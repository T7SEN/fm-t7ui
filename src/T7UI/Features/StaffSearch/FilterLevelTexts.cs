// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffSearch;

namespace T7UI.Features.StaffSearch;

/// <summary>
/// The level dropdowns and level texts of the staff search filter editor that T7UI tracks
/// (REQ-STAFF-05). Both sets are small and capped; a text is only ever given a new text through
/// the game's own SetText, never a new binding, so the filter's selection, choices, events and
/// stored value stay the game's (read only). Main thread only.
/// </summary>
internal static class FilterLevelTexts
{
    // An editor shows a handful of rule rows, two levels each, and one 8-row list at a time.
    private const int MaxTexts = 256;
    private const int MaxDropdowns = 128;

    private static readonly Dictionary<IntPtr, FilterLevelText> Texts = new();
    private static readonly Dictionary<IntPtr, FilterDropdown> Dropdowns = new();
    private static readonly List<FilterLevelText> Snapshot = new();
    private static readonly bool[] AppliedLogged = new bool[3];

    private static bool s_ok;
    private static bool s_overflowLogged;

    /// <summary>Tracked level texts.</summary>
    internal static int Count => Texts.Count;

    /// <summary>Tracked level dropdowns.</summary>
    internal static int DropdownCount => Dropdowns.Count;

    /// <summary>The value callback's single lookup.</summary>
    internal static bool TryGet(IntPtr text, out FilterLevelText entry)
    {
        return Texts.TryGetValue(text, out entry!);
    }

    /// <summary>The tracked level dropdown at this pointer.</summary>
    internal static bool TryDropdown(IntPtr dropdown, out FilterDropdown owner)
    {
        return Dropdowns.TryGetValue(dropdown, out owner!);
    }

    /// <summary>Remembers a dropdown that matched the gate and returns its entry.</summary>
    internal static FilterDropdown AddDropdown(SIDropdown dropdown, FilterPlace place)
    {
        if (Dropdowns.TryGetValue(dropdown.Pointer, out FilterDropdown? known))
        {
            return known;
        }

        if (Dropdowns.Count == 0)
        {
            // A new editor: read the words again, so a language change is picked up.
            FilterLevelWords.Forget();
        }
        else if (Dropdowns.Count >= MaxDropdowns)
        {
            Overflow();
        }

        FilterDropdown entry = new(dropdown, place);
        Dropdowns.Add(dropdown.Pointer, entry);
        return entry;
    }

    /// <summary>
    /// Tracks a level text and shows its range at once when it already holds a band word. The
    /// first word is the text the game shows now: for this direct binding of the item's Name the
    /// shown text is the bound value itself, and it is only ever compared exactly with the game's
    /// own band words, never parsed. Every later word comes from the value callback.
    /// </summary>
    internal static void Track(SIText text, FilterDropdown owner)
    {
        IntPtr pointer = text.Pointer;
        if (Texts.ContainsKey(pointer))
        {
            return;
        }

        if (Texts.Count >= MaxTexts)
        {
            Overflow();
            _ = Dropdowns.TryAdd(owner.Dropdown.Pointer, owner);
        }

        FilterLevelText entry = new(text, owner.Dropdown.Pointer, owner.Place) { Word = text.text };
        Texts.Add(pointer, entry);
        Show(entry);
    }

    /// <summary>The game handed the text a new value: it now shows the game's word for it.</summary>
    internal static void OnValue(FilterLevelText entry, string? word)
    {
        entry.Word = word;
        entry.ShowsRange = false;
        Show(entry);
    }

    /// <summary>Shows the range for every tracked text that holds a band word, for example after the words loaded late.</summary>
    internal static void ShowAll()
    {
        TakeSnapshot();
        foreach (FilterLevelText entry in Snapshot)
        {
            try
            {
                if (!entry.ShowsRange)
                {
                    Show(entry);
                }
            }
            catch (Exception)
            {
                // A text from a closed screen cannot change; the others still do.
            }
        }

        Snapshot.Clear();
    }

    /// <summary>Stops tracking one text and gives it the game's word back.</summary>
    internal static void Untrack(IntPtr text)
    {
        if (Texts.TryGetValue(text, out FilterLevelText? entry))
        {
            _ = Texts.Remove(text);
            Restore(entry);
        }
    }

    /// <summary>A level dropdown left its panel: its texts get the game's words back and are forgotten.</summary>
    internal static void DropOwner(IntPtr dropdown)
    {
        if (!Dropdowns.Remove(dropdown))
        {
            return;
        }

        TakeSnapshot();
        foreach (FilterLevelText entry in Snapshot)
        {
            if (entry.Owner == dropdown)
            {
                _ = Texts.Remove(entry.Text.Pointer);
                Restore(entry);
            }
        }

        Snapshot.Clear();
    }

    /// <summary>Gives every tracked text the game's word back and forgets everything. Returns how many texts were tracked.</summary>
    internal static int RestoreAndClear()
    {
        int count = Texts.Count;
        TakeSnapshot();
        Texts.Clear();
        Dropdowns.Clear();
        foreach (FilterLevelText entry in Snapshot)
        {
            Restore(entry);
        }

        Snapshot.Clear();
        return count;
    }

    /// <summary>A switch-on starts a new proof: the next range shown marks the feature OK again.</summary>
    internal static void ResetOk()
    {
        s_ok = false;
    }

    private static void Show(FilterLevelText entry)
    {
        if (!StaffSearchFilters.Active)
        {
            return;
        }

        if (!FilterLevelWords.Loaded && !FilterLevelWords.TryLoad())
        {
            return;
        }

        string? range = FilterLevelWords.RangeFor(entry.Word);
        if (range is null)
        {
            return;
        }

        entry.Text.SetText(range);
        entry.ShowsRange = true;
        MarkApplied(entry.Place);
    }

    private static void Restore(FilterLevelText entry)
    {
        if (!entry.ShowsRange)
        {
            return;
        }

        entry.ShowsRange = false;
        try
        {
            if (entry.Word is not null)
            {
                entry.Text.SetText(entry.Word);
            }
        }
        catch (Exception)
        {
            // A text from a closed screen cannot change; it gets the game's word at its next bind.
        }
    }

    private static void MarkApplied(FilterPlace place)
    {
        if (!s_ok)
        {
            s_ok = true;
            FeatureTable.MarkOk(FeatureTable.StaffSearch);
        }

        int index = (int)place;
        if (index >= 0 && index < AppliedLogged.Length && !AppliedLogged[index])
        {
            AppliedLogged[index] = true;
            Plugin.L.LogInfo(StaffFilterLines.Applied(place));
        }
    }

    // Bounded: everything goes back to the game's words and is tracked again at its next bind.
    private static void Overflow()
    {
        _ = RestoreAndClear();
        if (!s_overflowLogged)
        {
            s_overflowLogged = true;
            Plugin.L.LogWarning(StaffFilterLines.Overflow(MaxTexts));
        }
    }

    private static void TakeSnapshot()
    {
        Snapshot.Clear();
        foreach (FilterLevelText entry in Texts.Values)
        {
            Snapshot.Add(entry);
        }
    }
}
