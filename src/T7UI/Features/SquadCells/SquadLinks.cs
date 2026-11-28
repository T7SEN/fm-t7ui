// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The texts T7UI added, by native pointer: the Core cell book, which the hot game callbacks ask
/// with one lookup, and beside it the link that holds each text's wrappers. Both change together.
/// Main thread only.
/// </summary>
internal static class SquadLinks
{
    private static readonly Dictionary<IntPtr, SquadCellLink> Links = new();
    private static readonly List<SquadCellLink> Scratch = new();

    /// <summary>How many links there are.</summary>
    internal static int Count => Links.Count;

    /// <summary>The link of a T7UI text; false for any other pointer.</summary>
    internal static bool TryGet(IntPtr text, out SquadCellLink link)
    {
        return Links.TryGetValue(text, out link!);
    }

    /// <summary>True when the pointer is a T7UI text with a link.</summary>
    internal static bool Contains(IntPtr text)
    {
        return Links.ContainsKey(text);
    }

    /// <summary>Adds a text to the book and its link. False when the book refuses it (a limit); nothing is added then.</summary>
    internal static bool Add(SquadCellLink link)
    {
        if (!SquadCellEngine.Book.Add(link.Table, link.Pointer, link.Kind, link.Feature))
        {
            return false;
        }

        Links[link.Pointer] = link;
        return true;
    }

    /// <summary>Forgets one text.</summary>
    internal static void Remove(IntPtr text)
    {
        _ = SquadCellEngine.Book.Remove(text);
        _ = Links.Remove(text);
    }

    /// <summary>
    /// Forgets every text of a table that left the screen. Each value text first goes to the
    /// game-icon state with text and style writes only, safe inside the game's detach event, so a
    /// value the game binds while T7UI no longer guards the text never shows; a table that comes
    /// back is walked again and its numbers return.
    /// </summary>
    internal static void DropTable(IntPtr table)
    {
        Collect(table, null);
        foreach (SquadCellLink link in Scratch)
        {
            if (SquadColumns.HasValueRule(link.Kind))
            {
                try
                {
                    SquadValueGuard.ShowGameIcon(link);
                }
                catch (Exception)
                {
                    // A text whose screen has gone; the others still change.
                }
            }

            _ = Links.Remove(link.Pointer);
        }

        Scratch.Clear();
        _ = SquadCellEngine.Book.DropTable(table);
    }

    /// <summary>
    /// Takes every text of the feature out of its cell and forgets it, the texts a table walk did
    /// not reach included. Frame step only. Returns how many were taken out; failed counts the
    /// texts whose screen had already gone.
    /// </summary>
    internal static int RemoveFeature(SquadFeature feature, ref int failed)
    {
        Collect(IntPtr.Zero, feature);
        int removed = 0;
        foreach (SquadCellLink link in Scratch)
        {
            _ = Links.Remove(link.Pointer);
            if (SquadTexts.Remove(link.Text, link.Icon, link.Kind, link.IconHidden))
            {
                removed++;
            }
            else
            {
                failed++;
            }
        }

        Scratch.Clear();
        _ = SquadCellEngine.Book.RemoveFeature(feature);
        return removed;
    }

    /// <summary>
    /// Takes every text of the feature in one table out of its cell and forgets it, for a live
    /// screen switch-off; the table stays tracked. Frame step only. Returns how many were taken
    /// out; failed counts the texts whose screen had already gone.
    /// </summary>
    internal static int RemoveTableFeature(IntPtr table, SquadFeature feature, ref int failed)
    {
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, SquadCellLink> entry in Links)
        {
            SquadCellLink link = entry.Value;
            if (link.Table == table && link.Feature == feature)
            {
                Scratch.Add(link);
            }
        }

        int removed = 0;
        foreach (SquadCellLink link in Scratch)
        {
            Remove(link.Pointer);
            if (SquadTexts.Remove(link.Text, link.Icon, link.Kind, link.IconHidden))
            {
                removed++;
            }
            else
            {
                failed++;
            }
        }

        Scratch.Clear();
        return removed;
    }

    /// <summary>
    /// Calls the action for every text that shows a number; used by a live colour change, which
    /// writes styles only. Returns how many calls returned true.
    /// </summary>
    internal static int ForEachShown(Func<SquadCellLink, bool> action)
    {
        Scratch.Clear();
        Scratch.AddRange(Links.Values);
        int done = 0;
        foreach (SquadCellLink link in Scratch)
        {
            try
            {
                if (link.TextState == SquadCellLink.Shown && action(link))
                {
                    done++;
                }
            }
            catch (Exception)
            {
                // A text from a closed screen; the others still change.
            }
        }

        Scratch.Clear();
        return done;
    }

    // Fills Scratch with the links of a table (feature null) or of a feature (table zero).
    private static void Collect(IntPtr table, SquadFeature? feature)
    {
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, SquadCellLink> entry in Links)
        {
            SquadCellLink link = entry.Value;
            if (feature is null ? link.Table == table : link.Feature == feature.Value)
            {
                Scratch.Add(link);
            }
        }
    }
}
