<p align="center">
  <img src="docs/release/images/readme/banner.svg" width="830" alt="T7UI: numbers where FM27 shows words, built so a patch never crashes your game.">
</p>

<p align="center">
  <a href="https://github.com/T7SEN/fm-t7ui/releases"><img src="https://img.shields.io/github/v/release/T7SEN/fm-t7ui?include_prereleases&label=release&style=for-the-badge&color=a855f7" alt="Release"></a>
  <a href="#where-it-works"><img src="https://img.shields.io/badge/FM27-27.2.1-3b82f6?style=for-the-badge" alt="FM27 27.2.1"></a>
  <a href="docs/bepinex-guide.md"><img src="https://img.shields.io/badge/BepInEx-be.793-ef4444?style=for-the-badge" alt="BepInEx be.793"></a>
  <a href="https://github.com/T7SEN/fm-t7ui/actions/workflows/core-tests.yml"><img src="https://img.shields.io/github/actions/workflow/status/T7SEN/fm-t7ui/core-tests.yml?branch=main&label=tests&style=for-the-badge" alt="Core tests"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-GPL--3.0-6e40c9?style=for-the-badge" alt="Licence GPL-3.0"></a>
</p>

<p align="center">
  <img src="docs/release/images/readme/squad.svg" width="830" alt="The Squad table switching between the game's condition, sharpness and morale icons and T7UI's coloured percentages with the Morale word">
</p>

T7UI is a plugin for Football Manager 27 on Windows. It runs on BepInEx 6, changes only what the game shows on screen, and never writes to your saves or the game's files.

The current version is 1.0.0-beta.4, a beta tested on FM27 27.2.1 from Game Pass.

FM27 27.2.0 can show staff attributes as numbers itself: tick **Use numbers to display non-player attributes** in Preferences → Detailed → Display. T7UI 1.0.0-beta.1 had its own staff numbers; 1.0.0-beta.2 took them out.

## Install

1. Install BepInEx 6 IL2CPP, build be.793. The [BepInEx guide](docs/bepinex-guide.md) goes through it step by step, Game Pass included.
2. Close FM27. Download the T7UI zip from the [releases page](https://github.com/T7SEN/fm-t7ui/releases) and copy its `T7UI` folder into `<game folder>\BepInEx\plugins`.
3. Start FM27. The T7UI badge shows on the main menu, just right of the header buttons.

`<game folder>\BepInEx\LogOutput.log` should then have a line like:

```
T7UI 1.0.0-beta.4 loaded on 27.2.1+2536568 (GamePass 0.9.2701.0)
```

## What it does

<table>
  <tr>
    <td width="50%" valign="top">
      <b>Squad condition</b><br>
      Condition and Match Sharpness as coloured percentages in the Squad and Tactics tables, plus the game's Morale word and full column headers.<br><br>
      <img src="docs/release/images/readme/grid-squad.svg" width="400" alt="Condition, Sharpness and Morale columns: the game's icons, then coloured percentages and the Morale word">
    </td>
    <td width="50%" valign="top">
      <b>Jadedness</b><br>
      A coloured number in the game's own Fatigue column. T7UI adds no column; add Fatigue once through the column menu where a view doesn't have it.<br><br>
      <img src="docs/release/images/readme/grid-jadedness.svg" width="400" alt="The Risk Assessment view: the game's Fatigue icons, then the same column as coloured numbers">
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <b>Merged technicals</b><br>
      Technical and Set Pieces as one alphabetical list in the player profile and the hover tooltip. Goalkeepers keep the game's view.<br><br>
      <img src="docs/release/images/readme/grid-merged.svg" width="400" alt="A player's Technical list as the game shows it, then the same list with the Set Pieces attributes merged in alphabetically">
    </td>
    <td width="50%" valign="top">
      <b>Match tiles</b><br>
      The coloured Condition % in place of the condition icon in the live match squad bar, expanded and collapsed.<br><br>
      <img src="docs/release/images/readme/grid-match-tiles.svg" width="400" alt="The match squad bar: the game's condition icons, then the coloured Condition %">
    </td>
  </tr>
  <tr>
    <td colspan="2" valign="top">
      <b>Team fixtures</b><br>
      A small box next to the badge in the game's top bar, with the next match of your reserve team and your top two youth teams. Each team has a row with the opponent, home, away or neutral, the date and the days to go. A team with nothing left to play says "No upcoming fixtures", and you get a dash where the game hasn't given a text yet. When the bar is short of room, T7UI leaves out the date first, then the days, then the last rows. The first team isn't in it, because the game's own date box already shows its next match. B teams aren't in it either.<br><br>
      <img src="docs/release/images/readme/grid-team-fixtures.svg" width="800" alt="The right part of the game's top bar, then the same bar with a box next to the T7UI badge: the under 21s and under 18s, each with its next opponent, the date and the days to go">
    </td>
  </tr>
</table>

There's a switch for every feature and for every screen. Team fixtures has just the one. Colours follow the game's own bands unless you set your own. See [Settings](docs/settings.md).

If a feature keeps failing, it switches itself off and the game carries on. The health badge shows how many features work, and a click on it shows why one is off. See [The health badge and game patches](docs/health-badge.md).

## Where it works

| | |
| --- | --- |
| Windows | 64-bit only. No Mac |
| FM27 on Game Pass | 27.2.1, tested |
| FM27 on Steam or Epic | Should work, not tested yet |
| BepInEx | 6 IL2CPP be.793. This version isn't tested on any other build |
| Game language | Any, since T7UI reads the game's data and not the words on screen. Tested in English, with a short check of the squad tables and the team fixtures box in Arabic |

BepInEx brings its own .NET runtime, so you don't need to install .NET.

## Known issues

- Early in a match, before the game shows the players' body-language faces, the rating in an expanded squad bar tile covers the % of the Condition number. It reads properly once the faces show.
- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- Mapped from the game's screens but not checked in game yet: the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals). If one of them looks wrong, please report it.
- In the team fixtures box, home or away can be a dash for a moment after you press Continue, and for longer on holiday. The game is late with that value, and T7UI waits until it fits the match. Right when a team moves on to its next match, the row can still show the last match's word for up to about a second. On neutral ground the dash also stays while the opponent has another match to play first, and the row can say (Home) or (Away) for a while if the late value happens to fit.
- After a team's last match of the season, its row shows a wrong number of days for about a second, then a dash. When another match follows, the days can change about a second before the opponent does.
- In Arabic the top bar has less room. When I tried it, the box showed only the teams and their opponents, without the date and the days.
- In 1.0.0-beta.3 the rows could lose their opponents, and the box went with them. T7UI now asks the game for the names again, but they never went missing while I was testing, so I couldn't test that fix. If an opponent stays a dash for you, please report it.
- Not checked in game yet for team fixtures: a club with a separate reserve team, which should get three rows (I've only seen three on a test build), a youth team's match on neutral ground, and moving to another club. If the box looks wrong for your club, please report it.

## Settings

The first start writes `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg`. Edit it while the game runs and your change applies when you save. [Settings](docs/settings.md) explains every key.

## Reporting a problem

1. Open a GitHub issue with the [bug report form](https://github.com/T7SEN/fm-t7ui/issues/new?template=bug-report.yml) ([form source](.github/ISSUE_TEMPLATE/bug-report.yml)).
2. Paste the text from the health panel's **Copy** button.
3. Attach `<game folder>\BepInEx\LogOutput.log` and your self-check file from `<game folder>\BepInEx\T7UI\`.
4. If asked, set `DebugLog = true`, repeat what went wrong, and attach the new `LogOutput.log`.

## Uninstall

1. Close FM27.
2. Delete `<game folder>\BepInEx\plugins\T7UI\`.
3. Optional: delete `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg` and `<game folder>\BepInEx\T7UI\`.

To remove BepInEx as well, see [Uninstall in the BepInEx guide](docs/bepinex-guide.md#7-uninstall).

## More

- [Settings](docs/settings.md): every key, including your own colours and the per-screen switches.
- [The health badge and game patches](docs/health-badge.md): what the badge and panel show, and what happens after a game update.
- [BepInEx guide](docs/bepinex-guide.md): installing BepInEx from scratch.
- [Building T7UI](docs/building.md): build from source and the repository layout.

## Credits

Inspired by K-roll93's skin.

## Licence

GPL-3.0-only. Every source file carries the SPDX header `GPL-3.0-only`. See [LICENSE](LICENSE).
