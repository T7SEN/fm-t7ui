# Pictures for 1.0.0-beta.3, 2026-12-22

Two pictures: 08, team fixtures, from screenshots that already existed, and 07, the health badge, from a new session in the game.

## Picture 08, team fixtures

The picture is cut from two lossless 1920×1080 screenshots T7SEN took during the [team fixtures box round](2026-12-22-team-fixtures-block-ingame.md) and its recheck, on FM27 27.2.1+2536568 with the test save.

| Half | Taken | T7UI |
| --- | --- | --- |
| Without T7UI | Step 4 of the round, build 1 | `General.Enabled = false`, so no box and no badge |
| With T7UI | The recheck, build 2 | On, with both rows and `T7UI ✓ 5/5` |

Both show Friendly → Fixtures on Saturday 8 August 2026. The cut is the right part of the top bar, 880×62 pixels at 1:1, from after the LIFE menu to the end of the game's date box. Apart from the box and the badge, the two halves are the same pixels; the script that makes the picture compares them and stops if they differ.

Both builds read 1.0.0-beta.2. Since build 2 only comments, docs and the version number have changed, and the cut shows no version.

| File | Size | Pixels |
| --- | --- | --- |
| `docs/release/images/08-team-fixtures.png` | 42,055 bytes | 912×244 |
| `docs/release/images/readme/grid-team-fixtures.svg` | 51,252 bytes | 824×114, the last 800 pixels of the same cut |

Private data check: the picture shows only the game's bar, with no path and no manager name. The PNG holds no text or time data, and the overlay with the frame rate is outside the cut.

## Picture 07, the health badge

Shot on 2026-12-22 on a development build of 1.0.0-beta.3 (7112016), with FM27 27.2.1+2536568 (Game Pass 0.9.2701.0), BepInEx 6.0.0-be.793 and the test save ([D-084](../decisions.md)). It is a lossless 1920×1080 capture of the game window, cut at 1:1: the badge (97×50) and the panel (503×473). The file is 535×643 pixels and 78,909 bytes, and holds no text or time data. The panel shows only versions and feature states, with no path and no name.

Each feature's screen was opened before the shot, so the panel could show its real state:

| Screen | What it showed |
| --- | --- |
| Start screen, then the test save loaded | The badge at `T7UI ✓ 5/5` in both places |
| Top bar | The box with the under 21s (Wed Aug 12th) and the under 18s (Sat Aug 15th), before the friendly and again after it |
| Squad table | Condition and Match Sharpness as coloured percentages, the Morale word, an injured player's icon |
| Risk Assessment view | The Fatigue column as coloured numbers, for example -256, -195 and 91 |
| Player tooltip on the Squad screen, and a player's profile | One alphabetical Technical list in both |
| Team selection before the friendly | Condition and Match Sharpness as percentages and the Morale word |
| The friendly, played to the end | The Condition % on every tile of the expanded squad bar, falling and changing colour as the match went on, with the injury icon for the injured player. Now and then a tile showed the game's body language word for a moment, in place of the % and the rating |
| Health panel after the match | All six rows OK, badge `T7UI ✓ 5/5` |

Each screen was only looked at, and the values were not compared with another source. Not looked at: the collapsed squad bar, Jadedness in the team selection, colour overrides, the per-screen switches and saving.

T7UI logged no warning, no error and no disabled feature, and the log holds no exception from any plugin. The game was closed without saving, and the test save is the same file as before (compared by SHA-256). In the settings file only the version in the first line changed, which BepInEx writes itself.
