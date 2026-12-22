# Release listing

The text for the sortitoutsi download page. Everything below the line is pasted as it is. Copy it from a rendered view of this file, so the headings, bold text, lists and links carry over; a plain text box keeps the words and line breaks.

- Version (for a version box on the site): 1.0.0-beta.3
- sortitoutsi page: <https://sortitoutsi.net/content/80020/t7ui-numeric-staff-attributes-condition-jadedness-for-fm27>
- File: the plugin zip from the release (`T7UI\T7UI.dll`, `T7UI\T7UI.Core.dll`, `LICENSE` and a short readme)
- Pictures: `docs/release/images/03` to `06`, then `08` and `07`, in the order they appear below; upload them to the site's image box where a pasted copy does not carry them

---

# T7UI – Condition, Sharpness & Jadedness Numbers for FM27

Numbers where FM27 shows words, built so a patch never crashes your game.

**Beta, tested on FM27 27.2.1+2536568 (Game Pass) with BepInEx 6.0.0-be.793.** Version 1.0.0-beta.3.

T7UI is a plugin for Football Manager 27 on Windows. It runs on BepInEx 6 and only changes what the game shows on screen. It never writes to your saves, the game's data or the game's files.

FM27 27.2.0 can show staff attributes as numbers itself. Tick **Use numbers to display non-player attributes** in Preferences → Detailed → Display. T7UI 1.0.0-beta.1 had its own staff numbers, and 1.0.0-beta.2 took them out.

## Before and after

**Squad condition.** The Squad and Tactics tables show Condition and Match Sharpness as coloured percentages in place of the icons, with full column headers. An injured player keeps the game's injury icon, and Morale shows the game's word without its icon.

![Squad condition: the Squad table with the game's condition, sharpness and morale icons, then with Condition and Match Sharpness as coloured percentages and the Morale word](images/03-squad-condition.png)

**Jadedness.** The game's own Fatigue column in the Squad and Tactics tables shows a coloured number. T7UI doesn't add the column. The game's Reports, Injuries and Risk Assessment views already have it, and anywhere else you add it once through the game's column menu.

![Jadedness: the game's Fatigue icons in the Squad table, then the same column as coloured numbers](images/04-jadedness.png)

**Merged technicals.** For outfield players, the player profile and the hover tooltip on the Squad and Tactics screens show Technical and Set Pieces as one alphabetical list. Goalkeepers keep the game's view.

![Merged technicals: a player's Technical and Set Pieces lists, then one alphabetical Technical list](images/05-merged-technicals.png)

**Match tiles.** In the live match squad bar, expanded and collapsed, the coloured Condition % replaces the condition icon. Injured players keep the game's injury icon.

![Match tiles: the match squad bar with the game's condition icons, then with the coloured Condition %](images/06-match-tiles.png)

**Team fixtures.** A small box next to the T7UI badge in the game's top bar shows the next match of your reserve team and your top two youth teams. Each team has a row with the opponent, home or away, the date and the days to go. There's room for two rows at most, taken in that order, and fewer or none when the bar is short of room. The first team isn't in it, because the game's own date box already shows its next match. B teams aren't in it either.

![Team fixtures: the right part of the game's top bar, then the same bar with a box next to the T7UI badge that shows the next match of the under 21s and the under 18s](images/08-team-fixtures.png)

**Health badge and panel.** The badge shows how many features work. Click it to see each feature's state.

![Health badge and panel: the badge in the game's top bar, and the panel it opens with each feature's state and the block to copy for an issue report](images/07-health-badge.png)

## Requirements

- Windows, 64-bit.
- Football Manager 27 from Steam, Epic or Game Pass. Only Game Pass 27.2.1 is tested with this version.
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

- A switch for every feature and for every screen. Team fixtures has just the one.
- The game's own colours by default, or your own colour bands for Condition, Sharpness and Jadedness.

Every setting is explained here: <https://github.com/T7SEN/fm-t7ui/blob/main/docs/settings.md>

## The health badge

The badge on the main menu and in the top bar shows how many features work: `T7UI ✓ 5/5`, `T7UI ⚠ 4/5` or `T7UI ✗ 0/5`. Click it to see each feature's state (OK, not checked yet, off, or disabled with the reason).

After a game patch, a feature that no longer finds what it needs switches itself off, and so does a feature that fails three times in one session. The rest keep working, and the game keeps running. There's one exception: if a patch moves the fixtures data, team fixtures stays at "not checked yet" and shows no box.

## Known issues

- Early in a match, before the game shows the players' body-language faces, the rating in an expanded squad bar tile covers the % of the Condition number. It reads properly once the faces show.
- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- Mapped from the game's screens but not checked in game yet: the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals). If one of them looks wrong, please report it.
- Going by its measured size, the team fixtures box only has room for two rows. A club with a separate reserve team should get the reserves and the top youth team, without the second youth team. That isn't checked in game yet.
- Not checked in game yet for team fixtures: a team with no next match, and a club with a light top bar. If the box looks wrong for your club, please report it.

## Reporting a problem

Please report on GitHub first, with the bug report form: <https://github.com/T7SEN/fm-t7ui/issues>

If you comment here instead, attach `BepInEx\LogOutput.log` from your game folder, and paste the text from the health panel's Copy button.

## Credits

Inspired by K-roll93's skin.

## Licence and source

GPL-3.0-only. Source: <https://github.com/T7SEN/fm-t7ui>
