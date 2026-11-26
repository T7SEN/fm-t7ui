// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>
/// A v1 feature that has a switch in the Features section: its id, display name, settings key
/// and the English comment written above the key in t7sen.fm27.ui.cfg.
/// </summary>
public sealed record CatalogueEntry(string Id, string Name, string SwitchKey, string Description);
