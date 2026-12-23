# Pictures for 1.0.0-beta.4, 2026-12-23

New shots of the two pictures that show the team fixtures box or the version: 08, team fixtures, and 07, the health badge. T7SEN ran six short steps in one game session and took the screenshots (lossless PNG, 1920×1080).

Build: 1.0.0-beta.4 on top of commit efffc57, with only the version number changed in the code. FM27 27.2.1+2536568 (Game Pass 0.9.2701.0), BepInEx 6.0.0-be.793, next to ManagerLife 1.1.10, Ewige Tabelle 4.1.2, FM Manager Photo 1.0.4 and Heffem Academy Manager 1.3.15. Save: `t7ui-test.fm` (Arsenal, 8 August 2026), not saved.

## What was on screen

| Step | What it showed |
| --- | --- |
| 1. Portal, T7UI on | "U21 COV U21s (Away) Wed 12th Aug In 4 days" over "U18 TOT U18s (Away) Sat 15th Aug In 7 days", badge `T7UI ✓ 5/5` |
| 2. `General.Enabled = false`, live | No box and no badge. Back on, both rows returned (log) |
| 3. Squad, Risk Assessment view | Condition, Match Sharpness and Fatigue as coloured numbers, an injured player with the game's icon |
| 4. An outfield player's profile | Technical and Set Pieces as one alphabetical list of 14 |
| 5. A friendly, about five minutes in | The Condition % on ten tiles of the expanded squad bar, next to the rating and the face, and the game's injury icon on the eleventh |
| 6. Portal after the match, panel open | All six rows OK, badge `T7UI ✓ 5/5`, both rows in the box |

Steps 3 to 5 are there because the panel says OK only for a feature that has been on screen. The values were not compared with another source. The log holds no T7UI warning or error and no exception.

The dates read "Wed 12th Aug" here and "Wed Aug 12th" in the 1.0.0-beta.3 picture. The game's date order has been day first since the language test of the [beta.4 round](2026-12-23-team-fixtures-beta4-ingame.md).

## The files

| File | Size | Pixels | Made from |
| --- | --- | --- | --- |
| `docs/release/images/08-team-fixtures.png` | 43,500 bytes | 912×244 | Steps 2 and 1, the same 880×62 part of the top bar at 1:1 |
| `docs/release/images/readme/grid-team-fixtures.svg` | 53,336 bytes | 824×114 | 800 pixels of that cut, from just before the box to the date box |
| `docs/release/images/07-health-badge.png` | 78,780 bytes | 535×643 | Step 6: the badge (97×50) and the panel (503×473) at 1:1 |

Both halves of 08 come from one session this time, one right after the other, so they follow D-071 again. Apart from the box and the badge, the two halves are the same pixels.

Private data check: the pictures show the game's bar and T7UI's panel, with no path and no name of a person. The PNGs hold no text or time data, and the frame rate overlay is outside the cuts.

## Afterwards

The 1.0.0-beta.3 release went back in, its DLLs byte for byte the ones in the release zip, with the settings file, the self-check report and the other plugins' data from before the session.
