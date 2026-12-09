# Release check for 1.0.0-beta.2, 2026-12-09

Machine: Windows 11, .NET SDK 10.0.404, repo root, commit 5346cd1 (main, equal to the remote). Game install read for references only: FM27 27.2.0+2531741 (Game Pass 0.9.2667.0), BepInEx 6.0.0-be.793+dbc82f0. The checks run before any release, in order, with the beta.1 check (2026-11-29-release-check.md) as the model. First run: one failure, a line in the issue form; it is fixed below and the rerun passed.

## Gate

- `dotnet build -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors.
- `dotnet format --verify-no-changes`: exit 0.
- `dotnet test -c Release`: 1125 of 1125 passed.
- `tools/check-boundary.ps1`: passed on PowerShell 7 and Windows PowerShell 5.1 (0 declared references, 6 framework assembly references).
- `git status --short` after the gate: empty.

Result: passed.

## Placeholders in shipped content

`git grep -n -I -i -E '\[(FILL|CONFIRM)\]'` over README.md, docs/bepinex-guide.md, docs/release/, .github/ISSUE_TEMPLATE/ and src/: 1 line, `docs/release/beta-notes.md` line 9, `Released: [FILL]`. That is the release date D-072 accepts; it is filled on release day. The FM Scout page link in the listing's header is still waiting for FM Scout's moderator; the line says so in words and holds no placeholder. Nothing in the issue form or in the code, so the settings comments are clean.

Result: passed, with the one placeholder D-072 accepts.

## Version

`1.0.0-beta.2` in `Directory.Build.props` (`<Version>`), `src/T7UI/Plugin.cs` (`Version`), the README status line and load line, the guide's load line, the issue form's panel text and version placeholders, the listing's version box and status line, and the beta notes heading. Nothing still says 0.0.1 or 1.0.0-beta.1 where it should say beta.2; the beta.1 lines left are the staff note ("T7UI 1.0.0-beta.1 had its own staff numbers") and the beta.1 section of the beta notes, both about beta.1 on purpose.

Result: passed.

## Hygiene scans

- Trace scan, every file: 291 text files, 6 binary files skipped, 1 hit, the release date placeholder above. The 6 skipped files are the PNG pictures in docs/release/images/ (03 to 07 and the share card); each holds only the IHDR, IDAT and IEND chunks, with no text, time or Exif chunk, so the skip hides nothing.
- Voice scan, every file: 287 text files, 0 hits, 0 to review.
- Git log message scan: 74 commit messages on every branch, 0 hits.
- `git ls-files` check: 297 tracked paths, 0 untracked, 0 hits.
- Private pattern scan: every tracked file and the full git log with its diffs (74 commits), 0 hits.

Result: passed.

## What the staff removal left behind

D-076 removed the staff numbers, the staff search numbers, `General.Preset`, the Attribute colour pair and the five staff screen switches. Searched for staff, preset, the removed keys and screens, KRoll93Style, `6/6` and the old listing title words in the README, the guide, docs/release/ (listing, beta notes, plugin readme, pictures), the issue form and src/:

- Settings: the keys T7UI binds are General (Enabled, DebugLog), Features (SquadCondition, Jadedness, MergedTechnicals, MatchTiles, HealthBadge), Screens (SquadTable, TacticsTable, PlayerProfile, PlayerTooltip, MatchScreen), the three Colours pairs, Badge and Dev. The README tables list exactly these. No comment T7UI writes into the settings file names a staff screen, a preset or the Attribute colours, and the `SimulateMissingAnchors` comment lists only the four feature ids.
- Staff text: every mention left says that FM27 27.2.0 shows staff numbers itself, with the Preferences option by its name (README line 9, listing line 21, plugin readme lines 8 and 9, beta notes beta.2 section), or that the game's own staff numbers keep the game's colours (README line 151). The beta notes' beta.1 section still describes the staff features, as a record of that release. In src/ the word is only in comments that record the removal.
- Badge counts: every example reads 4/4, 3/4 or 0/4. The badge picture (07) shows `T7UI ✓ 4/4`, five lines OK and the copy block on 1.0.0-beta.2 and 27.2.0.
- Pictures: 01 and 02 (the staff pairs) are gone from docs/release/images/ and nothing links to them; the listing names 03 to 07. The share card shows the Squad table rows (Condition, Match Sharpness, Morale, Fatigue), no staff.
- Title: the listing title is "T7UI – Condition, Sharpness & Jadedness Numbers for FM27", as writing-voice section 2 now fixes it. The old title ("Numeric Staff Attributes") survives only in the sortitoutsi address in the listing's header (line 6), which is the live page's address and is not pasted; the site may change it when the title is edited. The GitHub repository description names no staff numbers.

Result: passed.

## Every text a person reads

The README, the guide, the listing, the beta notes' beta.2 section, the plugin readme, the issue form, the settings comments and the panel and log text in src/ read again against writing-voice section 7 (set 2026-12-06, after the beta.1 check), and searched for its banned openers, closers, fillers and shapes. One hit: the issue form opened with "Thanks for taking the time to report this. The fields below are what helps most to find and fix a problem quickly.", the support-bot opener section 7 names. The line after it already says where the answers come from, so the line is taken out. Nothing else hit; the one "not just" in src/ is a code comment used in its plain sense.

Relative links and heading anchors in the README, the guide, the listing and the beta notes: 0 broken.

Result: failed on the issue form line; fixed.

## Release build

`dotnet build src/T7UI/T7UI.csproj -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors. Output in `src/T7UI/bin/Release/net6.0/`:

| File | Bytes | File version | Product version |
| --- | --- | --- | --- |
| T7UI.dll | 187392 | 1.0.0.0 | 1.0.0-beta.2+5346cd1743ad46a68f928ef6d6f20489bebaee52 |
| T7UI.Core.dll | 107520 | 1.0.0.0 | 1.0.0-beta.2+5346cd1743ad46a68f928ef6d6f20489bebaee52 |

Also there and never shipped: the two `.pdb` files and `T7UI.deps.json`. No interop or game assembly is copied to the output.

Result: passed.

## Plugin zip file list

A trial zip built with the beta.1 plugin zip lines in a temporary folder (never in the release folder), entry names with forward slashes:

| Entry | Bytes | Same bytes as its source |
| --- | --- | --- |
| T7UI/T7UI.dll | 187392 | yes |
| T7UI/T7UI.Core.dll | 107520 | yes |
| LICENSE | 35149 | yes |
| README.txt (from docs/release/plugin-readme.txt) | 1454 | yes |

The same four entries as beta.1. Trial zip: 141646 bytes, SHA-256 `6F3C82C8B2534788E2ED8405C5AFC10A38CFEDB5D75718B3EFC601F2CD17DC47`. The release zip is built from the release commit, so its DLLs carry that commit's hash and its size and hash differ from these.

Result: passed.

## Rerun after the fix

On the work tree, 5346cd1 plus the issue form line taken out and this record:

- Gate: build 0 warnings, 0 errors; format exit 0; 1125 of 1125 tests passed; boundary passed on PowerShell 7 and 5.1.
- Placeholders in shipped content: 1, the release date D-072 accepts.
- Trace scan, every file: 292 text files, 1 hit, the same placeholder. Voice scan, every file: 288 files, 0 hits. Git log scan: 74 messages, 0 hits. `git ls-files` check: 298 paths (297 tracked, 1 untracked, this file), 0 hits. Private pattern scan: 0 hits. Trace and voice scans on the 3 changed files: 0 hits.
- The issue form still parses as YAML; its first block now starts with "Before you start".

Result: passed, with the one placeholder D-072 accepts. The fix touches only the issue form, so the Release build and the trial zip above stand. Before the release: the commit, then this check once more on that commit; the release files are built from the docs commit that fills the release date, so they carry that commit's hash.

## Rerun on the commit

On 2026-12-09 on dba9ef2, the second of the two commits. Gate: build 0 warnings, 0 errors; format exit 0; 1125 of 1125 tests passed; boundary passed on PowerShell 7 and 5.1. Placeholders in shipped content: 1, the release date D-072 accepts. Trace scan, every file: 292 text files, 1 hit, the same. Voice scan: 288 files, 0 hits. Git log scan: 76 messages, 0 hits. `git ls-files` check: 298 paths, 0 hits. Private pattern scan: 0 hits. Release build: `T7UI.dll` 187392 bytes and `T7UI.Core.dll` 107520 bytes, file version 1.0.0.0, product version `1.0.0-beta.2+dba9ef2...`. Trial zip from the plugin zip lines: the four planned entries, each byte for byte its source. Result: passed, with the one placeholder D-072 accepts. The release files are built from the 6.5 docs commit that fills the release date, so they carry that commit's hash.
