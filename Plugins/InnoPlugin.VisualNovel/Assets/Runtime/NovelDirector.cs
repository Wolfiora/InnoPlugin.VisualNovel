using System.Collections.Generic;
using System;
using System.Linq;
using InnoEditor.Annotations;
using InnoEngine.Assets;
using InnoEngine.Audio;
using InnoEngine.Core;
using InnoEngine.Rendering;
using InnoEngine.Scene;
using InnoEngine.Serialization;
using InnoEngine.Reflection;
using InnoPlugin.VisualNovel.Narrative;
using InnoPlugin.VisualNovel.Stage;
using InnoPlugin.VisualNovel.UI;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// Runs a narrative story in a scene: it drives the stage, the interface, audio and save slots.
/// </summary>
/// <remarks>
/// Add one director to a scene, assign a story and name the resources the script refers to. Everything else is
/// optional: a <see cref="StageSystem"/>, a <see cref="StageCamera"/>, a <see cref="UICanvas"/> and the screens
/// are reused when the scene already has them and created when it does not, so an authored layout always wins.
/// The director holds no rendering or widget logic of its own; it only translates narrative requests.
/// </remarks>
[StableTypeID("7c1e2a40-53b6-4d0f-8a67-1f2e3d4c5b10")]
[Icon(IconIDs.SCRIPT)]
public sealed partial class NovelDirector : GameBehavior
{
    private readonly NovelAudioMixer m_audio = new();
    private readonly NovelStorage m_storage = new();
    private NovelProfile m_profile = new();
    private readonly Dictionary<NovelActor, StageCharacterAsset> m_characters = [];
    private NarrativeStoryAsset? m_story;
    private NarrativeExecutor? m_executor;
    private StageSystem? m_stage;
    private NovelPhase m_phase;
    private bool m_restoring;
    private bool m_auto;
    private bool m_skip;
    private float m_autoTimer;
    private float m_skipTimer;
    private float m_waitTimer;

    /// <summary>
    /// Gets or sets the project path of the story to run.
    /// </summary>
    [SerializableProperty]
    [Header("Story", "The script this director plays.")]
    [InspectorName("Story Path")]
    [Tooltip("Project path of a Visual Novel Story asset, for example Stories/Chapter One.vnstory.")]
    public string storyPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets the story at <see cref="storyPath"/>, or <see langword="null"/> when the path names no story.
    /// </summary>
    /// <remarks>
    /// The story is named by path because the host Inspector cannot yet reference script-defined asset types.
    /// </remarks>
    public NarrativeStoryAsset? story
    {
        get
        {
            if (m_story is null && !string.IsNullOrWhiteSpace(storyPath)
                && InnoEngine.Assets.Assets.TryLoad(AssetPath.Project(storyPath.Trim()), out NarrativeStoryAsset? loaded)
            ) {
                m_story = loaded;
            }
            return m_story;
        }
    }

    /// <summary>
    /// Gets or sets the label a new game starts from; empty starts at the first chapter.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Start Label")]
    [Tooltip("Label a new game starts from. Leave empty to start at the beginning of the first chapter.")]
    public string startLabel { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether the director starts by itself when the scene starts.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Play On Start")]
    public bool playOnStart { get; set; } = true;

    /// <summary>
    /// Gets or sets whether a title screen is shown before the story.
    /// </summary>
    [SerializableProperty]
    [Header("Title Screen", "Shown before the story and after it ends.")]
    [InspectorName("Show Title Screen")]
    public bool showTitleScreen { get; set; } = true;

    /// <summary>
    /// Gets or sets the game title shown on the title screen.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Title")]
    public string title { get; set; } = "Visual Novel";

    /// <summary>
    /// Gets or sets the line shown under the title.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Subtitle")]
    public string subtitle { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the background shown behind the title screen.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Title Background")]
    public TextureAsset? titleBackground { get; set; }

    /// <summary>
    /// Gets or sets the music played on the title screen.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Title Music")]
    public AudioClipAsset? titleMusic { get; set; }

    /// <summary>
    /// Gets what the director is presenting.
    /// </summary>
    public NovelPhase phase => m_phase;

    /// <summary>
    /// Gets the running narrative executor, or <see langword="null"/> outside a story.
    /// </summary>
    public NarrativeExecutor? executor => m_executor;

    /// <summary>
    /// Gets the audio mixer used for music, ambience, sound effects and voice.
    /// </summary>
    public NovelAudioMixer audio => m_audio;

    /// <summary>
    /// Gets the player preferences and cross-save data.
    /// </summary>
    public NovelProfile profile => m_profile;

    /// <summary>
    /// Gets or sets whether lines advance by themselves after they are fully shown.
    /// </summary>
    public bool autoMode
    {
        get => m_auto;
        set
        {
            m_auto = value;
            m_autoTimer = 0f;
            if (value)
            {
                m_skip = false;
            }
            SyncQuickMenu();
        }
    }

    /// <summary>
    /// Gets or sets whether lines are fast-forwarded until the next choice.
    /// </summary>
    public bool skipMode
    {
        get => m_skip;
        set
        {
            m_skip = value;
            m_skipTimer = 0f;
            if (value)
            {
                m_auto = false;
            }
            SyncQuickMenu();
        }
    }

    /// <summary>
    /// Shows the title screen, stopping any running story.
    /// </summary>
    public void ShowTitle()
    {
        EnsurePresentation();
        StopStory();
        m_phase = NovelPhase.Title;
        m_stage!.HideAllCharacters(StageTransition.none);
        _ = m_stage.SetBackground(titleBackground, StageTransition.Fade(0.4f));
        if (titleMusic is not null)
        {
            m_audio.Play(NovelAudioChannel.Music, titleMusic, loop: true, fadeIn: 0.8f);
        }
        PresentTitle();
    }

    /// <summary>
    /// Starts the story from the beginning or from a label.
    /// </summary>
    /// <param name="label">
    /// The label to start from; <see langword="null"/> or empty uses <see cref="startLabel"/>.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// No story is assigned, or the story does not compile.
    /// </exception>
    public void StartStory(string? label = null)
    {
        EnsurePresentation();
        StopStory();
        NarrativeExecutor created = CreateExecutor();
        m_phase = NovelPhase.Story;
        HideMenus();
        m_stage!.HideAllCharacters(StageTransition.none);
        string entry = string.IsNullOrWhiteSpace(label) ? startLabel : label;
        created.Start(string.IsNullOrWhiteSpace(entry) ? null : entry);
    }

    /// <summary>
    /// Advances past the current line or wait.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the story was waiting for an advance.
    /// </returns>
    public bool Advance()
    {
        if (m_executor is not { state: NarrativeExecutionState.WaitingForAdvance } running)
        {
            return false;
        }

        m_waitTimer = 0f;
        m_autoTimer = 0f;
        m_stage?.SkipAll();
        running.Advance();
        return true;
    }

    /// <summary>
    /// Answers the current menu.
    /// </summary>
    /// <param name="choice">
    /// The zero-based index among the choices offered to the player.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the story was waiting for that choice.
    /// </returns>
    public bool Choose(int choice)
    {
        if (m_executor is not { state: NarrativeExecutionState.WaitingForChoice, pending: { } menu } running)
        {
            return false;
        }

        NarrativeRequestChoice[] offered = menu.choices.Where(static value => value.isEnabled).ToArray();
        if (choice < 0 || choice >= offered.Length)
        {
            return false;
        }

        m_skip = false;
        SyncQuickMenu();
        HideChoices();
        running.Choose(offered[choice].index);
        return true;
    }

    /// <summary>
    /// Returns to the previous line or menu.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when there was a previous point to return to.
    /// </returns>
    public bool Rollback()
    {
        if (m_executor is not { canRollback: true } running)
        {
            return false;
        }

        HideChoices();
        running.Rollback();
        return true;
    }

    /// <summary>
    /// Writes the current position to a save slot.
    /// </summary>
    /// <param name="slot">
    /// The zero-based slot index, below <see cref="NovelStorage.SLOT_COUNT"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a story was running and the slot was written.
    /// </returns>
    public bool Save(int slot)
    {
        if (m_executor is not { } running || m_phase != NovelPhase.Story)
        {
            return false;
        }

        NarrativeRequest? pending = running.pending;
        m_storage.SaveSlot(
            slot,
            new NovelSave
            {
                narrative = SessionSnapshots.Serialize(running.CaptureSnapshot()),
                caption = pending?.text ?? string.Empty,
                speaker = pending?.speakerName ?? string.Empty,
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)
            }
        );
        StoreProfile();
        return true;
    }

    /// <summary>
    /// Restores the position stored in a save slot.
    /// </summary>
    /// <param name="slot">
    /// The zero-based slot index, below <see cref="NovelStorage.SLOT_COUNT"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the slot held a save of this story and it was restored.
    /// </returns>
    public bool Load(int slot)
    {
        if (slot < 0 || slot >= NovelStorage.SLOT_COUNT || m_storage.slots[slot]?.narrative is not { Length: > 0 } bytes)
        {
            return false;
        }

        NarrativeSnapshot snapshot;
        try
        {
            snapshot = SessionSnapshots.Deserialize<NarrativeSnapshot>(bytes);
        }
        catch (Exception exception) when (exception is System.IO.InvalidDataException or InvalidOperationException)
        {
            Notify("This save could not be read.");
            return false;
        }

        EnsurePresentation();
        StopStory();
        NarrativeExecutor created = CreateExecutor();
        if (!string.Equals(snapshot.programHash, created.program.hash, StringComparison.Ordinal))
        {
            // The story changed since the slot was written; its instruction indices no longer mean anything.
            m_executor = null;
            Notify("This save belongs to a different version of the story.");
            return false;
        }

        m_phase = NovelPhase.Story;
        HideMenus();
        created.Restore(snapshot);
        return true;
    }

    /// <inheritdoc/>
    protected override void Start()
    {
        m_storage.LoadProfile(
            loaded =>
            {
                if (loaded is not null)
                {
                    m_profile = loaded;
                    ApplyProfile();
                }
            }
        );
        m_storage.LoadSlots();
        if (!playOnStart)
        {
            return;
        }

        if (showTitleScreen)
        {
            ShowTitle();
        }
        else if (story is not null)
        {
            StartStory();
        }
    }

    /// <inheritdoc/>
    protected override void Update()
    {
        float deltaTime = MathF.Max(0f, Time.deltaTime);
        m_storage.Update();
        m_audio.Update(deltaTime);
        if (m_phase != NovelPhase.Story || m_executor is not { } running || IsMenuOpen())
        {
            return;
        }

        if (running.state != NarrativeExecutionState.WaitingForAdvance || running.pending is not { } pending)
        {
            return;
        }

        if (pending.kind == NarrativeRequestKind.Wait)
        {
            m_waitTimer -= deltaTime;
            if (m_waitTimer <= 0f || m_skip)
            {
                Advance();
            }
            return;
        }

        if (pending.kind != NarrativeRequestKind.Dialogue)
        {
            Advance();
            return;
        }

        UpdateReading(deltaTime);
    }

    /// <inheritdoc/>
    protected override void OnDestroy()
    {
        StopStory();
        ReleaseInterface();
    }

    private NarrativeExecutor CreateExecutor()
    {
        if (story is null)
        {
            throw new InvalidOperationException("The Novel Director has no Visual Novel Story assigned.");
        }

        NovelCommands.Register();
        NarrativeExecutor created = story.CreateExecutor();
        created.RestorePersistent(m_profile.persistent);
        created.RestoreSeen(m_profile.seen);
        created.presenter = this;
        m_executor = created;
        return created;
    }

    private void StopStory()
    {
        if (m_executor is not null)
        {
            StoreProfile();
            m_executor.presenter = null;
            m_executor = null;
        }

        m_auto = false;
        m_skip = false;
        m_restoring = false;
        m_waitTimer = 0f;
        m_audio.StopAll();
        m_phase = NovelPhase.Idle;
    }

    private void StoreProfile()
    {
        if (m_executor is not null)
        {
            m_profile.persistent = m_executor.CapturePersistent();
            m_profile.seen = m_executor.CaptureSeen();
        }
        m_storage.SaveProfile(m_profile);
    }

    private void ApplyProfile()
    {
        m_audio.masterVolume = m_profile.masterVolume;
        m_audio.SetVolume(NovelAudioChannel.Music, m_profile.musicVolume);
        m_audio.SetVolume(NovelAudioChannel.Ambience, m_profile.musicVolume);
        m_audio.SetVolume(NovelAudioChannel.Sound, m_profile.soundVolume);
        m_audio.SetVolume(NovelAudioChannel.Voice, m_profile.voiceVolume);
        ApplyTextSpeed();
    }
}
