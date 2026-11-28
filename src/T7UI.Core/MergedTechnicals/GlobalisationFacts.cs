// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// Facts about the runtime's globalisation, logged once so the in-game round shows whether the
/// order is linguistic (ICU or NLS) or falls back to invariant mode, where every comparison is
/// ordinal.
/// </summary>
public static class GlobalisationFacts
{
    /// <summary>The runtime switch for globalisation invariant mode.</summary>
    public const string InvariantSwitch = "System.Globalization.Invariant";

    /// <summary>The runtime switch that asks for NLS instead of ICU on Windows.</summary>
    public const string UseNlsSwitch = "System.Globalization.UseNls";

    /// <summary>
    /// True when the sort version comes from ICU: the check Microsoft Learn gives in "Globalization
    /// and ICU" (read 2026-11-28), the version in the first four bytes of the sort id equal to the
    /// full version and not 0.
    /// </summary>
    public static bool IsIcu(SortVersion version)
    {
        if (version is null)
        {
            return false;
        }

        byte[] bytes = version.SortId.ToByteArray();
        int value = (bytes[3] << 24) | (bytes[2] << 16) | (bytes[1] << 8) | bytes[0];
        return value != 0 && value == version.FullVersion;
    }

    /// <summary>A switch value as log text: "not set" when the runtime has no value for it.</summary>
    public static string SwitchText(object? value)
    {
        return value is null ? "not set" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "not set";
    }
}
