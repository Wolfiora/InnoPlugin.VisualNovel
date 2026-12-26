using System;
using System.Runtime.CompilerServices;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Observes one timed stage change. It can be awaited, polled, skipped to its end state or cancelled.
/// </summary>
/// <remarks>
/// Operations advance on the scene update of the component that started them. Awaiting an operation resumes
/// the continuation on that update, so directors never need a separate thread.
/// </remarks>
public sealed class StageOperation
{
    private static readonly StageOperation COMPLETED = new(0f, StageEasing.Linear, null, null) { m_state = State.Completed };

    private readonly float m_duration;
    private readonly StageEasing m_easing;
    private readonly Action<float>? m_apply;
    private readonly Action<bool>? m_finish;
    private Action? m_continuations;
    private float m_elapsed;
    private State m_state;

    internal StageOperation(
        float duration,
        StageEasing easing,
        Action<float>? apply,
        Action<bool>? finish
    ) {
        m_duration = float.IsFinite(duration) ? MathF.Max(0f, duration) : 0f;
        m_easing = easing;
        m_apply = apply;
        m_finish = finish;
    }

    /// <summary>
    /// Gets an operation that has already completed.
    /// </summary>
    public static StageOperation completed => COMPLETED;

    /// <summary>
    /// Gets a value indicating whether the operation reached its end state, including by being skipped.
    /// </summary>
    public bool isCompleted => m_state == State.Completed;

    /// <summary>
    /// Gets a value indicating whether the operation was cancelled before reaching its end state.
    /// </summary>
    public bool isCancelled => m_state == State.Cancelled;

    /// <summary>
    /// Gets a value indicating whether the operation is still advancing.
    /// </summary>
    public bool isRunning => m_state == State.Running;

    /// <summary>
    /// Gets the linear progress from zero to one.
    /// </summary>
    public float progress => m_state == State.Completed || m_duration <= 0f ? 1f : Math.Clamp(m_elapsed / m_duration, 0f, 1f);

    /// <summary>
    /// Gets the total duration in seconds.
    /// </summary>
    public float duration => m_duration;

    /// <summary>
    /// Occurs once when the operation completes or is cancelled.
    /// </summary>
    public event Action<StageOperation>? finished;

    /// <summary>
    /// Jumps to the end state immediately and completes the operation.
    /// </summary>
    public void Skip()
    {
        if (m_state != State.Running)
        {
            return;
        }
        m_elapsed = m_duration;
        m_apply?.Invoke(1f);
        Finish(State.Completed);
    }

    /// <summary>
    /// Stops the operation at its current state without applying the end state.
    /// </summary>
    public void Cancel()
    {
        if (m_state == State.Running)
        {
            Finish(State.Cancelled);
        }
    }

    /// <summary>
    /// Gets an awaiter that resumes when the operation completes or is cancelled.
    /// </summary>
    /// <returns>
    /// The awaiter used by the <see langword="await"/> expression.
    /// </returns>
    public Awaiter GetAwaiter() => new(this);

    internal void Advance(float deltaTime)
    {
        if (m_state != State.Running)
        {
            return;
        }
        m_elapsed += float.IsFinite(deltaTime) ? MathF.Max(0f, deltaTime) : 0f;
        if (m_elapsed >= m_duration)
        {
            Skip();
            return;
        }
        m_apply?.Invoke(StageEase.Evaluate(m_easing, m_elapsed / m_duration));
    }

    private void Finish(State state)
    {
        m_state = state;
        m_finish?.Invoke(state == State.Completed);
        Action<StageOperation>? observers = finished;
        finished = null;
        observers?.Invoke(this);
        Action? continuations = m_continuations;
        m_continuations = null;
        continuations?.Invoke();
    }

    /// <summary>
    /// Awaits a <see cref="StageOperation"/>.
    /// </summary>
    public readonly struct Awaiter : INotifyCompletion
    {
        private readonly StageOperation m_operation;

        internal Awaiter(StageOperation operation)
        {
            m_operation = operation;
        }

        /// <summary>
        /// Gets a value indicating whether the operation is no longer running.
        /// </summary>
        public bool IsCompleted => !m_operation.isRunning;

        /// <summary>
        /// Schedules the continuation that runs when the operation stops.
        /// </summary>
        /// <param name="continuation">
        /// The continuation to invoke.
        /// </param>
        public void OnCompleted(Action continuation)
        {
            ArgumentNullException.ThrowIfNull(continuation);
            if (!m_operation.isRunning)
            {
                continuation();
                return;
            }
            m_operation.m_continuations += continuation;
        }

        /// <summary>
        /// Ends the await.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the operation completed; <see langword="false"/> when it was cancelled.
        /// </returns>
        public bool GetResult() => m_operation.isCompleted;
    }

    private enum State
    {
        Running,
        Completed,
        Cancelled
    }
}
