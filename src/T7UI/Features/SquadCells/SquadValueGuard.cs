// SPDX-License-Identifier: GPL-3.0-only
using SI.Core;

using T7UI.Core;
using T7UI.Core.Squad;
using T7UI.Settings;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The value rule where the game hands a bound value to a T7UI squad text (REQ-SQUAD-01 to
/// REQ-SQUAD-03, REQ-SQUAD-06). A whole number in the kind's range shows as T7UI's
/// coloured number and hides the game's icon; anything else, the game's -1 for an injured player
/// included, empties and hides the text and shows the game's own icon. Before the game binds a
/// text to a row it goes back to the game's icon, so a recycled row never keeps another player's
/// number. Only the text and its game element are written here, never the tree or a
/// binding, so it is safe inside the game's callbacks.
/// </summary>
internal static class SquadValueGuard
{
    // One slot per SquadCellKind, None included, so every kind the book accepts has its own.
    private const int KindCount = (int)SquadCellKind.MoraleIcon + 1;

    private static readonly bool[] Ok = new bool[2];
    private static readonly bool[] ValueLogged = new bool[KindCount];
    private static readonly bool[] BindLogged = new bool[KindCount];

    /// <summary>True while T7UI itself binds a text at the frame step, so the bind fact line is only written for the game's own binds.</summary>
    internal static bool OwnBind { get; set; }

    /// <summary>The guarded body for one value of one T7UI text.</summary>
    internal static void OnValue(SquadValueCall call)
    {
        if (!SquadLinks.TryGet(call.Text, out SquadCellLink link))
        {
            // In the book without a link: forget it rather than write to it.
            _ = SquadCellEngine.Book.Remove(call.Text);
            return;
        }

        if (!SquadColumns.HasValueRule(link.Kind))
        {
            // The morale word: the game's own word, written by the game itself.
            LogValueOnce(link, "the game's word");
            return;
        }

        bool isWhole = Read(call.Value, out long whole, out string valueKind);
        LogValueOnce(link, valueKind);
        if (SquadValueRule.Decide(link.Kind, isWhole, whole) == SquadDisplay.Number)
        {
            ShowNumber(link, (int)whole);
        }
        else
        {
            ShowGameIcon(link);
        }
    }

    /// <summary>
    /// The guarded body before the game binds a T7UI text: the text goes back to the game's icon
    /// (a value text) or to no word (the morale word) until the new row's value arrives.
    /// </summary>
    internal static void OnBind(IntPtr text)
    {
        if (!SquadLinks.TryGet(text, out SquadCellLink link))
        {
            return;
        }

        if (!OwnBind)
        {
            LogBindOnce(link);
        }

        if (SquadColumns.HasValueRule(link.Kind))
        {
            ShowGameIcon(link);
        }
        else
        {
            link.Text.SetText(string.Empty);
        }
    }

    /// <summary>A switch-on starts a new proof: the next number shown marks the feature OK again.</summary>
    internal static void ResetOk(SquadFeature feature)
    {
        Ok[(int)feature] = false;
    }

    /// <summary>Writes the current colour on a shown number; true when its colour changed.</summary>
    internal static bool Recolour(SquadCellLink link)
    {
        int before = link.ColourGeneration;
        ApplyColour(link, link.Value);
        return link.ColourGeneration != before;
    }

    /// <summary>
    /// Hides the game's icon of a Morale cell for as long as the feature is on (T7SEN, 2026-11-27:
    /// no Morale icons): no display, a minimum and maximum width of 0 and a hidden visibility,
    /// which the game's icon code does not undo when it shows the icon again. Style writes only.
    /// </summary>
    internal static void HideIcon(SquadCellLink link)
    {
        link.IconStyle.maxWidth = SquadTexts.ZeroWidth;
        link.IconStyle.minWidth = SquadTexts.ZeroWidth;
        link.IconStyle.visibility = SquadTexts.HiddenVisibility;
        link.IconStyle.display = SquadTexts.HiddenDisplay;
        link.IconHidden = true;
    }

    private static void ShowNumber(SquadCellLink link, int value)
    {
        link.Text.SetText(SquadText.For(link.Kind, value));
        link.Value = value;
        ApplyColour(link, value);
        if (link.TextState != SquadCellLink.Shown)
        {
            link.TextStyle.display = SquadTexts.ClearedDisplay;
            link.TextState = SquadCellLink.Shown;
        }

        // Both written on every value (a text found again on a returning table may never have had
        // the width set): the game's own icon code sets the icon's display again when its value
        // arrives after T7UI's (a cell filled after it was made), and the zero maximum width keeps
        // it hidden then (P4 round 1, D-051 item 1).
        link.IconStyle.maxWidth = SquadTexts.ZeroWidth;
        link.IconStyle.display = SquadTexts.HiddenDisplay;
        link.IconHidden = true;
        MarkOkOnce(link.Feature);
    }

    /// <summary>
    /// The game-icon state: the text empty and hidden, and the icon's inline display cleared when
    /// T7UI set it. Text and style writes only, so it is safe inside the game's callbacks and
    /// events. Used by the value rule, before a bind, and when a table leaves the screen.
    /// </summary>
    internal static void ShowGameIcon(SquadCellLink link)
    {
        link.Text.SetText(string.Empty);
        if (link.TextState != SquadCellLink.Hidden)
        {
            link.TextStyle.display = SquadTexts.HiddenDisplay;
            link.TextState = SquadCellLink.Hidden;
        }

        if (link.IconHidden)
        {
            link.IconStyle.display = SquadTexts.ClearedDisplay;
            link.IconStyle.maxWidth = SquadTexts.ClearedWidth;
            link.IconHidden = false;
        }
    }

    private static void ApplyColour(SquadCellLink link, int value)
    {
        int generation = SquadColours.Generation;
        if (!SquadColours.TryBand(link.Kind, value, out int band))
        {
            if (link.Band != SquadCellLink.NoBand)
            {
                link.TextStyle.color = SquadColours.NoColour;
                link.Band = SquadCellLink.NoBand;
                link.ColourGeneration = generation;
            }

            return;
        }

        if (link.Band == band && link.ColourGeneration == generation)
        {
            return;
        }

        link.TextStyle.color = SquadColours.Colour(link.Kind, band);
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

    // OK means a number really showed: the first value in range a text of the feature received.
    private static void MarkOkOnce(SquadFeature feature)
    {
        if (Ok[(int)feature])
        {
            return;
        }

        Ok[(int)feature] = true;
        FeatureTable.MarkOk(SquadFeatures.Id(feature));
    }

    // The decisive in-game check: the game's bind reaches a text T7UI inserted after the cell was made.
    private static void LogValueOnce(SquadCellLink link, string valueKind)
    {
        // A research line, so only with General.DebugLog on; read here, so a save applies at the next value.
        int kind = (int)link.Kind;
        if (!T7UISettings.DebugLogOn || (uint)kind >= (uint)ValueLogged.Length || ValueLogged[kind])
        {
            return;
        }

        ValueLogged[kind] = true;
        Plugin.L.LogInfo(DebugLines.Fact(SquadFeatures.Id(link.Feature), $"the game sent a value to an inserted {link.Kind} text, first value {valueKind}"));
    }

    private static void LogBindOnce(SquadCellLink link)
    {
        int kind = (int)link.Kind;
        if (!T7UISettings.DebugLogOn || (uint)kind >= (uint)BindLogged.Length || BindLogged[kind])
        {
            return;
        }

        BindLogged[kind] = true;
        Plugin.L.LogInfo(DebugLines.Fact(SquadFeatures.Id(link.Feature), $"the game's own bind reached an inserted {link.Kind} text"));
    }
}
