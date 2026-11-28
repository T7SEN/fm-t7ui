// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using FM.UI;

using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Core;
using SI.Translation;

using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;
using T7UI.Settings;

using UnityEngine;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The game's own word for a staff attribute value that is not shown as a number (D-016, rule
/// A11): the band from the game's NonPlayerAttributeDataCollection (Quantise), then the
/// translation in the TranslationNonGendered column the word cells use. No text is parsed and
/// no word is written by T7UI, so every game language works (REQ-CORE-06).
/// </summary>
internal static class StaffWordSource
{
    // Frames between lookups while the collection is not loaded: two seconds at first, doubling
    // after every miss to about two minutes (REQ-PERF-01).
    private const int RetryFrames = 120;
    private const int MaxRetryFrames = RetryFrames * 64;

    private static readonly int[] FactValues = { -1, 0, 1, 20, 1000 };
    private static readonly RetryBackoff Lookup = new(RetryFrames, MaxRetryFrames);

    private static DataCollection? s_collection;
    private static TranslationDataSet? s_column;
    private static bool s_factLogged;
    private static bool s_missingLogged;
    private static bool s_readFailLogged;

    /// <summary>True while the collection and its word column are cached.</summary>
    internal static bool Ready => s_collection is not null && s_column is not null;

    /// <summary>
    /// The game's word for the value. Looks the collection up when it is not cached, at most once
    /// per lookup interval, which grows while the lookup keeps failing. False when no word can be
    /// read; the caller then gives the cell back to the game's own binding.
    /// </summary>
    internal static bool TryWord(int bandInput, out string word)
    {
        word = string.Empty;
        if (!Ready && !TryLookup())
        {
            return false;
        }

        try
        {
            string? text = WordAt(s_collection!.Quantise(bandInput));
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            word = text;
            Lookup.Succeed();
            return true;
        }
        catch (Exception ex)
        {
            // An unloaded or changed collection: forget it and look again later. The cell keeps
            // the game's own binding meanwhile, so this is not counted as a feature error.
            Forget();
            NoteMiss();
            if (!s_readFailLogged)
            {
                s_readFailLogged = true;
                Plugin.L.LogWarning(StaffCellLines.WordCollectionUnreadable(ex.GetType().Name + ": " + ex.Message));
            }

            return false;
        }
    }

    /// <summary>
    /// The game's words for the bands of the given values, read only: the band from the same
    /// collection (Quantise), then the translation in the named column. Changes and caches
    /// nothing. Null when the collection or the column cannot be read; an entry is null when its
    /// word is empty.
    /// </summary>
    internal static string?[]? BandWords(string columnName, int[] values)
    {
        if (!Ready && !TryLookup())
        {
            return null;
        }

        try
        {
            TranslationDataSet? column = s_collection!.GetColumn(columnName)?.TryCast<TranslationDataSet>();
            if (column is null)
            {
                return null;
            }

            string?[] words = new string?[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                string? word = column.Get(s_collection.Quantise(values[i])).TranslatedString;
                words[i] = string.IsNullOrEmpty(word) ? null : word;
            }

            return words;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// The game's band for each value, read only through the collection's own Quantise: for
    /// example the staff level filters' ranges from the bands of 1 to 20. Changes and caches
    /// nothing. Null when the collection cannot be read.
    /// </summary>
    internal static int[]? Bands(int[] values)
    {
        if (!Ready && !TryLookup())
        {
            return null;
        }

        try
        {
            int[] bands = new int[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                bands[i] = s_collection!.Quantise(values[i]);
            }

            return bands;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Main thread, from the frame step: looks the collection up while cells exist and it is missing.</summary>
    internal static void TickLookup(bool cellsExist)
    {
        if (cellsExist && !Ready)
        {
            _ = TryLookup();
        }
    }

    /// <summary>Drops the cached collection, for example after it failed.</summary>
    internal static void Forget()
    {
        s_collection = null;
        s_column = null;
    }

    private static bool TryLookup()
    {
        if (!Lookup.TryStart(Time.frameCount))
        {
            return false;
        }

        Il2CppReferenceArray<UnityEngine.Object> found = Resources.FindObjectsOfTypeAll(Il2CppType.Of<DataCollection>());
        int count = found.Length;
        for (int i = 0; i < count; i++)
        {
            UnityEngine.Object? item = found[i];
            if (item is null || !StaffWordFunctions.IsCollectionName(item.name))
            {
                continue;
            }

            DataCollection? collection = item.TryCast<DataCollection>();
            TranslationDataSet? column = collection?.GetColumn(StaffWordFunctions.WordColumn)?.TryCast<TranslationDataSet>();
            if (collection is null || column is null)
            {
                continue;
            }

            s_collection = collection;
            s_column = column;
            LogFactOnce();
            return true;
        }

        if (!s_missingLogged && T7UISettings.DebugLogOn)
        {
            s_missingLogged = true;
            Plugin.L.LogInfo(StaffCellLines.Fact("the word collection " + StaffWordFunctions.CollectionName + " is not loaded yet; cells without a number keep the game's binding"));
        }

        NoteMiss();
        return false;
    }

    // A failed lookup or read: the next lookup waits longer, with one line when the wait is longest.
    private static void NoteMiss()
    {
        if (Lookup.Fail() && T7UISettings.DebugLogOn)
        {
            Plugin.L.LogInfo(StaffCellLines.Fact(string.Format(
                CultureInfo.InvariantCulture,
                "the word collection lookup keeps failing; it now runs once every {0} frames",
                MaxRetryFrames)));
        }
    }

    private static string? WordAt(int row)
    {
        TranslationID id = s_column!.Get(row);
        return id.TranslatedString;
    }

    // Once per session while DebugLog is on, the facts the in-game round confirms: the bands of a
    // few values and the lowest band's word.
    private static void LogFactOnce()
    {
        if (s_factLogged || !T7UISettings.DebugLogOn)
        {
            return;
        }

        s_factLogged = true;
        System.Text.StringBuilder line = new("word collection found; Quantise");
        foreach (int value in FactValues)
        {
            _ = line.Append(' ').Append(value.ToString(CultureInfo.InvariantCulture)).Append('=')
                .Append(s_collection!.Quantise(value).ToString(CultureInfo.InvariantCulture));
        }

        string? lowest = WordAt(s_collection!.Quantise(0));
        _ = line.Append("; word for 0: \"").Append(lowest ?? string.Empty).Append('"');
        Plugin.L.LogInfo(StaffCellLines.Fact(line.ToString()));
    }
}
