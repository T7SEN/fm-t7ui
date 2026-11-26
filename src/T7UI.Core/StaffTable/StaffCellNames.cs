// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;

namespace T7UI.Core.StaffTable;

/// <summary>
/// The element names of the staff word texts on 27.1.1, from the game's templates. Names are
/// anchors and never shown, so the game language does not matter (REQ-CORE-06). A name alone is
/// never enough: each shape is also checked by its binding.
/// </summary>
public static class StaffCellNames
{
    /// <summary>The text of a table word cell.</summary>
    public const string TableTextName = "text";

    /// <summary>The text of a data-table word cell and of a scout assignment cell.</summary>
    public const string ValueTextName = "value";

    /// <summary>The cell parameter of the table word cell: the attribute's number.</summary>
    public const string TableValueParameter = "binding";

    /// <summary>The element name of the shape's word text.</summary>
    public static string TextName(StaffCellShape shape)
    {
        switch (shape)
        {
            case StaffCellShape.Profile:
                return StaffAttributeBinding.ValueElementName;
            case StaffCellShape.Table:
                return TableTextName;
            default:
                return ValueTextName;
        }
    }

    /// <summary>True when the element name is the shape's text name (ordinal).</summary>
    public static bool IsTextName(string? name, StaffCellShape shape)
    {
        return string.Equals(name, TextName(shape), StringComparison.Ordinal);
    }
}
