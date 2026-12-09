# Release listing

The text for the sortitoutsi and FM Scout download pages. Everything below the line is pasted as it is. Copy it from a rendered view of this file, so the headings, bold text, lists and links carry over; a plain text box keeps the words and line breaks.

- Version (for a version box on the site): 1.0.0-beta.2
- sortitoutsi page: <https://sortitoutsi.net/content/80020/t7ui-numeric-staff-attributes-condition-jadedness-for-fm27>
- FM Scout page: submitted on 2026-11-29 to Downloads, FM 2027 Download Area, Football Manager 2027 Mods, and waiting for FM Scout's moderator; the link is added once the page is public. Its title leaves out " for FM27", because FM Scout's title box takes 60 characters (D-074)
- File: the plugin zip from the release (`T7UI\T7UI.dll`, `T7UI\T7UI.Core.dll`, `LICENSE` and a short readme)
- Pictures: `docs/release/images/03` to `07`, in the order they appear below; upload them to the site's image box where a pasted copy does not carry them

---

# T7UI – Condition, Sharpness & Jadedness Numbers for FM27

Numbers where FM27 shows words, built so a patch never crashes your game.

**Beta, tested on FM27 27.2.0+2531741 (Game Pass) with BepInEx 6.0.0-be.793.** Version 1.0.0-beta.2.

T7UI is a plugin for Football Manager 27 on Windows. It runs on BepInEx 6 and changes only what the game shows on screen: it never writes your saves, the game's data or the game's files.

**Staff attributes as numbers:** FM27 27.2.0 does this itself. Tick **Use numbers to display non-player attributes** in Preferences → Detailed → Display. T7UI 1.0.0-beta.1 had its own staff numbers; they were taken out in 1.0.0-beta.2.

## Before and after

**Squad condition:** in the Squad and Tactics tables, Condition and Match Sharpness as coloured percentages in place of the icons, the game's injury icon for an injured player, the game's Morale word without its icon, and full column headers.

![Squad condition: the Squad table with the game's condition, sharpness and morale icons, then with Condition and Match Sharpness as coloured percentages and the Morale word](images/03-squad-condition.png)

**Jadedness:** a coloured number in the game's own Fatigue column of the Squad and Tactics tables. T7UI adds no column: some of the game's views (Reports, Injuries, Risk Assessment) already have it, and anywhere else you add it once through the game's column menu.

![Jadedness: the game's Fatigue icons in the Squad table, then the same column as coloured numbers](images/04-jadedness.png)

**Merged technicals:** for outfield players, Technical and Set Pieces as one alphabetical list, in the player profile and the player hover tooltip on the Squad and Tactics screens. Goalkeepers keep the game's view.

![Merged technicals: a player's Technical and Set Pieces lists, then one alphabetical Technical list](images/05-merged-technicals.png)

**Match tiles:** in the live match squad bar, expanded and collapsed, the coloured Condition % replaces the condition icon. Injured players keep the game's injury icon.

![Match tiles: the match squad bar with the game's condition icons, then with the coloured Condition %](images/06-match-tiles.png)

**Health badge and panel:** how many features work, and each feature's state.

![Health badge and panel: the badge in the game's top bar, and the panel it opens with each feature's state and the block to copy for an issue report](images/07-health-badge.png)

## Requirements

- Windows, 64-bit.
- Football Manager 27 from Steam, Epic or Game Pass. Only Game Pass 27.2.0 is tested with this version.
- BepInEx 6 IL2CPP, build be.793. BepInEx brings its own .NET runtime, so you do not need to install .NET.
- Game language: T7UI reads the numbers from the game's data, not from the words on screen, so it does not depend on the game's language. Tested in English only.

## Install

1. Install BepInEx be.793: extract its zip into the game folder as it is, start the game once, and check that `BepInEx\LogOutput.log` has appeared. New to BepInEx, or on Game Pass? Follow the step-by-step guide: <https://github.com/T7SEN/fm-t7ui/blob/main/docs/bepinex-guide.md>
2. Close FM27.
3. Download the T7UI zip from this page, or from <https://github.com/T7SEN/fm-t7ui/releases>
4. Copy the `T7UI` folder from the zip into `BepInEx\plugins` in your game folder, so the files sit in `BepInEx\plugins\T7UI\`.
5. Start FM27. The T7UI badge shows on the main menu.

## Settings

The first start writes `BepInEx\config\t7sen.fm27.ui.cfg`. Edit it while the game runs; a change applies when you save the file, with no restart.

- A switch for every feature, and for every screen.
- The game's own colours by default, or your own colour bands for Condition, Sharpness and Jadedness.

Every setting is explained in the README: <https://github.com/T7SEN/fm-t7ui#settings>

## The health badge

The badge on the main menu and in the top bar shows how many features work: `T7UI ✓ 4/4`, `T7UI ⚠ 3/4` or `T7UI ✗ 0/4`. Click it to see each feature's state (OK, not checked yet, off, or disabled with the reason).

After a game patch, a feature that no longer finds what it needs switches itself off, and so does a feature that fails three times in one session. The rest keep working, and the game keeps running.

## Known issues

- Early in a match, before the game shows the players' body-language faces, the rating in an expanded squad bar tile covers the % of the Condition number. It reads properly once the faces show.
- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- Mapped from the game's screens but not checked in game yet: the pre-match team selection (squad condition and jadedness), the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals). If one of them looks wrong, please report it.

## Reporting a problem

Please report on GitHub first, with the bug report form: <https://github.com/T7SEN/fm-t7ui/issues>

If you comment here instead, attach `BepInEx\LogOutput.log` from your game folder, and paste the text from the health panel's Copy button.

## Credits

Inspired by K-roll93's skin.

## Licence and source

GPL-3.0-only. Source: <https://github.com/T7SEN/fm-t7ui>
