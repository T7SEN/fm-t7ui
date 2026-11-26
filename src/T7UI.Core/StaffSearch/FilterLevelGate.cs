// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffSearch;

/// <summary>
/// Which dropdowns of the staff search filter editor choose a staff attribute level
/// (REQ-STAFF-05). A dropdown is told by the data path its selection is bound to, as the
/// game's templates define it on 27.1.1, never by what it shows. The rule rows share their
/// dropdown with the Conditions list, so a rule row only counts inside the list bound to the
/// attribute rules. Binding paths are compared without regard to case, as the game's templates
/// spell them both ways.
/// </summary>
public static class FilterLevelGate
{
    /// <summary>The name of the text that shows a level, in the selected value and in every list row.</summary>
    public const string LevelTextName = "text";

    /// <summary>The direct binding path of that text: the chosen item's name.</summary>
    public const string LevelTextPath = "row.Name";

    /// <summary>The list binding of the Attributes rule rows.</summary>
    public const string RuleListPath = "Filter.AttributeRules";

    /// <summary>A rule row's minimum level.</summary>
    public const string RuleMinPath = "rule.minvalue";

    /// <summary>A rule row's maximum level ("Is Between" and "Is Not Between").</summary>
    public const string RuleMaxPath = "rule.maxvalue";

    /// <summary>The Pick Attributes tab's minimum level.</summary>
    public const string PickMinPath = "personsearch.AttributesMinValue";

    /// <summary>The Pick Attributes tab's maximum level.</summary>
    public const string PickMaxPath = "personsearch.AttributesMaxValue";

    /// <summary>True when the selection path is a rule row's level, which also needs its list's path.</summary>
    public static bool NeedsListPath(string? selectionPath)
    {
        return Same(selectionPath, RuleMinPath) || Same(selectionPath, RuleMaxPath);
    }

    /// <summary>The place a dropdown with this selection path, inside a list with this path, stands for.</summary>
    public static FilterPlace PlaceOf(string? selectionPath, string? listPath)
    {
        if (Same(selectionPath, PickMinPath) || Same(selectionPath, PickMaxPath))
        {
            return FilterPlace.PickAttributes;
        }

        if (NeedsListPath(selectionPath) && IsRuleList(listPath))
        {
            return FilterPlace.RuleRows;
        }

        return FilterPlace.None;
    }

    /// <summary>True when the list path is the Attributes rule list.</summary>
    public static bool IsRuleList(string? listPath)
    {
        return Same(listPath, RuleListPath);
    }

    /// <summary>True for the text that shows a level: its name and its direct binding path.</summary>
    public static bool IsLevelText(string? name, string? directPath)
    {
        return string.Equals(name, LevelTextName, StringComparison.Ordinal) && Same(directPath, LevelTextPath);
    }

    /// <summary>A short name of the place for log lines.</summary>
    public static string Name(FilterPlace place)
    {
        return place switch
        {
            FilterPlace.RuleRows => "rule rows",
            FilterPlace.PickAttributes => "Pick Attributes",
            _ => "none",
        };
    }

    private static bool Same(string? path, string expected)
    {
        return string.Equals(path, expected, StringComparison.OrdinalIgnoreCase);
    }
}
