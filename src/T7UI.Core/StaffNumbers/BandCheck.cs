// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>The outcome of comparing a shown staff attribute with its band class.</summary>
public enum BandCheck
{
    /// <summary>The shown number lies inside the band the class names.</summary>
    Fits,

    /// <summary>The shown number lies outside the band the class names.</summary>
    Mismatch,

    /// <summary>The shown text is not a whole number, so nothing can be compared.</summary>
    NotANumber,

    /// <summary>The element carries no coaching rating class, so nothing can be compared.</summary>
    NoBandClass,
}
