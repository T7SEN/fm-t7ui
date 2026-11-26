// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Badge;

/// <summary>
/// Makes health text drawable in the game's UI font. On 27.1.1 the game's text font and its
/// fallback fonts draw "✓" (U+2713), "⚠" (U+26A0), "○" (U+25CB) and "?", but none of them has
/// "✗" (U+2717), so it would show as an empty box. The game font's own "×" (U+00D7) is drawn
/// instead: still a cross, so the state reads the same without colour (REQ-HEALTH-07). Only
/// the shown text changes; copied text keeps the original characters.
/// </summary>
public static class BadgeGlyphs
{
    /// <summary>The cross the health text uses.</summary>
    public const char Cross = '✗';

    /// <summary>The cross the game's font can draw.</summary>
    public const char GameFontCross = '×';

    /// <summary>The text with every cross the game cannot draw replaced; the same string when there is none.</summary>
    public static string ForGameFont(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf(Cross, StringComparison.Ordinal) < 0)
        {
            return text;
        }

        return text.Replace(Cross, GameFontCross);
    }
}
