// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// Tells whether a team still has a next match (REQ-FIX-03). After its last match the game keeps
/// that match's texts on screen, and only a fresh bind of <see cref="TilePart.MatchSign"/> comes back
/// empty. So the text is bound again every third step, and two empty binds in a row mean there is
/// no match.
/// </summary>
public sealed class MatchWatch
{
    private const int StepsPerBind = 3;
    private const int EmptyBindsForNone = 2;

    private int _steps;
    private int _emptyBinds;

    /// <summary>True with a next match, false with none, null until the first answer.</summary>
    public bool? HasMatch { get; private set; }

    /// <summary>
    /// Takes the text of one step. True when the caller should bind it again now.
    /// </summary>
    public bool Step(string? text)
    {
        bool empty = string.IsNullOrWhiteSpace(text);
        if (!empty)
        {
            HasMatch = true;
            _emptyBinds = 0;
        }

        if (++_steps < StepsPerBind)
        {
            return false;
        }

        _steps = 0;
        if (empty && ++_emptyBinds >= EmptyBindsForNone)
        {
            HasMatch = false;
        }

        return true;
    }
}
