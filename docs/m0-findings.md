# M0 findings and decision

Game: FM27 Game Pass 0.9.2562.0 (27.1.1+2511875), BepInEx 6.0.0-be.755, 1920×1080, English UI. Date: 2026-11-26. Details: docs/m0/ingame.md. Evidence: docs/results/ (files dated 2026-11-26) and docs/test-log.md.

## Decision: GO with approach A

Tasks 5, 6 and 7 all met their expected results, so the plan's rule gives GO: a runtime plugin (approach A) can show staff attributes as numbers in the staff profile and in scrolling staff tables, and can read jadedness. T7SEN confirmed GO on 2026-11-26.

| Task | Expected | Result |
| --- | --- | --- |
| 5, staff profile | numbers replace words, nothing else changes, 15 of 15 | 57 of 57 match FMLibreEditor; colours unchanged |
| 5, forced error | game runs, own words, one disabled line | passed |
| 5, save and load | numbers again, no T7UI errors | passed |
| 6, staff table | 15 of 15 after scrolling 200+ rows end and back twice | 45 of 45 after scrolling 10,000 rows |
| 6, frame time | within 10% of the run without the proof, no stutter | +3.5% and -0.6%, no stutter (60 fps cap noted) |
| 6, save and load | numbers again, no T7UI errors | passed |
| 7, jadedness | equals FMLibreEditor's jadedness for 5 players | equal for every player |
| 8, coexistence | F10, Ewige Tabelle, save and load, no plugin errors | passed |

Caveats carried forward:

- Jadedness was only seen at one value (-125, every player rested on the first day of pre-season). P4 checks it with tired players.
- The frame check is coarse under the game's 60 fps cap.
- The jadedness proof's log line shows an encoded text instead of the player's name; the bound `Name` value is not plain text. P4 does not need names, but a name read must use another property.

## Q1: which templates and elements show staff attribute words

- Staff profile and Training, Coach Assignments: the cell `NonPlayerAttributeCell`, an `SIText` named `attribute-value` bound directly to `attributebind.DisplayString`, inside the recycled rows of `StreamedObjectList` elements bound to `Person.AttributesCoaching`, `Person.AttributesCoachingMental`, `Person.AttributesCoachingKnowledge`, `Person.AttributesScouting` and `Person.AttributesMedical` (template `NonPlayerAttributesBlock`).
- Staff tables: the table factory `NonPlayerTableFactory`, word cell `NonPlayerAttributeTableCell` in 22 staff attribute columns (27 with the five scouting columns of `RecruitmentFocusStaffTableFactory`), whose text is the visual function `BindAndMapToText` on the cell parameter `binding`. Staff search is the `StreamedTable` named `nonplayertable` bound to `personsearch.PersonList`; recruitment focus tables use the same cell.

## Q2: how the 1 to 20 value is read

From the game's binding layer, never from the word: in the profile cell the number is `attributebind.PropertyValue`, next to the word; in a table cell it is the cell parameter `binding` (the row's `binding.<Attribute>`). Pointing the cell's own text binding at the number makes the game bind and show it (decision D-016). 102 of 102 values compared in game matched FMLibreEditor, and every shown number fit the band of the word it replaced.

## Q3: the row-recycling hook

`SI.Bindable.StreamedTable` reuses rows through `OnUnbindItem` and then `OnBindItem` while scrolling (about 10,000 of each in the test); `OnRebindItem` runs when the view changes. `CreateRowCell` runs once per cell when a table builds its columns. Because the number binding is set when a cell is created and the game rebinds it for each new row, T7UI needs no work per row, and a reused row never keeps another person's number (45 of 45 after scrolling).

## Q4: the jadedness source and scale

The player property `Fatigue` (Int16) is what FMLibreEditor shows as jadedness. Scale about -500 (fully rested) to 1000; higher means more jaded (FMLibreEditor's tooltip and the game's own bands: 0 fresh, 399, 599 becoming fatigued, 799 fatigued, 1000 exhausted). The game also has a yes or no flag `PlayerStatusFlag.Jaded`; the value at which it turns on is not found.

## Q5: the frame-time cost

Within the budget: scrolling 10,000 staff rows averaged 17.88 ms with nothing patched, 18.50 ms with the table proof and 17.77 ms with both staff proofs, with no visible stutter (docs/results/2026-11-26-frames-staff-table.md).

## Q6: any dependency on English text

None. Anchors are type names, element names, binding paths and column ids; values are read as numbers from bound data; no displayed text is parsed.
