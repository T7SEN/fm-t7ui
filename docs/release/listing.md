# Release listing

The text for the sortitoutsi and FM Scout download pages. Everything below the line is pasted as it is.

- sortitoutsi page: [FILL]
- FM Scout page: [FILL]

---

# T7UI – Numeric Staff Attributes, Condition & Jadedness for FM27

Numbers where FM27 shows words, built so a patch never crashes your game.

**Beta, tested on Game Pass 27.1.1.**

## Before and after

**Staff numbers:** staff attributes as numbers from 1 to 20 in staff profiles, My Profile, Coach Assignments, the club staff table, the recruitment focus scouts, Scouting Assignments and new career manager creation.

[FILL] (before and after screenshots)

**Staff search numbers:** numbers in the staff search result cells, and number ranges for the staff levels in the search filters.

[FILL] (before and after screenshots)

**Squad condition:** in the Squad and Tactics tables, Condition and Match Sharpness as coloured %, the game's injury icon for an injured player, the Morale word and full column headers.

[FILL] (before and after screenshots)

**Jadedness:** a coloured number in the game's own Fatigue column of the Squad and Tactics tables (add the column through the game's column menu where a view lacks it).

[FILL] (before and after screenshots)

**Merged technicals:** Technical and Set Pieces as one alphabetical list for outfield players, in the player profile and the hover tooltip. Goalkeepers are unchanged.

[FILL] (before and after screenshots)

**Match tiles:** the coloured Condition % in place of the condition icon in the live match squad bar, expanded and collapsed.

[FILL] (before and after screenshots)

**Health badge and panel:** how many features work, and each feature's state.

[FILL] (screenshot)

## Requirements

- Windows, 64-bit
- Football Manager 27 (Steam, Epic or Game Pass; only Game Pass 27.1.1 is tested so far)
- BepInEx 6 IL2CPP, build be.793
- Game language: T7UI reads the numbers from the game's data, not from the words on screen, so it does not depend on the game's language. Tested in English only.

## Install

1. Install BepInEx be.793: extract its zip into the game folder as it is and start the game once. New to BepInEx, or on Game Pass? Follow the step-by-step guide: https://github.com/T7SEN/fm-t7ui/blob/main/docs/bepinex-guide.md
2. Close FM27.
3. Copy the `T7UI` folder from the zip into `BepInEx\plugins` in your game folder, so the files sit in `BepInEx\plugins\T7UI\`.
4. Start FM27. The T7UI badge shows on the main menu.

## Settings and presets

The first start writes `BepInEx\config\t7sen.fm27.ui.cfg`. Edit it while the game runs; a change applies when you save the file.

- A switch for every feature, and for every screen.
- Two colour presets: **Game** (the game's own colours) and **KRoll93Style** (staff attributes 16+ orange, 11+ green, 6+ white, below 6 grey).
- Your own colour bands for staff attributes, Condition, Sharpness and Jadedness.

Every setting is explained in the README: https://github.com/T7SEN/fm-t7ui#settings

## The health badge

The badge on the main menu and in the top bar shows how many features work: `T7UI ✓ 6/6`, `T7UI ⚠ 4/6` or `T7UI ✗ 0/6`. Click it to see each feature's state and, if one has switched itself off, why.

After a game patch, a feature that no longer finds what it needs switches itself off. The rest keep working, and the game keeps running.

## Known issues

- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- [FILL]

## Reporting a problem

Please report on GitHub first, with the bug report form: https://github.com/T7SEN/fm-t7ui/issues

If you comment here instead, attach `BepInEx\LogOutput.log` from your game folder, and paste the text from the health panel's Copy button.

## Credits

Inspired by K-roll93's skin.

## Licence and source

GPL-3.0. Source: https://github.com/T7SEN/fm-t7ui
