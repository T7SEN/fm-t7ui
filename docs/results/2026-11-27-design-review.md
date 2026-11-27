# Design review, 2026-11-27

Machine: T7SEN's PC (RTX 4060 Ti), Windows 11, a 1920×1080 monitor; 2560×1440 and 3840×2160 through NVIDIA DSR, with the Windows resolution and FM27's resolution set the same for each set. FM27 Game Pass 0.9.2562.0 (27.1.1+2511875), BepInEx 6.0.0-be.755. T7UI 0.0.1 at commit 3fe1fc6, Release build, deployed with `tools/deploy-dev.ps1` while FM27 was closed. Test save only (managing Arsenal, 13 Jul 2026). Other plugins loaded: ManagerLife and Ewige Tabelle. Settings at their defaults (Preset Game). Requirement IDs: REQ-HEALTH-02 to REQ-HEALTH-07, REQ-COL-01, REQ-COL-04, REQ-PERF-02.

FM27's text size is Preferences, Interface, Text Scaling: Small, Normal, Large, Larger. The 1080p set used Normal with Information Display Large in Fullscreen. Screenshots are full-screen, lossless and kept outside the repository.

## Screens

| Set | Resolution | Text Scaling | Screens |
| --- | --- | --- | --- |
| A | 1920×1080 | Normal | Main menu badge, top bar badge, health panel, staff profile, Coach Assignments, Coaching Team table, staff search at the top and about 500 rows down, scout assignments |
| B | 2560×1440 | Small | Main menu badge, top bar badge, health panel, staff profile |
| C | 2560×1440 | Larger | The same four |
| D | 3840×2160 | Small | The same four |
| E | 3840×2160 | Larger | The same four |

T7SEN, asked after the round: nothing from T7UI moved apart from the one red pulse (no badge shift, no words flashing into numbers, no column changing width), and nothing looked hard to read, too small to click or out of place.

## What reads as built in

- Numbers use the game's font, size, weight and alignment: right aligned under "Ability" in profiles and the Coach Assignments panel, left aligned under the left-aligned headers in tables, as the game's words were. Band colours come from the game's own classes; against their rows they measured from 5.7:1 (orange 3) to 13.7:1 (yellow green 12). They scale with the resolution and with Text Scaling. One staff member's staff search row equals his profile, and after scrolling about 500 rows no word is left.
- The main menu badge matches the header buttons beside it at every size. At Larger the header row grows and the badge moves past the card column into scenery; every game button keeps its full name.
- The top bar badge has the same text size and colour as Search at every size.
- The health panel fits at every size, its rows wrap instead of clipping, and it opens below the badge, fully on screen.
- The badge uses the game's own button classes, so its click target is the size of the game's own small buttons.
- No overflow or clipping in any of the five sets.

## Findings and outcomes

| Finding | Measure | Outcome |
| --- | --- | --- |
| The top bar badge's icon keeps a fixed state colour on any club colour | Red club bar: tick 3.65:1, cross 1.8:1 (from the game's red). Computed: white bar, tick 1.6:1 and warning 1.1:1; yellow bar 1.2:1 | Changed (D-041): the state colour only where it reads at 3:1, otherwise the bar's text colour |
| Scout assignment values are light text inside the game's tinted badge | 11.2:1 and 9.0:1 | Kept (D-035) |
| The health panel's colours are fixed copies of the game's dark colours | Not checked: FM27 has no official light mode | Not tested unless FM27 adds one (D-040) |
| Panel row icons are white while the badge icon is coloured | State colours on the panel: 8.2:1, 12.0:1, 4.1:1 | Changed (D-041): row icons in the state colours |
| Gap from the badge to Search wider than the bar's own | About 36 px against 23 to 24 px at 1080p | Changed (D-041): the badge goes first in the game's own row of bar buttons |

## Not checked

Club bar colours other than the test save's red (computed, not seen); 1080p at Small and Larger; the yellow and red badge states and the pulse at 1440p and 4K (seen at 1080p in P2 and P3); hover looks.

## Gate after the changes

Gate run 2, after the fresh review's fixes, 2026-11-27 03:23: `dotnet build -c Release -warnaserror` 0 warnings, 0 errors; `dotnet format --verify-no-changes` exit 0; `dotnet test` 602 of 602; `tools/check-boundary.ps1` passed on PowerShell 7 and 5.1; the trace, voice and private scans found nothing. The fresh review found that a first version read the badge's ancestors only, which on 27.1.1 would have given the dark panel colour behind the bar on every club instead of the club colour; it was fixed before any in-game run (D-041).

## Recheck after the changes

Same machine and save, 1920×1080, Text Scaling Normal, the build of gate run 2 deployed at 03:23 while FM27 was closed. `[Dev] SimulateAllDisabled` was switched on and off live for step 4 and the pulse recording, with T7SEN's agreement, and is back at its default.

| Step | Check | Result |
| --- | --- | --- |
| 1 | Top bar badge, the colour read and the spacing | Passed. The log line read "T7UI badge top bar colour #CD0713FF", the bar colour measured from the review's screenshots. The gap from the badge to Search is 22 px; the bar's other gaps are 23 to 25 px (was 36 px). The tick stays green (3.65:1) |
| 2 | Panel row icons | Passed. Green tick for OK, grey question marks for not checked yet, the text beside each icon |
| 3 | Panel after a staff profile | Passed. Three green ticks |
| 4 | Red state, simulated | Passed. The top bar badge read "T7UI × 0/2" with the cross in the bar's white text colour (no pixel of the state red); the panel's crosses were red and the long row wrapped beside its icon |
| 5 | Main menu badge | Passed. Green tick on the header button surface, as before |
| Pulse | A second simulated red, recorded at 120 fps and read frame by frame on the PC | Passed. Exactly one pulse, 0.5 s, the badge's ink 72 px wide growing to 81 px and back, nothing clipped by the game's row at the peak; the cross white; green again with no pulse |
| 6 | Whole log after quitting | Passed. No T7UI warning or error; the only warning is Il2CppInterop's known "Class::Init signatures have been exhausted" during another plugin's start; `ErrorLog.log` empty |
