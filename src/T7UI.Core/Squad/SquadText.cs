// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.Squad;

/// <summary>
/// The text of a squad number. The percent form is the game's own, "[%number#1]%" in its
/// percentage cells: digits then "%" with no space, a constant in the game's templates for every
/// language (recon 2026-11-27, p4-runtime R1). Digits are invariant. The strings are made once,
/// so a cell bind allocates nothing (REQ-PERF-01).
/// </summary>
public static class SquadText
{
    private const int PercentMin = 0;
    private const int PercentMax = 100;
    private const int JadednessMin = -500;
    private const int JadednessMax = 1000;

    // About 1,600 short strings, made on first use and kept for the session.
    private static readonly string[] Percents = MakePercents();
    private static readonly string[] Jadednesses = MakeJadednesses();

    /// <summary>"0%" to "100%" for 0 to 100, the same string instance on every call. Throws ArgumentOutOfRangeException outside 0 to 100.</summary>
    public static string Percent(int value)
    {
        if (value is < PercentMin or > PercentMax)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "A percentage is 0 to 100.");
        }

        return Percents[value - PercentMin];
    }

    /// <summary>The jadedness number as invariant digits with "-" for negatives, for example "-125", "0", "740"; the same instance on every call for -500 to 1000. Throws ArgumentOutOfRangeException outside -500 to 1000.</summary>
    public static string Jadedness(int value)
    {
        if (value is < JadednessMin or > JadednessMax)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Jadedness is -500 to 1000.");
        }

        return Jadednesses[value - JadednessMin];
    }

    /// <summary>The text for a value the rule shows as a Number: Percent for Condition and Sharpness, Jadedness for Fatigue. Throws ArgumentOutOfRangeException for other kinds or a value out of range.</summary>
    public static string For(SquadCellKind kind, int value)
    {
        return kind switch
        {
            SquadCellKind.Condition or SquadCellKind.Sharpness => Percent(value),
            SquadCellKind.Fatigue => Jadedness(value),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind has no number text."),
        };
    }

    // Internal so a test can build the texts under another culture; the session's copies are made once.
    internal static string[] MakePercents()
    {
        string[] texts = new string[PercentMax - PercentMin + 1];
        for (int value = PercentMin; value <= PercentMax; value++)
        {
            texts[value - PercentMin] = value.ToString(CultureInfo.InvariantCulture) + "%";
        }

        return texts;
    }

    internal static string[] MakeJadednesses()
    {
        // Invariant culture: ASCII digits and "-", whatever the Windows number format is.
        string[] texts = new string[JadednessMax - JadednessMin + 1];
        for (int value = JadednessMin; value <= JadednessMax; value++)
        {
            texts[value - JadednessMin] = value.ToString(CultureInfo.InvariantCulture);
        }

        return texts;
    }
}
