# Release check for 1.0.0-beta.4, 2026-12-23

Machine: Windows 11, .NET SDK 10.0.405, repo root, the work tree on top of commit efffc57 (main, 10 commits ahead of the remote): the version change, the player texts, the pictures and the records. FM27 was closed. These are the checks run before every release, modelled on [the beta.3 one](2026-12-22-release-check.md). All of them passed, with the release date still open.

## Gate

- `dotnet build -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors.
- `dotnet format --verify-no-changes`: exit 0.
- `dotnet test -c Release`: 1334 of 1334 passed.
- `tools/check-boundary.ps1`: passed on PowerShell 7 and Windows PowerShell 5.1 (0 declared references, 6 framework assembly references).

## Placeholders in shipped content

Searched for open placeholders: the README, the settings, health badge, building and guide pages, docs/release/, the issue form and every C# file in src/. One is left, the release date in the beta notes, filled on release day (D-072).

## Version, tested builds and badges

- `1.0.0-beta.4` in `Directory.Build.props`, `src/T7UI/Plugin.cs`, the README's status and load lines, the guide's load line, the issue form's two examples, the listing's version box and status line, and the beta notes heading.
- The README's fixed badges say FM27 27.2.1 and BepInEx be.793, the builds this version was tested on. The release badge says beta.3 until beta.4 is out.
- Older versions in the player texts are there on purpose: where the staff numbers went, and what was wrong in 1.0.0-beta.3.
- No setting was added, renamed or removed since beta.3, and no setting's description in the settings file changed.
- be.794 is still the newest build on the BepInEx builds page. T7UI stays on be.793 (D-068), and be.794 was not tried.

## Hygiene scans, every file

| Scan | Files | Hits |
| --- | --- | --- |
| Trace | 353 text files | 1, the release date placeholder |
| Voice | 349 text files | 0 |
| Git log messages | 120 commits | 0 |
| `git ls-files` | 360 paths (359 tracked) | 0 |
| Private patterns | 353 text files and 120 commits | 0 |

The scans ran again with this page added, one file more, with the same hits.

The seven PNG pictures hold only IHDR, IDAT and IEND chunks. Pictures 07 and 08 are new ([session](2026-12-23-beta4-pictures.md)) and show no path and no name of a person.

## Texts and links

- A fresh review read every changed text against the code and the test records. It found nothing false, but several claims said more than was tested, and those are corrected. The texts now say that the box has no date and no days in Arabic, that three rows were only seen on a test build, and that after a game patch the box can say "No upcoming fixtures" by mistake.
- Relative links and heading anchors in 67 pages, 310 links: 0 broken.
- External links: 12 of 13 answered 200. The sortitoutsi page refuses a plain request (403). I did not open it in a browser this time. Its address has not changed.
- The README, the health badge page, the listing and the beta notes, rendered at 1280 and 375 px: no overflow, no missing picture.

## Release build and plugin zip file list

| Entry in the trial zip | Bytes | Same bytes as its source |
| --- | --- | --- |
| T7UI/T7UI.dll | 223232 | yes |
| T7UI/T7UI.Core.dll | 130560 | yes |
| LICENSE | 35149 | yes |
| README.txt (from docs/release/plugin-readme.txt) | 1519 | yes |

Both DLLs have product version 1.0.0-beta.4+efffc57. The release zip comes from the release commit, so its DLLs carry that commit's hash, and its size and hash will differ.

## Not run

The live check from the release zip, with a save and load, belongs to the release itself. Steam, Epic and other BepInEx builds have no tester.

## Rerun on the commit

An audit of the texts came after this check, so I ran it again on bef10a9, the audit's commit. Build 0 warnings, 0 errors; format exit 0; 1334 of 1334 tests passed; the Core boundary passed on PowerShell 7 and 5.1.

The beta notes' release date was still the only placeholder. The trace scan read every file, 354 text files, and that date was its one hit. The other scans had none: voice over 350 files, git log over 124 messages, `git ls-files` over 361 paths, and the private patterns. All 313 relative links in 68 pages work.

`T7UI.dll` came out at 223232 bytes and `T7UI.Core.dll` at 130560, both with product version `1.0.0-beta.4+bef10a9...`. The trial zip (164632 bytes) has the four planned entries, each byte for byte its source.

I also unpacked the source archive of that commit, 361 files, in an empty folder. It restores with the lock files, builds with 0 warnings and passes all 1334 tests.

Result: passed. The release files come from the commit that fills in the date, so they carry that commit's hash.
