// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>What a staff attribute cell shows for the value it received (decision D-032).</summary>
public enum StaffValueAction
{
    /// <summary>The value is a whole number from 1 to 20: the cell keeps the number the game wrote.</summary>
    ShowNumber,

    /// <summary>A whole number outside 1 to 20: the cell shows the game's own word for its band.</summary>
    ShowBandWord,

    /// <summary>A fraction or a value that is not a number: the cell goes back to the game's own word binding.</summary>
    UseGameBinding,

    /// <summary>
    /// No value: the cell keeps what the game's binding showed (no text), never a number. A row
    /// being recycled can deliver this, so nothing is changed and no binding is touched.
    /// </summary>
    LeaveAsShown,
}
