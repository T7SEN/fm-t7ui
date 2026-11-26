// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// A kind of value T7UI colours, with its key prefix in the Colours section and its range:
/// Attribute 1 to 20, Condition 0 to 100, Sharpness 0 to 100, Jadedness -500 to 1000
/// (docs/m0-findings.md Q4). Keys are "{Name}Thresholds" and "{Name}Colours".
/// </summary>
public sealed record ValueScale(string Name, int Min, int Max)
{
    /// <summary>Staff and player attributes, 1 to 20.</summary>
    public static ValueScale Attribute { get; } = new("Attribute", 1, 20);

    /// <summary>Condition, 0 to 100 %.</summary>
    public static ValueScale Condition { get; } = new("Condition", 0, 100);

    /// <summary>Match Sharpness, 0 to 100 %.</summary>
    public static ValueScale Sharpness { get; } = new("Sharpness", 0, 100);

    /// <summary>Jadedness, about -500 (fully rested) to 1000; higher is more jaded.</summary>
    public static ValueScale Jadedness { get; } = new("Jadedness", -500, 1000);

    /// <summary>The four scales in the order above.</summary>
    public static IReadOnlyList<ValueScale> All { get; } = Array.AsReadOnly(new[] { Attribute, Condition, Sharpness, Jadedness });
}
