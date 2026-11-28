// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffSearch;
using T7UI.Features.StaffCells;
using T7UI.Settings;

using UnityEngine;

namespace T7UI.Features.StaffSearch;

/// <summary>
/// The game's own words for the staff attribute bands, and the 1 to 20 range of each band, read
/// at runtime from NonPlayerAttributeDataCollection, the same source the cell engine uses
/// (REQ-STAFF-05, REQ-CORE-06, pillar 3): the band of every value from 1 to 20 (Quantise) gives
/// the ranges, and the words come from both translation columns at one value of each band. The
/// copy of the 27.1.1 band table in Core is only a cross-check for the log.
/// <para>
/// Why an exact match is safe in any language: a filter level's text is bound to the chosen
/// item's Name, which the game fills with its own word for the band in the game's current
/// language, and the words here come from the same translation table in the same language. So
/// the two sides are compared as they are (ordinal), no English text is written in T7UI, and no
/// number is ever read from text. A word that matches no band, or more than one, keeps the
/// game's word. Main thread only.
/// </para>
/// </summary>
internal static class FilterLevelWords
{
    // Frames between loads while the words cannot be read: half a second at first, doubling after
    // every miss to about a minute (REQ-PERF-01).
    private const int RetryFrames = 30;
    private const int MaxRetryFrames = RetryFrames * 128;

    private static readonly StaffLevelWords Words = new();
    private static readonly int[] ZeroToMax = BuildValues();
    private static readonly RetryBackoff Load = new(RetryFrames, MaxRetryFrames);

    private static bool s_factLogged;
    private static bool s_missingLogged;
    private static bool s_crossChecked;
    private static bool s_unreadableLogged;

    /// <summary>True once the words were read since the last <see cref="Forget"/>.</summary>
    internal static bool Loaded { get; private set; }

    /// <summary>
    /// Reads the ranges and words from the game. Rate limited: while they cannot be read, a call
    /// returns at once until the next load is due, and the collection lookup has its own limit in
    /// the word source. True when words are held.
    /// </summary>
    internal static bool TryLoad()
    {
        if (Loaded)
        {
            return true;
        }

        if (!Load.TryStart(Time.frameCount))
        {
            return false;
        }

        Loaded = Read();
        if (Loaded)
        {
            Load.Succeed();
        }
        else
        {
            _ = Load.Fail();
        }

        return Loaded;
    }

    /// <summary>Drops the words, so the next editor reads them again (for example after a language change).</summary>
    internal static void Forget()
    {
        Loaded = false;
        Load.Reset();
    }

    /// <summary>The range for the game's word, or null to keep the word. Allocates nothing.</summary>
    internal static string? RangeFor(string? word)
    {
        return Loaded ? Words.RangeFor(word) : null;
    }

    private static bool Read()
    {
        // The band of 0, then of every staff value from 1 to 20.
        int[]? bands = StaffWordSource.Bands(ZeroToMax);
        if (bands is null)
        {
            LogMissingOnce();
            return false;
        }

        ArraySegment<int> staffBands = new(bands, 1, StaffLevelRanges.ValueCount);
        StaffLevelRanges? ranges = StaffLevelRanges.FromBands(staffBands);
        if (ranges is null)
        {
            if (!s_unreadableLogged)
            {
                s_unreadableLogged = true;
                Plugin.L.LogWarning(StaffFilterLines.BandsUnreadable(string.Join(" ", staffBands)));
            }

            return false;
        }

        if (!s_crossChecked)
        {
            s_crossChecked = true;
            if (T7UISettings.DebugLogOn && !StaffLevelRanges.MatchesFixedTable(staffBands))
            {
                Plugin.L.LogInfo(StaffFilterLines.BandsDiffer(ranges.Describe()));
            }
        }

        int[] values = ranges.LookupValues(bands[0], out int[] lookupBands);
        string?[]? plain = StaffWordSource.BandWords(StaffWordFunctions.WordColumn, values);
        string?[]? gendered = plain is null ? null : StaffWordSource.BandWords(StaffLevelWords.GenderedColumn, values);
        if (plain is null)
        {
            LogMissingOnce();
            return false;
        }

        Words.Clear();
        Words.Ranges = ranges;
        for (int i = 0; i < plain.Length; i++)
        {
            Words.Add(lookupBands[i], plain[i]);
            if (gendered is not null)
            {
                Words.Add(lookupBands[i], gendered[i]);
            }
        }

        bool loaded = Words.Count > 0;
        if (loaded && !s_factLogged && T7UISettings.DebugLogOn)
        {
            s_factLogged = true;
            Plugin.L.LogInfo(StaffFilterLines.WordsRead(lookupBands.Length, Words.Count, plain.Length > 0 ? plain[0] : null, ranges.Describe()));
        }

        return loaded;
    }

    private static void LogMissingOnce()
    {
        if (!s_missingLogged && T7UISettings.DebugLogOn)
        {
            s_missingLogged = true;
            Plugin.L.LogInfo(StaffFilterLines.WordsMissing());
        }
    }

    // 0, then every staff value from 1 to 20, for the game's own band lookup (Quantise).
    private static int[] BuildValues()
    {
        int[] values = new int[StaffLevelRanges.ValueCount + 1];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = i;
        }

        return values;
    }
}
