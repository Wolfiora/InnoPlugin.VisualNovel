using System.Globalization;
using InnoEditor.Annotations;
using InnoEngine.Input;
using InnoEngine.Mathematics;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Base of the full-screen modal presets: a backdrop, a heading and a close command.
/// </summary>
/// <remarks>
/// Closing announces <see cref="UIActionEvent"/> with the action identifier <c>close</c>.
/// </remarks>
public abstract class UIScreen : UIElement
{
    /// <summary>
    /// Action identifier announced when the screen is closed by the player.
    /// </summary>
    public const string CLOSE_ACTION = "close";

    private protected const float MARGIN = 120f;
    private protected const float CONTENT_TOP = 190f;
    private protected const float CONTENT_BOTTOM = 130f;

    private string m_heading;

    private protected UIScreen(string heading)
    {
        m_heading = heading;
        size = new Vector2(UICanvas.REFERENCE_WIDTH, UICanvas.REFERENCE_HEIGHT);
        horizontalAnchor = UIHorizontalAnchor.Stretch;
        verticalAnchor = UIVerticalAnchor.Stretch;
        visible = false;
    }

    /// <summary>
    /// Gets or sets the heading drawn at the top of the screen.
    /// </summary>
    [SerializableProperty]
    [Header("Screen", "Full-screen modal preset. Open it with Open(); closing announces the close action.")]
    [InspectorName("Heading")]
    public string heading
    {
        get => m_heading;
        set
        {
            m_heading = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the caption of the close button.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Close Text")]
    public string closeText { get; set; } = "Back";

    /// <summary>
    /// Shows the screen on top of the canvas stack and gives it input.
    /// </summary>
    public void Open()
    {
        Invalidate();
        canvas?.Push(this);
    }

    /// <summary>
    /// Hides the screen and returns input to the screen below.
    /// </summary>
    public void Close()
    {
        if (canvas?.Pop(this) != true)
        {
            visible = false;
        }
    }

    internal sealed override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        root.Add(context.Fill(UIBox.fill, theme.backdrop));
        root.Add(
            context.Text(
                new UIBox(UIAxis.Stretch(MARGIN, MARGIN + 260f), UIAxis.Start(72f, 84f)),
                UIRichText.Escape(m_heading),
                theme.headingSize,
                theme.text,
                bold: true,
                title: true,
                middle: true
            )
        );
        root.Add(context.Fill(new UIBox(UIAxis.Stretch(MARGIN, MARGIN), UIAxis.Start(162f, 2f)), theme.border));
        root.Add(context.Button(this, CLOSE_ACTION, new UIBox(UIAxis.End(MARGIN, 220f), UIAxis.Start(80f, 64f)), closeText));
        UINode content = root.Add(
            new UINode
            {
                box = new UIBox(UIAxis.Stretch(MARGIN, MARGIN), UIAxis.Stretch(CONTENT_TOP, CONTENT_BOTTOM)),
                style = "overflow:visible;"
            }
        );
        BuildContent(context, content, root);
    }

    internal sealed override void OnAction(string key)
    {
        if (key == CLOSE_ACTION)
        {
            RequestClose();
            return;
        }
        if (key == "page:prev" || key == "page:next")
        {
            Turn(key == "page:next" ? 1 : -1);
            return;
        }
        OnContentAction(key);
    }

    internal override bool OnKey(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.Escape:
                RequestClose();
                return true;
            case KeyCode.PageDown:
                Turn(1);
                return true;
            case KeyCode.PageUp:
                Turn(-1);
                return true;
            default:
                return false;
        }
    }

    private protected abstract void BuildContent(
        UIBuildContext context,
        UINode content,
        UINode root
    );

    private protected virtual void OnContentAction(string key) {}

    private protected virtual void Turn(int direction) {}

    private protected void BuildPager(
        UIBuildContext context,
        UINode root,
        int page,
        int pageCount
    ) {
        if (pageCount <= 1)
        {
            return;
        }
        root.Add(context.Button(this, "page:prev", new UIBox(UIAxis.Center(-230f, 180f), UIAxis.End(44f, 60f)), "Previous", enabled: page > 0));
        root.Add(
            context.Text(
                new UIBox(UIAxis.Center(0f, 240f), UIAxis.End(44f, 60f)),
                (page + 1).ToString(CultureInfo.InvariantCulture) + " / " + pageCount.ToString(CultureInfo.InvariantCulture),
                context.theme.controlSize,
                context.theme.textMuted,
                UITextAlignment.Center,
                middle: true
            )
        );
        root.Add(context.Button(this, "page:next", new UIBox(UIAxis.Center(230f, 180f), UIAxis.End(44f, 60f)), "Next", enabled: page < pageCount - 1));
    }

    private void RequestClose()
    {
        Play(UISoundCue.Cancel);
        UICanvas? owner = canvas;
        Close();
        owner?.Announce(new UIActionEvent(this, CLOSE_ACTION));
    }
}
