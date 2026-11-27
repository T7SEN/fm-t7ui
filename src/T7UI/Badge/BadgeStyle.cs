// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Badge;

/// <summary>
/// Style helpers for T7UI's own elements. Sizes, fonts and button looks come from the game's
/// USS classes by name where one fits; these helpers set the few plain values that have no
/// game class (the pill's surface and radius, the panel's surface). Main thread only; used when
/// elements are built or their state changes, never per frame.
/// </summary>
internal static class BadgeStyle
{
    // Game USS classes, found by name in the game's style sheets on 27.1.1.
    internal const string TextClass = "label-md";
    internal const string HeadingClass = "heading-sm";
    internal const string NoWrapClass = "content-no-wrap";
    internal const string MediumHeightClass = "button-size-medium";
    internal const string ClickCursorClass = "sitext-hover-cursor";
    internal const string GapRightClass = "margin-right-global-gap-regular";
    internal const string GameButtonClass = "buttons-button-base-default";

    // The top bar's own buttons (Search, FMpedia, the menu): no surface, the bar's hover, and
    // text that follows the bar's light or dark club colours.
    internal const string TopBarButtonClass = "nonDiegeticButton";
    internal const string TopBarTextClass = "nd-flat-black";

    // The main menu header buttons' text colour.
    internal const string PrimaryTextClass = "global-text-primary";

    // Unity's own control classes; the game's copy of Unity's default theme styles them in a
    // light grey that does not belong in the game's dark UI, so T7UI's elements drop them.
    internal const string UnityButtonClass = "unity-button";
    internal const string UnityLabelClass = "unity-label";

    /// <summary>The game's small button height (--interaction-global-height-sm), the smallest click target.</summary>
    internal const float MinClickHeight = 24f;

    internal static Color ToUnityColour(RgbaColour colour)
    {
        return new Color
        {
            r = colour.R / 255f,
            g = colour.G / 255f,
            b = colour.B / 255f,
            a = colour.A / 255f,
        };
    }

    /// <summary>
    /// A Unity colour as RGBA bytes for the Core colour checks, its alpha multiplied by the
    /// opacity of the element it is drawn in; each channel clamped to 0 to 255.
    /// </summary>
    internal static RgbaColour ToRgbaColour(Color colour, float opacity)
    {
        return new RgbaColour(Byte(colour.r), Byte(colour.g), Byte(colour.b), Byte(colour.a * opacity));
    }

    /// <summary>A label in the game's text style with no rich text, so feature names and reasons show as written.</summary>
    internal static Label NewLabel(string text, RgbaColour colour)
    {
        Label label = new(text);
        label.RemoveFromClassList(UnityLabelClass);
        label.AddToClassList(TextClass);
        label.enableRichText = false;
        label.style.color = ToUnityColour(colour);
        Margin(label, 0f);
        Padding(label, 0f, 0f);
        return label;
    }

    /// <summary>
    /// A label in the game's text style whose colour comes from a game class, so it follows the
    /// game's theme (for example the top bar's light or dark club colours).
    /// </summary>
    internal static Label NewThemedLabel(string text, string colourClass)
    {
        Label label = new(text);
        label.RemoveFromClassList(UnityLabelClass);
        label.AddToClassList(TextClass);
        label.AddToClassList(colourClass);
        label.enableRichText = false;
        Margin(label, 0f);
        Padding(label, 0f, 0f);
        return label;
    }

    /// <summary>A button in the game's own base button style (used inside the panel, on its dark surface).</summary>
    internal static Button NewGameButton(string text)
    {
        Button button = new();

        // A focused button would react to Enter and arrow keys; T7UI takes no key from the game.
        button.focusable = false;
        button.RemoveFromClassList(UnityButtonClass);
        button.AddToClassList(GameButtonClass);
        button.AddToClassList(MediumHeightClass);
        button.AddToClassList(TextClass);
        button.AddToClassList(NoWrapClass);
        button.enableRichText = false;
        button.text = text;
        button.style.minHeight = MinClickHeight;
        button.style.flexShrink = 0f;
        return button;
    }

    internal static void Margin(VisualElement element, float all)
    {
        IStyle style = element.style;
        style.marginLeft = all;
        style.marginRight = all;
        style.marginTop = all;
        style.marginBottom = all;
    }

    internal static void Padding(VisualElement element, float vertical, float horizontal)
    {
        IStyle style = element.style;
        style.paddingTop = vertical;
        style.paddingBottom = vertical;
        style.paddingLeft = horizontal;
        style.paddingRight = horizontal;
    }

    internal static void Radius(VisualElement element, float radius)
    {
        IStyle style = element.style;
        style.borderTopLeftRadius = radius;
        style.borderTopRightRadius = radius;
        style.borderBottomLeftRadius = radius;
        style.borderBottomRightRadius = radius;
    }

    private static byte Byte(float channel)
    {
        return (byte)Math.Round(Math.Clamp(channel, 0f, 1f) * 255f);
    }

    internal static void Border(VisualElement element, float width, RgbaColour colour)
    {
        IStyle style = element.style;
        Color shade = ToUnityColour(colour);
        style.borderTopWidth = width;
        style.borderBottomWidth = width;
        style.borderLeftWidth = width;
        style.borderRightWidth = width;
        style.borderTopColor = shade;
        style.borderBottomColor = shade;
        style.borderLeftColor = shade;
        style.borderRightColor = shade;
    }
}
