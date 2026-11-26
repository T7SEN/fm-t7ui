// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Badge;

/// <summary>
/// Where the health panel goes, in the coordinates of the full-screen layer it floats in
/// (REQ-HEALTH-05). It opens below the badge with its right edge lined up with the badge's, is
/// kept inside the screen, and opens above the badge only when there is clearly more room
/// there. <see cref="Edge"/> is the distance from the top of the layer when the panel is below
/// the badge, and from the bottom of the layer when it is above.
/// </summary>
public readonly record struct PanelPlacement(float Left, float Edge, float Width, float MaxHeight, bool Above)
{
    /// <summary>The space between the badge and the panel.</summary>
    public const float Gap = 4f;

    /// <summary>The space kept between the panel and the edge of the screen.</summary>
    public const float Margin = 8f;

    /// <summary>Below this height the panel opens above the badge if there is more room there.</summary>
    public const float MinHeight = 160f;

    /// <summary>
    /// The placement for a badge rectangle in a layer of the given size, or false when the
    /// sizes are not known yet (layout not done) or the layer is too small to hold any panel.
    /// </summary>
    public static bool TryPlace(
        float anchorLeft,
        float anchorTop,
        float anchorWidth,
        float anchorHeight,
        float layerWidth,
        float layerHeight,
        float panelWidth,
        out PanelPlacement placement)
    {
        placement = default;
        if (!IsSize(layerWidth) || !IsSize(layerHeight) || !IsSize(panelWidth)
            || !IsFinite(anchorLeft) || !IsFinite(anchorTop) || !IsSize(anchorWidth) || !IsSize(anchorHeight))
        {
            return false;
        }

        float room = layerWidth - (2 * Margin);
        if (room <= 0)
        {
            return false;
        }

        float width = Math.Min(panelWidth, room);
        float left = anchorLeft + anchorWidth - width;
        left = Math.Clamp(left, Margin, layerWidth - Margin - width);

        float anchorBottom = anchorTop + anchorHeight;
        float below = layerHeight - anchorBottom - Gap - Margin;
        float above = anchorTop - Gap - Margin;
        if (below >= MinHeight || below >= above)
        {
            if (below <= 0)
            {
                return false;
            }

            placement = new PanelPlacement(left, anchorBottom + Gap, width, below, Above: false);
            return true;
        }

        if (above <= 0)
        {
            return false;
        }

        placement = new PanelPlacement(left, layerHeight - anchorTop + Gap, width, above, Above: true);
        return true;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private static bool IsSize(float value)
    {
        return IsFinite(value) && value > 0;
    }
}
