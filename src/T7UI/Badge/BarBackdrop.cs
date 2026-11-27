// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.Badge;
using T7UI.Core.Settings;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Badge;

/// <summary>
/// Reads the colour behind the top bar badge (decision D-041). The game paints the bar's club
/// colour with an SIGradient in a layer named "Gradients", which sits behind the row the badge
/// is in rather than on one of the badge's ancestors. So the walk up from the badge's host also
/// looks, at each ancestor, for that layer among the children drawn before the one the walk
/// came from. Each element's own background and the gradient's two end colours go under what
/// was already seen, nearest first, until both ends are solid. A shown gradient layer that
/// cannot be read makes the colour unknown, so the icon falls back to the bar's text colour.
/// Main thread only; runs with the badge's host check, never per frame.
/// </summary>
internal static class BarBackdrop
{
    // The gradient element sits a few levels inside its layer (a visibility and a switch element).
    private const int MaxGradientDepth = 6;

    // A layer this faint draws nothing (the game hides the bar gradient with opacity 0 on some days).
    private const float Invisible = 0.01f;

    private enum GradientRead
    {
        None,
        Read,
        Unreadable,
    }

    /// <summary>The colours behind the host at the gradient's two ends; null when not known.</summary>
    internal static void Read(VisualElement host, out RgbaColour? start, out RgbaColour? end)
    {
        Backdrop first = default;
        Backdrop second = default;
        VisualElement? child = null;
        VisualElement? element = host;
        for (int depth = 0; element is not null && depth < BadgeAnchors.MaxSearchDepth && !(first.IsSolid && second.IsSolid); depth++)
        {
            if (child is not null)
            {
                GradientRead read = ReadGradientBehind(element, child, out RgbaColour gradientStart, out RgbaColour gradientEnd);
                if (read == GradientRead.Unreadable)
                {
                    start = null;
                    end = null;
                    return;
                }

                if (read == GradientRead.Read)
                {
                    first = first.Under(gradientStart);
                    second = second.Under(gradientEnd);
                }
            }

            RgbaColour own = BadgeStyle.ToRgbaColour(element.resolvedStyle.backgroundColor, 1f);
            first = first.Under(own);
            second = second.Under(own);
            child = element;
            element = element.parent;
        }

        start = first.Colour;
        end = second.Colour;
    }

    // The gradient layer among the parent's children drawn before the child, if there is one.
    private static GradientRead ReadGradientBehind(VisualElement parent, VisualElement child, out RgbaColour start, out RgbaColour end)
    {
        start = default;
        end = default;
        VisualElement.Hierarchy children = parent.hierarchy;
        int count = children.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? sibling = children[i];
            if (sibling is null)
            {
                continue;
            }

            if (sibling.Pointer == child.Pointer)
            {
                return GradientRead.None;
            }

            if (!string.Equals(sibling.name, BadgeAnchors.TopBarGradients, StringComparison.Ordinal) || !HostFinder.IsShown(sibling))
            {
                continue;
            }

            float opacity = sibling.resolvedStyle.opacity;
            if (opacity < Invisible)
            {
                return GradientRead.None;
            }

            SIGradient? gradient = FindGradient(sibling, 0, ref opacity);
            if (gradient is null)
            {
                return GradientRead.Unreadable;
            }

            start = BadgeStyle.ToRgbaColour(gradient.m_startColour, opacity);
            end = BadgeStyle.ToRgbaColour(gradient.m_endColour, opacity);

            // Both ends clear means the game has not coloured the bar yet: not known for now.
            return start.A == 0 && end.A == 0 ? GradientRead.Unreadable : GradientRead.Read;
        }

        return GradientRead.None;
    }

    // The first shown SIGradient under the layer; the opacity is multiplied along the way to it.
    private static SIGradient? FindGradient(VisualElement element, int depth, ref float opacity)
    {
        VisualElement.Hierarchy children = element.hierarchy;
        int count = children.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = children[i];
            if (child is null || !HostFinder.IsShown(child))
            {
                continue;
            }

            float below = opacity * child.resolvedStyle.opacity;
            SIGradient? gradient = child.TryCast<SIGradient>();
            if (gradient is not null)
            {
                opacity = below;
                return gradient;
            }

            if (depth < MaxGradientDepth)
            {
                float inner = below;
                gradient = FindGradient(child, depth + 1, ref inner);
                if (gradient is not null)
                {
                    opacity = inner;
                    return gradient;
                }
            }
        }

        return null;
    }
}
