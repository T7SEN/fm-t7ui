// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>What T7UI adds to a squad or tactics table cell, by the cell's column.</summary>
public enum SquadCellKind
{
    /// <summary>A column T7UI leaves alone.</summary>
    None,

    /// <summary>Condition: a coloured "NN%" in place of the game's condition icon; the game's injury icon stays for injured players.</summary>
    Condition,

    /// <summary>Match Sharpness: a coloured "NN%" in place of the game's sharpness icon.</summary>
    Sharpness,

    /// <summary>The game's Fatigue column: the coloured jadedness number in place of the game's fatigue icon.</summary>
    Fatigue,

    /// <summary>The game's icon-only Morale column: the game's own morale word in place of its icon (T7SEN, 2026-11-27: no Morale icons).</summary>
    MoraleWord,

    /// <summary>The game's icon-plus-word Morale column: its icon hidden, the game's own word stays (T7SEN, 2026-11-27: no Morale icons).</summary>
    MoraleIcon,
}
