# Beta notes checks, 2026-11-29

Machine: Windows 11, repo root. No game build, BepInEx build or T7UI build used: the change is the 1.0.0-beta.1 section of `docs/release/beta-notes.md` only.

## Sources

- The test log up to the release listing row, and decisions D-062 to D-069. Every claim in the section comes from a test log row or a decision.
- The self-check report in the install, `BepInEx\T7UI\selfcheck-27.1.1-2511875.txt`, read without changing it. It was written at 02:04 on be.755 by T7UI 0.0.1 and shows `T7UI ✓ 5/5` with match tiles off. The later sessions on be.793 did not write it again, because a report is written again only for a new game build or a new T7UI version (D-064). So it does not describe the release build, and "What is switched off" comes from the be.793 load check in the test log instead (`T7UI ✓ 6/6`, every feature installed, no T7UI warning or error). The release build's first start writes a new report, because its version is new to the file.
- The same file gives the second known issue: after a BepInEx update on the same game build and T7UI version, the report keeps the old BepInEx build and the old feature states.

## Preview

`docs/release/beta-notes.md` rendered from Markdown to HTML offline, with long words wrapping as on GitHub (`overflow-wrap: break-word`), and opened in a browser at two widths.

- 1280×900: the page is 1265 px wide (the window less its scroll bar); no element ends past the window. Two links.
- 375×812: the page is 375 px wide; no element ends past the window. The issues link and three code spans (the badge text and the two report file names) wrap across two lines. Each link line is 21 px high (links inside running text).

## Scans (changed files)

- Voice scan: 0 hits.
- Trace scan: 1 hit, the `[FILL]` of the release date, which is filled on the day the repo goes public.
- Private scan: 0 hits.
