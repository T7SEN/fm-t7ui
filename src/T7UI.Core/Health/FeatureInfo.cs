// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>
/// One entry of the feature table: the short kebab id used in logs (for example "badge"), the
/// English display name (for example "Health badge"), whether it is a Dev diagnostic, which is
/// listed only while its Dev switch is on, and whether it counts on the badge. The badge
/// itself does not: a visible badge would otherwise always count one working feature, so a
/// real failure of everything else could never show red (decision D-027). It is still listed
/// in the panel and the report.
/// </summary>
public sealed record FeatureInfo(string Id, string Name, bool IsDev, bool CountsOnBadge = true);
