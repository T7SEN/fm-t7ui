// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// The result of reading one value kind's Colours pair. Valid with null
/// <paramref name="Bands"/> means "no override, use the game's own bands". When not valid,
/// <paramref name="BadKey"/> is the full key at fault (for example "ConditionThresholds") and
/// <paramref name="Problem"/> a short English reason.
/// </summary>
public sealed record ColourParse(ColourBands? Bands, string? BadKey, string? Problem)
{
    /// <summary>True when the pair can be used (an override or none).</summary>
    public bool IsValid => Problem is null;
}
