// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>
/// The anchors of a staff attribute cell, by name: the text element <c>attribute-value</c> binds
/// the word through <c>attributebind.DisplayString</c>, and the same row binds the 1 to 20 number
/// as <c>attributebind.PropertyValue</c> (REQ-STAFF-01). Retargeting the text from the word to the
/// number lets the game bind and refresh the number itself, so a recycled row always shows its
/// own person's value.
/// </summary>
public static class StaffAttributeBinding
{
    /// <summary>The element name of the attribute word.</summary>
    public const string ValueElementName = "attribute-value";

    /// <summary>The binding path of the word the game shows.</summary>
    public const string WordPath = "attributebind.DisplayString";

    /// <summary>The binding path of the attribute's number.</summary>
    public const string NumberPath = "attributebind.PropertyValue";
}
