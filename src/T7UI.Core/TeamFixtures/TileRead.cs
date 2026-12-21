// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The five texts of one tile as the game showed them in one step. A text that could not be read
/// is null.
/// </summary>
public sealed record TileRead(string? Label, string? Opponent, string? Venue, string? Days, string? Date);
