// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// Tells the step when the game never formats T7UI's date (REQ-FIX-05). Every row's date goes
/// through the same function and format, so one row that shows a date proves the route, and the
/// watch then ends until <see cref="Reset"/>. Until then it counts each step in which some row's
/// date is the only text missing; a step without one starts the count again, and the 60th tells
/// the step to switch the feature off.
/// After the watch ends, a row whose date stays empty just does not show.
/// </summary>
public sealed class DateWatch
{
    /// <summary>Steps in a row, about a minute at one step a second.</summary>
    public const int Limit = 60;

    private int _missing;
    private bool _dateSeen;

    /// <summary>
    /// Counts one step. <paramref name="dateOnlyMissing"/> is true when some row's other texts
    /// came in and its date did not; <paramref name="anyFull"/> is true when some row has every
    /// text, its date included. True only on the step that reaches <see cref="Limit"/>, so the
    /// feature switches off once. It allocates nothing.
    /// </summary>
    public bool Step(bool dateOnlyMissing, bool anyFull)
    {
        if (_dateSeen)
        {
            return false;
        }

        if (anyFull)
        {
            _dateSeen = true;
            _missing = 0;
            return false;
        }

        if (!dateOnlyMissing)
        {
            _missing = 0;
            return false;
        }

        return ++_missing == Limit;
    }

    /// <summary>Starts the watch again. The remover calls it when it takes the box out.</summary>
    public void Reset()
    {
        _missing = 0;
        _dateSeen = false;
    }
}
