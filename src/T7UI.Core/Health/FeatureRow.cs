// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>One feature and its shown state, as the panel and the report list it.</summary>
public sealed record FeatureRow(FeatureInfo Info, FeatureHealth Health);
