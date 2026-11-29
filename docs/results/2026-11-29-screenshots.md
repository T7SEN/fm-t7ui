# Before and after screenshots, 2026-11-29

Machine: T7SEN's PC (RTX 4060 Ti), Windows 11, 1920×1080, FM27 Text Scaling Normal. FM27 Game Pass 0.9.2562.0 (27.1.1+2511875), BepInEx 6.0.0-be.793. T7UI 0.0.1, a Release build of commit 3ad8575 deployed with `tools/deploy-dev.ps1` while the game was closed (the installed `T7UI.dll` and `T7UI.Core.dll` matched the build byte for byte). Test save only, in-game date 8 Aug 2026, the day of a match against Athletic Club. Settings at their defaults (preset Game). ManagerLife and Ewige Tabelle loaded. Requirement ID: REQ-DOC-06.

## Method

- One pair per feature: the same screen at the same moment, with T7UI switched off and on through `General.Enabled` in `t7sen.fm27.ui.cfg`, edited between shots while the game ran. The game was started with T7UI on, so every switch was a live change of a running session (decision D-071).
- Each shot is a Windows screenshot (lossless PNG) of the whole 1920×1080 screen. The pictures in `docs/release/images/` are cut from them at 1:1 pixels, with a "Without T7UI" and a "With T7UI" label; nothing inside a cut was changed.
- One club's staff in the test data have edited values (docs/plans/m0.md, item 4). No member of that club's staff appears in any shot; the staff profile is a free agent and the player profile is a player at another club. The Squad and match pictures show the save's own squad, whose values are not edited.

## Pairs

| Pair | Screen | Switch applied live (log) |
| --- | --- | --- |
| 01 Staff numbers | A free agent head coach's profile (coaching, mental and knowledge attributes) | Off: `staff-numbers switched off live`, 34 profile texts back to the game's words |
| 02 Staff search numbers | Recruitment, Staff Recruitment, Coaching view, the first rows by name | On: `staff-search switched on live: 594 table cell visits` |
| 03 Squad condition | Squad, Selection Info view | Off: `squad-condition switched off live: 156 cell visits, 78 texts removed`; full headers: 3 headers back to the game's text |
| 04 Jadedness | Squad, Risk Assessment view | On: `jadedness switched on live: 52 cell visits, 26 texts added` |
| 05 Merged technicals | An outfield player's profile at another club | Off: `merged-technicals switched off live: 1 pairs back to the game's two lists` |
| 06 Match tiles | The live match squad bar, expanded, paused at 60:04 | On: `match-tiles switched on live: 1 squad bar lists, 11 tiles seen, 11 texts added, 11 bound at once` |

Every word in the "without" shots of pairs 01 and 02 matches the band of the number in the "with" shot (for example 18 Outstanding, 20 Elite, 15 Very Good, 14 Good, 1 Unsuited). In pairs 03 and 04 the Selection Info and Risk Assessment columns are narrow, so the game cuts the full headers to "Conditi..." and "Match ..." and longer Morale words to their first letters with "...". The log had no T7UI warning or error in the session, and the settings file ended equal to its copy from before the round.

## Private data check

- Metadata: the screenshots held only the PNG chunks IHDR, IDAT, IEND, gAMA, pHYs and sRGB (no text, time or EXIF chunks). The pictures in the repo hold only IHDR, IDAT and IEND.
- Content: no file path, no Windows taskbar or notification and no real name in any shot. Every full shot shows Ewige Tabelle's "MODS" button in the bottom left corner; none of the cut pictures includes it.

## Share image

`docs/release/images/share-card.png`: 1280×640 PNG, 138 KB, chunks IHDR, IDAT and IEND only. It shows four rows of pair 01 and four rows of pair 03 at 1:1, without and with T7UI, under the T7UI name and the pitch.

- Brand: T7SEN's own files. The T7 mark is one vector shape; the card uses the purple version, drawn from its shape, its gradient (#ef4444, #a855f7, #3b82f6) and its glow. The background is #111114, the dark version's colour.
- Contrast on #111114: white text 18.85:1, the grey pitch line 11.27:1, the #a855f7 label 4.76:1.
- Text in Segoe UI. Microsoft's font redistribution FAQ (page dated 2024-11-19, read 2026-11-29) allows graphic files such as PNGs made with Windows fonts, for a logo or a banner, without the font file.
- GitHub's social preview page (read 2026-11-29): 1280×640 for best display, under 1 MB, PNG, JPG or GIF; shown only from a public repository.

## Preview

The README's Before and after section rendered from Markdown to HTML offline (images at most the page width, as on GitHub) and opened in a browser.

- 1280×800: the page is 1265 px wide; no element ends past the window. All six pictures load; five show at 948 px (pair 02 at 55% of its size, so its cells are small until the picture is opened), pair 05 at its own 690 px.
- 375×812: the page is 375 px wide; no element ends past the window. Every picture shows at 343 px wide.
