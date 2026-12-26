using System;
using InnoEngine.Audio;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// Plays visual novel audio on named channels with fades and per-channel volume.
/// </summary>
/// <remarks>
/// The mixer owns only voice handles started through it. It uses the engine audio service directly and keeps no
/// device state; <see cref="StopAll"/> releases everything it started.
/// </remarks>
public sealed class NovelAudioMixer
{
    private const int CHANNEL_COUNT = 4;

    private readonly Voice[] m_voices = new Voice[CHANNEL_COUNT];
    private readonly float[] m_volumes = [1f, 1f, 1f, 1f];
    private float m_masterVolume = 1f;

    /// <summary>
    /// Gets or sets the volume applied to every channel, from 0 to 1.
    /// </summary>
    public float masterVolume
    {
        get => m_masterVolume;
        set
        {
            m_masterVolume = Math.Clamp(value, 0f, 1f);
            ApplyAll();
        }
    }

    /// <summary>
    /// Gets the volume of a channel.
    /// </summary>
    /// <param name="channel">
    /// The channel to read.
    /// </param>
    /// <returns>
    /// The channel volume from 0 to 1.
    /// </returns>
    public float GetVolume(NovelAudioChannel channel) => m_volumes[(int)channel];

    /// <summary>
    /// Sets the volume of a channel.
    /// </summary>
    /// <param name="channel">
    /// The channel to change.
    /// </param>
    /// <param name="volume">
    /// The channel volume from 0 to 1.
    /// </param>
    public void SetVolume(
        NovelAudioChannel channel,
        float volume
    ) {
        m_volumes[(int)channel] = Math.Clamp(volume, 0f, 1f);
        Apply((int)channel);
    }

    /// <summary>
    /// Gets the clip currently owned by a channel.
    /// </summary>
    /// <param name="channel">
    /// The channel to read.
    /// </param>
    /// <returns>
    /// The playing clip, or <see langword="null"/> when the channel is silent or fading out.
    /// </returns>
    public AudioClipAsset? GetClip(NovelAudioChannel channel)
    {
        Voice voice = m_voices[(int)channel];
        return voice.handle.isValid && voice.target > 0f ? voice.clip : null;
    }

    /// <summary>
    /// Determines whether a channel is still producing sound.
    /// </summary>
    /// <param name="channel">
    /// The channel to query.
    /// </param>
    /// <returns>
    /// <see langword="true"/> while the voice started on the channel is playing.
    /// </returns>
    public bool IsPlaying(NovelAudioChannel channel)
    {
        Voice voice = m_voices[(int)channel];
        return voice.handle.isValid
            && Audio.TryGetVoiceState(voice.handle, out AudioPlaybackState state)
            && state == AudioPlaybackState.Playing;
    }

    /// <summary>
    /// Starts a clip on a channel, replacing what the channel was playing.
    /// </summary>
    /// <param name="channel">
    /// The channel to play on.
    /// </param>
    /// <param name="clip">
    /// The clip to play.
    /// </param>
    /// <param name="volume">
    /// The clip gain from 0 to 1, multiplied by the channel and master volume.
    /// </param>
    /// <param name="loop">
    /// Whether the clip repeats until stopped.
    /// </param>
    /// <param name="fadeIn">
    /// Seconds over which the clip reaches its gain; 0 starts at full gain.
    /// </param>
    public void Play(
        NovelAudioChannel channel,
        AudioClipAsset clip,
        float volume = 1f,
        bool loop = false,
        float fadeIn = 0f
    ) {
        ArgumentNullException.ThrowIfNull(clip);
        int index = (int)channel;
        Voice current = m_voices[index];
        if (loop && current.handle.isValid && current.target > 0f && ReferenceEquals(current.clip, clip))
        {
            current.gain = Math.Clamp(volume, 0f, 1f);
            m_voices[index] = current;
            Apply(index);
            return;
        }

        if (channel != NovelAudioChannel.Sound)
        {
            Release(index);
        }

        float gain = Math.Clamp(volume, 0f, 1f);
        float level = fadeIn > 0f ? 0f : 1f;
        AudioVoiceHandle handle = Audio.Play(
            clip,
            new AudioPlayOptions(
                volume: gain * level * m_volumes[index] * m_masterVolume,
                loop: loop
            )
        );
        m_voices[index] = new Voice
        {
            handle = handle,
            clip = clip,
            gain = gain,
            level = level,
            target = 1f,
            rate = fadeIn > 0f ? 1f / fadeIn : 0f
        };
    }

    /// <summary>
    /// Stops a channel.
    /// </summary>
    /// <param name="channel">
    /// The channel to stop.
    /// </param>
    /// <param name="fadeOut">
    /// Seconds over which the channel fades to silence; 0 stops immediately.
    /// </param>
    public void Stop(
        NovelAudioChannel channel,
        float fadeOut = 0f
    ) {
        int index = (int)channel;
        Voice voice = m_voices[index];
        if (!voice.handle.isValid)
        {
            return;
        }

        if (fadeOut <= 0f)
        {
            Release(index);
            return;
        }

        voice.target = 0f;
        voice.rate = 1f / fadeOut;
        m_voices[index] = voice;
    }

    /// <summary>
    /// Stops every channel immediately.
    /// </summary>
    public void StopAll()
    {
        for (int index = 0; index < CHANNEL_COUNT; index++)
        {
            Release(index);
        }
    }

    /// <summary>
    /// Advances fades.
    /// </summary>
    /// <param name="deltaTime">
    /// Elapsed seconds since the previous update.
    /// </param>
    public void Update(float deltaTime)
    {
        for (int index = 0; index < CHANNEL_COUNT; index++)
        {
            Voice voice = m_voices[index];
            if (!voice.handle.isValid || voice.rate <= 0f)
            {
                continue;
            }

            float step = voice.rate * deltaTime;
            voice.level = voice.target > voice.level
                ? Math.Min(voice.target, voice.level + step)
                : Math.Max(voice.target, voice.level - step);
            if (voice.level == voice.target)
            {
                voice.rate = 0f;
            }

            m_voices[index] = voice;
            if (voice.level <= 0f && voice.target <= 0f)
            {
                Release(index);
            }
            else
            {
                Apply(index);
            }
        }
    }

    private void ApplyAll()
    {
        for (int index = 0; index < CHANNEL_COUNT; index++)
        {
            Apply(index);
        }
    }

    private void Apply(int index)
    {
        Voice voice = m_voices[index];
        if (voice.handle.isValid)
        {
            Audio.SetVoiceParameters(
                voice.handle,
                new AudioVoiceParameters(
                    voice.gain * voice.level * m_volumes[index] * m_masterVolume,
                    1f,
                    0f
                )
            );
        }
    }

    private void Release(int index)
    {
        Voice voice = m_voices[index];
        if (voice.handle.isValid)
        {
            Audio.Stop(voice.handle);
        }
        m_voices[index] = default;
    }

    private struct Voice
    {
        public AudioVoiceHandle handle;
        public AudioClipAsset? clip;
        public float gain;
        public float level;
        public float target;
        public float rate;
    }
}
