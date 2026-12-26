using System;
using InnoEditor.PlayMode;
using InnoEngine.Input;
using InnoEngine.Mathematics;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI.Tests;

/// <summary>
/// Functional acceptance of the UI kit contracts: typewriter timing, choice input and theme swapping.
/// </summary>
public static class UIKitTests
{
    [EditorTest]
    public static void TypewriterRevealsAtConfiguredSpeed(EditorTestContext context)
    {
        var typewriter = new UITypewriter { charactersPerSecond = 10f, punctuationPause = 0f };
        typewriter.Begin(UIRichText.Parse("abcdefghij"));
        context.assert.Equal(0, typewriter.visibleCount);
        typewriter.Advance(0.5f);
        context.assert.Equal(5, typewriter.visibleCount);
        context.assert.True(!typewriter.isComplete, "The reveal finished too early.");
        typewriter.Advance(0.55f);
        context.assert.True(typewriter.isComplete, "The reveal did not finish in time.");
    }

    [EditorTest]
    public static void TypewriterPausesAfterPunctuation(EditorTestContext context)
    {
        var typewriter = new UITypewriter { charactersPerSecond = 10f, punctuationPause = 0.5f };
        typewriter.Begin(UIRichText.Parse("Hi. Yo"));
        typewriter.Advance(0.3f);
        context.assert.Equal(3, typewriter.visibleCount);
        typewriter.Advance(0.3f);
        context.assert.Equal(3, typewriter.visibleCount);
        typewriter.Advance(0.3f);
        context.assert.Equal(4, typewriter.visibleCount);
    }

    [EditorTest]
    public static void TypewriterSkipRevealsEverything(EditorTestContext context)
    {
        var typewriter = new UITypewriter { charactersPerSecond = 1f };
        typewriter.Begin(UIRichText.Parse("A long line that would take a while."));
        typewriter.Skip();
        context.assert.True(typewriter.isComplete, "Skip left characters hidden.");
        context.assert.True(!typewriter.Advance(1f), "A completed reveal reported progress.");
    }

    [EditorTest]
    public static void RichTextKeepsLayoutWhileRevealing(EditorTestContext context)
    {
        UIRichText text = UIRichText.Parse("[b]Bold[/b] and [color=#ff0000]red[/color] <ok>");
        context.assert.Equal("Bold and red <ok>", text.plainText);
        string full = text.ToMarkup();
        context.assert.True(full.Contains("font-weight:bold"), "Bold tag was not applied.");
        context.assert.True(full.Contains("color:#ff0000"), "Color tag was not applied.");
        context.assert.True(full.Contains("&lt;ok&gt;"), "Markup characters were not escaped.");
        string partial = text.ToMarkup(2);
        context.assert.True(partial.Contains("color:#00000000"), "Hidden characters were not kept in place.");
    }

    [PlayTest(randomSeed = 1)]
    public static void DialogueBoxRevealsThenAdvances(PlayTestContext context)
    {
        UIKitProbe probe = CreateProbe(context, "dialogue", out GameObject root);
        DialogueBox dialogue = context.scene.CreateObject("Dialogue", root.transform).AddComponent<DialogueBox>();
        dialogue.charactersPerSecond = 20f;
        dialogue.punctuationPause = 0f;
        context.Step(4);
        context.assert.True(probe.revealing, "The reveal did not start.");
        int early = probe.visibleCharacters;
        context.Step(10);
        context.assert.True(probe.visibleCharacters > early, "Characters did not appear over time.");
        context.assert.True(probe.revealing, "The reveal finished before it was skipped.");
        Focus(context);
        Press(context, KeyCode.Enter);
        context.assert.True(!probe.revealing, "Enter did not complete the reveal.");
        context.assert.Equal(1, probe.revealed);
        context.assert.Equal(0, probe.advanced);
        Press(context, KeyCode.Enter);
        context.assert.Equal(1, probe.advanced);
    }

    [PlayTest(randomSeed = 1)]
    public static void ChoiceIsSelectedByKeyboard(PlayTestContext context)
    {
        UIKitProbe probe = CreateProbe(context, "choices", out GameObject root);
        context.scene.CreateObject("Choices", root.transform).AddComponent<ChoiceMenu>();
        context.Step(4);
        context.assert.True(probe.menuOpen, "The menu did not open.");
        Focus(context);
        Press(context, KeyCode.DownArrow);
        Press(context, KeyCode.DownArrow);
        context.assert.Equal(0, probe.selections);
        Press(context, KeyCode.Enter);
        context.assert.Equal(1, probe.selections);
        context.assert.Equal(1, probe.selectedIndex);
        context.assert.Equal("Right", probe.selectedLabel);
        context.assert.True(!probe.menuOpen, "The menu stayed open after a choice.");
    }

    [PlayTest(randomSeed = 1)]
    public static void ChoiceIsSelectedByPointer(PlayTestContext context)
    {
        UIKitProbe probe = CreateProbe(context, "pointer", out GameObject root);
        ChoiceMenu menu = context.scene.CreateObject("Choices", root.transform).AddComponent<ChoiceMenu>();
        menu.size = new Vector2(8000f, 8000f);
        menu.optionHeight = 3900f;
        menu.optionSpacing = 20f;
        context.Step(5);
        context.assert.True(probe.presented, "The canvas has no HUD document, so pointer input cannot be tested.");
        Focus(context);
        Pointer(context, EditorRuntimeInputKind.PointerMove);
        context.Step(2);
        Pointer(context, EditorRuntimeInputKind.PointerDown);
        context.Step(2);
        Pointer(context, EditorRuntimeInputKind.PointerUp);
        context.Step(3);
        context.assert.Equal(1, probe.selections);
        context.assert.Equal(0, probe.selectedIndex);
        context.assert.Equal("Left", probe.selectedLabel);
    }

    [PlayTest(randomSeed = 1)]
    public static void ThemeSwapRestylesTheCanvas(PlayTestContext context)
    {
        UIKitProbe probe = CreateProbe(context, "theme", out GameObject root);
        context.scene.CreateObject("Button", root.transform).AddComponent<UIButton>();
        context.Step(3);
        int before = probe.revision;
        Color midnight = probe.accent;
        context.assert.True(before > 0, "The canvas never built its document.");
        context.Step(8);
        context.assert.True(probe.revision > before, "Changing the theme did not rebuild the document.");
        context.assert.True(probe.accent != midnight, "The built-in theme did not change the palette.");
        Color sakura = probe.accent;
        before = probe.revision;
        context.Step(8);
        context.assert.True(probe.revision > before, "Restoring the theme did not rebuild the document.");
        context.assert.True(probe.accent == midnight && probe.accent != sakura, "The original palette was not restored.");
    }

    private static UIKitProbe CreateProbe(
        PlayTestContext context,
        string scenario,
        out GameObject root
    ) {
        root = context.scene.CreateObject("Test Canvas");
        root.AddComponent<UICanvas>();
        UIKitProbe probe = root.AddComponent<UIKitProbe>();
        probe.scenario = scenario;
        return probe;
    }

    private static void Focus(PlayTestContext context)
        => context.Input(new EditorRuntimeInput { kind = EditorRuntimeInputKind.FocusAcquire, outputGeneration = context.outputGeneration });

    // An unrendered test preview keeps its HUD surface at one pixel, so the pointer targets that pixel
    // and the menu is sized to cover it with its first option.
    private static void Pointer(
        PlayTestContext context,
        EditorRuntimeInputKind kind
    ) => context.Input(
        new EditorRuntimeInput { kind = kind, button = MouseButton.Left, x = 0f, y = 0f, outputGeneration = context.outputGeneration }
    );

    private static void Press(
        PlayTestContext context,
        KeyCode key
    ) {
        context.KeyDown(key);
        context.Step(1);
        context.KeyUp(key);
        context.Step(1);
    }
}

/// <summary>
/// Drives the public UI kit API inside the simulated world and mirrors what it observes into serialized state,
/// because a PlayTest only sees the serialized scene after each step.
/// </summary>
public sealed class UIKitProbe : GameBehavior
{
    private const int SWAP_FRAME = 6;
    private const int RESTORE_FRAME = 12;
    private IDisposable? m_selected;
    private IDisposable? m_revealed;
    private IDisposable? m_advanced;
    private IDisposable? m_sounds;
    private int m_frame;

    /// <summary>
    /// Gets or sets which scenario the probe drives: dialogue, choices, pointer or theme.
    /// </summary>
    [SerializableProperty]
    public string scenario { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether the canvas owns a presented document.
    /// </summary>
    [SerializableProperty]
    public bool presented { get; set; }

    /// <summary>
    /// Gets or sets the observed document revision.
    /// </summary>
    [SerializableProperty]
    public int revision { get; set; }

    /// <summary>
    /// Gets or sets the observed accent color.
    /// </summary>
    [SerializableProperty]
    public Color accent { get; set; }

    /// <summary>
    /// Gets or sets whether the dialogue is still revealing.
    /// </summary>
    [SerializableProperty]
    public bool revealing { get; set; }

    /// <summary>
    /// Gets or sets the number of revealed dialogue characters.
    /// </summary>
    [SerializableProperty]
    public int visibleCharacters { get; set; }

    /// <summary>
    /// Gets or sets how many reveal-completed events arrived.
    /// </summary>
    [SerializableProperty]
    public int revealed { get; set; }

    /// <summary>
    /// Gets or sets how many advance events arrived.
    /// </summary>
    [SerializableProperty]
    public int advanced { get; set; }

    /// <summary>
    /// Gets or sets whether the choice menu is shown.
    /// </summary>
    [SerializableProperty]
    public bool menuOpen { get; set; }

    /// <summary>
    /// Gets or sets how many selection events arrived.
    /// </summary>
    [SerializableProperty]
    public int selections { get; set; }

    /// <summary>
    /// Gets or sets how many UI sound cues were announced.
    /// </summary>
    [SerializableProperty]
    public int sounds { get; set; }

    /// <summary>
    /// Gets or sets the last selected index.
    /// </summary>
    [SerializableProperty]
    public int selectedIndex { get; set; } = -1;

    /// <summary>
    /// Gets or sets the last selected caption.
    /// </summary>
    [SerializableProperty]
    public string selectedLabel { get; set; } = string.Empty;

    /// <inheritdoc/>
    protected override void Update()
    {
        UICanvas? canvas = gameObject.GetComponent<UICanvas>();
        if (canvas is null)
        {
            return;
        }
        m_frame++;
        if (m_frame == 2)
        {
            m_selected = canvas.Listen<UIItemSelectedEvent>(
                value =>
                {
                    selections++;
                    selectedIndex = value.index;
                    selectedLabel = value.label;
                }
            );
            m_sounds = canvas.Listen<UISoundEvent>(_ => sounds++);
            m_revealed = canvas.Listen<UITextRevealedEvent>(_ => revealed++);
            m_advanced = canvas.Listen<UIDialogueAdvanceEvent>(_ => advanced++);
            if (scenario == "dialogue")
            {
                canvas.Find<DialogueBox>()?.Present("Airi", "A line of dialogue that takes several frames to appear on screen.");
            }
            else if (scenario == "pointer")
            {
                canvas.Find<ChoiceMenu>()?.Show(["Left", "Right"]);
            }
            else if (scenario == "choices")
            {
                canvas.Find<ChoiceMenu>()?.Show(["Left", "Right", "Wait"], "Which way?");
            }
        }
        if (scenario == "theme" && m_frame == SWAP_FRAME)
        {
            canvas.builtInTheme = UIBuiltInTheme.Sakura;
        }
        if (scenario == "theme" && m_frame == RESTORE_FRAME)
        {
            canvas.builtInTheme = UIBuiltInTheme.Midnight;
        }
        presented = canvas.isPresented;
        revision = canvas.revision;
        accent = canvas.activeTheme.accent;
        if (canvas.Find<DialogueBox>() is { } dialogue)
        {
            revealing = dialogue.isRevealing;
            visibleCharacters = dialogue.visibleCharacters;
        }
        if (canvas.Find<ChoiceMenu>() is { } menu)
        {
            menuOpen = menu.visible;
        }
    }

    /// <inheritdoc/>
    protected override void OnDestroy()
    {
        m_selected?.Dispose();
        m_revealed?.Dispose();
        m_advanced?.Dispose();
        m_sounds?.Dispose();
    }
}
