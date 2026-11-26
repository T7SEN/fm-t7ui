// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

using T7UI.Core.StaffNumbers;

namespace T7UI.Core.StaffSearch;

/// <summary>
/// The 1 to 20 range each staff attribute level stands for, built from the game's own data: the
/// band the game's collection gives every staff value from 1 to 20 (Quantise), read at runtime
/// (REQ-STAFF-05, REQ-CORE-06, pillar 3). A band shows "low-high" with an ASCII hyphen-minus, or
/// one number when it holds one value (Elite shows "20" on 27.1.1). A band that holds no staff
/// value has no range and keeps the game's word. A band whose values are not one unbroken run
/// cannot be shown as a range, so then no band gets one. The texts are built once, so showing
/// one allocates nothing.
/// </summary>
public sealed class StaffLevelRanges
{
    /// <summary>The lowest staff attribute value.</summary>
    public const int StaffMin = 1;

    /// <summary>The highest staff attribute value.</summary>
    public const int StaffMax = 20;

    /// <summary>How many staff values the band list holds, one for each value from 1 to 20.</summary>
    public const int ValueCount = StaffMax - StaffMin + 1;

    /// <summary>The highest band index accepted from the game; the collection has 9 rows on 27.1.1.</summary>
    public const int MaxBand = 255;

    private readonly int[] _lows;
    private readonly int[] _highs;
    private readonly string?[] _texts;
    private readonly int[] _bands;

    private StaffLevelRanges(int[] lows, int[] highs, string?[] texts, int[] bands)
    {
        _lows = lows;
        _highs = highs;
        _texts = texts;
        _bands = bands;
    }

    /// <summary>The bands that hold a staff value, in the order of their values.</summary>
    public IReadOnlyList<int> Bands => _bands;

    /// <summary>
    /// The ranges for the game's band of each staff value: <paramref name="bandOfValue"/>[0] is
    /// the band of 1 and [19] the band of 20. Null when the list does not hold 20 bands, a band is
    /// outside 0 to <see cref="MaxBand"/>, or a band's values are not one unbroken run.
    /// </summary>
    public static StaffLevelRanges? FromBands(IReadOnlyList<int>? bandOfValue)
    {
        if (bandOfValue is null || bandOfValue.Count != ValueCount)
        {
            return null;
        }

        int top = -1;
        for (int i = 0; i < ValueCount; i++)
        {
            int band = bandOfValue[i];
            if (band < 0 || band > MaxBand)
            {
                return null;
            }

            top = Math.Max(top, band);
        }

        int[] lows = new int[top + 1];
        int[] highs = new int[top + 1];
        string?[] texts = new string?[top + 1];
        List<int> bands = new();
        int previous = -1;
        for (int i = 0; i < ValueCount; i++)
        {
            int band = bandOfValue[i];
            int value = StaffMin + i;
            if (band == previous)
            {
                highs[band] = value;
                continue;
            }

            // A band seen before that comes back after another band is split.
            if (texts[band] is not null)
            {
                return null;
            }

            texts[band] = string.Empty;
            lows[band] = value;
            highs[band] = value;
            bands.Add(band);
            previous = band;
        }

        foreach (int band in bands)
        {
            texts[band] = lows[band] == highs[band]
                ? lows[band].ToString(CultureInfo.InvariantCulture)
                : lows[band].ToString(CultureInfo.InvariantCulture) + "-" + highs[band].ToString(CultureInfo.InvariantCulture);
        }

        return new StaffLevelRanges(lows, highs, texts, bands.ToArray());
    }

    /// <summary>
    /// True when the game's bands are those of the copy of the 27.1.1 table in
    /// <see cref="CoachingRatingBands"/>. A cross-check for the log only: the ranges always follow
    /// the game.
    /// </summary>
    public static bool MatchesFixedTable(IReadOnlyList<int>? bandOfValue)
    {
        if (bandOfValue is null || bandOfValue.Count != ValueCount)
        {
            return false;
        }

        for (int i = 0; i < ValueCount; i++)
        {
            if (bandOfValue[i] != CoachingRatingBands.BandOf(StaffMin + i))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The range text of a band, or null for a band that holds no staff value.</summary>
    public string? RangeText(int band)
    {
        return band >= 0 && band < _texts.Length ? _texts[band] : null;
    }

    /// <summary>The lowest and highest staff value of a band. False when it holds none.</summary>
    public bool TryRange(int band, out int low, out int high)
    {
        low = 0;
        high = 0;
        if (RangeText(band) is null)
        {
            return false;
        }

        low = _lows[band];
        high = _highs[band];
        return true;
    }

    /// <summary>A value inside the band for the game's word lookup: its highest staff value, or -1 when it holds none.</summary>
    public int SampleValue(int band)
    {
        return TryRange(band, out _, out int high) ? high : -1;
    }

    /// <summary>
    /// The values whose words are read, with their bands: each band that holds a staff value
    /// with its highest value, in value order, then the band of 0 with the value 0 when that band
    /// holds no staff value. Its word then keeps the game's word, and a word it shares with
    /// another band is known to be ambiguous.
    /// </summary>
    public int[] LookupValues(int bandOfZero, out int[] bands)
    {
        bool extra = bandOfZero >= 0 && bandOfZero <= MaxBand && RangeText(bandOfZero) is null;
        int count = _bands.Length + (extra ? 1 : 0);
        int[] values = new int[count];
        bands = new int[count];
        for (int i = 0; i < _bands.Length; i++)
        {
            bands[i] = _bands[i];
            values[i] = _highs[_bands[i]];
        }

        if (extra)
        {
            bands[count - 1] = bandOfZero;
            values[count - 1] = 0;
        }

        return values;
    }

    /// <summary>Every band and its range, for example "1:1-3 2:4-6", for the log.</summary>
    public string Describe()
    {
        StringBuilder text = new();
        foreach (int band in _bands)
        {
            if (text.Length > 0)
            {
                _ = text.Append(' ');
            }

            _ = text.Append(band.ToString(CultureInfo.InvariantCulture)).Append(':').Append(_texts[band]);
        }

        return text.ToString();
    }
}
