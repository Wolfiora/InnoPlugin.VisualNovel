using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A themed push button that announces <see cref="UIActionEvent"/> when activated.
/// </summary>
[StableTypeID("9a1d2e3f-4b5c-4d6e-8f70-1a2b3c4d5e06")]
[Icon(IconIDs.BUTTON)]
public sealed class UIButton : UIElement
{
    private string m_text = "Button";
    private bool m_interactable = true;

    /// <summary>
    /// Creates a button with a standard default size.
    /// </summary>
    public UIButton()
    {
        size = new Vector2(320f, 72f);
    }

    /// <summary>
    /// Gets or sets the caption.
    /// </summary>
    [SerializableProperty]
    [Header("Button", "Announces UIActionEvent with the action identifier when activated.")]
    [InspectorName("Text")]
    public string text
    {
        get => m_text;
        set
        {
            m_text = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the identifier announced when the button is activated.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Action ID")]
    [Tooltip("Event binding: listeners receive this identifier in UIActionEvent.actionID.")]
    public string actionID { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the button reacts to input.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Interactable")]
    public bool interactable
    {
        get => m_interactable;
        set
        {
            m_interactable = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button is drawn without a frame until highlighted.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Quiet Style")]
    public bool quiet { get; set; }

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        root.style = "overflow:visible;";
        root.Add(context.Button(this, "press", UIBox.fill with { vertical = UIAxis.Start(0f, size.y) }, m_text, quiet: quiet, enabled: m_interactable));
    }

    internal override void OnAction(string key) => Announce(new UIActionEvent(this, actionID));
}
