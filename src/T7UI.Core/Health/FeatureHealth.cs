// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>
/// The shown state of one feature. <paramref name="Reason"/> is one line (for example
/// "InvalidOperationException: T7UI test throw") when <paramref name="Kind"/> is Disabled and
/// empty otherwise.
/// </summary>
public sealed record FeatureHealth(HealthKind Kind, string Reason);
