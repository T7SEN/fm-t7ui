// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// Notices when the box shows dashes for too long (REQ-HEALTH-01), so the log says so once and
/// the feature stops counting as checked. A row with every text starts the watch again. The same
/// count tells when a team has not been read for that long.
/// </summary>
public sealed class RowWatch
{
    /// <summary>Steps in a row without a complete row, about ten seconds at one step a second.</summary>
    public const int Limit = 10;

    private int _steps;

    /// <summary>Counts one step. True only on the step that reaches <see cref="Limit"/>.</summary>
    public bool Step(bool anyComplete)
    {
        if (anyComplete)
        {
            _steps = 0;
            return false;
        }

        // Stops one past the limit, so the count cannot run over.
        if (_steps > Limit)
        {
            return false;
        }

        return ++_steps == Limit;
    }

    /// <summary>Starts the watch again, for a new box.</summary>
    public void Reset()
    {
        _steps = 0;
    }
}
