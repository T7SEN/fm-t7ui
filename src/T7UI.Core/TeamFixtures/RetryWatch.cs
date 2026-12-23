// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// Says when a team's empty texts should be bound again (REQ-FIX-03). A top bar the game builds
/// right after a match can leave a text empty for good, and a new bind may fill it. The first five
/// tries come every three steps, later ones every thirty, so a text that never fills costs next
/// to nothing. A text that empties later gets its own five quick tries.
/// </summary>
public sealed class RetryWatch
{
    private const int FastTries = 5;
    private const int FastSteps = 3;
    private const int SlowSteps = 30;

    private int _steps;
    private int _tries;
    private int _empty;
    private int _tried;

    /// <summary>True when the last try had a text no earlier try had, so it is worth a log line.</summary>
    public bool IsNew { get; private set; }

    /// <summary>Counts one step. True when the empty texts should be bound again now.</summary>
    public bool Step(IReadOnlyList<TilePart> empty)
    {
        ArgumentNullException.ThrowIfNull(empty);
        int parts = 0;
        for (int i = 0; i < empty.Count; i++)
        {
            parts |= 1 << (int)empty[i];
        }

        bool added = (parts & ~_empty) != 0;
        _empty = parts;
        if (parts == 0)
        {
            _steps = 0;
            _tries = 0;
            return false;
        }

        if (added)
        {
            _tries = 0;
            _steps = _steps < FastSteps ? _steps : 0;
        }

        if (++_steps < (_tries < FastTries ? FastSteps : SlowSteps))
        {
            return false;
        }

        _steps = 0;
        if (_tries < FastTries)
        {
            _tries++;
        }

        IsNew = (parts & ~_tried) != 0;
        _tried |= parts;
        return true;
    }
}
