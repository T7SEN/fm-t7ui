// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Runtime.CompilerServices;

using SI.Translation;

using T7UI.Core.MergedTechnicals;
using T7UI.Settings;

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

    // True while the game has set neither language string (at install it has not yet): the
    // culture then is a fallback, and the first pick from set strings is not a language change.
    private static bool s_unread;

    // The culture facts are debug lines (REQ-SET-05, D-060): made from the first strings the game
    // has set and written then, or with the first debug counts line when General.DebugLog is
    // switched on later.
    private static string? s_cultureFact;
    private static string? s_notMappedFact;

    /// <summary>The comparer every order is worked out with.</summary>
    internal static NameComparer Comparer { get; private set; } = new(CultureInfo.InvariantCulture);

    /// <summary>Once at install: picks the culture and keeps the facts it was picked from, written while General.DebugLog is on.</summary>
    internal static void Start()
    {
        ReadSafely(out string? language, out string? defaultCulture);
        CultureChoice choice = CultureChoice.Pick(language, defaultCulture);
        Comparer = new NameComparer(choice.Culture);
        s_name = choice.Name;
        s_unread = CultureChoice.IsUnread(language, defaultCulture);
        if (!s_unread)
        {
            KeepFacts(choice, language, defaultCulture);
            LogFactsOnce();
        }
    }

    // The facts a culture was picked from, kept until written.
    private static void KeepFacts(CultureChoice choice, string? language, string? defaultCulture)
    {
        bool icu = false;
        try
        {
            icu = GlobalisationFacts.IsIcu(CultureInfo.InvariantCulture.CompareInfo.Version);
        }
        catch (Exception)
        {
            // Logged as "no"; the order still uses the culture's comparison.
        }

        s_cultureFact = MergedLines.Culture(
            choice,
            language,
            defaultCulture,
            CultureInfo.CurrentCulture.Name,
            GlobalisationFacts.SwitchText(AppContext.GetData(GlobalisationFacts.InvariantSwitch)),
            GlobalisationFacts.SwitchText(AppContext.GetData(GlobalisationFacts.UseNlsSwitch)),
            icu);
        s_notMappedFact = choice.Source == CultureSource.Invariant ? MergedLines.NotMapped(language, defaultCulture) : null;
    }

    /// <summary>Writes the culture facts once, the first time this is called while General.DebugLog is on.</summary>
    internal static void LogFactsOnce()
    {
        if (s_cultureFact is null || !T7UISettings.DebugLogOn)
        {
            return;
        }

        Plugin.L.LogInfo(s_cultureFact);
        if (s_notMappedFact is not null)
        {
            Plugin.L.LogInfo(s_notMappedFact);
        }

        s_cultureFact = null;
        s_notMappedFact = null;
    }

    /// <summary>Reads the game's language again; true when the culture changed (the caller drops remembered orders).</summary>
    internal static bool Refresh()
    {
        ReadSafely(out string? language, out string? defaultCulture);
        CultureChoice choice = CultureChoice.Pick(language, defaultCulture);
        bool firstRead = s_unread && !CultureChoice.IsUnread(language, defaultCulture);
        if (firstRead)
        {
            // The game has set its language since the install: the session's first real pick,
            // written as debug facts only, never as a change.
            s_unread = false;
            KeepFacts(choice, language, defaultCulture);
            LogFactsOnce();
        }

        if (string.Equals(choice.Name, s_name, StringComparison.Ordinal))
        {
            return false;
        }

        if (!firstRead)
        {
            Plugin.L.LogInfo(MergedLines.LanguageChanged(s_name, choice.Name));
        }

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
