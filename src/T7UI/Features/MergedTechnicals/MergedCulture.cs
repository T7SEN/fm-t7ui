// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Runtime.CompilerServices;

using SI.Translation;

using T7UI.Core.MergedTechnicals;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// The culture the merged list is ordered in, from the game's own language
/// (SI.Translation.TranslationManager: its current language string and its default culture),
/// not from Windows (REQ-PLAYER-03). Read at install and again whenever an order has to be
/// worked out, so a language change during the session drops the remembered orders. Reading
/// the game's fields never throws out of here: a failed read counts as "not set". Main thread
/// only.
/// </summary>
internal static class MergedCulture
{
    private static string? s_name;

    /// <summary>The comparer every order is worked out with.</summary>
    internal static NameComparer Comparer { get; private set; } = new(CultureInfo.InvariantCulture);

    /// <summary>Once at install: picks the culture and logs the facts it was picked from.</summary>
    internal static void Start()
    {
        ReadSafely(out string? language, out string? defaultCulture);
        CultureChoice choice = CultureChoice.Pick(language, defaultCulture);
        Comparer = new NameComparer(choice.Culture);
        s_name = choice.Name;

        bool icu = false;
        try
        {
            icu = GlobalisationFacts.IsIcu(CultureInfo.InvariantCulture.CompareInfo.Version);
        }
        catch (Exception)
        {
            // Logged as "no"; the order still uses the culture's comparison.
        }

        Plugin.L.LogInfo(MergedLines.Culture(
            choice,
            language,
            defaultCulture,
            CultureInfo.CurrentCulture.Name,
            GlobalisationFacts.SwitchText(AppContext.GetData(GlobalisationFacts.InvariantSwitch)),
            GlobalisationFacts.SwitchText(AppContext.GetData(GlobalisationFacts.UseNlsSwitch)),
            icu));
        if (choice.Source == CultureSource.Invariant)
        {
            Plugin.L.LogInfo(MergedLines.NotMapped(language, defaultCulture));
        }
    }

    /// <summary>Reads the game's language again; true when the culture changed (the caller drops remembered orders).</summary>
    internal static bool Refresh()
    {
        ReadSafely(out string? language, out string? defaultCulture);
        CultureChoice choice = CultureChoice.Pick(language, defaultCulture);
        if (string.Equals(choice.Name, s_name, StringComparison.Ordinal))
        {
            return false;
        }

        Plugin.L.LogInfo(MergedLines.LanguageChanged(s_name, choice.Name));
        Comparer = new NameComparer(choice.Culture);
        s_name = choice.Name;
        return true;
    }

    // A game patch that renames the language fields fails when Read is compiled, at this call,
    // so the names fall back to the invariant culture instead of stopping the feature.
    private static void ReadSafely(out string? language, out string? defaultCulture)
    {
        try
        {
            Read(out language, out defaultCulture);
        }
        catch (Exception)
        {
            language = null;
            defaultCulture = null;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Read(out string? language, out string? defaultCulture)
    {
        language = null;
        defaultCulture = null;
        try
        {
            language = TranslationManager._CurrentLanguage_k__BackingField;
        }
        catch (Exception)
        {
            // Not set: the default culture or the invariant fallback decides.
        }

        try
        {
            defaultCulture = TranslationManager.s_defaultCulture?.Name;
        }
        catch (Exception)
        {
            // Not set.
        }
    }
}
