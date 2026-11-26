// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>The kinds of staff attribute cell the engine changes; each has its own text element and bindings.</summary>
public enum StaffCellShape
{
    /// <summary>NonPlayerAttributeCell and NonPlayerAttributeWithIconCell: SIText#attribute-value bound to attributebind.DisplayString.</summary>
    Profile,

    /// <summary>NonPlayerAttributeTableCell: SIText#text with the word function on the cell parameter "binding".</summary>
    Table,

    /// <summary>NonPlayerAttributeStyledNotGenderedCell: SIText#value with the word function on the cell parameter PropertyValue.</summary>
    DataTable,

    /// <summary>Recruitment scout assignments: SIText#value with the coloured word function on scout.JudgingPlayer paths.</summary>
    Scout,
}
