// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;

using UnityEngine.UIElements;

namespace T7UI.Features.StaffCells;

/// <summary>
/// Every staff number text that carries a preset colour, keyed by the text's pointer (REQ-COL-02,
/// REQ-STAFF-06). A link is made the first time a coloured number reaches a text and costs one
/// cast and one style read for the text's life, never per value. Every way a cell leaves the
/// number (a band word, a missing or pending value, a rebind, a switch or screen change, a table
/// drop, a restore) clears its inline colours first, so the game's classes show again and a
/// recycled row never keeps another person's colour. The cell book in Core forgets cells on its
/// own; when its loose purge runs every loose link goes with it, and links it no longer knows,
/// or loose links whose text left the screen, are cleared and let go when a table leaves and when
/// the cache is full. Under the Game preset with no override nothing is made here. Main thread only.
/// </summary>
internal static class StaffColourLinks
{
    /// <summary>The most coloured texts kept at once, the size of one full staff table in the cell book.</summary>
    internal const int MaxLinks = 16384;

    // About ten seconds at 60 frames a second: a full cache looks for room at the frame step no
    // more often than this, never inside the game's value callback.
    private const int FullRetryFrames = 600;

    // A purge at the limit that frees fewer links than this still marks the cache full, so the
    // value callback scans at most once per this many new coloured numbers.
    private const int MinPurgeRoom = 1024;

    private static readonly Dictionary<IntPtr, StaffColourLink> Links = new();
    private static readonly List<IntPtr> Scratch = new();
    private static readonly ColourCapGate Cap = new(FullRetryFrames);

    private static bool s_fullLogged;

    /// <summary>How many texts are known.</summary>
    internal static int Count => Links.Count;

    /// <summary>True while the cache is full and new numbers keep the game's colour.</summary>
    internal static bool IsFull => Cap.Full;

    /// <summary>Clears that failed, for the debug counts; one text that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>
    /// A shown number reached a T7UI cell, inside the game's value callback: style writes only,
    /// no tree or binding change. Makes the link when colours are in use, then sets the band's
    /// colour unless the band and the colour generation are unchanged.
    /// </summary>
    internal static void Show(IBindableComponent target, StaffCellTag tag, int value)
    {
        IntPtr pointer = target.Pointer;
        _ = Links.TryGetValue(pointer, out StaffColourLink? link);
        if (!StaffColours.TryBand(value, out int band))
        {
            if (link is not null)
            {
                Unpaint(link);
            }

            return;
        }

        if (link is null)
        {
            // A full cache makes no link, so no text is read for one either.
            if (!StaffColourRule.ShapeTakesColour(tag.Shape) || (Cap.Full && Links.Count >= MaxLinks))
            {
                return;
            }

            SIText? text = target.TryCast<SIText>();
            if (text is null)
            {
                return;
            }

            // The book can outlive a closed screen's loose cells, and nothing pins those texts
            // until a link exists, so the address may now hold another text (a shirt number, an
            // age). Checked once per link, before anything is written or pinned.
            if (!StaffTexts.IsNumberCell(text, tag.Shape))
            {
                StaffValueGuard.ForgetStale(pointer, tag);
                return;
            }

            link = Make(pointer, text, tag);
            if (link is null)
            {
                return;
            }
        }

        link.Value = value;
        int generation = StaffColours.Generation;
        if (link.Band == band && link.Generation == generation)
        {
            return;
        }

        Paint(link, band, generation);
    }

    /// <summary>A band word, a pending or missing value: the game's colours show again and the link stays for the next number.</summary>
    internal static void Clear(IntPtr pointer)
    {
        if (Links.TryGetValue(pointer, out StaffColourLink? link))
        {
            Unpaint(link);
        }
    }

    /// <summary>The cell goes back to the game's word or is rebound: clears its colours and lets the link go.</summary>
    internal static void Forget(IntPtr pointer)
    {
        if (Links.Count == 0 || !Links.TryGetValue(pointer, out StaffColourLink? link))
        {
            return;
        }

        SafeUnpaint(link);
        _ = Links.Remove(pointer);
    }

    /// <summary>
    /// A table left the screen: its links go, and so do links whose cells the book no longer
    /// knows and loose links whose text is on no panel. The book keeps a closed profile screen's
    /// cells until its own purge, so the panel read is what lets those texts and their trees go
    /// between screens. One dictionary walk and one property read per loose link, at a table drop.
    /// </summary>
    internal static void ForgetTable(IntPtr table)
    {
        if (Links.Count == 0)
        {
            return;
        }

        StaffCellBook book = StaffCellEngine.Book;
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, StaffColourLink> entry in Links)
        {
            if (entry.Value.Table == table || IsStale(entry.Key, entry.Value, book))
            {
                Scratch.Add(entry.Key);
            }
        }

        RemoveScratch();
        Cap.Release();
    }

    /// <summary>
    /// The cell book forgot every loose cell at its limit: the value guard no longer sees them,
    /// so their colours are cleared and their links let go now, or a hover card whose person
    /// changes without a new bind would keep the previous person's colour.
    /// </summary>
    internal static void ForgetLoose()
    {
        if (Links.Count == 0)
        {
            return;
        }

        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, StaffColourLink> entry in Links)
        {
            if (entry.Value.Table == IntPtr.Zero)
            {
                Scratch.Add(entry.Key);
            }
        }

        RemoveScratch();
        Cap.Release();
    }

    /// <summary>
    /// Main thread, from the frame step, only while the cache is full: at most once every
    /// <see cref="FullRetryFrames"/> frames it looks for links to let go, so new numbers can take
    /// their colour again without a scan inside the game's value callback.
    /// </summary>
    internal static void TickFull()
    {
        if (!Cap.Tick())
        {
            return;
        }

        // Released only with real room, or the next number at the limit would scan again at once.
        if (Purge() >= MinPurgeRoom || Links.Count <= MaxLinks - MinPurgeRoom)
        {
            Cap.Release();
        }
    }

    /// <summary>A feature was switched off: every link of it goes, colours cleared.</summary>
    internal static void ForgetFeature(StaffFeature feature)
    {
        if (Links.Count == 0)
        {
            return;
        }

        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, StaffColourLink> entry in Links)
        {
            if (entry.Value.Feature == feature)
            {
                Scratch.Add(entry.Key);
            }
        }

        RemoveScratch();
        Cap.Release();
    }

    /// <summary>
    /// After a settings change of the staff colours: each shown number takes its new band colour
    /// once. With no bands in use every link is cleared and let go. Returns how many texts changed.
    /// </summary>
    internal static int Recolour()
    {
        int changed = 0;
        if (!StaffColours.Active)
        {
            Scratch.Clear();
            foreach (KeyValuePair<IntPtr, StaffColourLink> entry in Links)
            {
                if (entry.Value.Band != StaffColourLink.NoBand)
                {
                    changed++;
                }

                Scratch.Add(entry.Key);
            }

            RemoveScratch();
            Cap.Release();
            return changed;
        }

        int generation = StaffColours.Generation;
        foreach (KeyValuePair<IntPtr, StaffColourLink> entry in Links)
        {
            StaffColourLink link = entry.Value;
            if (link.Band == StaffColourLink.NoBand || !StaffColours.TryBand(link.Value, out int band))
            {
                continue;
            }

            try
            {
                Paint(link, band, generation);
                changed++;
            }
            catch (Exception)
            {
                // A text from a closed screen; it takes its colour at its next value.
                Failed++;
            }
        }

        return changed;
    }

    private static StaffColourLink? Make(IntPtr pointer, SIText text, StaffCellTag tag)
    {
        if (Links.Count >= MaxLinks)
        {
            // Full since the last purge found no room: no scan here, inside the game's value
            // callback, until links are let go or the frame step's retry finds room.
            if (Cap.Full)
            {
                return null;
            }

            int freed = Purge();
            if (Links.Count >= MaxLinks)
            {
                Cap.MarkFull();
                if (!s_fullLogged)
                {
                    s_fullLogged = true;
                    Plugin.L.LogWarning(StaffCellLines.ColourLinksFull(MaxLinks));
                }

                return null;
            }

            // A purge that found little room would run again a few numbers later: the room it
            // found is used, then the cache counts as full until links are let go.
            if (freed < MinPurgeRoom)
            {
                Cap.MarkFull();
            }
        }

        StaffColourLink link = new(text, text.style, tag);
        Links[pointer] = link;
        return link;
    }

    private static void Paint(StaffColourLink link, int band, int generation)
    {
        link.TextStyle.color = StaffColours.TextColour(band);

        link.Band = band;
        link.Generation = generation;
    }

    private static void Unpaint(StaffColourLink link)
    {
        if (link.Band == StaffColourLink.NoBand)
        {
            return;
        }

        link.TextStyle.color = StaffColours.NoColour;

        link.Band = StaffColourLink.NoBand;
    }

    private static void SafeUnpaint(StaffColourLink link)
    {
        try
        {
            Unpaint(link);
        }
        catch (Exception)
        {
            // A text from a closed screen keeps nothing that shows; the link still goes.
            Failed++;
        }
    }

    // At the limit: links whose cells the book forgot, and loose links whose text left the screen, go first.
    // Returns how many links went.
    private static int Purge()
    {
        StaffCellBook book = StaffCellEngine.Book;
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, StaffColourLink> entry in Links)
        {
            if (IsStale(entry.Key, entry.Value, book))
            {
                Scratch.Add(entry.Key);
            }
        }

        int freed = Scratch.Count;
        RemoveScratch();
        return freed;
    }

    // A link no shown number needs: its cell is gone from the book, or it is a loose cell whose
    // text is on no panel (a closed profile screen or hover card). A table's links go with the table.
    private static bool IsStale(IntPtr pointer, StaffColourLink link, StaffCellBook book)
    {
        if (!book.TryGet(pointer, out _))
        {
            return true;
        }

        if (link.Table != IntPtr.Zero)
        {
            return false;
        }

        try
        {
            return link.Text.panel is null;
        }
        catch (Exception)
        {
            // A text that cannot say where it is shows nothing T7UI can keep a colour on.
            return true;
        }
    }

    private static void RemoveScratch()
    {
        foreach (IntPtr pointer in Scratch)
        {
            if (Links.Remove(pointer, out StaffColourLink? link))
            {
                SafeUnpaint(link);
            }
        }

        Scratch.Clear();
    }
}
