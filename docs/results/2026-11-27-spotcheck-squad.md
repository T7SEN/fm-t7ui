# Spot-check: squad values against FMLibreEditor, 2026-11-27

Machine and builds as in the P4 in-game checks of the same day (T7UI 0.0.1, squad-condition and jadedness on). Test save only. FMLibreEditor 0.5.5, read only, My club view, taken on the same save at the same in-game date and time (4 Aug 2026, 22:30) as every T7UI screenshot below. FMLibreEditor's ENERGY is the game's Condition for players who are not injured; its JADED. is the game's Fatigue (docs/m0-findings.md Q4). Requirement IDs: REQ-SQUAD-01, REQ-SQUAD-02, REQ-SQUAD-03, REQ-SQUAD-06.

## Condition and Match Sharpness, Squad table, Selection Info

Chosen: five players who are not injured, two values each. Result: 10 of 10.

| Player | T7UI Condition | FMLibreEditor ENERGY | T7UI Sharpness | FMLibreEditor SHARPNESS |
| --- | --- | --- | --- | --- |
| Piero Hincapié | 59% | 59% | 98% | 98% |
| Riccardo Calafiori | 60% | 60% | 99% | 99% |
| Benjamin White | 44% | 44% | 69% | 69% |
| Myles Lewis-Skelly | 55% | 55% | 98% | 98% |
| Kai Havertz | 61% | 61% | 99% | 99% |

Also equal, read from the same screenshots: Viktor Gyökeres 58% and 97%, David Raya 100% and 56%, Jurriën Timber 91% and 35%, Gabriel 100% and 55%, Ezri Konsa 100% and 56%, Bruno Guimarães 100% and 55%; and, after scrolling the table to the end and back twice, Declan Rice 100% and 59%, Martín Zubimendi 100% and 54%, Mikel Merino 100% and 56%, Martin Ødegaard 100% and 56%, Bukayo Saka 100% and 58%, Ebere Eze 100% and 54%. In all 34 of 34 values.

William Saliba is injured: the game's Condition is -1 and its own injury icon shows, so T7UI shows the same icon, never "-1%" (FMLibreEditor shows his ENERGY as 86%, a value the game does not show in the table). His Sharpness, 35%, matches.

Colours, sampled from the screenshot (the most saturated pixel of each cell): 88% and 91% to 100% green, 72% yellow, 58% to 61% orange, 44% red; Sharpness 95% to 99% green, 69% and 62% lime, 56% yellow, 35% orange. Every value sits in its band of D-044.

## Jadedness, Squad table, Risk Assessment view

Chosen: five players. Result: 5 of 5, and 12 of 12 in all.

| Player | T7UI | FMLibreEditor JADED. |
| --- | --- | --- |
| William Saliba | -307 | -307 |
| Kai Havertz | -167 | -167 |
| Riccardo Calafiori | -159 | -159 |
| Benjamin White | -157 | -157 |
| Myles Lewis-Skelly | -122 | -122 |

Also equal: Gabriel -301, David Raya -304, Bruno Guimarães -305, Jurriën Timber -300, Ezri Konsa -303, Piero Hincapié -173, Viktor Gyökeres -162.

Colours: every value up to 0 green (the first band); Max Dowman, at 124, lime (the band from 1 to 399), and the game's own fatigue icon for him is lime too, while the other players' icons are green. Jadedness above 399 does not occur on this save yet.
