// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>
/// The element names and style classes of the match screen's squad bar tiles, all from the game's
/// own templates and live dumps (recon 2026-11-27, p5-match; dumps 180310, 180316, 180324). Names
/// and classes are template anchors, never text the player reads, so they are the same in every
/// game language (REQ-CORE-06).
/// </summary>
public static class MatchTileNames
{
    /// <summary>The last part of the squad bar list's binding (match.Tactic.SquadOverviewPlayerInformation).</summary>
    public const string SquadListLeaf = "SquadOverviewPlayerInformation";

    /// <summary>
    /// The whole list binding of the substitutes' own lists: the key "sublist", which the squad
    /// overview's remapper points at match.tactic.SquadOverviewPlayerInformationSubsOnly. The lists
    /// bind the key itself, not a path ending in SquadOverviewPlayerInformationSubsOnly.
    /// </summary>
    public const string SubsListBinding = "sublist";

    // The element names of the substitutes' own lists in the squad overview template: the expanded
    // bar's list and its small form, and the collapsed bar's list and its small form.
    private static readonly string[] SubsLists = { "SubsPlayersList", "SubsPlayersListSmall", "subscollapsedlist", "subscollapsedlistsmall" };

    /// <summary>Each tile's binding root: BindingRoot#BindingRoot_SquadOverviewPlayerBlock, in the expanded and collapsed bars alike.</summary>
    public const string RowRoot = "BindingRoot_SquadOverviewPlayerBlock";

    /// <summary>The switch between the condition icon and the injury image: BindableSwitchElement#ConditioninjurySwitch.</summary>
    public const string ConditionSwitch = "ConditioninjurySwitch";

    /// <summary>The condition icon inside the switch: SIImage#Conditionicon.</summary>
    public const string ConditionIcon = "Conditionicon";

    /// <summary>The rating's coloured background, which holds the rating text: SIStyleSetter#Background.</summary>
    public const string RatingBackground = "Background";

    /// <summary>The body-language face of the expanded tile: SIVisible#BodyLanguageMorphIcon.</summary>
    public const string Face = "BodyLanguageMorphIcon";

    /// <summary>The body-language word shown briefly over the line on a change: SIVisible#BodyLanguageMorphLabel. T7UI never touches it.</summary>
    public const string FaceLabel = "BodyLanguageMorphLabel";

    /// <summary>The last part of the condition icon's binding path (playerinfo.Condition in the templates).</summary>
    public const string ConditionLeaf = "Condition";

    /// <summary>The name T7UI gives the text it adds, so a walk finds it next to its anchor.</summary>
    public const string TextName = "T7UIMatchTileText";

    // The rating text's classes in both tiles (SIText#text in SIStyleSetter#Background: body-sm-strong,
    // and content-no-wrap in the collapsed tile), so the number keeps the game's font and size.
    // The expanded tile adds the game's own body-language-morph-rest, which the line's other
    // elements carry, so the number fades with them while the body-language word shows. The number
    // takes the icon's place right after the switch, and the line's own space-between spacing gives
    // the gaps, so no margin class is added (decision D-056).
    private static readonly string[] ExpandedClasses = { "body-sm-strong", "content-no-wrap", "body-language-morph-rest" };
    private static readonly string[] CollapsedClasses = { "body-sm-strong", "content-no-wrap" };

    /// <summary>The element names of the substitutes' own lists, compared exactly.</summary>
    public static IReadOnlyList<string> SubsListNames => SubsLists;

    /// <summary>The game's classes for T7UI's text in a tile of this kind; empty for None.</summary>
    public static IReadOnlyList<string> ClassesFor(MatchTileKind kind)
    {
        return kind switch
        {
            MatchTileKind.Expanded => ExpandedClasses,
            MatchTileKind.Collapsed => CollapsedClasses,
            _ => Array.Empty<string>(),
        };
    }
}
