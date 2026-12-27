using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using InnoEngine.Core;
using InnoEngine.Serialization;
using InnoEngine.Storage;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// Reads and writes save slots and the player profile through the engine storage service.
/// </summary>
/// <remarks>
/// Storage is asynchronous. Requests are queued here and their results are delivered on the game thread from
/// <see cref="Update"/>, so callers never block a frame and never observe a result off-thread.
/// </remarks>
public sealed class NovelStorage
{
    /// <summary>
    /// The number of save slots offered to the player.
    /// </summary>
    public const int SLOT_COUNT = 12;

    private const string PROFILE_KEY = "VisualNovel/Profile.bin";

    private readonly List<Pending> m_pending = [];
    private readonly NovelSave?[] m_slots = new NovelSave?[SLOT_COUNT];

    /// <summary>
    /// Gets the slots read so far; an entry is <see langword="null"/> while empty or not yet loaded.
    /// </summary>
    public IReadOnlyList<NovelSave?> slots => m_slots;

    /// <summary>
    /// Gets whether a request is still in flight.
    /// </summary>
    public bool isBusy => m_pending.Count > 0;

    /// <summary>
    /// Reads the player profile.
    /// </summary>
    /// <param name="completed">
    /// Receives the stored profile, or <see langword="null"/> when none exists or it cannot be read.
    /// </param>
    public void LoadProfile(Action<NovelProfile?> completed)
    {
        ArgumentNullException.ThrowIfNull(completed);
        Read(
            new StorageKey(PROFILE_KEY),
            bytes => completed(Decode<NovelProfile>(bytes))
        );
    }

    /// <summary>
    /// Writes the player profile.
    /// </summary>
    /// <param name="profile">
    /// The profile to store.
    /// </param>
    public void SaveProfile(NovelProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        Write(new StorageKey(PROFILE_KEY), SessionSnapshots.Serialize(profile));
    }

    /// <summary>
    /// Reads every slot into <see cref="slots"/>.
    /// </summary>
    /// <param name="completed">
    /// Invoked once after the last slot has been read.
    /// </param>
    public void LoadSlots(Action? completed = null)
    {
        int remaining = SLOT_COUNT;
        for (int index = 0; index < SLOT_COUNT; index++)
        {
            int slot = index;
            Read(
                SlotKey(slot),
                bytes =>
                {
                    m_slots[slot] = Decode<NovelSave>(bytes);
                    if (--remaining == 0)
                    {
                        completed?.Invoke();
                    }
                }
            );
        }
    }

    /// <summary>
    /// Writes a slot and updates <see cref="slots"/>.
    /// </summary>
    /// <param name="slot">
    /// The zero-based slot index.
    /// </param>
    /// <param name="save">
    /// The data to store.
    /// </param>
    public void SaveSlot(
        int slot,
        NovelSave save
    ) {
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, SLOT_COUNT);
        ArgumentNullException.ThrowIfNull(save);
        m_slots[slot] = save;
        Write(SlotKey(slot), SessionSnapshots.Serialize(save));
    }

    /// <summary>
    /// Delivers the results of completed requests.
    /// </summary>
    public void Update()
    {
        for (int index = 0; index < m_pending.Count;)
        {
            Pending pending = m_pending[index];
            if (!pending.task.IsCompleted)
            {
                index++;
                continue;
            }

            m_pending.RemoveAt(index);
            pending.completed?.Invoke(pending.task.IsCompletedSuccessfully ? pending.task.Result : null);
        }
    }

    private static StorageKey SlotKey(int slot)
        => new("VisualNovel/Slot" + slot.ToString("00", CultureInfo.InvariantCulture) + ".bin");

    private static T? Decode<T>(byte[]? bytes) where T : class, ISerializable
    {
        if (bytes is null || bytes.Length == 0)
        {
            return null;
        }

        try
        {
            return SessionSnapshots.Deserialize<T>(bytes);
        }
        catch (Exception exception) when (exception is System.IO.InvalidDataException or InvalidOperationException)
        {
            // A slot written by an incompatible version is treated as empty rather than breaking the menu.
            return null;
        }
    }

    private void Read(
        StorageKey key,
        Action<byte[]?> completed
    ) => m_pending.Add(new Pending(Storage.ReadAsync(key).AsTask(), completed));

    private void Write(
        StorageKey key,
        byte[] bytes
    ) => m_pending.Add(new Pending(WriteAsync(key, bytes), null));

    private static async Task<byte[]?> WriteAsync(
        StorageKey key,
        byte[] bytes
    ) {
        await Storage.WriteAsync(key, bytes);
        return null;
    }

    private readonly record struct Pending(
        Task<byte[]?> task,
        Action<byte[]?>? completed
    );
}
