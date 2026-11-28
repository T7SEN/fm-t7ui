// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>Which squad bar list an object list is, by its list binding (REQ-MATCH-01).</summary>
public enum MatchListKind
{
    /// <summary>Any other list: T7UI leaves it alone.</summary>
    None,

    /// <summary>The squad bar's player list (starters, and the subs view in the same list).</summary>
    Squad,

    /// <summary>
    /// The substitutes' own list beside the player list, in the expanded and collapsed bars
    /// (#SubsPlayersList, #subscollapsedlist and their small forms), bound to the key "sublist"
    /// (template outline, recon 2026-11-26).
    /// </summary>
    Subs,
}
