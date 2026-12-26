using System;
using System.Collections.Generic;
using System.Globalization;
using InnoEditor.Annotations;
using InnoEngine.Input;
using InnoEngine.Reflection;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI.Samples;

/// <summary>
/// Drives every preset screen of a canvas with placeholder data so the kit can be previewed without a story runtime.
/// Add it to the GameObject that carries the <see cref="UICanvas"/>. Press T during play to swap the built-in theme.
/// </summary>
[StableTypeID("b5c6d7e8-f9a0-4b12-8cd3-e4f5a6b7c814")]
[Icon(IconIDs.CODE)]
public sealed class UIShowcase : GameBehavior
{
    private static readonly (string speaker, string text)[] LINES =
    [
        ("Airi", "Good morning! The rain finally stopped, so I walked the long way along the [color=#7fb8ff]river[/color]."),
        ("Airi", "You should have seen it... the whole street was [b]glowing[/b]."),
        (string.Empty, "She shakes the last drops from her umbrella and smiles. [i]Something is different today.[/i]"),
        ("Airi", "So, where shall we go first?")
    ];

    private readonly List<IDisposable> m_subscriptions = [];
    private readonly List<UIBacklogEntry> m_history = [];
    private readonly UISaveSlot?[] m_slots = new UISaveSlot?[18];
    private UICanvas? m_canvas;
    private int m_line = -1;

    /// <summary>
    /// Gets or sets a value indicating whether the showcase starts on the title screen instead of the dialogue.
    /// </summary>
    [SerializableProperty]
    [Header("Showcase", "Placeholder flow for previewing the UI kit.")]
    [InspectorName("Start On Title")]
    public bool startOnTitle { get; set; } = true;

    /// <inheritdoc/>
    protected override void Start()
    {
        if (!gameObject.TryGetComponent(out m_canvas) || m_canvas is null)
        {
            return;
        }
        UICanvas canvas = m_canvas;
        RegisterImages(canvas);
        m_slots[0] = new UISaveSlot("The whole street was glowing.", "Chapter 1 - After the Rain", "2026-12-24 21:14", "thumb-0");
        m_slots[1] = new UISaveSlot("So, where shall we go first?", "Chapter 1 - After the Rain", "2026-12-25 09:02", "thumb-1");
        m_subscriptions.Add(canvas.Listen<UIItemSelectedEvent>(OnItem));
        m_subscriptions.Add(canvas.Listen<UIActionEvent>(OnAction));
        m_subscriptions.Add(canvas.Listen<UIDialogueAdvanceEvent>(_ => Next()));
        m_subscriptions.Add(canvas.Listen<UIConfirmEvent>(OnConfirm));
        m_subscriptions.Add(canvas.Listen<UIValueChangedEvent>(OnValue));
        TitleScreen? title = canvas.Find<TitleScreen>();
        DialogueBox? dialogue = canvas.Find<DialogueBox>();
        if (title is not null && startOnTitle)
        {
            title.Show();
            dialogue?.Hide();
        }
        else
        {
            title?.Hide();
            Next();
        }
    }

    /// <inheritdoc/>
    protected override void Update()
    {
        if (m_canvas is { } canvas && Input.WasKeyPressed(KeyCode.T))
        {
            canvas.builtInTheme = canvas.builtInTheme == UIBuiltInTheme.Midnight ? UIBuiltInTheme.Sakura : UIBuiltInTheme.Midnight;
            canvas.Find<ToastNotification>()?.Notify("Theme: " + canvas.builtInTheme);
        }
    }

    /// <inheritdoc/>
    protected override void OnDestroy()
    {
        foreach (IDisposable subscription in m_subscriptions)
        {
            subscription.Dispose();
        }
        m_subscriptions.Clear();
    }

    private void Next()
    {
        if (m_canvas?.Find<DialogueBox>() is not { } dialogue)
        {
            return;
        }
        m_line++;
        if (m_line >= LINES.Length)
        {
            m_line = -1;
            m_canvas.Find<ChoiceMenu>()?.Show(["Walk to the old bookshop", "Take the tram downtown", "Stay and watch the sky"], "Where to?");
            return;
        }
        (string speaker, string text) = LINES[m_line];
        dialogue.avatarKey = speaker.Length > 0 ? "avatar" : string.Empty;
        dialogue.Present(speaker, text);
        m_history.Add(new UIBacklogEntry(speaker, text));
    }

    private void OnItem(UIItemSelectedEvent selected)
    {
        UICanvas canvas = m_canvas!;
        switch (selected.source)
        {
            case TitleScreen title:
                switch (selected.index)
                {
                    case 0 or 1:
                        title.Hide();
                        Next();
                        break;
                    case 2:
                        OpenSlots(UISaveLoadMode.Load);
                        break;
                    case 3:
                        OpenGallery(0);
                        break;
                    case 4:
                        canvas.Find<SettingsScreen>()?.Open();
                        break;
                    default:
                        canvas.Find<ConfirmDialog>()?.Ask("Return to the desktop?", "quit");
                        break;
                }
                break;
            case ChoiceMenu:
                canvas.Find<ToastNotification>()?.Notify("You chose: " + selected.label);
                Next();
                break;
            case SaveLoadScreen when selected.label == "save":
                canvas.Find<ConfirmDialog>()?.Ask(
                    "Save to slot " + (selected.index + 1).ToString(CultureInfo.InvariantCulture) + "?",
                    "save:" + selected.index.ToString(CultureInfo.InvariantCulture)
                );
                break;
            case SaveLoadScreen screen:
                screen.Close();
                canvas.Find<ToastNotification>()?.Notify("Loaded slot " + (selected.index + 1).ToString(CultureInfo.InvariantCulture));
                break;
            case GalleryScreen:
                canvas.Find<ToastNotification>()?.Notify("Opened " + selected.label);
                break;
        }
    }

    private void OnAction(UIActionEvent action)
    {
        UICanvas canvas = m_canvas!;
        DialogueBox? dialogue = canvas.Find<DialogueBox>();
        switch (action.actionID)
        {
            case "quick.auto" when dialogue is not null:
                dialogue.autoActive = !dialogue.autoActive;
                break;
            case "quick.skip" when dialogue is not null:
                dialogue.skipActive = !dialogue.skipActive;
                break;
            case "quick.log":
                if (canvas.Find<BacklogScreen>() is { } backlog)
                {
                    backlog.SetEntries(m_history);
                    backlog.Open();
                }
                break;
            case "quick.save":
                OpenSlots(UISaveLoadMode.Save);
                break;
            case "quick.load":
                OpenSlots(UISaveLoadMode.Load);
                break;
            case "quick.settings":
                canvas.Find<SettingsScreen>()?.Open();
                break;
            case "quick.hide":
                canvas.Find<ToastNotification>()?.Notify("The host hides the window here.");
                break;
            case "tab:0" or "tab:1" when action.source is GalleryScreen:
                OpenGallery(action.actionID[^1] - '0');
                break;
        }
    }

    private void OnConfirm(UIConfirmEvent answer)
    {
        if (!answer.confirmed || !answer.context.StartsWith("save:", StringComparison.Ordinal))
        {
            return;
        }
        int index = int.Parse(answer.context.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture);
        (string speaker, string text) = LINES[Math.Max(0, m_line)];
        m_slots[index] = new UISaveSlot(UIRichText.Parse(text).plainText, "Chapter 1 - After the Rain", "2026-12-27 01:30", "thumb-" + (index % 6).ToString(CultureInfo.InvariantCulture));
        _ = speaker;
        m_canvas!.Find<SaveLoadScreen>()?.SetSlots(m_slots);
        m_canvas.Find<ToastNotification>()?.Notify("Saved.");
    }

    private void OnValue(UIValueChangedEvent changed)
    {
        if (changed.actionID == SettingsScreen.TEXT_SPEED && m_canvas!.Find<DialogueBox>() is { } dialogue)
        {
            dialogue.charactersPerSecond = 10f + changed.value * 110f;
        }
    }

    private void OpenSlots(UISaveLoadMode mode)
    {
        if (m_canvas!.Find<SaveLoadScreen>() is not { } screen)
        {
            return;
        }
        screen.mode = mode;
        screen.SetSlots(m_slots);
        screen.Open();
    }

    private void OpenGallery(int tab)
    {
        if (m_canvas!.Find<GalleryScreen>() is not { } gallery)
        {
            return;
        }
        var items = new List<UIGalleryItem>();
        for (int index = 0; index < 16; index++)
        {
            string title = (tab == 0 ? "Scene " : "Track ") + (index + 1).ToString("00", CultureInfo.InvariantCulture);
            items.Add(new UIGalleryItem(title, index < 7, tab == 0 ? "thumb-" + (index % 6).ToString(CultureInfo.InvariantCulture) : string.Empty));
        }
        gallery.activeTab = tab;
        gallery.SetItems(items);
        if (!gallery.visible)
        {
            gallery.Open();
        }
    }

    private static void RegisterImages(UICanvas canvas)
    {
        (byte r, byte g, byte b)[] palette =
        [
            (88, 126, 214), (214, 120, 150), (96, 176, 150), (226, 170, 96), (140, 110, 200), (90, 160, 200)
        ];
        for (int index = 0; index < palette.Length; index++)
        {
            canvas.RegisterImage("thumb-" + index.ToString(CultureInfo.InvariantCulture), 64, 36, Gradient(64, 36, palette[index]));
        }
        canvas.RegisterImage("avatar", 48, 48, Gradient(48, 48, (236, 170, 190)));
    }

    private static byte[] Gradient(
        int width,
        int height,
        (byte r, byte g, byte b) color
    ) {
        byte[] pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float shade = 0.55f + 0.45f * (1f - (x + y) / (float)(width + height));
                int offset = (y * width + x) * 4;
                pixels[offset] = (byte)(color.r * shade);
                pixels[offset + 1] = (byte)(color.g * shade);
                pixels[offset + 2] = (byte)(color.b * shade);
                pixels[offset + 3] = byte.MaxValue;
            }
        }
        return pixels;
    }
}
