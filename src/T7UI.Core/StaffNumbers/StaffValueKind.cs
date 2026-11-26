// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>What a staff attribute cell received from the game's data, as far as the rule needs to know.</summary>
public enum StaffValueKind
{
    /// <summary>No value, or the game's own null value.</summary>
    Missing,

    /// <summary>A signed whole number.</summary>
    SignedWhole,

    /// <summary>An unsigned whole number.</summary>
    UnsignedWhole,

    /// <summary>A number with a fraction part (any floating point value).</summary>
    Fraction,

    /// <summary>A value that is not a number, or a number the game marks invalid.</summary>
    NotANumber,
}
