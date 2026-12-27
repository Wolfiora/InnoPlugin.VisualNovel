using InnoEngine.Audio;
using InnoEngine.Events;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Base type of every event announced by a canvas.
/// </summary>
public abstract class UIKitEvent : Event
{
    private protected UIKitEvent(UIElement source)
    {
        this.source = source;
    }

    /// <summary>
    /// Gets the element that raised the event.
    /// </summary>
    public UIElement source { get; }
}

/// <summary>
/// Announced when a button or preset command with an action identifier is activated.
/// </summary>
public sealed class UIActionEvent : UIKitEvent
{
    internal UIActionEvent(
        UIElement source,
        string actionID
    ) : base(source)
    {
        this.actionID = actionID;
    }

    /// <summary>
    /// Gets the serialized action identifier of the activated control.
    /// </summary>
    public string actionID { get; }
}

/// <summary>
/// Announced when a slider, toggle or setting changes value.
/// </summary>
public sealed class UIValueChangedEvent : UIKitEvent
{
    internal UIValueChangedEvent(
        UIElement source,
        string actionID,
        float value
    ) : base(source)
    {
        this.actionID = actionID;
        this.value = value;
    }

    /// <summary>
    /// Gets the serialized action identifier or setting key of the control.
    /// </summary>
    public string actionID { get; }

    /// <summary>
    /// Gets the new value; toggles report zero or one.
    /// </summary>
    public float value { get; }
}

/// <summary>
/// Announced when an entry of a list, grid, menu or slot screen is chosen.
/// </summary>
public sealed class UIItemSelectedEvent : UIKitEvent
{
    internal UIItemSelectedEvent(
        UIElement source,
        int index,
        string label
    ) : base(source)
    {
        this.index = index;
        this.label = label;
    }

    /// <summary>
    /// Gets the zero-based index of the chosen entry in the bound data.
    /// </summary>
    public int index { get; }

    /// <summary>
    /// Gets the display text or identifier of the chosen entry.
    /// </summary>
    public string label { get; }
}

/// <summary>
/// Announced when the player asks a dialogue box to continue after its text is fully revealed.
/// </summary>
public sealed class UIDialogueAdvanceEvent : UIKitEvent
{
    internal UIDialogueAdvanceEvent(UIElement source) : base(source) {}
}

/// <summary>
/// Announced when a typewriter finishes revealing its text.
/// </summary>
public sealed class UITextRevealedEvent : UIKitEvent
{
    internal UITextRevealedEvent(
        UIElement source,
        bool skipped
    ) : base(source)
    {
        this.skipped = skipped;
    }

    /// <summary>
    /// Gets a value indicating whether the reveal ended because the player skipped it.
    /// </summary>
    public bool skipped { get; }
}

/// <summary>
/// Announced when a confirm dialog is answered.
/// </summary>
public sealed class UIConfirmEvent : UIKitEvent
{
    internal UIConfirmEvent(
        UIElement source,
        bool confirmed,
        string context
    ) : base(source)
    {
        this.confirmed = confirmed;
        this.context = context;
    }

    /// <summary>
    /// Gets a value indicating whether the player accepted.
    /// </summary>
    public bool confirmed { get; }

    /// <summary>
    /// Gets the caller-supplied context passed when the dialog was shown.
    /// </summary>
    public string context { get; }
}

/// <summary>
/// Announced when an element becomes visible or hidden.
/// </summary>
public sealed class UIVisibilityEvent : UIKitEvent
{
    internal UIVisibilityEvent(
        UIElement source,
        bool visible
    ) : base(source)
    {
        this.visible = visible;
    }

    /// <summary>
    /// Gets a value indicating whether the element is now visible.
    /// </summary>
    public bool visible { get; }
}

/// <summary>
/// Announced when the kit wants a theme sound to be played; the kit itself never plays audio.
/// </summary>
public sealed class UISoundEvent : UIKitEvent
{
    internal UISoundEvent(
        UIElement source,
        UISoundCue cue,
        AudioClipAsset? clip
    ) : base(source)
    {
        this.cue = cue;
        this.clip = clip;
    }

    /// <summary>
    /// Gets the kind of interaction that asked for a sound.
    /// </summary>
    public UISoundCue cue { get; }

    /// <summary>
    /// Gets the clip assigned by the active theme, or null when the theme has none.
    /// </summary>
    public AudioClipAsset? clip { get; }
}

/// <summary>
/// Identifies the interaction sounds a theme can provide.
/// </summary>
public enum UISoundCue
{
    /// <summary>
    /// A control gained hover or keyboard focus.
    /// </summary>
    Hover,

    /// <summary>
    /// A control was activated.
    /// </summary>
    Click,

    /// <summary>
    /// A screen opened.
    /// </summary>
    Open,

    /// <summary>
    /// A screen closed or an action was cancelled.
    /// </summary>
    Cancel
}
