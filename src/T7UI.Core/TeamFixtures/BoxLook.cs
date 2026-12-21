// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The colour of the team fixtures box (REQ-FIX-03): the game's own date box colour, read from
/// the game's elements in the order given, so the box looks like the date box beside it. A
/// colour with no alpha draws nothing, so it never counts.
/// </summary>
public static class BoxLook
{
    /// <summary>The first candidate with an alpha above 0, or null when none has one.</summary>
    public static RgbaColour? Pick(IReadOnlyList<RgbaColour?> candidates)
    {
        int index = IndexOf(candidates);
        return index < 0 ? null : candidates[index];
    }

    /// <summary>
    /// The index <see cref="Pick"/> takes its colour from, or -1 when no candidate has an alpha
    /// above 0. The caller reads the corner radius from the same element.
    /// </summary>
    public static int IndexOf(IReadOnlyList<RgbaColour?> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        for (int i = 0; i < candidates.Count; i++)
        {
            if (candidates[i] is { A: > 0 })
            {
                return i;
            }
        }

        return -1;
    }
}
