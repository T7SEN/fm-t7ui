# Release check, 2026-11-29

Machine: Windows 11, .NET SDK 10.0.404, repo root, commit 1f4ccbb (main, equal to the remote). Game install read for references only: FM27 27.1.1+2511875 (Game Pass 0.9.2562.0), BepInEx 6.0.0-be.793+dbc82f0. The checks run before any release, in order. First run: failed, the release stopped; every hit is listed below with its fix. Rerun after the fixes: passed (at the end).

## Gate

- `dotnet build -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors.
- `dotnet format --verify-no-changes`: exit 0.
- `dotnet test -c Release`: 1468 of 1468 passed.
- `tools/check-boundary.ps1`: passed on PowerShell 7 and Windows PowerShell 5.1 (0 declared references, 6 framework assembly references).
- `git status --short` after the gate: empty.

Result: passed.

## Placeholders in shipped content

`git grep -n -I -i -E '\[(FILL|CONFIRM)\]'` over README.md, docs/bepinex-guide.md, docs/release/, .github/ISSUE_TEMPLATE/ and src/: 20 lines. None in the issue form or in the code, so the settings comments are clean.

| File and line | Placeholder | Fix |
| --- | --- | --- |
| README.md 7 | Version `[FILL]` | 1.0.0-beta.1, the version already chosen, written in the same change that sets the code's version (see Version below) |
| README.md 84 | Link to the release page `[FILL]` | A link to the repository's releases page, which works once the repository is public and the release exists |
| README.md 222 | `[CONFIRM]` on "the first start after a game update can be slow again" | The rebuild is confirmed by the tested install's `BepInEx.cfg`: `UpdateInteropAssemblies = true`, described as generating the interop assemblies again "when they are outdated", after a game or BepInEx update. No start time was ever measured, so the line says that the first start rebuilds them, without "slow", and the placeholder goes |
| README.md 227 | Second known issue `[FILL]` | The line the listing and the beta notes already carry: the screens mapped but not checked in game yet |
| docs/bepinex-guide.md 45 | `[CONFIRM]` on what Game Pass players set in the Xbox app to copy files into the game folder | A fact only a Game Pass install can give: the setting used on the test machine, or the sentence comes out |
| docs/bepinex-guide.md 46 | Steam path `[CONFIRM]` | Steam's own help page or an early Steam user; until then the guide names no exact path |
| docs/bepinex-guide.md 47 | Epic default path `[CONFIRM]` | Epic's own help page or an early Epic user; until then the guide names no exact path |
| docs/bepinex-guide.md 61 | Whether `winhttp.dll` starts BepInEx on Game Pass `[CONFIRM]` | A start on a Game Pass install with the zip's name, or the guide tells Game Pass players to use `version.dll`, the name on the tested install |
| docs/bepinex-guide.md 78 | Whether renaming to `version.dll` fixes a Game Pass install that does not start BepInEx `[CONFIRM]` | Settled with line 61 |
| docs/bepinex-guide.md 119 | Uninstall list `[CONFIRM]` | Checked against the be.793 zip: its top level is `.doorstop_version`, `BepInEx/`, `changelog.txt`, `doorstop_config.ini`, `dotnet/` and `winhttp.dll`. The list misses `changelog.txt`; with it added the list matches the zip and the placeholder goes |
| docs/release/beta-notes.md 9 | Release date `[FILL]` | Filled on the day the repository goes public |
| docs/release/listing.md 6, 7 | sortitoutsi and FM Scout page links `[FILL]` | They exist only after the uploads. These two lines sit above the text that is pasted to the sites, so they can say "added after the upload" until then |
| docs/release/listing.md 24, 28, 32, 36, 40, 44 | Before and after screenshots `[FILL]` | The six pictures exist (docs/release/images/01 to 06); each line names its picture for the site's image upload |
| docs/release/listing.md 48 | Badge and panel screenshot `[FILL]` | Taken during the live checks of the release build, as planned with the screenshots |

Result: failed.

## Hygiene scans

- Trace scan, every file: 362 text files, 7 binary files skipped, 20 hits, every one a placeholder from the table above. No other word and no file name hit. The 7 skipped files are the PNG pictures in docs/release/images/; each holds only the IHDR, IDAT and IEND chunks, with no text, time or Exif chunk, so the skip hides nothing.
- Voice scan, every file: 358 text files, 0 hits, 0 to review.
- Git log message scan: 63 commit messages on every branch, 0 hits.
- `git ls-files` check: 369 tracked paths, 0 untracked, 0 hits.
- Private pattern scan: every tracked file and the full git log with its diffs, 0 hits.

Result: the trace scan failed on the placeholders only; the other four passed.

## Release build

`dotnet build src/T7UI/T7UI.csproj -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors. Output in `src/T7UI/bin/Release/net6.0/`:

| File | Bytes | File version | Product version |
| --- | --- | --- | --- |
| T7UI.dll | 247808 | 0.0.1.0 | 0.0.1+1f4ccbbf053f20dc9d68f7af89d741c8f7f8d300 |
| T7UI.Core.dll | 134656 | 0.0.1.0 | 0.0.1+1f4ccbbf053f20dc9d68f7af89d741c8f7f8d300 |

Also there and never shipped: the two `.pdb` files and `T7UI.deps.json`. No interop or game assembly is copied to the output.

### Version

The build says 0.0.1; the release is 1.0.0-beta.1. The version is set in two places, `Directory.Build.props` (`<Version>`) and `src/T7UI/Plugin.cs` (the `Version` constant passed to `BepInPlugin`), and both change together. The be.793 `BepInEx.Core.dll` (read 2026-11-29) parses the `BepInPlugin` version with `SemanticVersioning.Version.TryParse`, so `1.0.0-beta.1` is accepted as it is. The new version also makes the next start write the self-check report again (D-064, D-070).

Result: failed, the release would ship as 0.0.1.

## Plugin zip file list

A trial zip built in a temporary folder from the build above (never in the release folder), entry names with forward slashes:

| Entry | Bytes | Same bytes as its source |
| --- | --- | --- |
| T7UI/T7UI.dll | 247808 | yes |
| T7UI/T7UI.Core.dll | 134656 | yes |
| LICENSE | 35149 | yes |
| README.txt (from docs/release/plugin-readme.txt) | 1303 | yes |

Four entries, as REQ-REL-03 asks: the two plugin files, the licence and a short readme; nothing else. Result: passed for the file list; the version inside is 0.0.1 (see Version).

## What stops the release

1. 20 placeholders in shipped content.
2. The version: the code says 0.0.1.
3. The guide's uninstall list leaves out `changelog.txt` from the BepInEx zip.

The source zip command and the plugin zip lines are given only when every check passes.

## Rerun after the fixes

Chosen on 2026-11-29: fix the ten placeholders that need no new fact, set the version now, accept the four release day placeholders by name and write the guide for the tested setup (D-072). The rerun ran on the work tree with these changes on top of 1f4ccbb:

- Version 1.0.0-beta.1 in `Directory.Build.props` and `src/T7UI/Plugin.cs`, the README status line, and the example lines that showed 0.0.1 (the load line in the README and the guide, the panel text and version placeholders in the issue form).
- README: the link to the releases page, the same link the listing uses; the interop rebuild after a game update, from `BepInEx.cfg`, without a claim about speed; the second known issue, word for word from the listing.
- Listing: the six before and after pictures, the README's own picture lines, and a note to upload them where a pasted copy does not carry them.
- Guide: Game Pass players rename `winhttp.dll` to `version.dll` before the first start; Steam and Epic name the folder the launcher installed the game into; the Xbox app line and the old fallback paragraph are gone; the uninstall list adds `changelog.txt`.

Results:

- Gate: build 0 warnings, 0 errors; format exit 0; 1468 of 1468 tests passed; boundary passed on PowerShell 7 and 5.1.
- Placeholders in shipped content: 4, exactly the ones D-072 accepts (beta notes line 9, listing lines 6, 7 and 49).
- Trace scan, every file: 363 text files, 4 hits, the same four placeholders. Voice scan: 359 files, 0 hits. Git log scan: 63 messages, 0 hits. `git ls-files` check: 370 paths (369 tracked, 1 untracked, this file), 0 hits. Private pattern scan: 0 hits.
- Release build: `T7UI.dll` 247808 bytes and `T7UI.Core.dll` 134656 bytes, file version 1.0.0.0, product version `1.0.0-beta.1+1f4ccbb...`. The hash is the commit under the work tree, so the files for the release are built again from the release commit.
- Trial zip: the same four entries, each byte for byte its source.
- Rendered preview of the README, the listing and the guide at 1280 and 375 px: no page wider than the window; every picture loads and fits (343 px wide at 375); code blocks scroll inside themselves; links 21 px per line. The preview breaks long words as GitHub's renderer does; without that, two older long lines (the guide's bare download link and the settings file path in inline code) widen the page at 375 px.

Result: passed, with the four placeholders D-072 accepts. Before the release: the commit, then this check once more on that commit.

## Whole repository review

Asked for on 2026-11-29 before the commit: every tracked file and the new results file read again for anything missing, wrong or left unfilled. Mechanical checks over every file, then a line by line read of the shipped texts, then a read of every source file, test, tool, build file and record, each finding checked against the code or the records before a change.

Mechanical checks:

- Placeholders: only the four that D-072 accepts are left; every other hit is a dated record quoting an earlier scan, or a code word such as `IsNullOrEmpty`.
- Links: every relative link, picture and heading anchor in the Markdown, YAML and text files resolves. Both builds.bepinex.dev addresses answer, and the zip's length equals the tested be.793 zip.
- Decisions D-001 to D-072 run with no gap; every decision and requirement id cited exists.
- No American spelling in prose, no doubled word, no stray control character, and the SPDX line in all 303 source and build files. A common misspellings list found nothing real.
- The README's settings tables match the code: keys, sections, defaults, the four value scales, the threshold rules and the KRoll93Style colours. The issue form's upload fields match GitHub's form schema.

Fixed:

- Guide: step 4.2 still said not to rename any file while the Game Pass note after it renames one.
- Code comments that disagreed with the code beside them (the Tactics table kind, the squad text paths for both Morale kinds, the full header pairs, the switch change kinds, the match tile rule's input, the on-screen check's timing, the squad colour generation, the missing cell line, which is a debug line, and a profile path check), comments that named a removed layout or a removed proof, decision numbers cited wrongly (D-032 for the value rule, D-051 item 1, D-054, D-025), stale versions in examples (be.793, 1.0.0-beta.1, Il2CppInterop 1.5.3, checked in its wrapper code), and comments that named notes kept outside the repository (recon file names and lines, dump ids, a handbook rule label), as D-067 item 13 asks.
- Test names: one that said the opposite of its assert, two that left out part of what they check; five test traits that named the wrong requirement; two test comments.
- Tools and build files: the deploy script's default folder, a hard to read sentence in the boundary check, one American spelling in `.editorconfig`.
- Records: two swapped step numbers in the M0 plan, a doubled clause and a wrong word in the decisions, marks for the D-062 and D-071 text that later decisions replaced, an open point in D-068 that the pin refresh answered, the staff column names in the design, a test log row linking outside the results folder, and five unclear or contradicting lines in the results files.

Left as they are: two quotations of the owner's own words in the decisions keep their spelling, and `tools/recon/requirements.txt` keeps no SPDX line (D-067 item 10). Not changed because the record cannot settle it: 2026-11-28-frames-match.md gives six worst frames for four switches.

Open at the end of the review: five log line builders write a plural after a count of 1 (for example "over 1 frames", "1 steps failed", "1 squad bar lists", "1 pairs", "3 headers in 1 tables", "1 full headers restored"). Fixed afterwards; see the next section.

After the fixes: build 0 warnings, 0 errors; format exit 0; 1468 of 1468 tests passed; boundary passed on PowerShell 7 and 5.1; placeholders 4, the accepted ones; trace scan 4 hits, the same; voice, git log, ls-files and private scans 0 hits; no broken link and no stray control character.

## Plurals after a count of 1

Asked for on 2026-11-29 after the review: every log line with a count writes the singular when the count is 1. A scan of every format string and interpolated line in `src/` found more such places than the five builders named above, in Core and in lines the plugin builds itself.

Fixed:

- `LogText` gains three helpers, tested in Core: a count and its noun written the same in every culture ("1 cell", "0 cells"), the same for a noun with an irregular plural ("1 property", "4 properties"), and a choice between the words that follow a count, such as "was" and "were".
- The seven Core line builders use them: FrameWindow, MatchTileLines, MergedLines, SquadHeaderLines, SquadScreenLines, StaffFilterLines and StaffCellLines. Verbs and pronouns after a count agree with it, for example "1 inserted text was still unbound at the periodic check while its tile's icon was bound; T7UI binds it at the next frame step".
- Fourteen lines the plugin builds itself use them too: the squad cell engine's switch-on, switch-off, walk and colour lines, its two could-not-set lines and its three debug facts; the staff cell engine's could-not-set line and its two debug facts; the match tile colour line; and the UI dump line.
- Tests: 18 new (10 for the helpers, 8 for the builders, the plural kept for other counts included); eight older tests expected the plural after a count of 1 and now expect the singular.

Left as they are: lines that print a fixed limit (16 to 16384 in the code) or a fixed wait (300 frames or more) never print 1; the merged rows line prints the two list sizes as a sum ("12 + 4 rows"). The screenshots record (2026-11-29-screenshots.md) quotes two lines as the earlier build wrote them and keeps their words.

Results: build 0 warnings, 0 errors; format exit 0; 1486 of 1486 tests passed; boundary passed on PowerShell 7 and 5.1; trace scan 4 hits, the accepted placeholders; voice, git log, ls-files and private scans 0 hits. Not checked in game: the change is log text only, but the release build now differs from the build checked in game in more than its version.

## Rerun on the commit

On 2026-11-29 on a5ff4b0, the last of the five commits. Gate: build 0 warnings, 0 errors; format exit 0; 1486 of 1486 tests passed; boundary passed on PowerShell 7 and 5.1. Placeholders in shipped content: 4, the ones D-072 accepts. Trace scan, every file: 363 text files, 4 hits, the same four. Voice scan: 359 files, 0 hits. Git log scan: 68 messages, 0 hits. `git ls-files` check: 370 paths, 0 hits. Private pattern scan: 0 hits. Release build: `T7UI.dll` 248320 bytes and `T7UI.Core.dll` 134656 bytes, file version 1.0.0.0, product version `1.0.0-beta.1+a5ff4b0...`. Trial zip from the plugin zip lines: the four planned entries, each byte for byte its source. Result: passed, with the four placeholders D-072 accepts. The release files are built from the later docs commit that fills the release date, so they carry that commit's hash.
