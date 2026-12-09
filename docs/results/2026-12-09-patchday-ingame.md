# Patch day 27.2.0, in-game rounds, 2026-12-09

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.2.0+2531741 (Game Pass 0.9.2667.0), BepInEx 6.0.0-be.793+dbc82f0 with the interop regenerated on 27.2.0. Test save `t7ui-test.fm` (Arsenal, August 2026). ManagerLife 1.1.10, Ewige Tabelle 4.1.2 and Heffem Academy Manager loaded (1.0.51 at the first start; its own updater moved it to 1.0.53 during the day). Settings changed only in `BepInEx\config\t7sen.fm27.ui.cfg`: `Dev.ThrowInHook` for the forced error, set back afterwards, the file then equal to its copy from before.

## What 1.0.0-beta.1 did on 27.2.0

Read from the self-check report and `LogOutput.log` of a session T7SEN played before the fix:

- Badge `T7UI ⚠ 4/6`; staff-numbers and staff-search disabled with `SI.Translation.TranslationID.TranslatedString not found`.
- The squad Morale word and the full headers skipped at start (`SI.Bindable.SIStyleSetter.m_bindingHandler not found`, the same TranslatedString reason).
- On the Squad screen the pending cell step stopped with an `ArgumentOutOfRangeException`, which switched squad-condition and jadedness off live. Cause: a method that reads the moved member could not be compiled, every call threw, and the step's catch removed the same pending cell a second time. The game kept running.

## Round 1: the first 1.0.0-beta.2 build (the two member fixes, all six features)

| Step | Result |
| --- | --- |
| Load check | Passed: `T7UI 1.0.0-beta.2 loaded on 27.2.0+2531741 (GamePass 0.9.2667.0)`, every feature installed, no skipped or disabled line, badge `T7UI ✓ 6/6`, the self-check report written again for the new version |
| Staff Recruitment table and a staff profile | Failed: both kept the game's words. 27.2.0 rebuilt the staff attribute cells: a new template, `AttributeBadgeNonPlayer`, holds a word badge and a number badge, and a game setting picks one. The badge stayed `✓ 6/6`, as a feature counts as working until it fails (D-019), and the panel kept both staff features at "not checked yet" |
| The game's own option | Found in Preferences → Detailed → Display: "Use numbers to display non-player attributes", off by default. Ticked, the game shows numbers 1 to 20 in its own badges in the Staff Recruitment table, the staff profile, All Staff, the Coach Assignments panel and the staff search filter ("Is At Least" with a number). Godwin Ababio's 19 values equal the ones checked against FMLibreEditor on 27.1.1 (2026-11-29 final round). T7UI changed none of it |
| Squad: Selection Info, Risk Assessment, Dynamics | Passed: Condition and Match Sharpness as coloured %, the Morale word with no icon, Fatigue numbers, the injury icon kept, full headers applied |
| Tactics table | Passed: the same values, full headers applied |
| Player profile and hover tooltip | Passed: one alphabetical Technical list of 14 in both |
| Coexistence | Passed: Heffem Academy used on the test save (scouting trip, a signing), ManagerLife's Life panel and a decision, Ewige Tabelle running; no error from any plugin |
| Health panel | Passed: squad-condition, jadedness, merged-technicals OK; both staff features and match tiles "not checked yet" |
| Match tiles at 15' | Passed: expanded tiles read Condition %, rating, face; injured White keeps the game's icon; the collapsed bar and the subs view show the coloured % |

T7SEN then chose to remove the staff features and the presets (D-076).

## Round 2: the 1.0.0-beta.2 build without the staff features

| Step | Result |
| --- | --- |
| Load check | Passed: badge `T7UI ✓ 4/4`; the panel and its copy block list badge OK and the four features "not checked yet", no staff lines; four installed lines, no exception. The self-check report was not written again, as the earlier build carried the same version, game, store and BepInEx lines (D-070); it was moved away and the next start wrote it fresh (`✓ 4/4`, no Preset line) |
| Squad (Selection Info, Risk Assessment) and Tactics | Passed: as in round 1, with the same Fatigue values |
| Player profile and hover tooltip | Passed: the merged list of 14 |
| Save and load (required check 3) | Passed: Save Game, Quit to Start Screen, load the same save, then Squad: values and words as before, badge `✓ 4/4`, no exception |
| Match tiles | Passed at 20': expanded tiles read Condition %, rating, face (90% 6.7, 84% 6.5 ...); White keeps the injury icon; the subs view and the collapsed bar show the coloured %. At 4', before the game shows any body-language face, the expanded tile's rating pill covers the % of the number (see Open points) |
| Health panel | Passed: after Squad, a profile and a match, all four features OK, badge `✓ 4/4`; the report the same. The new picture 07 is this panel |
| Forced error (required check 1) | Passed: with `Dev.ThrowInHook = true`, Squad and a profile: badge `T7UI ⚠ 1/4`; squad-condition, jadedness and merged-technicals disabled with "InvalidOperationException: T7UI test throw", each with one error line and one disabled line; the Squad table and the profile went back to the game's own look (icons, short headers, a separate Set Pieces list); match tiles stayed OK (no match opened); the game kept running |

Required check 2, the FMLibreEditor spot-check of staff values, does not apply to 1.0.0-beta.2: T7UI shows no staff values (D-076).

## Open points

| Point | State |
| --- | --- |
| Expanded match tile before the faces show | Cosmetic: early in a match, until the game draws the body-language faces, the rating pill covers the % of T7UI's number. Once the faces show, the line reads as designed. Not known whether 1.0.0-beta.1 on 27.1.1 did the same |
| Old settings lines | The settings file keeps the lines for the removed settings (BepInEx keeps entries it read). They do nothing |

## Not run in this round

| Check | Why |
| --- | --- |
| Frame time | No per-row or per-frame work was added; the changes read a moved member and remove code |
| A second game language | As in earlier rounds, English only |
| Steam and Epic | No tester |
