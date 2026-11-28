// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>What an attribute list is to the merged-technicals feature, read from its list binding path.</summary>
public enum ListRole
{
    /// <summary>Any other list, the goalkeeper lists included.</summary>
    None = 0,

    /// <summary>A list bound to a path ending with ".AttributesTechnical".</summary>
    Technical = 1,

    /// <summary>A list bound to a path ending with ".AttributesSetPieces".</summary>
    SetPieces = 2,
}
