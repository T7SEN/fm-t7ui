// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;
using SI.Core;

using T7UI.Core.MatchTiles;
using T7UI.Core.Squad;
using T7UI.Settings;

using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// The value rule where the game hands a bound value to a T7UI match tile text (REQ-MATCH-01).
/// A whole Condition from 0 to 100 shows as the coloured "NN%" and hides the game's
/// condition icon, unless the game shows another icon in the tile's switch (the injury image);
/// anything else empties and hides the text and shows the game's own icon. Before the game binds
/// a text to another player it goes back to the game's icon, so a recycled tile never keeps
/// another player's number. Only the text and the icon's style are written here, never
/// the tree or a binding, so it is safe inside the game's callbacks.
/// </summary>
internal static class MatchTileGuard
{
    // Below this resolved opacity an element counts as hidden (a switch may fade its children).
    private const float ShownOpacity = 0.01f;

    // One fact line per game-look reason (MatchTileGameLook), so a round can tell the causes apart.
    private static readonly bool[] LookLogged = new bool[4];

    private static bool s_ok;
    private static bool s_valueLogged;
    private static bool s_bindLogged;
    private static bool s_iconFollowedLogged;

    /// <summary>True while T7UI itself binds a text at the frame step, so the bind fact line is only written for the game's own binds.</summary>
    internal static bool OwnBind { get; set; }

    /// <summary>The guarded body for one value of one T7UI text.</summary>
    internal static void OnValue(MatchTileValueCall call)
    {
        if (!MatchTileLists.TryGetLink(call.Text, out MatchTileLink? link))
        {
            // In the book without a link: forget it rather than write to it.
            _ = MatchTileEngine.Book.Remove(call.Text);
            return;
        }

        bool isWhole = Read(call.Value, out long whole, out string valueKind);
        if (!s_valueLogged && T7UISettings.DebugLogOn)
        {
            s_valueLogged = true;
            Plugin.L.LogInfo(MatchTileLines.ValueSent(valueKind));
        }

        link.HasValue = call.Value is not null;
        link.IsWhole = isWhole;
        link.Whole = whole;
        Show(link);

        // The switch's resolved styles can lag a frame behind a rebind, so the tile looks again
        // at the next frame steps rather than waiting for the periodic check.
        MatchTileLists.QueueSoon(link);
    }

    /// <summary>The guarded body before the game binds a T7UI text: back to the game's icon until the new player's value arrives.</summary>
    internal static void OnBind(IntPtr text)
    {
        if (!MatchTileLists.TryGetLink(text, out MatchTileLink? link))
        {
            return;
        }

        if (!OwnBind && !s_bindLogged && T7UISettings.DebugLogOn)
        {
            s_bindLogged = true;
            Plugin.L.LogInfo(MatchTileLines.GameBind());
        }

        link.HasValue = false;
        ShowGameIcon(link);
        MatchTileLists.QueueSoon(link);
    }

    /// <summary>
    /// Frame step: decides again from the last value, for tiles whose switch may have changed
    /// since (an injury during the match, or styles resolved a frame after a rebind), with no
    /// allocation while nothing changed.
    /// </summary>
    internal static void Recheck(MatchTileLink link)
    {
        if (link.HasValue)
        {
            Show(link);
        }
    }

    /// <summary>A switch-on starts a new proof: the next number shown marks the feature OK again.</summary>
    internal static void ResetOk()
    {
        s_ok = false;
    }

    /// <summary>Writes the current colour on a shown number; true when its colour changed.</summary>
    internal static bool Recolour(MatchTileLink link)
    {
        if (link.TextState != MatchTileLink.Shown)
        {
            return false;
        }

        int before = link.ColourGeneration;
        int band = link.Band;
        ApplyColour(link, link.Value);
        return link.ColourGeneration != before || link.Band != band;
    }

    /// <summary>
    /// The game-icon state: the text empty and hidden, and the icon's inline width, height and visibility
    /// cleared when T7UI set them. Text and style writes only, so it is safe inside the game's
    /// callbacks and events.
    /// </summary>
    internal static void ShowGameIcon(MatchTileLink link)
    {
        if (link.TextState != MatchTileLink.Hidden)
        {
            link.Text.SetText(string.Empty);
            link.TextStyle.display = MatchTileStyles.Hidden;
            link.TextState = MatchTileLink.Hidden;
        }

        if (link.IconHidden)
        {
            MatchTileParts.ShowIcon(link.IconStyle);
            link.IconHidden = false;
        }
    }

    private static void Show(MatchTileLink link)
    {
        bool other = GameShowsOwnLook(link, out MatchTileGameLook reason);
        if (other)
        {
            NoteGameLook(reason);
        }

        if (MatchTileValueRule.Decide(link.HasValue, link.IsWhole, link.Whole, other) == SquadDisplay.Number)
        {
            ShowNumber(link, (int)link.Whole);
        }
        else
        {
            ShowGameIcon(link);
        }
    }

    private static void ShowNumber(MatchTileLink link, int value)
    {
        if (link.TextState != MatchTileLink.Shown || link.Value != value)
        {
            link.Text.SetText(MatchTileValueRule.Text(value));
            link.Value = value;
        }

        ApplyColour(link, value);
        if (link.TextState != MatchTileLink.Shown)
        {
            link.TextStyle.display = MatchTileStyles.ClearedDisplay;
            link.TextState = MatchTileLink.Shown;
        }

        // The game's icon is hidden by size and visibility only: its display belongs to the
        // game's switch, which shows the injury image in its place, and is read back above.
        MatchTileParts.HideIcon(link.IconStyle);
        link.IconHidden = true;
        MatchTileEngine.NoteShown(link);
        if (!s_ok)
        {
            s_ok = true;
            FeatureTable.MarkOk(FeatureTable.MatchTiles);
        }
    }

    // True when the tile keeps the game's look, with the reason: the switch holds no condition
    // icon at the moment, the game hides or fades the icon itself, or it shows another child of
    // the switch (the injury image). T7UI never sets the icon's display or opacity, so both are
    // the game's.
    private static bool GameShowsOwnLook(MatchTileLink link, out MatchTileGameLook reason)
    {
        if (!FollowIcon(link))
        {
            reason = MatchTileGameLook.NoIcon;
            return true;
        }

        IResolvedStyle icon = link.IconResolved;
        if (icon.display == DisplayStyle.None)
        {
            reason = MatchTileGameLook.IconHidden;
            return true;
        }

        if (icon.opacity < ShownOpacity)
        {
            reason = MatchTileGameLook.IconFaded;
            return true;
        }

        reason = MatchTileGameLook.OtherIcon;
        RefreshOthers(link);
        IResolvedStyle?[] others = link.Others;
        int count = link.OtherCount;
        for (int i = 0; i < count; i++)
        {
            IResolvedStyle? other = others[i];
            if (other is not null && other.display != DisplayStyle.None && other.visibility != Visibility.Hidden && other.opacity >= ShownOpacity)
            {
                return true;
            }
        }

        return false;
    }

    // The switch can replace its condition icon after T7UI linked a freshly made tile (it clones a
    // child the first time it shows it). That was the first guess for the P5 round 1 tiles that kept
    // the game's heart; their cause was texts never bound (D-056 item 3), and this check stays as a
    // guard. So the icon T7UI holds must still be the switch's
    // child; when it is not, the switch's current icon takes its place, T7UI's inline styles come
    // off the old one, and the caller hides the new one when a number shows. False when the switch
    // holds no condition icon at the moment.
    private static bool FollowIcon(MatchTileLink link)
    {
        VisualElement? parent = link.Icon.hierarchy.parent;
        if (parent is not null && parent.Pointer == link.SwitchPointer)
        {
            return true;
        }

        SIImage? current = MatchTileParts.FindIcon(link.Switch);
        if (current is null)
        {
            return false;
        }

        if (link.IconHidden)
        {
            MatchTileParts.ShowIcon(link.IconStyle);
            link.IconHidden = false;
        }

        link.UseIcon(current);
        if (!s_iconFollowedLogged && T7UISettings.DebugLogOn)
        {
            s_iconFollowedLogged = true;
            Plugin.L.LogInfo(MatchTileLines.IconFollowed());
        }

        return true;
    }

    private static void NoteGameLook(MatchTileGameLook reason)
    {
        int index = (int)reason;
        if (!T7UISettings.DebugLogOn || index < 0 || index >= LookLogged.Length || LookLogged[index])
        {
            return;
        }

        LookLogged[index] = true;
        Plugin.L.LogInfo(MatchTileLines.GameLook(reason));
    }

    // The switch clones a child the first time it shows it (one child for a fit player, two after
    // an injury in a live UI dump), so the other children are read again only when the count changes.
    private static void RefreshOthers(MatchTileLink link)
    {
        VisualElement conditionSwitch = link.Switch;
        int known = conditionSwitch.childCount;
        if (known == link.KnownChildCount)
        {
            return;
        }

        IResolvedStyle?[] others = link.Others;
        Array.Clear(others, 0, others.Length);
        int filled = 0;
        IntPtr icon = link.Icon.Pointer;
        VisualElement.Hierarchy hierarchy = conditionSwitch.hierarchy;
        int count = hierarchy.childCount;
        for (int i = 0; i < count && filled < others.Length; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is not null && child.Pointer != icon)
            {
                others[filled++] = child.resolvedStyle;
            }
        }

        link.OtherCount = filled;
        link.KnownChildCount = known;
    }

    private static void ApplyColour(MatchTileLink link, int value)
    {
        int generation = MatchTileColours.Generation;
        if (!MatchTileColours.TryBand(value, out int band))
        {
            if (link.Band != MatchTileLink.NoBand)
            {
                link.TextStyle.color = MatchTileStyles.NoColour;
                link.Band = MatchTileLink.NoBand;
                link.ColourGeneration = generation;
            }

            return;
        }

        if (link.Band == band && link.ColourGeneration == generation)
        {
            return;
        }

        link.TextStyle.color = MatchTileColours.Colour(band);
        link.Band = band;
        link.ColourGeneration = generation;
    }

    // The bound value as the rule sees it, from the game's own numeric value; never the raw field.
    private static bool Read(TypedValue? value, out long whole, out string valueKind)
    {
        whole = 0;
        if (value is null)
        {
            valueKind = "missing";
            return false;
        }

        NumericTypedValue? number = value.TryCast<NumericTypedValue>();
        if (number is null)
        {
            valueKind = value.IsNull ? "missing" : "not a number";
            return false;
        }

        DynamicNumber amount = number.Value;
        switch (amount.Kind)
        {
            case DynamicNumber.NumberKind.SignedWhole:
                valueKind = "SignedWhole";
                whole = amount.m_value.SignedWhole;
                return true;
            case DynamicNumber.NumberKind.UnsignedWhole:
                valueKind = "UnsignedWhole";
                ulong positive = amount.m_value.UnsignedWhole;
                if (positive > long.MaxValue)
                {
                    return false;
                }

                whole = (long)positive;
                return true;
            case DynamicNumber.NumberKind.FloatingPoint:
                valueKind = "FloatingPoint";
                return false;
            default:
                valueKind = "not a number";
                return false;
        }
    }
}
