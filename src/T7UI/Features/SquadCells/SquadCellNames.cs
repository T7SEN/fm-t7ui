// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The element names and style classes the squad cells use, all from the game's own templates
/// (recon 2026-11-27, p4-tables cell trees). Names and classes are template anchors, never text
/// the player reads, so they are the same in every game language.
/// </summary>
internal static class SquadCellNames
{
    /// <summary>The name T7UI gives the text it adds, so a walk finds it next to the game's element.</summary>
    internal const string TextName = "T7UISquadText";

    /// <summary>PlayerConditionIconCell: the icon's container, VisualElement#Content.</summary>
    internal const string ConditionContainer = "Content";

    /// <summary>PlayerConditionIconCell: the condition icon, SIImage#ConditionIcon.</summary>
    internal const string ConditionIcon = "ConditionIcon";

    /// <summary>PlayerSharpnessCell and PlayerFatigueIconCell: the class of the container holding the icon.</summary>
    internal const string IconContainerClass = "regular-horizontal-container-center-all";

    /// <summary>PlayerMoraleCellNoText: the icon's container, VisualElement#Morale.</summary>
    internal const string MoraleContainer = "Morale";

    /// <summary>PlayerMoraleCellNoText: the icon, SIStyleSetter#Image.</summary>
    internal const string MoraleIcon = "Image";

    // The game's centred percentage cell text (StandardDataDisplayPercentageCellCentered SIText#text).
    private static readonly string[] NumberClasses = { "body-md", "content-no-wrap" };

    // The game's own morale word text in PlayerMoraleCell, plus the game's own content-ellipsis
    // class (no wrap, hidden overflow, an ellipsis), so in the game's narrow icon-only column a
    // long word ends with an ellipsis instead of running into the next column (T7SEN, P4 round 1).
    private static readonly string[] WordClasses = { "text-regular", "white", "padding-left-global-padding-small", "content-ellipsis" };

    /// <summary>The game's table text classes for the text of this kind.</summary>
    internal static string[] ClassesFor(SquadCellKind kind)
    {
        return kind is SquadCellKind.MoraleWord or SquadCellKind.MoraleIcon ? WordClasses : NumberClasses;
    }
}
