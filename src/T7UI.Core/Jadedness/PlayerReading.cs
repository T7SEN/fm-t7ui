// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Jadedness;

/// <summary>
/// One player's values while they arrive. The game sends bound values later and one at a time,
/// so a reading collects them until all are in or its time is up. Readings are reused from a
/// fixed pool, so a table row costs no new reading.
/// </summary>
public sealed class PlayerReading
{
    private const int AllArrived = (1 << JadednessFields.Count) - 1;

    private readonly string?[] _values = new string?[JadednessFields.Count];
    private int _arrived;

    /// <summary>True between Start and Release.</summary>
    public bool InUse { get; private set; }

    /// <summary>The player's identity, or 0 when the row gave none.</summary>
    public long Identity { get; private set; }

    /// <summary>The table row the values are bound under.</summary>
    public ulong RowKey { get; private set; }

    /// <summary>When the reading started, in the caller's time unit.</summary>
    public long StartedAt { get; private set; }

    /// <summary>The values by field; null where nothing has arrived.</summary>
    public IReadOnlyList<string?> Values => _values;

    /// <summary>True once every field has a value.</summary>
    public bool IsComplete => _arrived == AllArrived;

    /// <summary>How many fields have no value yet.</summary>
    public int MissingCount
    {
        get
        {
            int missing = 0;
            for (int field = 0; field < JadednessFields.Count; field++)
            {
                if ((_arrived & (1 << field)) == 0)
                {
                    missing++;
                }
            }

            return missing;
        }
    }

    public void Start(long identity, ulong rowKey, long now)
    {
        Clear();
        Identity = identity;
        RowKey = rowKey;
        StartedAt = now;
        InUse = true;
    }

    /// <summary>
    /// Stores a field's value. Null or empty text is not a value (the binding has no data yet),
    /// so the field keeps waiting. A later value replaces an earlier one.
    /// </summary>
    public void Set(int field, string? text)
    {
        if (!InUse || field < 0 || field >= JadednessFields.Count || string.IsNullOrEmpty(text))
        {
            return;
        }

        _values[field] = text;
        _arrived |= 1 << field;
    }

    /// <summary>True once the reading has waited at least the timeout.</summary>
    public bool HasTimedOut(long now, long timeout)
    {
        return now - StartedAt >= timeout;
    }

    /// <summary>The log line for this player, with "?" for every missing value.</summary>
    public string FormatLine()
    {
        return JadednessText.Line(_values);
    }

    public void Release()
    {
        Clear();
        InUse = false;
    }

    private void Clear()
    {
        Array.Clear(_values);
        _arrived = 0;
        Identity = 0;
        RowKey = 0;
        StartedAt = 0;
    }
}
