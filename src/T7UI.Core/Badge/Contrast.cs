// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

namespace T7UI.Core.Badge;

/// <summary>
/// The WCAG 2 contrast ratio between two opaque colours, used to check that the badge and
/// panel colours stay readable (REQ-HEALTH-07). Alpha is ignored.
/// </summary>
public static class Contrast
{
    /// <summary>Relative luminance from 0 (black) to 1 (white).</summary>
    public static double Luminance(RgbaColour colour)
    {
        return (0.2126 * Linear(colour.R)) + (0.7152 * Linear(colour.G)) + (0.0722 * Linear(colour.B));
    }

    /// <summary>The ratio from 1 (no contrast) to 21 (black on white); the order does not matter.</summary>
    public static double Ratio(RgbaColour first, RgbaColour second)
    {
        double a = Luminance(first);
        double b = Luminance(second);
        double lighter = Math.Max(a, b);
        double darker = Math.Min(a, b);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Linear(byte channel)
    {
        double c = channel / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
