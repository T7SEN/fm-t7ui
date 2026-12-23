// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>
/// The health of every feature in this build: the one state the badge, the health panel and
/// the self-check report all read (REQ-HEALTH-01, REQ-HEALTH-02).
/// Every member is safe to call from any thread.
/// </summary>
/// <remarks>
/// Each feature keeps three facts: switched on or off (from the settings), proven (it applied
/// once since it was last switched on) and a disabled reason (from the fail-safe or a failed
/// resolve, kept for the whole session). The shown kind is Off when switched off; otherwise
/// Disabled when it has a reason; otherwise Ok when proven; otherwise Unverified.
/// While <see cref="SimulateAllDisabled"/> is on, every switched-on feature without a reason of
/// its own shows Disabled with <see cref="SimulatedReason"/>; turning it off brings the real
/// states back. A Dev feature (FeatureInfo.IsDev) that is switched off is left out of
/// <see cref="Rows"/> and of the summary.
/// </remarks>
public sealed class HealthBook
{
    /// <summary>The reason shown while the Dev simulation is on.</summary>
    public const string SimulatedReason = "simulated through Dev.SimulateAllDisabled";

    private readonly object _lock = new();
    private readonly List<Entry> _entries = new();
    private readonly Dictionary<string, Entry> _byId = new(StringComparer.Ordinal);

    // Written only inside the lock; read without it, so the badge can poll it every frame.
    private int _version;
    private bool _simulate;

    /// <summary>
    /// Changes whenever anything that <see cref="Rows"/> or <see cref="Summary"/> returns changes,
    /// so the badge and the report redraw only after a real change. Starts at 0.
    /// </summary>
    public int Version => Volatile.Read(ref _version);

    /// <summary>The Dev overlay described in the remarks. Setting the same value again is not a change.</summary>
    public bool SimulateAllDisabled
    {
        get
        {
            lock (_lock)
            {
                return _simulate;
            }
        }

        set
        {
            lock (_lock)
            {
                if (_simulate == value)
                {
                    return;
                }

                _simulate = value;

                // Only switched-on features without a reason of their own look different.
                foreach (Entry entry in _entries)
                {
                    if (entry.SwitchedOn && entry.Reason is null)
                    {
                        BumpVersion();
                        return;
                    }
                }
            }
        }
    }

    /// <summary>Adds a feature in table order. Throws ArgumentException when the id is already registered.</summary>
    public void Register(FeatureInfo info, bool switchedOn)
    {
        ArgumentNullException.ThrowIfNull(info);
        lock (_lock)
        {
            if (_byId.ContainsKey(info.Id))
            {
                throw new ArgumentException("A feature with the id '" + info.Id + "' is already registered.", nameof(info));
            }

            Entry entry = new(info) { SwitchedOn = switchedOn };
            _entries.Add(entry);
            _byId.Add(info.Id, entry);
            BumpVersion();
        }
    }

    /// <summary>True when a feature with this id is registered.</summary>
    public bool IsRegistered(string id)
    {
        lock (_lock)
        {
            return _byId.ContainsKey(id);
        }
    }

    /// <summary>
    /// Applies the feature's switch from the settings. Switching on clears the proof, so the
    /// feature shows Unverified (or Disabled, if it has a reason) until it applies again. A
    /// disabled reason survives switching off and on. Unknown ids are ignored. Returns true
    /// when the shown state changed.
    /// </summary>
    public bool SetSwitch(string id, bool switchedOn)
    {
        lock (_lock)
        {
            // Every settings reload sets every switch again; an unchanged switch keeps the proof.
            if (!_byId.TryGetValue(id, out Entry? entry) || entry.SwitchedOn == switchedOn)
            {
                return false;
            }

            entry.SwitchedOn = switchedOn;
            entry.Proven = false;

            // Off and every switched-on state differ, so a real switch change is always shown.
            BumpVersion();
            return true;
        }
    }

    /// <summary>
    /// Records that the feature applied successfully. Ignored while it is switched off and for
    /// unknown ids; a disabled feature keeps showing Disabled. Returns true when the shown
    /// state changed.
    /// </summary>
    public bool MarkOk(string id)
    {
        lock (_lock)
        {
            if (!_byId.TryGetValue(id, out Entry? entry) || !entry.SwitchedOn || entry.Proven)
            {
                return false;
            }

            entry.Proven = true;

            // A real or simulated reason still hides the proof; it shows once the reason goes.
            if (entry.Reason is not null || _simulate)
            {
                return false;
            }

            BumpVersion();
            return true;
        }
    }

    /// <summary>
    /// Takes the proof back, so a feature that worked and then stopped showing anything reads
    /// "not checked yet" until it applies again. Unknown ids are ignored. Returns true when the
    /// shown state changed.
    /// </summary>
    public bool ClearOk(string id)
    {
        lock (_lock)
        {
            if (!_byId.TryGetValue(id, out Entry? entry) || !entry.Proven)
            {
                return false;
            }

            entry.Proven = false;
            if (entry.Reason is not null || _simulate)
            {
                return false;
            }

            BumpVersion();
            return true;
        }
    }

    /// <summary>
    /// Records why the feature was switched off for the session. The first reason is kept;
    /// later calls change nothing. Unknown ids are ignored. Returns true when the shown state
    /// changed.
    /// </summary>
    public bool Disable(string id, string reason)
    {
        lock (_lock)
        {
            if (!_byId.TryGetValue(id, out Entry? entry) || entry.Reason is not null)
            {
                return false;
            }

            // FeatureHealth promises a one-line reason.
            string line = LogText.OneLine(reason);
            HealthKind kindBefore = KindOf(entry, out string reasonBefore);
            entry.Reason = line;
            HealthKind kindAfter = KindOf(entry, out string reasonAfter);
            if (kindBefore == kindAfter && string.Equals(reasonBefore, reasonAfter, StringComparison.Ordinal))
            {
                return false;
            }

            BumpVersion();
            return true;
        }
    }

    /// <summary>The shown state of one feature, with the Dev simulation applied; null for an unknown id.</summary>
    public FeatureHealth? Get(string id)
    {
        lock (_lock)
        {
            if (!_byId.TryGetValue(id, out Entry? entry))
            {
                return null;
            }

            HealthKind kind = KindOf(entry, out string reason);
            return new FeatureHealth(kind, reason);
        }
    }

    /// <summary>A new snapshot of the listed features in table order, with the Dev simulation applied.</summary>
    public IReadOnlyList<FeatureRow> Rows()
    {
        lock (_lock)
        {
            List<FeatureRow> rows = new(_entries.Count);
            foreach (Entry entry in _entries)
            {
                if (!IsListed(entry))
                {
                    continue;
                }

                HealthKind kind = KindOf(entry, out string reason);
                rows.Add(new FeatureRow(entry.Info, new FeatureHealth(kind, reason)));
            }

            return rows;
        }
    }

    /// <summary>
    /// The badge count over the listed features that count on the badge
    /// (FeatureInfo.CountsOnBadge; the badge itself does not, decision D-027): SwitchedOn counts
    /// rows not Off; Working counts rows that are Ok or Unverified. Level is Good when Working
    /// equals SwitchedOn (including 0 of 0), Bad when Working is 0 and SwitchedOn is above 0, and
    /// Warn otherwise.
    /// </summary>
    public HealthSummary Summary()
    {
        int switchedOn = 0;
        int working = 0;
        lock (_lock)
        {
            // Every listed row that is not Off is a switched-on feature.
            foreach (Entry entry in _entries)
            {
                if (!entry.SwitchedOn || !entry.Info.CountsOnBadge)
                {
                    continue;
                }

                switchedOn++;
                if (entry.Reason is null && !_simulate)
                {
                    working++;
                }
            }
        }

        BadgeLevel level = working == switchedOn
            ? BadgeLevel.Good
            : working == 0 ? BadgeLevel.Bad : BadgeLevel.Warn;
        return new HealthSummary(working, switchedOn, level);
    }

    private static bool IsListed(Entry entry)
    {
        return entry.SwitchedOn || !entry.Info.IsDev;
    }

    private void BumpVersion()
    {
        Volatile.Write(ref _version, _version + 1);
    }

    private HealthKind KindOf(Entry entry, out string reason)
    {
        reason = string.Empty;
        if (!entry.SwitchedOn)
        {
            return HealthKind.Off;
        }

        if (entry.Reason is not null)
        {
            reason = entry.Reason;
            return HealthKind.Disabled;
        }

        if (_simulate)
        {
            reason = SimulatedReason;
            return HealthKind.Disabled;
        }

        return entry.Proven ? HealthKind.Ok : HealthKind.Unverified;
    }

    // The three facts of one feature; changed only inside the book's lock.
    private sealed class Entry
    {
        internal Entry(FeatureInfo info)
        {
            Info = info;
        }

        internal FeatureInfo Info { get; }

        internal bool SwitchedOn { get; set; }

        internal bool Proven { get; set; }

        internal string? Reason { get; set; }
    }
}
