# Release check for 1.0.0-beta.3, 2026-12-22

Machine: Windows 11, .NET SDK 10.0.405, repo root, commit b822f10 (main, 8 commits ahead of the remote). FM27 was closed and nothing was copied into the install. I read its log once, for the plugin list. These are the checks run before every release, modelled on the beta.2 one (2026-12-09-release-check.md). One failed: the BepInEx guide called be.793 the newest build, and it no longer is. The fix is below, and the rerun passed.

## Gate

- `dotnet build -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors.
- `dotnet format --verify-no-changes`: exit 0.
- `dotnet test -c Release`: 1277 of 1277 passed. The test command in docs/building.md gives the same count.
- `tools/check-boundary.ps1`: passed on PowerShell 7 and Windows PowerShell 5.1 (0 declared references, 6 framework assembly references).
- `git status --short` after the gate: empty.

Result: passed.

## Placeholders in shipped content

`git grep -n -I -i -E '\[(FILL|CONFIRM)\]'` over README.md, docs/settings.md, docs/health-badge.md, docs/building.md, docs/bepinex-guide.md, docs/release/, .github/ISSUE_TEMPLATE/ and src/: 1 line, `docs/release/beta-notes.md` line 9, `Released: [FILL]`. That is the release date, filled on release day (D-072).

Result: passed, with that one placeholder.

## Version, tested builds and badges

- `1.0.0-beta.3` in `Directory.Build.props`, `src/T7UI/Plugin.cs`, the README's status and load lines, the guide's load line, the issue form's panel text and version placeholders, the listing's version box and status line, and the beta notes heading.
- The README's fixed badges say FM27 27.2.1 and BepInEx be.793, the builds this release was tested on. The release badge reads the newest GitHub release, so it says beta.2 until beta.3 is out.
- Mentions of 27.2.0, beta.1 and beta.2 that are left in the player texts are there on purpose: the game's own staff numbers came with 27.2.0, the beta.3 notes say what was last checked on 27.2.0, and the older sections of the beta notes describe their own releases.
- Settings: the keys the code writes (General 2, Features 6, Screens 5, Colours 6, Badge 2, Dev 5) are the ones in docs/settings.md. `SimulateMissingAnchors` lists the same five feature ids in the code and on that page. Every badge example for beta.3 counts to five.

Result: passed.

## Hygiene scans

- Trace scan, every file: 331 text files, 7 binary files skipped, 1 hit, the release date placeholder.
- Voice scan, every file: 327 text files, 0 hits, 0 to review.
- Git log message scan: 105 commit messages, 0 hits.
- `git ls-files` check: 338 tracked paths, 0 untracked, 0 hits.
- Private pattern scan: every tracked file and the git log (105 commits), 0 hits.
- The 7 skipped files are the PNG pictures 03 to 08 and the share card. Each holds only IHDR, IDAT and IEND chunks, with no text, time or Exif chunk. The 12 PNGs inside the README's SVG pictures are the same.
- Picture 07 shows `T7UI ✓ 5/5`, six lines OK and the copy block on 1.0.0-beta.3 and 27.2.1. Picture 08 shows the top bar without and with the team fixtures box. The share card still shows the Squad and Risk Assessment rows from beta.2. None of the three shows a path or an account name.

Result: passed.

## Texts and links

The README, settings, health badge and building pages, the guide, the listing, the beta.3 notes, the zip's readme and the issue form were read again against the writing rules, then searched for the banned openers, closers and fillers: 0 hits. The log, panel and settings texts added since beta.2 were read too.

- Relative links and heading anchors in the README and the pages in docs/, docs/release/ and docs/results/ (60 pages, 276 links): 0 broken.
- External links: 15 of 16 answered 200. The sortitoutsi page refuses a plain request (403), so it was opened in a browser: it is up, with the current title. The settings link in the listing opens the old settings page until main is pushed, so the push comes before the listing goes up.
- The BepInEx builds page lists be.794, built 2026-12-18. The guide said "be.793, the newest bleeding-edge build". The guide and the README also said only older builds are untested.

Result: failed on the BepInEx lines; fixed.

## The fix

Four lines of text changed. The guide now calls be.793 the build T7UI is tested with, says newer builds are listed above it on the builds page, and says this version is not tested on any other build. The README's table says the same. T7UI stays on be.793 (D-068), and be.794 was not tried. The guide's direct link to be.793 still answers.

## Release build

`dotnet build src/T7UI/T7UI.csproj -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors. Output in `src/T7UI/bin/Release/net6.0/`:

| File | Bytes | File version | Product version |
| --- | --- | --- | --- |
| T7UI.dll | 212992 | 1.0.0.0 | 1.0.0-beta.3+b822f1098c1827dc753a9c9319f001abe84bc878 |
| T7UI.Core.dll | 116224 | 1.0.0.0 | 1.0.0-beta.3+b822f1098c1827dc753a9c9319f001abe84bc878 |

The two `.pdb` files and `T7UI.deps.json` are there too and never ship. No interop or game assembly is in the output.

Result: passed.

## Plugin zip file list

A trial zip in a temporary folder, built with the same lines as the beta.2 zip:

| Entry | Bytes | Same bytes as its source |
| --- | --- | --- |
| T7UI/T7UI.dll | 212992 | yes |
| T7UI/T7UI.Core.dll | 116224 | yes |
| LICENSE | 35149 | yes |
| README.txt (from docs/release/plugin-readme.txt) | 1519 | yes |

Trial zip: 156266 bytes, SHA-256 `9CFC321178569FF10A4D5F625FF8C9798DEA7E2A27DE0A33460BC12315573B3D`. The release zip comes from the release commit, so its DLLs carry that commit's hash and its size and hash will differ.

Result: passed.

## Rerun after the fix

On the work tree, b822f10 plus the four lines and this record:

- Gate: build 0 warnings, 0 errors; format exit 0; 1277 of 1277 tests; boundary passed on PowerShell 7 and 5.1.
- Placeholders in shipped content: 1, the release date.
- Trace scan, every file: 332 text files, 1 hit, the same placeholder. Voice scan: 328 files, 0 hits. Git log scan: 105 messages, 0 hits. `git ls-files` check: 339 paths (338 tracked, 1 untracked, this file), 0 hits. Private pattern scan: 0 hits.

Result: passed, with the one placeholder. The fix changed no code and no file in the plugin zip, so the trial zip was not made again. The gate built both DLLs again, and they are byte for byte the ones in it. No page was rendered again either: only words changed in four plain lines. Nothing was run in game. The check runs once more on the commit before the release.

## Rerun on the commit

I ran the check again on 89265d8, the second of the two commits. Gate: build 0 warnings, 0 errors; format exit 0; 1277 of 1277 tests passed; boundary passed on PowerShell 7 and 5.1. Placeholders in shipped content: 1, the beta notes' release date. Trace scan, every file: 332 text files, 1 hit, the same one. Voice scan: 328 files, 0 hits. Git log scan: 107 messages, 0 hits. `git ls-files` check: 339 paths, 0 hits. Private pattern scan: 0 hits. Release build: `T7UI.dll` 212992 bytes and `T7UI.Core.dll` 116224 bytes, product version `1.0.0-beta.3+89265d8...`. The trial zip (156251 bytes) has the four planned entries, each byte for byte its source.

I also unpacked the source archive of the commit (339 files) in an empty folder. It restores with the lock files, builds with 0 warnings and passes all 1277 tests. The README and the guide, rendered at 1280 and 375 px, have no overflow and no missing picture.

Result: passed. The release files come from the commit that fills in the date, so they carry that commit's hash.
