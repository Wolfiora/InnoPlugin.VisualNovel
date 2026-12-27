using System;
using System.Collections.Generic;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Owns the running operations of one stage component and advances them on its update.
/// </summary>
internal sealed class StageOperationQueue
{
    private readonly List<StageOperation> m_operations = [];
    private readonly List<StageOperation> m_scratch = [];

    internal bool isIdle
    {
        get
        {
            // An operation skipped or cancelled through its own handle stays listed until the next advance.
            foreach (StageOperation operation in m_operations)
            {
                if (operation.isRunning)
                {
                    return false;
                }
            }
            return true;
        }
    }

    internal StageOperation Start(
        float duration,
        StageEasing easing,
        Action<float> apply,
        Action<bool>? finish = null
    ) {
        var operation = new StageOperation(duration, easing, apply, finish);
        if (!(operation.duration > 0f))
        {
            m_operations.Add(operation);
            operation.Skip();
            m_operations.Remove(operation);
            return operation;
        }
        apply(0f);
        m_operations.Add(operation);
        return operation;
    }

    internal void Advance(float deltaTime)
    {
        if (m_operations.Count == 0)
        {
            return;
        }
        m_scratch.Clear();
        m_scratch.AddRange(m_operations);
        foreach (StageOperation operation in m_scratch)
        {
            operation.Advance(deltaTime);
        }
        m_scratch.Clear();
        m_operations.RemoveAll(static operation => !operation.isRunning);
    }

    internal void SkipAll()
    {
        while (m_operations.Count > 0)
        {
            StageOperation operation = m_operations[0];
            m_operations.RemoveAt(0);
            operation.Skip();
        }
    }

    internal void CancelAll()
    {
        while (m_operations.Count > 0)
        {
            StageOperation operation = m_operations[0];
            m_operations.RemoveAt(0);
            operation.Cancel();
        }
    }
}
