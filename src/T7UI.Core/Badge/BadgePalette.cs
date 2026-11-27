// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Health;
using T7UI.Core.Settings;

namespace T7UI.Core.Badge;

/// <summary>
/// The badge and panel colours. Each is the value of one of the game's own colour variables on
/// 27.1.1, so T7UI matches the game's dark UI without a new palette (pillar 7). The badge itself
/// has no surface: it takes the look of the game's own buttons next to it, and only its icon
/// carries a state colour (decision D-029).
/// </summary>
public static class BadgePalette
{
    /// <summary>The panel border (--colours-alpha-light-20, the game's base border).</summary>
    public static readonly RgbaColour Border = new(0xFF, 0xFF, 0xFF, 0x33);

    /// <summary>Main text (--colours-ui-text-strong, the game's primary text).</summary>
    public static readonly RgbaColour Text = new(0xEB, 0xEB, 0xEB, 0xFF);

    /// <summary>Secondary text (--colours-ui-text-soft).</summary>
    public static readonly RgbaColour TextSoft = new(0xB7, 0xB7, 0xB9, 0xFF);

    /// <summary>The health panel's surface (--colours-ui-strong, the game's modal surface).</summary>
    public static readonly RgbaColour PanelSurface = new(0x2E, 0x31, 0x38, 0xFF);

    /// <summary>The surface of the copyable block inside the panel: the game's midnight blue (--colours-brand-foundation-midnight).</summary>
    public static readonly RgbaColour BlockSurface = new(0x0A, 0x0F, 0x1E, 0xFF);

    /// <summary>Good: the game's strong green (--colours-base-green-strong).</summary>
    public static readonly RgbaColour Good = new(0x4E, 0xEB, 0x3D, 0xFF);

    /// <summary>Warn: the game's strong yellow (--colours-base-yellow-strong).</summary>
    public static readonly RgbaColour Warn = new(0xF7, 0xFF, 0x12, 0xFF);

    /// <summary>Bad: the game's strong red (--colours-base-red-strong).</summary>
    public static readonly RgbaColour Bad = new(0xFD, 0x53, 0x53, 0xFF);

    /// <summary>
    /// The least contrast a state colour needs against what is behind the icon: the WCAG 2
    /// minimum for graphics, 3:1.
    /// </summary>
    public const double MinIconContrast = 3.0;

    /// <summary>The icon colour for a level. The icon shape carries the state too (REQ-HEALTH-07).</summary>
    public static RgbaColour IconColour(BadgeLevel level)
    {
        return level switch
        {
            BadgeLevel.Good => Good,
            BadgeLevel.Warn => Warn,
            _ => Bad,
        };
    }

    /// <summary>
    /// The icon colour for a level on a backdrop: the state colour when it stands out from the
    /// backdrop by at least <see cref="MinIconContrast"/>, otherwise null, which means the icon
    /// takes the text colour of the place it sits in, so it never vanishes into a club's colour
    /// (REQ-HEALTH-07, decision D-041). An unknown backdrop gives null too.
    /// </summary>
    public static RgbaColour? IconColourOn(BadgeLevel level, RgbaColour? backdrop)
    {
        if (backdrop is not { } behind)
        {
            return null;
        }

        RgbaColour colour = IconColour(level);
        return Contrast.Ratio(colour, behind) >= MinIconContrast ? colour : null;
    }

    /// <summary>
    /// The icon colour for a level on a backdrop that runs between two colours, as the game's
    /// gradient on the top bar does: the state colour only when it stands out from both ends by
    /// at least <see cref="MinIconContrast"/>; null otherwise, or when either end is unknown
    /// (decision D-041).
    /// </summary>
    public static RgbaColour? IconColourOn(BadgeLevel level, RgbaColour? start, RgbaColour? end)
    {
        RgbaColour? colour = IconColourOn(level, start);
        return colour is not null && IconColourOn(level, end) is not null ? colour : null;
    }

    /// <summary>
    /// The icon colour of a health panel row: green for OK, red for disabled, the soft text
    /// colour for not checked yet and off (decision D-041). The icon shape carries the state too.
    /// </summary>
    public static RgbaColour RowIconColour(HealthKind kind)
    {
        return kind switch
        {
            HealthKind.Ok => Good,
            HealthKind.Disabled => Bad,
            _ => TextSoft,
        };
    }
}
