// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffSearch;

/// <summary>Where a staff attribute level dropdown of the staff search filter editor sits (REQ-STAFF-05).</summary>
public enum FilterPlace
{
    /// <summary>Not a staff attribute level dropdown.</summary>
    None = 0,

    /// <summary>A rule row of the Attributes list, bound to Filter.AttributeRules.</summary>
    RuleRows = 1,

    /// <summary>The minimum or maximum level of the Pick Attributes tab.</summary>
    PickAttributes = 2,
}
