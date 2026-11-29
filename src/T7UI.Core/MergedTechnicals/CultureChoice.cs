// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.MergedTechnicals;

/// <summary>Where the culture the names are ordered in came from.</summary>
public enum CultureSource
{
    /// <summary>The game's current language string named a culture.</summary>
    GameLanguage,

    /// <summary>The game's default culture, when its language string names none.</summary>
    GameDefaultCulture,

    /// <summary>Neither could be mapped: the invariant culture's linguistic comparison.</summary>
    Invariant,
}

/// <summary>
/// Picks the culture the merged list is ordered in from the game's own language strings, not
/// from Windows, whose culture can differ from the game's language (REQ-PLAYER-03). The game's
/// current language comes first, then its default culture's name; a string that names no
/// predefined culture is skipped. With neither, the invariant culture's linguistic comparison is
/// used (never ordinal), and the caller logs one line.
/// </summary>
public sealed class CultureChoice
{
    private CultureChoice(CultureInfo culture, CultureSource source)
    {
        Culture = culture;
        Source = source;
    }

    /// <summary>The culture picked.</summary>
    public CultureInfo Culture { get; }

    /// <summary>Where it came from.</summary>
    public CultureSource Source { get; }

    /// <summary>The culture's name, "invariant" for the invariant culture.</summary>
    public string Name => Culture.Name.Length == 0 ? "invariant" : Culture.Name;

    /// <summary>The choice for the game's current language string and its default culture's name, either of which may be null.</summary>
    public static CultureChoice Pick(string? currentLanguage, string? defaultCultureName)
    {
        if (TryCulture(currentLanguage, out CultureInfo culture))
        {
            return new CultureChoice(culture, CultureSource.GameLanguage);
        }

        if (TryCulture(defaultCultureName, out culture))
        {
            return new CultureChoice(culture, CultureSource.GameDefaultCulture);
        }

        return new CultureChoice(CultureInfo.InvariantCulture, CultureSource.Invariant);
    }

    /// <summary>
    /// True when the game has set neither language string yet (both null, empty or blank), as
    /// at install before the game's translation manager starts. A pick from such strings is a
    /// fallback, so the first pick from strings that are set is the session's first real one,
    /// not a language change.
    /// </summary>
    public static bool IsUnread(string? currentLanguage, string? defaultCultureName)
    {
        return string.IsNullOrWhiteSpace(currentLanguage) && string.IsNullOrWhiteSpace(defaultCultureName);
    }

    /// <summary>
    /// True when the text names a predefined, non-invariant culture ("en-GB", also written
    /// "en_GB"). A display name such as "English" names none.
    /// </summary>
    public static bool TryCulture(string? name, out CultureInfo culture)
    {
        culture = CultureInfo.InvariantCulture;
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        string trimmed = name.Trim().Replace('_', '-');
        try
        {
            CultureInfo found = CultureInfo.GetCultureInfo(trimmed, predefinedOnly: true);
            if (found.Name.Length == 0)
            {
                return false;
            }

            culture = found;
            return true;
        }
        catch (ArgumentException)
        {
            // CultureNotFoundException is an ArgumentException: the text names no culture.
            return false;
        }
    }
}
