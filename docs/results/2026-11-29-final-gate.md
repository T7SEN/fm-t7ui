# Final gate, 2026-11-29

Machine: Windows 11, .NET SDK 10.0.404, repo root. Game install read for references only: FM27 27.1.1+2511875 (Game Pass 0.9.2562.0), BepInEx 6.0.0-be.755. The whole solution, after P0 to P7.

## Run 1 (before any change, on the P7 commit), 03:22

- `dotnet build -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors.
- `dotnet format --verify-no-changes`: exit 0.
- `dotnet test -c Release`: 1440 of 1440 passed.
- `tools/check-boundary.ps1`: passed on PowerShell 7 and Windows PowerShell 5.1.
- Trace scan, every file: 27 hits, every one a `[FILL]` or `[CONFIRM]` placeholder in the README, the BepInEx guide and the two release drafts. Voice, private, ls-files and git log scans: 0 hits.

## Review

One review of every file built in P0 to P7, split by area (staff, squad, match tiles, merged technicals, framework, Core, build and tools, shipped docs, record docs, and one sweep across all engines). 41 findings; each was checked against the code or the docs before any change. The majors:

- The `morale` column (icon and word) made a text of a kind the squad value guard had no log slot for, so its first bind would have thrown and three binds would have stopped squad-condition. No in-game round had opened a view with that column.
- A stopped staff frame step or staff tool never reached health, so the badge could show OK while live switches no longer reached the staff cells.
- After the fail-safe stopped staff-numbers, a profile or scout cell the restore walk could not reach kept its number at its next bind, with no value guard.
- When the staff cell book reached its loose cell limit it forgot the cells still on screen.

The minors and nits: a stopped full headers frame step left the headers active, a dropdown walk on every bind, a match list lost without its detach event never let go, a false "language changed" line in every session, a boundary check that missed some game assemblies, a culture test that could not fail, no test for the manifest's DTD refusal, the SPDX line missing from the build files, statements in the README, guide, beta notes and plugin readme that went beyond the test log, test log rows with the wrong evidence or wording, replaced decisions not marked, and comments and docs naming internal notes. All were fixed (D-067), apart from three left on purpose:

| Finding | Why it stays |
| --- | --- |
| A remembered "not a scout cell" pointer can be reused by a new scout assignment cell | The cell then keeps the game's word, never a wrong number; keeping the elements alive to stop the reuse would hold closed screens in memory |
| Squad table cells destroyed while their table stays on screen are not forgotten | Needs in-game evidence first (the counts line across view switches without leaving the screen); no wrong value can show |
| The debug symbols' source link record keeps the local repository path | Debug symbols are never shipped; the plugin files hold only repository-relative paths |

Sources read for the doc fixes: `BepInEx\config\BepInEx.cfg` of the tested install (the `UnityBaseLibrariesSource` setting and its description: the first start downloads Unity's base libraries from unity.bepinex.dev unless the file is already in `unity-libs`), and the BepInEx page "Running games on Steam" (docs.bepinex.dev, read 2026-11-29: Linux, macOS and Proton only, no setting for Windows).

## Run 2 (after every fix and T7SEN's answers), 04:07

- Build: 0 warnings, 0 errors. Format: exit 0. Tests: 1438 of 1438 (9 new; 11 removed with the proof helpers). Boundary: passed on both, with the new rule that the built Core may reference only .NET framework assemblies.
- Trace scan: 23 hits, every one a placeholder. Voice, private, ls-files and git log scans: 0 hits.

## In game

The final round found the game's Morale icon still showing in the icon-plus-word Morale column; fixed (D-067 item 14), then the round passed on the fixed build (2026-11-29-final-ingame.md).

## Run 3 (after the Morale icon fix and the round's records), 04:57

- Build: 0 warnings, 0 errors. Format: exit 0. Tests: 1438 of 1438. Boundary: passed on both.
- The built `T7UI.dll` and `T7UI.Core.dll` are byte for byte the files the final round ran.
- Trace scan, every file: 23 hits, every one a placeholder. Voice, private, ls-files and git log scans: 0 hits.

## Placeholders left in shipped content

23 lines, each a fact that only the release steps can give:

| File | Lines | What is missing |
| --- | --- | --- |
| README.md | 5 | The version, the screenshots, the release link, whether the first start after a game patch is slow again, more known issues |
| docs/bepinex-guide.md | 6 | What Game Pass players set to copy files into the game folder, the Steam and Epic paths, whether `winhttp.dll` starts BepInEx on Game Pass and whether renaming it helps, the uninstall file list |
| docs/release/beta-notes.md | 2 | The version, more known issues |
| docs/release/listing.md | 10 | The two site pages, the screenshots, more known issues |
