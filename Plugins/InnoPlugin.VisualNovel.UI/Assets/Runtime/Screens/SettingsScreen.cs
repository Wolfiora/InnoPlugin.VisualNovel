using System;
using InnoEditor.Annotations;
using InnoEngine.Input;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// The preferences screen: text speed, auto speed, volumes and window mode. Every change announces
/// <see cref="UIValueChangedEvent"/> whose action identifier is one of the setting key constants.
/// </summary>
[StableTypeID("60718293-a4b5-4c6d-97e8-f9a0b1c2d30f")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class SettingsScreen : UIScreen
{
    /// <summary>
    /// Setting key of the text speed.
    /// </summary>
    public const string TEXT_SPEED = "textSpeed";

    /// <summary>
    /// Setting key of the auto-advance speed.
    /// </summary>
    public const string AUTO_SPEED = "autoSpeed";

    /// <summary>
    /// Setting key of the master volume.
    /// </summary>
    public const string MASTER_VOLUME = "masterVolume";

    /// <summary>
    /// Setting key of the music volume.
    /// </summary>
    public const string MUSIC_VOLUME = "musicVolume";

    /// <summary>
    /// Setting key of the sound effect volume.
    /// </summary>
    public const string SOUND_VOLUME = "soundVolume";

    /// <summary>
    /// Setting key of the voice volume.
    /// </summary>
    public const string VOICE_VOLUME = "voiceVolume";

    /// <summary>
    /// Setting key of the window mode; one means fullscreen.
    /// </summary>
    public const string FULLSCREEN = "fullscreen";

    private const int STEPS = 20;
    private const float ROW_HEIGHT = 76f;
    private const float ROW_GAP = 18f;

    private static readonly (string key, string label)[] LEFT = [(TEXT_SPEED, "Text Speed"), (AUTO_SPEED, "Auto Speed")];

    private static readonly (string key, string label)[] RIGHT =
    [
        (MASTER_VOLUME, "Master Volume"), (MUSIC_VOLUME, "Music Volume"), (SOUND_VOLUME, "Sound Volume"), (VOICE_VOLUME, "Voice Volume")
    ];

    private readonly float[] m_values = [0.5f, 0.5f, 1f, 0.8f, 0.8f, 0.8f];
    private bool m_fullscreen;

    /// <summary>
    /// Creates a hidden settings screen with default values.
    /// </summary>
    public SettingsScreen() : base("Settings") {}

    /// <summary>
    /// Gets or sets the text speed from zero to one.
    /// </summary>
    [SerializableProperty]
    [Header("Values", "Initial values from 0 to 1; bind them at runtime with SetValue().")]
    [InspectorName("Text Speed")]
    [Range(0, 1)]
    public float textSpeed
    {
        get => m_values[0];
        set => Store(0, value);
    }

    /// <summary>
    /// Gets or sets the auto-advance speed from zero to one.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Auto Speed")]
    [Range(0, 1)]
    public float autoSpeed
    {
        get => m_values[1];
        set => Store(1, value);
    }

    /// <summary>
    /// Gets or sets the master volume from zero to one.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Master Volume")]
    [Range(0, 1)]
    public float masterVolume
    {
        get => m_values[2];
        set => Store(2, value);
    }

    /// <summary>
    /// Gets or sets the music volume from zero to one.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Music Volume")]
    [Range(0, 1)]
    public float musicVolume
    {
        get => m_values[3];
        set => Store(3, value);
    }

    /// <summary>
    /// Gets or sets the sound effect volume from zero to one.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Sound Volume")]
    [Range(0, 1)]
    public float soundVolume
    {
        get => m_values[4];
        set => Store(4, value);
    }

    /// <summary>
    /// Gets or sets the voice volume from zero to one.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Voice Volume")]
    [Range(0, 1)]
    public float voiceVolume
    {
        get => m_values[5];
        set => Store(5, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether fullscreen is selected.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Fullscreen")]
    public bool fullscreen
    {
        get => m_fullscreen;
        set
        {
            if (m_fullscreen == value) return;
            m_fullscreen = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Reads a setting by key.
    /// </summary>
    /// <param name="key">
    /// One of the setting key constants.
    /// </param>
    /// <returns>
    /// The value from zero to one; fullscreen reports zero or one.
    /// </returns>
    public float GetValue(string key) => key == FULLSCREEN ? (m_fullscreen ? 1f : 0f) : m_values[IndexOf(key)];

    /// <summary>
    /// Writes a setting by key without announcing a change.
    /// </summary>
    /// <param name="key">
    /// One of the setting key constants.
    /// </param>
    /// <param name="value">
    /// The value from zero to one; fullscreen treats values of one half or more as on.
    /// </param>
    public void SetValue(
        string key,
        float value
    ) {
        if (key == FULLSCREEN)
        {
            fullscreen = value >= 0.5f;
        }
        else
        {
            Store(IndexOf(key), value);
        }
    }

    internal override bool OnKey(KeyCode key)
    {
        if (key is (KeyCode.LeftArrow or KeyCode.RightArrow) && canvas is { } owner)
        {
            for (int index = 0; index < LEFT.Length + RIGHT.Length; index++)
            {
                string name = index < LEFT.Length ? LEFT[index].key : RIGHT[index - LEFT.Length].key;
                if (owner.IsFocused(this, name))
                {
                    Change(name, m_values[IndexOf(name)] + (key == KeyCode.RightArrow ? 1f : -1f) / STEPS);
                    return true;
                }
            }
        }
        return base.OnKey(key);
    }

    internal override void OnHover(
        string key,
        bool pressed
    ) {
        if (pressed)
        {
            OnContentAction(key);
        }
    }

    private protected override void BuildContent(
        UIBuildContext context,
        UINode content,
        UINode root
    ) {
        UITheme theme = context.theme;
        float column = (UICanvas.REFERENCE_WIDTH - MARGIN * 2f - 60f) * 0.5f;
        Column(0f, "Text", LEFT);
        Column(column + 60f, "Audio", RIGHT);
        float top = 64f + LEFT.Length * (ROW_HEIGHT + ROW_GAP) + 40f;
        content.Add(context.Text(UIBox.TopLeft(0f, top, column, 48f), "Display", theme.nameSize, theme.accent, bold: true, title: true));
        UIToggle.BuildRow(context, content, this, FULLSCREEN, UIBox.TopLeft(0f, top + 64f, column, ROW_HEIGHT), "Fullscreen", m_fullscreen);

        void Column(
            float left,
            string title,
            (string key, string label)[] rows
        ) {
            content.Add(context.Text(UIBox.TopLeft(left, 0f, column, 48f), title, theme.nameSize, theme.accent, bold: true, title: true));
            for (int index = 0; index < rows.Length; index++)
            {
                UISlider.BuildRow(
                    context,
                    content,
                    this,
                    rows[index].key,
                    UIBox.TopLeft(left, 64f + index * (ROW_HEIGHT + ROW_GAP), column, ROW_HEIGHT),
                    column,
                    rows[index].label,
                    m_values[IndexOf(rows[index].key)],
                    STEPS
                );
            }
        }
    }

    private protected override void OnContentAction(string key)
    {
        if (key == FULLSCREEN)
        {
            fullscreen = !m_fullscreen;
            Announce(new UIValueChangedEvent(this, FULLSCREEN, m_fullscreen ? 1f : 0f));
            return;
        }
        int separator = key.IndexOf(':');
        if (separator > 0 && UISlider.TryStep(key, STEPS, out float normalized))
        {
            Change(key[..separator], normalized);
        }
    }

    private void Change(
        string key,
        float value
    ) {
        int index = IndexOf(key);
        float before = m_values[index];
        Store(index, value);
        if (m_values[index] != before)
        {
            Announce(new UIValueChangedEvent(this, key, m_values[index]));
        }
    }

    private void Store(
        int index,
        float value
    ) {
        float clamped = Math.Clamp(value, 0f, 1f);
        if (m_values[index] == clamped)
        {
            return;
        }
        m_values[index] = clamped;
        Invalidate();
    }

    private static int IndexOf(string key) => key switch
    {
        TEXT_SPEED => 0,
        AUTO_SPEED => 1,
        MASTER_VOLUME => 2,
        MUSIC_VOLUME => 3,
        SOUND_VOLUME => 4,
        VOICE_VOLUME => 5,
        _ => throw new ArgumentException("Unknown setting key.", nameof(key))
    };
}
