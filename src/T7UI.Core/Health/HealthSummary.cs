// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>
/// The badge count: <paramref name="Working"/> features that have not failed (OK or not checked
/// yet) out of <paramref name="SwitchedOn"/> features that are switched on, and the level that
/// follows from them (decision D-019: a feature counts as working until it fails).
/// </summary>
public readonly record struct HealthSummary(int Working, int SwitchedOn, BadgeLevel Level);
