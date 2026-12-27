using System;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Reveals text one character at a time with punctuation pauses, independent of any rendering.
/// </summary>
public sealed class UITypewriter
{
    private const string LONG_PAUSES = ".!?…。！？";
    private const string SHORT_PAUSES = ",;:、，；：—";

    private UIRichText m_text = UIRichText.Parse(string.Empty);
    private float m_budget;
    private float m_pause;

    /// <summary>
    /// Gets or sets the reveal speed in characters per second; zero or less reveals everything at once.
    /// </summary>
    public float charactersPerSecond { get; set; } = 40f;

    /// <summary>
    /// Gets or sets the extra delay in seconds after sentence punctuation; commas wait half as long.
    /// </summary>
    public float punctuationPause { get; set; } = 0.18f;

    /// <summary>
    /// Gets the text being revealed.
    /// </summary>
    public UIRichText text => m_text;

    /// <summary>
    /// Gets the number of characters currently revealed.
    /// </summary>
    public int visibleCount { get; private set; }

    /// <summary>
    /// Gets a value indicating whether every character is revealed.
    /// </summary>
    public bool isComplete => visibleCount >= m_text.length;

    /// <summary>
    /// Starts revealing new text from the first character.
    /// </summary>
    /// <param name="text">
    /// The parsed text to reveal.
    /// </param>
    public void Begin(UIRichText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        m_text = text;
        m_budget = 0f;
        m_pause = 0f;
        visibleCount = charactersPerSecond <= 0f ? text.length : 0;
    }

    /// <summary>
    /// Reveals every remaining character immediately.
    /// </summary>
    public void Skip()
    {
        visibleCount = m_text.length;
        m_budget = 0f;
        m_pause = 0f;
    }

    /// <summary>
    /// Advances the reveal by elapsed time.
    /// </summary>
    /// <param name="deltaTime">
    /// The elapsed time in seconds.
    /// </param>
    /// <returns>
    /// True when the number of revealed characters changed.
    /// </returns>
    public bool Advance(float deltaTime)
    {
        if (isComplete || !(deltaTime > 0f))
        {
            return false;
        }
        if (charactersPerSecond <= 0f)
        {
            Skip();
            return true;
        }
        int before = visibleCount;
        float remaining = deltaTime;
        float interval = 1f / charactersPerSecond;
        while (remaining > 0f && !isComplete)
        {
            if (m_pause > 0f)
            {
                float waited = MathF.Min(m_pause, remaining);
                m_pause -= waited;
                remaining -= waited;
                continue;
            }
            m_budget += remaining;
            remaining = 0f;
            while (m_budget >= interval && !isComplete)
            {
                m_budget -= interval;
                char revealed = m_text.plainText[visibleCount++];
                float pause = PauseAfter(revealed);
                if (pause > 0f && !isComplete)
                {
                    m_pause = pause;
                    remaining = m_budget;
                    m_budget = 0f;
                    break;
                }
            }
        }
        if (isComplete)
        {
            m_budget = 0f;
            m_pause = 0f;
        }
        return visibleCount != before;
    }

    private float PauseAfter(char value)
    {
        if (punctuationPause <= 0f)
        {
            return 0f;
        }
        if (LONG_PAUSES.Contains(value))
        {
            return punctuationPause;
        }
        return SHORT_PAUSES.Contains(value) ? punctuationPause * 0.5f : 0f;
    }
}
