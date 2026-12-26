using System;
using InnoEditor.Annotations;
using InnoEngine.Events;
using InnoEngine.Input;
using InnoEngine.Mathematics;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Base component of every widget and preset screen placed under a <see cref="UICanvas"/>.
/// </summary>
/// <remarks>
/// The Transform position plus <see cref="offset"/> is the center of the element relative to the center of its
/// parent, in reference pixels with Y pointing up. The Scene View move and resize tools edit the offset and size. The reference layout is 1920 x 1080; anchors decide which parent edge the element follows
/// on other aspect ratios.
/// </remarks>
public abstract class UIElement : GameBehavior
{
    private Vector2 m_size = new(400f, 120f);
    private Vector2 m_offset;
    private bool m_visible = true;
    private string m_visibleWhen = string.Empty;

    /// <summary>
    /// Gets or sets the element size in reference pixels.
    /// </summary>
    [SerializableProperty]
    [Header("Layout", "Size and anchoring in 1920 x 1080 reference pixels. Drag the element with the Scene View tools.")]
    [InspectorName("Size")]
    public Vector2 size
    {
        get => m_size;
        set => m_size = new Vector2(MathF.Max(0f, value.x), MathF.Max(0f, value.y));
    }

    /// <summary>
    /// Gets or sets the element offset from its Transform position, in reference pixels with Y pointing up.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Offset")]
    public Vector2 offset
    {
        get => m_offset;
        set
        {
            if (m_offset == value)
            {
                return;
            }
            m_offset = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets the element center relative to the center of its parent, in reference pixels with Y pointing up.
    /// </summary>
    public Vector2 localCenter
    {
        get
        {
            Vector3 position = transform.localPosition;
            return new Vector2(position.x + m_offset.x, position.y + m_offset.y);
        }
    }

    /// <summary>
    /// Gets or sets <see cref="horizontalAnchor"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Horizontal Anchor")]
    public string horizontalAnchorName
    {
        get => horizontalAnchor.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UIHorizontalAnchor parsed))
            {
                horizontalAnchor = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the parent edge the element follows horizontally when the aspect ratio changes.
    /// </summary>
    public UIHorizontalAnchor horizontalAnchor { get; set; } = UIHorizontalAnchor.Center;

    /// <summary>
    /// Gets or sets <see cref="verticalAnchor"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Vertical Anchor")]
    public string verticalAnchorName
    {
        get => verticalAnchor.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UIVerticalAnchor parsed))
            {
                verticalAnchor = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the parent edge the element follows vertically.
    /// </summary>
    public UIVerticalAnchor verticalAnchor { get; set; } = UIVerticalAnchor.Middle;

    /// <summary>
    /// Gets or sets a value indicating whether the element is shown.
    /// </summary>
    [SerializableProperty]
    [Header("Visibility", "Hidden elements fade out and stop receiving input.")]
    [InspectorName("Visible")]
    public bool visible
    {
        get => m_visible;
        set => m_visible = value;
    }

    /// <summary>
    /// Gets or sets the name of a canvas flag that must be set for the element to be shown; empty means always.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Visible When Flag")]
    [Tooltip("Name of a canvas flag set through UICanvas.SetFlag. Prefix with ! to show while the flag is clear.")]
    public string visibleWhen
    {
        get => m_visibleWhen;
        set => m_visibleWhen = value ?? string.Empty;
    }

    /// <summary>
    /// Gets the canvas that owns this element, or null when it is not placed under one.
    /// </summary>
    public UICanvas? canvas
    {
        get
        {
            // Inspector pages edit detached copies, whose property setters still invalidate.
            if (isDestroyed || !isAttached)
            {
                return null;
            }
            for (Transform? current = transform; current is not null; current = current.parent)
            {
                if (current.gameObject.TryGetComponent(out UICanvas? found) && found is not null)
                {
                    return found;
                }
            }
            return null;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the element and all of its ancestors are currently shown.
    /// </summary>
    public bool isShown
    {
        get
        {
            UICanvas? owner = canvas;
            if (owner is null || !isActiveAndEnabled)
            {
                return false;
            }
            for (Transform? current = transform; current is not null && current.gameObject != owner.gameObject; current = current.parent)
            {
                if (current.gameObject.TryGetComponent(out UIElement? element) && element is not null && !owner.IsSelfVisible(element))
                {
                    return false;
                }
            }
            return true;
        }
    }

    private bool isAttached
    {
        get
        {
            try
            {
                return gameObject is not null;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }
    }

    internal string nodeID { get; set; } = string.Empty;

    /// <summary>
    /// Shows the element with its fade animation.
    /// </summary>
    public void Show() => visible = true;

    /// <summary>
    /// Hides the element with its fade animation.
    /// </summary>
    public void Hide() => visible = false;

    /// <summary>
    /// Requests that the element markup is rebuilt before the next frame is presented.
    /// </summary>
    public void Invalidate() => canvas?.MarkDirty(this);

    internal abstract void Build(
        UIBuildContext context,
        UINode root
    );

    internal virtual void OnAction(string key) {}

    internal virtual void OnHover(
        string key,
        bool pressed
    ) {}

    internal virtual bool OnKey(KeyCode key) => false;

    // A screen on top of the modal stack that still lets the pointer reach elements outside it.
    internal virtual bool sharesPointer => false;

    internal virtual void Tick(float deltaTime) {}

    internal void Announce(Event value) => canvas?.Announce(value);

    internal void Play(UISoundCue cue) => canvas?.Play(this, cue);
}

/// <summary>
/// Horizontal edge an element follows when its parent is wider or narrower than the reference layout.
/// </summary>
public enum UIHorizontalAnchor
{
    /// <summary>
    /// Keeps the distance to the left edge.
    /// </summary>
    Left,

    /// <summary>
    /// Keeps the distance to the horizontal center.
    /// </summary>
    Center,

    /// <summary>
    /// Keeps the distance to the right edge.
    /// </summary>
    Right,

    /// <summary>
    /// Keeps the distance to both edges and stretches.
    /// </summary>
    Stretch
}

/// <summary>
/// Vertical edge an element follows when its parent is taller or shorter than the reference layout.
/// </summary>
public enum UIVerticalAnchor
{
    /// <summary>
    /// Keeps the distance to the top edge.
    /// </summary>
    Top,

    /// <summary>
    /// Keeps the distance to the vertical center.
    /// </summary>
    Middle,

    /// <summary>
    /// Keeps the distance to the bottom edge.
    /// </summary>
    Bottom,

    /// <summary>
    /// Keeps the distance to both edges and stretches.
    /// </summary>
    Stretch
}
