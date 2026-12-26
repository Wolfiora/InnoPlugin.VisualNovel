using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using InnoEditor.Annotations;
using InnoEngine.Assets;
using InnoEngine.Core;
using InnoEngine.Events;
using InnoEngine.Input;
using InnoEngine.Logging;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Scene;
using InnoEngine.Serialization;
using InnoEngine.UI;

using AssetsApi = InnoEngine.Assets.Assets;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Root of a themed UI hierarchy. Child GameObjects that carry <see cref="UIElement"/> components become its
/// widgets and screens, drawn on the session HUD above the game output.
/// </summary>
[StableTypeID("c2f7a1d4-93b5-4e0a-8a55-0d6d1d6f1b02")]
[Icon(IconIDs.CANVAS)]
public sealed class UICanvas : GameBehavior
{
    /// <summary>
    /// Width of the reference layout in pixels.
    /// </summary>
    public const float REFERENCE_WIDTH = UIMarkup.REFERENCE_WIDTH;

    /// <summary>
    /// Height of the reference layout in pixels.
    /// </summary>
    public const float REFERENCE_HEIGHT = UIMarkup.REFERENCE_HEIGHT;

    private const string DOCUMENT_PATH = "Runtime/Documents/VisualNovelUI.rml";
    private const string ROOT_ID = "vnui-root";

    private static readonly KeyCode[] NAVIGATION_KEYS =
    [
        KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Tab, KeyCode.Enter,
        KeyCode.Space, KeyCode.Escape, KeyCode.PageUp, KeyCode.PageDown, KeyCode.D1, KeyCode.D2, KeyCode.D3,
        KeyCode.D4, KeyCode.D5, KeyCode.D6, KeyCode.D7, KeyCode.D8, KeyCode.D9
    ];

    private readonly EventDispatcher m_dispatcher = new();
    private readonly EventHub m_events;
    private readonly List<UIElement> m_elements = [];
    private readonly List<UIElement> m_stack = [];
    private readonly HashSet<UIElement> m_dirty = [];
    private readonly HashSet<string> m_flags = new(StringComparer.Ordinal);
    private readonly Dictionary<string, UINode> m_bindings = new(StringComparer.Ordinal);
    private readonly List<UINode> m_focusOrder = [];
    private readonly Dictionary<UIElement, bool> m_shown = [];
    private readonly Dictionary<UIElement, int> m_layouts = [];
    private readonly Dictionary<string, UITextureData> m_images = new(StringComparer.Ordinal);
    private readonly HashSet<string> m_registeredImages = new(StringComparer.Ordinal);
    private UITheme? m_theme;
    private UITheme? m_builtIn;
    private UIBuiltInTheme m_builtInTheme;
    private IUIService? m_ui;
    private UIContextHandle m_context;
    private UIDocumentHandle m_document;
    private bool m_documentFailed;
    private bool m_fullDirty = true;
    private string? m_focused;
    private bool m_focusFromPointer;
    private UIDocumentLanguageID m_language;

    /// <summary>
    /// Creates a canvas with its own event hub.
    /// </summary>
    public UICanvas()
    {
        m_events = m_dispatcher.CreateHub();
    }

    /// <summary>
    /// Gets or sets <see cref="builtInTheme"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [Header("Theme", "Restyles every widget and screen under this canvas at once.")]
    [InspectorName("Built-in Theme")]
    public string builtInThemeName
    {
        get => builtInTheme.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UIBuiltInTheme parsed))
            {
                builtInTheme = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the built-in theme used while no theme asset is assigned.
    /// </summary>
    public UIBuiltInTheme builtInTheme
    {
        get => m_builtInTheme;
        set
        {
            if (m_builtInTheme == value) return;
            m_builtInTheme = value;
            m_builtIn = null;
            m_fullDirty = true;
        }
    }

    /// <summary>
    /// Gets or sets a theme asset that overrides the built-in theme.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Theme Asset")]
    public UITheme? theme
    {
        get => m_theme;
        set
        {
            if (ReferenceEquals(m_theme, value)) return;
            m_theme = value;
            m_fullDirty = true;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether arrow keys, Tab, Enter and Space move and activate focus.
    /// </summary>
    [SerializableProperty]
    [Header("Input", "Pointer hover and keyboard focus share one highlight.")]
    [InspectorName("Keyboard Navigation")]
    public bool keyboardNavigation { get; set; } = true;

    /// <summary>
    /// Gets the theme currently applied to the canvas.
    /// </summary>
    public UITheme activeTheme => m_theme is { isMissing: false } assigned
                                  ? assigned
                                  : m_builtIn ??= UITheme.CreateBuiltIn(m_builtInTheme);

    /// <summary>
    /// Gets the elements under this canvas in drawing order, refreshed every frame.
    /// </summary>
    public IReadOnlyList<UIElement> elements => m_elements;

    /// <summary>
    /// Gets the screen on top of the modal stack, or null when no screen captures input.
    /// </summary>
    public UIElement? topScreen => m_stack.Count == 0 ? null : m_stack[^1];

    /// <summary>
    /// Gets the element that owns the highlighted control, or null when nothing is highlighted.
    /// </summary>
    public UIElement? focusedElement => m_focused is not null && m_bindings.TryGetValue(m_focused, out UINode? node) ? node.owner : null;

    /// <summary>
    /// Gets a value indicating whether the canvas is attached to a live HUD document.
    /// </summary>
    public bool isPresented => m_ui is not null && m_document.isValid;

    /// <summary>
    /// Gets or sets <see cref="background"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Background")]
    public string backgroundHex
    {
        get => UIColorCode.Format(background);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                background = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the color drawn behind the UI when no other renderer fills the output.
    /// </summary>
    public Color background { get; set; } = new(0.02f, 0.02f, 0.04f, 1f);

    /// <summary>
    /// Gets or sets whether the canvas fills the output with <see cref="background"/> before the UI is drawn.
    /// </summary>
    /// <remarks>
    /// The host accepts one renderer per output. Turn this off when another renderer, such as a stage camera,
    /// draws the scene behind the UI.
    /// </remarks>
    [SerializableProperty]
    [InspectorName("Draw Background")]
    [Tooltip("Fill the Game View with the background color. Turn off when another renderer draws the scene.")]
    public bool drawBackground { get; set; } = true;

    /// <summary>
    /// Gets the number of times the document was rebuilt; it grows whenever layout, theme or content changes.
    /// </summary>
    public int revision { get; private set; }

    /// <summary>
    /// Subscribes to an event type announced by any element under this canvas.
    /// </summary>
    /// <typeparam name="TEvent">
    /// The event type, for example <see cref="UIItemSelectedEvent"/>.
    /// </typeparam>
    /// <param name="handler">
    /// The callback invoked on the scene thread.
    /// </param>
    /// <param name="priority">
    /// Higher priorities run first.
    /// </param>
    /// <returns>
    /// A subscription that stops listening when disposed.
    /// </returns>
    public IDisposable Listen<TEvent>(
        Action<TEvent> handler,
        int priority = 0
    )
        where TEvent : Event
    {
        ArgumentNullException.ThrowIfNull(handler);
        return m_events.Listen(handler, priority);
    }

    /// <summary>
    /// Sets or clears a named flag used by element visibility conditions.
    /// </summary>
    /// <param name="name">
    /// The flag name.
    /// </param>
    /// <param name="value">
    /// True to set the flag; false to clear it.
    /// </param>
    public void SetFlag(
        string name,
        bool value
    ) {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (value)
        {
            m_flags.Add(name);
        }
        else
        {
            m_flags.Remove(name);
        }
    }

    /// <summary>
    /// Reads a named visibility flag.
    /// </summary>
    /// <param name="name">
    /// The flag name.
    /// </param>
    /// <returns>
    /// True when the flag is set.
    /// </returns>
    public bool GetFlag(string name) => m_flags.Contains(name);

    /// <summary>
    /// Registers RGBA8 pixels under a key that image widgets, avatars and thumbnails can display.
    /// </summary>
    /// <param name="key">
    /// The image key referenced by widgets.
    /// </param>
    /// <param name="width">
    /// The image width in pixels.
    /// </param>
    /// <param name="height">
    /// The image height in pixels.
    /// </param>
    /// <param name="pixels">
    /// Tightly packed RGBA8 pixels, top row first.
    /// </param>
    public void RegisterImage(
        string key,
        int width,
        int height,
        ReadOnlySpan<byte> pixels
    ) {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        m_images[key] = new UITextureData(width, height, pixels);
        m_registeredImages.Remove(key);
        m_fullDirty = true;
    }

    /// <summary>
    /// Returns whether pixels were registered for an image key.
    /// </summary>
    /// <param name="key">
    /// The image key.
    /// </param>
    /// <returns>
    /// True when the key can be displayed.
    /// </returns>
    public bool HasImage(string key) => !string.IsNullOrEmpty(key) && m_images.ContainsKey(key);

    /// <summary>
    /// Shows a screen and makes it the only receiver of input until it is popped.
    /// </summary>
    /// <param name="screen">
    /// An element under this canvas.
    /// </param>
    public void Push(UIElement screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        m_stack.Remove(screen);
        m_stack.Add(screen);
        screen.visible = true;
        ClearFocus();
        Play(screen, UISoundCue.Open);
    }

    /// <summary>
    /// Hides a screen and returns input to the screen below it.
    /// </summary>
    /// <param name="screen">
    /// The screen to remove, or null to remove the top screen.
    /// </param>
    /// <returns>
    /// True when a screen was removed.
    /// </returns>
    public bool Pop(UIElement? screen = null)
    {
        screen ??= topScreen;
        if (screen is null || !m_stack.Remove(screen))
        {
            return false;
        }
        screen.visible = false;
        ClearFocus();
        return true;
    }

    /// <summary>
    /// Rebuilds the whole document before the next frame is presented.
    /// </summary>
    public void Refresh() => m_fullDirty = true;

    /// <summary>
    /// Finds the first element of a type under this canvas.
    /// </summary>
    /// <typeparam name="TElement">
    /// The element type.
    /// </typeparam>
    /// <returns>
    /// The element, or null when none exists.
    /// </returns>
    public TElement? Find<TElement>()
        where TElement : UIElement
    {
        foreach (UIElement element in Collect())
        {
            if (element is TElement match)
            {
                return match;
            }
        }
        return null;
    }

    /// <summary>
    /// Computes the reference-layout rectangle of an element relative to the canvas center.
    /// </summary>
    /// <param name="element">
    /// An element under this canvas.
    /// </param>
    /// <returns>
    /// The center (x, y) and size (z, w) in reference pixels with Y pointing up.
    /// </returns>
    public Vector4 GetReferenceRect(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        Vector3 offset = element.transform.worldPosition - transform.worldPosition;
        float x = offset.x;
        float y = offset.y;
        for (Transform? current = element.transform; current is not null && current != transform; current = current.parent)
        {
            if (current.gameObject.TryGetComponent(out UIElement? owner) && owner is not null)
            {
                x += owner.offset.x;
                y += owner.offset.y;
            }
        }
        return new Vector4(x, y, element.size.x, element.size.y);
    }

    internal bool IsSelfVisible(UIElement element)
    {
        if (!element.visible || !element.isActiveAndEnabled)
        {
            return false;
        }
        string condition = element.visibleWhen;
        if (condition.Length == 0)
        {
            return true;
        }
        return condition[0] == '!' ? !m_flags.Contains(condition[1..]) : m_flags.Contains(condition);
    }

    internal void MarkDirty(UIElement element) => m_dirty.Add(element);

    internal void Announce(Event value) => m_dispatcher.Emit(value);

    internal void Play(
        UIElement source,
        UISoundCue cue
    ) {
        UITheme current = activeTheme;
        Announce(
            new UISoundEvent(
                source,
                cue,
                cue switch
                {
                    UISoundCue.Hover => current.hoverSound,
                    UISoundCue.Click => current.clickSound,
                    UISoundCue.Open => current.openSound,
                    _ => current.cancelSound
                }
            )
        );
    }

    internal void SetContent(
        string nodeID,
        string markup
    ) {
        if (isPresented && !m_fullDirty)
        {
            m_ui!.SetContent(m_context, m_document, nodeID, new UIDocumentFragment(m_language, markup));
        }
    }

    internal void SetStyle(
        string nodeID,
        string style
    ) {
        if (isPresented && !m_fullDirty)
        {
            m_ui!.SetAttribute(m_context, m_document, nodeID, "style", style);
        }
    }

    internal void SetClass(
        string nodeID,
        string className,
        bool active
    ) {
        if (isPresented && !m_fullDirty)
        {
            m_ui!.SetClass(m_context, m_document, nodeID, className, active);
        }
    }

    internal bool IsFocused(
        UIElement element,
        string key
    ) => m_focused == element.nodeID + "-" + key;

    internal void Focus(
        UIElement element,
        string key
    ) {
        if (m_bindings.TryGetValue(element.nodeID + "-" + key, out UINode? node))
        {
            SetFocus(node, fromPointer: false, silent: true);
        }
    }

    /// <inheritdoc/>
    protected override void Update()
    {
        EnsureDocument();
        SyncElements();
        float deltaTime = MathF.Max(0f, Time.deltaTime);
        foreach (UIElement element in m_elements.ToArray())
        {
            if (element.isActiveAndEnabled)
            {
                element.Tick(deltaTime);
            }
        }
        SyncVisibility();
        Rebuild();
        if (isPresented)
        {
            foreach (UIEvent uiEvent in m_ui!.DrainEvents(m_context, m_document))
            {
                HandlePointer(uiEvent);
            }
        }
        if (keyboardNavigation)
        {
            foreach (KeyCode key in NAVIGATION_KEYS)
            {
                if (Input.WasKeyPressed(key))
                {
                    HandleKey(key);
                }
            }
        }
        SyncVisibility();
        Rebuild();
    }

    /// <inheritdoc/>
    protected override void OnDisable() => ReleaseDocument();

    /// <inheritdoc/>
    protected override void OnDestroy()
    {
        ReleaseDocument();
        m_events.Dispose();
        m_dispatcher.Dispose();
    }


    private void EnsureDocument()
    {
        if (m_documentFailed)
        {
            return;
        }
        try
        {
            IUIService ui = UIExecutionContext.current;
            if (m_ui is not null && !ReferenceEquals(m_ui, ui))
            {
                m_ui = null;
                m_document = default;
            }
            if (m_ui is null)
            {
                UIDocumentAsset asset = AssetsApi.Load<UIDocumentAsset>(AssetPath.Project(DOCUMENT_PATH).WithCallerSource());
                if (asset.source is null)
                {
                    throw new InvalidOperationException("The Visual Novel UI document is not imported.");
                }
                UIContextHandle context = ui.hud;
                UIDocumentHandle document = ui.LoadDocument(context, asset);
                ui.ShowDocument(context, document);
                m_ui = ui;
                m_context = context;
                m_document = document;
                m_language = asset.source.language;
                m_registeredImages.Clear();
                m_fullDirty = true;
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            m_documentFailed = true;
            Log.Warn(typeof(UICanvas), "Visual Novel UI runs without presentation: " + exception.Message);
        }
    }

    private void ReleaseDocument()
    {
        IUIService? ui = m_ui;
        m_ui = null;
        m_documentFailed = false;
        m_fullDirty = true;
        if (ui is not null && m_document.isValid)
        {
            try
            {
                ui.CloseDocument(m_context, m_document);
            }
            catch (Exception exception) when (exception is ObjectDisposedException or InvalidOperationException) {}
        }
        m_document = default;
    }

    private List<UIElement> Collect()
    {
        var result = new List<UIElement>();
        Visit(transform);
        return result;

        void Visit(Transform parent)
        {
            foreach (Transform child in parent.children)
            {
                UIElement? element = FirstElement(child.gameObject);
                if (element is not null)
                {
                    result.Add(element);
                    Visit(child);
                }
            }
        }
    }

    private static UIElement? FirstElement(GameObject gameObject)
    {
        foreach (GameBehavior behavior in gameObject.GetComponents())
        {
            if (behavior is UIElement element)
            {
                return element;
            }
        }
        return null;
    }

    private void SyncElements()
    {
        List<UIElement> collected = Collect();
        if (!collected.SequenceEqual(m_elements))
        {
            m_elements.Clear();
            m_elements.AddRange(collected);
            for (int index = 0; index < m_elements.Count; index++)
            {
                m_elements[index].nodeID = "vn" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            m_stack.RemoveAll(screen => !m_elements.Contains(screen));
            m_shown.Clear();
            m_layouts.Clear();
            m_fullDirty = true;
        }
        foreach (UIElement element in m_elements)
        {
            Vector2 position = element.localCenter;
            int layout = HashCode.Combine(position.x, position.y, element.size, element.horizontalAnchor, element.verticalAnchor);
            if (!m_layouts.TryGetValue(element, out int previous) || previous != layout)
            {
                m_layouts[element] = layout;
                m_fullDirty = true;
            }
        }
    }

    private void SyncVisibility()
    {
        foreach (UIElement element in m_elements)
        {
            bool shown = IsSelfVisible(element);
            if (m_shown.TryGetValue(element, out bool previous) && previous == shown)
            {
                continue;
            }
            bool first = !m_shown.ContainsKey(element);
            m_shown[element] = shown;
            SetClass(element.nodeID, "on", shown);
            if (!first)
            {
                if (!shown)
                {
                    m_stack.Remove(element);
                    if (focusedElement is { } focused && !IsInScope(focused))
                    {
                        ClearFocus();
                    }
                }
                Announce(new UIVisibilityEvent(element, shown));
            }
        }
    }

    private void Rebuild()
    {
        if (!m_fullDirty && m_dirty.Count == 0)
        {
            return;
        }
        var context = new UIBuildContext(this, activeTheme);
        var root = new UINode { id = ROOT_ID };
        var nodes = new Dictionary<UIElement, UINode>();
        foreach (UIElement element in m_elements)
        {
            UIElement? parent = ParentOf(element);
            Vector2 parentSize = parent?.size ?? new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
            var node = new UINode
            {
                id = element.nodeID,
                classes = IsSelfVisible(element) ? "fx on" : "fx",
                box = Layout(element, parentSize),
                owner = element
            };
            element.Build(context, node);
            nodes[element] = node;
            (parent is null ? root : nodes[parent]).Add(node);
        }
        m_bindings.Clear();
        m_focusOrder.Clear();
        Bind(root);
        if (isPresented)
        {
            RegisterImages();
            var builder = new StringBuilder(4096);
            if (m_fullDirty)
            {
                UIMarkup.WriteInner(builder, root);
                m_ui!.SetContent(m_context, m_document, ROOT_ID, new UIDocumentFragment(m_language, builder.ToString()));
            }
            else
            {
                foreach (UIElement element in m_dirty)
                {
                    if (!nodes.TryGetValue(element, out UINode? node) || HasDirtyAncestor(element))
                    {
                        continue;
                    }
                    builder.Clear();
                    UIMarkup.WriteInner(builder, node);
                    m_ui!.SetContent(m_context, m_document, node.id, new UIDocumentFragment(m_language, builder.ToString()));
                }
            }
        }
        m_fullDirty = false;
        m_dirty.Clear();
        revision++;
        if (m_focused is not null)
        {
            if (m_bindings.TryGetValue(m_focused, out UINode? focused) && focused.owner is { } owner && IsInScope(owner))
            {
                SetStyle(focused.id, focused.HoverStyle());
            }
            else
            {
                m_focused = null;
            }
        }
    }

    private void RegisterImages()
    {
        foreach ((string key, UITextureData data) in m_images)
        {
            if (m_registeredImages.Add(key))
            {
                m_ui!.RegisterTexture(m_context, key, data);
            }
        }
    }

    private bool HasDirtyAncestor(UIElement element)
    {
        for (UIElement? parent = ParentOf(element); parent is not null; parent = ParentOf(parent))
        {
            if (m_dirty.Contains(parent))
            {
                return true;
            }
        }
        return false;
    }

    private UIElement? ParentOf(UIElement element)
    {
        Transform? parent = element.transform.parent;
        return parent is null || parent.gameObject == gameObject ? null : FirstElement(parent.gameObject);
    }

    private static UIBox Layout(
        UIElement element,
        Vector2 parentSize
    ) {
        Vector2 position = element.localCenter;
        Vector2 size = element.size;
        float left = parentSize.x * 0.5f + position.x - size.x * 0.5f;
        float top = parentSize.y * 0.5f - position.y - size.y * 0.5f;
        UIAxis horizontal = element.horizontalAnchor switch
        {
            UIHorizontalAnchor.Left => UIAxis.Start(left, size.x),
            UIHorizontalAnchor.Right => UIAxis.End(parentSize.x - left - size.x, size.x),
            UIHorizontalAnchor.Stretch => UIAxis.Stretch(left, parentSize.x - left - size.x),
            _ => UIAxis.Center(position.x, size.x)
        };
        UIAxis vertical = element.verticalAnchor switch
        {
            UIVerticalAnchor.Top => UIAxis.Start(top, size.y),
            UIVerticalAnchor.Bottom => UIAxis.End(parentSize.y - top - size.y, size.y),
            UIVerticalAnchor.Stretch => UIAxis.Stretch(top, parentSize.y - top - size.y),
            _ => UIAxis.Center(-position.y, size.y)
        };
        return new UIBox(horizontal, vertical);
    }

    private void Bind(UINode node)
    {
        if (node.action is not null && node.owner is not null && node.id.Length > 0)
        {
            m_bindings[node.id] = node;
            if (node.focusable)
            {
                m_focusOrder.Add(node);
            }
        }
        foreach (UINode child in node.children)
        {
            child.owner ??= node.owner;
            Bind(child);
        }
    }

    private bool IsInScope(
        UIElement element,
        bool pointer = false
    ) {
        if (!element.isShown)
        {
            return false;
        }
        UIElement? top = topScreen;
        if (top is null || (pointer && top.sharesPointer))
        {
            return true;
        }
        for (UIElement? current = element; current is not null; current = ParentOf(current))
        {
            if (ReferenceEquals(current, top))
            {
                return true;
            }
        }
        return false;
    }

    private void HandlePointer(UIEvent uiEvent)
    {
        if (!m_bindings.TryGetValue(uiEvent.targetID, out UINode? node) || node.owner is not { } owner || !IsInScope(owner, pointer: true))
        {
            return;
        }
        switch (uiEvent.type)
        {
            case UIEventType.MouseEnter:
                if (node.focusable)
                {
                    SetFocus(node, fromPointer: true, silent: false);
                }
                owner.OnHover(node.action!, Input.IsMouseButtonDown(MouseButton.Left));
                break;
            case UIEventType.MouseLeave:
                if (m_focused == node.id && m_focusFromPointer)
                {
                    ClearFocus();
                }
                break;
            case UIEventType.Click:
                Activate(node);
                break;
        }
    }

    private void HandleKey(KeyCode key)
    {
        UIElement? focusOwner = focusedElement;
        if (focusOwner is not null && IsInScope(focusOwner) && focusOwner.OnKey(key))
        {
            return;
        }
        for (int index = m_elements.Count - 1; index >= 0; index--)
        {
            UIElement element = m_elements[index];
            if (!ReferenceEquals(element, focusOwner) && IsInScope(element) && element.OnKey(key))
            {
                return;
            }
        }
        List<UINode> order = m_focusOrder.Where(node => node.owner is { } owner && IsInScope(owner)).ToList();
        if (order.Count == 0)
        {
            return;
        }
        int current = m_focused is null ? -1 : order.FindIndex(node => node.id == m_focused);
        switch (key)
        {
            case KeyCode.DownArrow or KeyCode.RightArrow or KeyCode.Tab:
                SetFocus(order[(current + 1) % order.Count], fromPointer: false, silent: false);
                break;
            case KeyCode.UpArrow or KeyCode.LeftArrow:
                SetFocus(order[current <= 0 ? order.Count - 1 : current - 1], fromPointer: false, silent: false);
                break;
            case KeyCode.Enter or KeyCode.Space when current >= 0:
                Activate(order[current]);
                break;
        }
    }

    private void Activate(UINode node)
    {
        if (node.owner is not { } owner || node.action is null)
        {
            return;
        }
        Play(owner, UISoundCue.Click);
        owner.OnAction(node.action);
    }

    private void SetFocus(
        UINode node,
        bool fromPointer,
        bool silent
    ) {
        m_focusFromPointer = fromPointer;
        if (m_focused == node.id)
        {
            return;
        }
        ClearFocus();
        m_focused = node.id;
        SetStyle(node.id, node.HoverStyle());
        if (!silent && node.owner is { } owner)
        {
            Play(owner, UISoundCue.Hover);
        }
    }

    private void ClearFocus()
    {
        if (m_focused is not null && m_bindings.TryGetValue(m_focused, out UINode? node))
        {
            SetStyle(node.id, node.BaseStyle());
        }
        m_focused = null;
    }
}
