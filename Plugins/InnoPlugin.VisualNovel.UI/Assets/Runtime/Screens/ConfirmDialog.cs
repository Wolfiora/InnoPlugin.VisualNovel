using InnoEditor.Annotations;
using InnoEngine.Input;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A modal yes/no question. The answer is announced as <see cref="UIConfirmEvent"/>.
/// </summary>
[StableTypeID("8293a4b5-c6d7-4e8f-b9a0-b1c2d3e4f511")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class ConfirmDialog : UIElement
{
    private string m_message = "Are you sure?";
    private string m_context = string.Empty;

    /// <summary>
    /// Creates a hidden confirm dialog centered in the reference layout.
    /// </summary>
    public ConfirmDialog()
    {
        size = new Vector2(820f, 360f);
        visible = false;
    }

    /// <summary>
    /// Gets or sets the question.
    /// </summary>
    [SerializableProperty]
    [Header("Dialog", "Initial content; drive it at runtime with Ask().")]
    [InspectorName("Message")]
    public string message
    {
        get => m_message;
        set
        {
            m_message = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the caption of the accepting button.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Confirm Text")]
    public string confirmText { get; set; } = "Yes";

    /// <summary>
    /// Gets or sets the caption of the declining button.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Cancel Text")]
    public string cancelText { get; set; } = "No";

    /// <summary>
    /// Shows the dialog with a question and captures input until it is answered.
    /// </summary>
    /// <param name="message">
    /// The question.
    /// </param>
    /// <param name="context">
    /// A caller-defined value returned in <see cref="UIConfirmEvent.context"/>.
    /// </param>
    public void Ask(
        string message,
        string context = ""
    ) {
        m_message = message ?? string.Empty;
        m_context = context ?? string.Empty;
        Invalidate();
        canvas?.Push(this);
        canvas?.Focus(this, "cancel");
    }

    /// <summary>
    /// Answers the dialog as if the player had chosen a button.
    /// </summary>
    /// <param name="confirmed">
    /// True to accept; false to decline.
    /// </param>
    public void Answer(bool confirmed)
    {
        UICanvas? owner = canvas;
        if (owner?.Pop(this) != true)
        {
            visible = false;
        }
        owner?.Announce(new UIConfirmEvent(this, confirmed, m_context));
    }

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        root.style = "overflow:visible;";
        root.Add(context.Fill(UIBox.Inset(-4000f), theme.backdrop));
        UINode window = root.Add(context.Panel(UIBox.fill, new Color(theme.surface.r, theme.surface.g, theme.surface.b, 1f)));
        window.Add(
            context.Text(
                new UIBox(UIAxis.Stretch(theme.padding, theme.padding), UIAxis.Stretch(theme.padding * 1.3f, 130f)),
                UIRichText.Parse(m_message).ToMarkup(),
                theme.dialogueSize,
                theme.text,
                UITextAlignment.Center
            )
        );
        root.Add(context.Button(this, "confirm", new UIBox(UIAxis.Center(-150f, 260f), UIAxis.End(theme.padding, 72f)), confirmText));
        root.Add(context.Button(this, "cancel", new UIBox(UIAxis.Center(150f, 260f), UIAxis.End(theme.padding, 72f)), cancelText));
    }

    internal override void OnAction(string key) => Answer(key == "confirm");

    internal override bool OnKey(KeyCode key)
    {
        if (key != KeyCode.Escape)
        {
            return false;
        }
        Play(UISoundCue.Cancel);
        Answer(false);
        return true;
    }
}
