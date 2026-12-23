// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// Tells whether a team still has a next match (REQ-FIX-03). After its last match the game keeps
/// that match's texts on screen, and only a fresh bind of <see cref="TilePart.MatchSign"/> comes back
/// empty. So the text is bound again every third step and when the days text changes. Two empty
/// third steps in a row mean there is no match.
/// </summary>
public sealed class MatchWatch
{
    private const int StepsPerBind = 3;
    private const int EmptyBindsForNone = 2;

    private int _steps;
    private int _emptyBinds;
    private string? _days;

    /// <summary>True with a next match, false with none, null until the first answer.</summary>
    public bool? HasMatch { get; private set; }

    /// <summary>
    /// Takes the text of one step. True when the caller should bind it again now: every third step,
    /// and at once when <paramref name="days"/>, the team's days text, has changed, because the
    /// match may have been played. That extra bind leaves the count of three alone, as on a
    /// holiday the days can change at every step.
    /// </summary>
    public bool Step(string? text, string? days)
    {
        bool empty = string.IsNullOrWhiteSpace(text);
        if (!empty)
        {
            HasMatch = true;
            _emptyBinds = 0;
        }

        bool newDays = false;
        if (!string.IsNullOrWhiteSpace(days))
        {
            newDays = _days is not null && !string.Equals(days, _days, StringComparison.Ordinal);
            _days = days;
        }

        if (++_steps < StepsPerBind)
        {
            return newDays;
        }

        _steps = 0;
        if (empty && ++_emptyBinds >= EmptyBindsForNone)
        {
            HasMatch = false;
        }

        return true;
    }
}
