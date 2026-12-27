using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Plays a pre-decoded frame sheet, such as an opening movie or a cutscene, fitted to the reference frame.
/// </summary>
/// <remarks>
/// The sheet is an ordinary texture extracted from a video file ahead of time; the component does not decode video
/// containers and does not play audio.
/// </remarks>
[StableTypeID("a6d4e2b8-3c1f-4e75-9b02-7f5c1d8e4a13")]
[Icon(IconIDs.IMAGE)]
public sealed class StageVideo : StageVisual
{
    private const float DEFAULT_FRAME_RATE = 24f;
    private const float LOOP_LENGTH = 1E9f;

    private StageOperation? m_playback;
    private int m_frameIndex;
    private float m_time;

    /// <summary>
    /// Gets or sets the sheet texture that holds every frame in a grid, ordered left to right and top to bottom.
    /// </summary>
    [SerializableProperty]
    [Header("Video", "A frame sheet extracted from a video file. Frames run left to right, then top to bottom.")]
    [HelpBox("Assign a frame sheet to play this video.", nameof(sheet), InspectorCondition.NotAssigned)]
    public TextureAsset? sheet { get; set; }

    /// <summary>
    /// Gets or sets the number of frames in one row of the sheet.
    /// </summary>
    [SerializableProperty]
    public int columns
    {
        get;
        set => field = Math.Max(1, value);
    } = 1;

    /// <summary>
    /// Gets or sets the number of rows in the sheet.
    /// </summary>
    [SerializableProperty]
    public int rows
    {
        get;
        set => field = Math.Max(1, value);
    } = 1;

    /// <summary>
    /// Gets or sets the number of frames to play; 0 plays every cell of the sheet.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Frame Count")]
    [Tooltip("0 plays every cell of the sheet.")]
    public int frameCount
    {
        get;
        set => field = Math.Max(0, value);
    }

    /// <summary>
    /// Gets or sets the playback speed in frames per second.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Frame Rate")]
    public float frameRate
    {
        get;
        set => field = float.IsFinite(value) && value > 0f ? value : DEFAULT_FRAME_RATE;
    } = DEFAULT_FRAME_RATE;

    /// <summary>
    /// Gets or sets a value indicating whether playback restarts from the first frame when it reaches the end.
    /// </summary>
    [SerializableProperty]
    public bool loop { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether playback starts when the game starts.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Play On Start")]
    public bool playOnStart { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the video hides itself when playback ends or is skipped.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Hide When Finished")]
    public bool hideWhenFinished { get; set; }

    /// <summary>
    /// Gets or sets how the frames fill the reference frame.
    /// </summary>
    [SerializableProperty]
    [Tooltip("0 Cover, 1 Contain, 2 Stretch, 3 Original.")]
    [InspectorName("Fit Mode")]
    [Range(0, 3)]
    public int fitModeIndex { get; set; } = (int)StageFitMode.Contain;

    /// <summary>
    /// Gets or sets how the frames fill the reference frame.
    /// </summary>
    public StageFitMode fitMode
    {
        get => (StageFitMode)Math.Clamp(fitModeIndex, 0, 3);
        set => fitModeIndex = (int)value;
    }

    /// <summary>
    /// Gets the index of the frame being shown.
    /// </summary>
    public int frameIndex => Math.Clamp(m_frameIndex, 0, totalFrames - 1);

    /// <summary>
    /// Gets the number of frames one pass plays.
    /// </summary>
    public int totalFrames => frameCount > 0 ? Math.Min(frameCount, columns * rows) : columns * rows;

    /// <summary>
    /// Gets the length of one pass over the frames in seconds.
    /// </summary>
    public float duration => totalFrames / frameRate;

    /// <summary>
    /// Gets a value indicating whether the video is playing.
    /// </summary>
    public bool isPlaying => m_playback is { isRunning: true };

    /// <summary>
    /// Plays the video from the first frame.
    /// </summary>
    /// <returns>
    /// The playback operation. It completes after the last frame, or when skipped; a looping video runs until it is skipped or stopped.
    /// </returns>
    public StageOperation Play()
    {
        m_playback?.Cancel();
        m_frameIndex = 0;
        visible = true;
        m_time = 0f;
        return m_playback = operations.Start(
            loop ? LOOP_LENGTH : duration,
            StageEasing.Linear,
            progress =>
            {
                if (!loop && progress >= 1f)
                {
                    m_frameIndex = totalFrames - 1;
                }
            },
            completed =>
            {
                if (completed && hideWhenFinished)
                {
                    visible = false;
                }
            }
        );
    }

    /// <summary>
    /// Stops playback on the current frame.
    /// </summary>
    public void Stop() => m_playback?.Cancel();

    /// <summary>
    /// Jumps to the end of the video, completing its playback operation.
    /// </summary>
    public void Skip() => m_playback?.Skip();

    /// <summary>
    /// Starts playback when the game starts and the component asks for it.
    /// </summary>
    protected override void Start()
    {
        if (playOnStart)
        {
            Play();
        }
    }

    internal override void OnAdvance(float deltaTime)
    {
        if (!isPlaying)
        {
            return;
        }
        m_time += deltaTime;
        int frame = (int)MathF.Floor(m_time * frameRate);
        m_frameIndex = loop ? frame % totalFrames : Math.Min(frame, totalFrames - 1);
    }

    internal override StageImage ResolveImage()
    {
        if (sheet is not { isMissing: false } image)
        {
            return StageImage.empty;
        }
        float cellWidth = image.width / (float)columns;
        float cellHeight = image.height / (float)rows;
        int column = frameIndex % columns;
        int row = frameIndex / columns;

        // Half a texel is kept clear on every side so filtering never samples the neighboring frame.
        float insetX = 0.5f / image.width;
        float insetY = 0.5f / image.height;
        return new StageImage(
            image,
            null,
            StageBackground.Fit(cellWidth, cellHeight, StageProjectSettings.current, fitMode),
            new Vector2(0.5f, 0.5f)
        ) {
            region = new Vector4(
                column / (float)columns + insetX,
                row / (float)rows + insetY,
                (column + 1) / (float)columns - insetX,
                (row + 1) / (float)rows - insetY
            )
        };
    }
}
