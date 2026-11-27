// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

namespace T7UI.Core.Badge;

/// <summary>
/// The colour behind an element, built from the background colours of its ancestors, nearest
/// first (REQ-HEALTH-07, decision D-041). Each layer goes under the ones already seen, so a
/// see-through layer lets the next one show. The colour counts only once the layers add up to
/// a solid colour; until then it is unknown, because something without a colour of its own (an
/// image, the 3D scene) may be behind. The channels are kept already weighted by coverage.
/// </summary>
public readonly record struct Backdrop(double R, double G, double B, double Coverage)
{
    /// <summary>How much of the colour must come from known layers before it counts.</summary>
    public const double SolidCoverage = 0.98;

    /// <summary>True once the layers seen so far hide whatever is behind them.</summary>
    public bool IsSolid => Coverage >= SolidCoverage;

    /// <summary>The solid colour behind the element, or null while it is not known.</summary>
    public RgbaColour? Colour => IsSolid ? new RgbaColour(Channel(R), Channel(G), Channel(B), 0xFF) : null;

    /// <summary>Adds the next layer behind the ones seen so far; a solid backdrop stays as it is.</summary>
    public Backdrop Under(RgbaColour layer)
    {
        if (IsSolid || layer.A == 0)
        {
            return this;
        }

        double share = (1.0 - Coverage) * (layer.A / 255.0);
        return new Backdrop(R + (share * layer.R), G + (share * layer.G), B + (share * layer.B), Coverage + share);
    }

    private byte Channel(double weighted)
    {
        return (byte)Math.Clamp(Math.Round(weighted / Coverage), 0.0, 255.0);
    }
}
