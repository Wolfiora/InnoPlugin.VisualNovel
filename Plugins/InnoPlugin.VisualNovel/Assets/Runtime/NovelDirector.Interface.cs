using System;
using System.Collections.Generic;
using InnoEngine.Mathematics;
using InnoEngine.Scene;
using InnoPlugin.VisualNovel.Narrative;
using InnoPlugin.VisualNovel.Stage;
using InnoPlugin.VisualNovel.UI;

namespace InnoPlugin.VisualNovel;

public sealed partial class NovelDirector
{
    private const string TITLE_NEW_GAME = "New Game";
    private const string TITLE_CONTINUE = "Continue";
    private const string TITLE_LOAD = "Load";
    private const string TITLE_SETTINGS = "Settings";
    private const string CONFIRM_TITLE = "title";
    private const float DIALOGUE_MARGIN = 48f;
    private const float CHOICE_LIFT = 170f;
    private const float MIN_TEXT_SPEED = 12f;
    private const float MAX_TEXT_SPEED = 120f;
    private const float MIN_AUTO_DELAY = 0.4f;
    private const float MAX_AUTO_DELAY = 4f;

    private readonly List<IDisposable> m_listeners = [];
    private UICanvas? m_canvas;
    private DialogueBox? m_dialogue;
    private ChoiceMenu? m_choices;
    private TitleScreen? m_title;
    private SaveLoadScreen? m_saves;
    private SettingsScreen? m_settings;
    private BacklogScreen? m_backlog;
    private ConfirmDialog? m_confirm;
    private ToastNotification? m_toast;
    private bool m_dialogueHidden;

    private void EnsurePresentation()
    {
        if (m_canvas is not null)
        {
            return;
        }

        GameScene scene = gameObject.scene;
        foreach (GameSystem system in scene.GetSystems())
        {
            if (system is StageSystem found)
            {
                m_stage = found;
                break;
            }
        }

        m_stage ??= scene.AddSystem<StageSystem>();
        if (scene.GetComponents<StageCamera>().Count == 0)
        {
            scene.CreateObject("Stage Camera").AddComponent<StageCamera>();
        }

        IReadOnlyList<UICanvas> canvases = scene.GetComponents<UICanvas>();
        m_canvas = canvases.Count > 0 ? canvases[0] : scene.CreateObject("Interface").AddComponent<UICanvas>();

        // The stage camera renders the output; the canvas only overlays it.
        m_canvas.drawBackground = false;
        m_dialogue = Require<DialogueBox>("Dialogue Box", new Vector2(0f, DIALOGUE_MARGIN - UICanvas.REFERENCE_HEIGHT * 0.5f + 160f));
        m_choices = Require<ChoiceMenu>("Choice Menu", new Vector2(0f, CHOICE_LIFT));
        m_choices.sharePointer = true;
        m_title = Require<TitleScreen>("Title Screen");
        m_saves = Require<SaveLoadScreen>("Save Load Screen");
        m_settings = Require<SettingsScreen>("Settings Screen");
        m_backlog = Require<BacklogScreen>("Backlog Screen");
        m_confirm = Require<ConfirmDialog>("Confirm Dialog");
        m_toast = Require<ToastNotification>(
            "Toast",
            new Vector2(UICanvas.REFERENCE_WIDTH * 0.5f - 320f, UICanvas.REFERENCE_HEIGHT * 0.5f - 78f)
        );
        HideMenus();
        m_dialogue.Hide();

        m_listeners.Add(m_canvas.Listen<UIDialogueAdvanceEvent>(_ => Advance()));
        m_listeners.Add(m_canvas.Listen<UIItemSelectedEvent>(OnItemSelected));
        m_listeners.Add(m_canvas.Listen<UIActionEvent>(OnAction));
        m_listeners.Add(m_canvas.Listen<UIValueChangedEvent>(OnValueChanged));
        m_listeners.Add(m_canvas.Listen<UIConfirmEvent>(OnConfirm));
        m_listeners.Add(m_canvas.Listen<UISoundEvent>(OnSound));
        ApplyProfile();
    }

    private void ReleaseInterface()
    {
        foreach (IDisposable listener in m_listeners)
        {
            listener.Dispose();
        }
        m_listeners.Clear();
        m_canvas = null;
    }

    private TElement Require<TElement>(
        string objectName,
        Vector2 position = default
    ) where TElement : UIElement
    {
        if (m_canvas!.Find<TElement>() is { } existing)
        {
            return existing;
        }

        GameObject created = gameObject.scene.CreateObject(objectName);
        created.transform.SetParent(m_canvas.transform);
        created.transform.localPosition = new Vector3(position.x, position.y, 0f);
        return created.AddComponent<TElement>();
    }

    private void PresentTitle()
    {
        HideMenus();
        m_dialogue!.Hide();
        m_title!.title = title;
        m_title.subtitle = subtitle;
        m_title.drawBackdrop = titleBackground is null;
        m_title.items = [TITLE_NEW_GAME, TITLE_CONTINUE, TITLE_LOAD, TITLE_SETTINGS];
        m_title.Show();
    }

    private void PresentDialogue(
        string speaker,
        string markup
    ) {
        m_dialogueHidden = false;
        m_dialogue!.Present(speaker, markup);
    }

    private void PresentChoices(
        string[] options,
        string prompt
    ) => m_choices!.Show(options, prompt);

    private void HideChoices()
    {
        if (m_choices is { isShown: true } && m_canvas?.Pop(m_choices) != true)
        {
            m_choices.Hide();
        }
    }

    private void HideMenus()
    {
        HideChoices();
        m_title?.Hide();
        Close(m_saves);
        Close(m_settings);
        Close(m_backlog);
    }

    private static void Close(UIScreen? screen)
    {
        if (screen is { isShown: true })
        {
            screen.Close();
        }
    }

    private bool IsMenuOpen()
        => m_saves is { isShown: true }
           || m_settings is { isShown: true }
           || m_backlog is { isShown: true }
           || m_confirm is { isShown: true }
           || m_dialogueHidden;

    private bool IsRevealing() => m_dialogue is { isRevealing: true };

    private void SyncQuickMenu()
    {
        if (m_dialogue is not null)
        {
            m_dialogue.autoActive = m_auto;
            m_dialogue.skipActive = m_skip;
        }
    }

    private void Notify(string message)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            m_toast?.Notify(message);
        }
    }

    private void ApplyTextSpeed()
    {
        if (m_dialogue is not null)
        {
            m_dialogue.charactersPerSecond = m_profile.textSpeed;
        }
    }

    private void OpenSaves(UISaveLoadMode mode)
    {
        var slots = new UISaveSlot?[NovelStorage.SLOT_COUNT];
        for (int index = 0; index < slots.Length; index++)
        {
            if (m_storage.slots[index] is { } save)
            {
                slots[index] = new UISaveSlot(
                    "Slot " + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    save.speaker.Length > 0 ? save.speaker + ": " + save.caption : save.caption,
                    save.savedAt
                );
            }
        }

        m_saves!.mode = mode;
        m_saves.SetSlots(slots);
        m_saves.Open();
    }

    private void OpenSettings()
    {
        m_settings!.SetValue(
            SettingsScreen.TEXT_SPEED,
            (m_profile.textSpeed - MIN_TEXT_SPEED) / (MAX_TEXT_SPEED - MIN_TEXT_SPEED)
        );
        m_settings.SetValue(
            SettingsScreen.AUTO_SPEED,
            1f - (m_profile.autoDelay - MIN_AUTO_DELAY) / (MAX_AUTO_DELAY - MIN_AUTO_DELAY)
        );
        m_settings.SetValue(SettingsScreen.MASTER_VOLUME, m_profile.masterVolume);
        m_settings.SetValue(SettingsScreen.MUSIC_VOLUME, m_profile.musicVolume);
        m_settings.SetValue(SettingsScreen.SOUND_VOLUME, m_profile.soundVolume);
        m_settings.SetValue(SettingsScreen.VOICE_VOLUME, m_profile.voiceVolume);
        m_settings.Open();
    }

    private void OpenBacklog()
    {
        var entries = new List<UIBacklogEntry>();
        if (m_executor is not null)
        {
            foreach (NarrativeBacklogEntry entry in m_executor.backlog)
            {
                entries.Add(new UIBacklogEntry(entry.speaker ?? string.Empty, entry.text ?? string.Empty));
            }
        }

        m_backlog!.SetEntries(entries);
        m_backlog.page = m_backlog.pageCount - 1;
        m_backlog.Open();
    }

    private void OnItemSelected(UIItemSelectedEvent selected)
    {
        if (ReferenceEquals(selected.source, m_choices))
        {
            Choose(selected.index);
        }
        else if (ReferenceEquals(selected.source, m_saves))
        {
            SelectSlot(selected.index);
        }
        else if (ReferenceEquals(selected.source, m_title))
        {
            SelectTitleCommand(selected.label);
        }
    }

    private void SelectTitleCommand(string command)
    {
        switch (command)
        {
            case TITLE_NEW_GAME when story is not null:
                StartStory();
                break;
            case TITLE_NEW_GAME:
                Notify("Assign a story to the Novel Director first.");
                break;
            case TITLE_CONTINUE:
                Continue();
                break;
            case TITLE_LOAD:
                OpenSaves(UISaveLoadMode.Load);
                break;
            case TITLE_SETTINGS:
                OpenSettings();
                break;
        }
    }

    private void Continue()
    {
        int latest = -1;
        for (int index = 0; index < NovelStorage.SLOT_COUNT; index++)
        {
            if (m_storage.slots[index] is { } save
                && (latest < 0 || string.CompareOrdinal(save.savedAt, m_storage.slots[latest]!.savedAt) >= 0))
            {
                latest = index;
            }
        }

        if (latest < 0)
        {
            Notify("There is no save to continue from.");
        }
        else
        {
            Load(latest);
        }
    }

    private void SelectSlot(int slot)
    {
        if (m_saves!.mode == UISaveLoadMode.Save)
        {
            if (Save(slot))
            {
                Close(m_saves);
                Notify("Saved to slot " + (slot + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
            }
        }
        else if (!Load(slot) && m_storage.slots[slot] is null)
        {
            Notify("This slot is empty.");
        }
    }

    private void OnAction(UIActionEvent action)
    {
        if (ReferenceEquals(action.source, m_dialogue))
        {
            RunQuickAction(action.actionID);
        }
    }

    private void RunQuickAction(string actionID)
    {
        if (m_dialogueHidden)
        {
            m_dialogueHidden = false;
            m_dialogue!.Show();
            return;
        }

        switch (actionID)
        {
            case "quick.auto":
                autoMode = !m_auto;
                break;
            case "quick.skip":
                skipMode = !m_skip;
                break;
            case "quick.log":
                OpenBacklog();
                break;
            case "quick.save":
                OpenSaves(UISaveLoadMode.Save);
                break;
            case "quick.load":
                OpenSaves(UISaveLoadMode.Load);
                break;
            case "quick.settings":
                OpenSettings();
                break;
            case "quick.hide":
                m_dialogueHidden = true;
                m_dialogue!.Hide();
                Notify("Dialogue hidden. Open the quick menu or press Escape to bring it back.");
                break;
            case "quick.title":
                m_confirm!.Ask("Return to the title screen? Unsaved progress will be lost.", CONFIRM_TITLE);
                break;
        }
    }

    private void OnValueChanged(UIValueChangedEvent changed)
    {
        if (!ReferenceEquals(changed.source, m_settings))
        {
            return;
        }

        float value = Math.Clamp(changed.value, 0f, 1f);
        switch (changed.actionID)
        {
            case SettingsScreen.TEXT_SPEED:
                m_profile.textSpeed = MIN_TEXT_SPEED + (MAX_TEXT_SPEED - MIN_TEXT_SPEED) * value;
                break;
            case SettingsScreen.AUTO_SPEED:
                m_profile.autoDelay = MAX_AUTO_DELAY - (MAX_AUTO_DELAY - MIN_AUTO_DELAY) * value;
                break;
            case SettingsScreen.MASTER_VOLUME:
                m_profile.masterVolume = value;
                break;
            case SettingsScreen.MUSIC_VOLUME:
                m_profile.musicVolume = value;
                break;
            case SettingsScreen.SOUND_VOLUME:
                m_profile.soundVolume = value;
                break;
            case SettingsScreen.VOICE_VOLUME:
                m_profile.voiceVolume = value;
                break;
            default:
                return;
        }

        ApplyProfile();
        m_storage.SaveProfile(m_profile);
    }

    private void OnConfirm(UIConfirmEvent confirm)
    {
        if (confirm.confirmed && confirm.context == CONFIRM_TITLE)
        {
            ShowTitle();
        }
    }

    private void OnSound(UISoundEvent sound)
    {
        if (sound.clip is not null)
        {
            m_audio.Play(NovelAudioChannel.Sound, sound.clip);
        }
    }
}
