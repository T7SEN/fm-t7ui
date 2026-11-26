# M0 findings in detail

Our own notes from the M0 recon and in-game checks on FM27 27.1.1+2511875 (Game Pass 0.9.2562.0), BepInEx 6.0.0-be.755, 1920×1080, English UI. Raw template dumps, interop listings and UI tree dumps stay outside the repository. Type and member names are given so later work can find them again; no game code is copied here. Anything not confirmed in game is marked "not confirmed in game".

## 1. Offline template recon (Task 2), 2026-11-26

- UnityPy 1.25.4 reads FM27's UI bundles: they report Unity 6000.3.18f1 and carry type trees. Its optional native reader crashed on one bundle, so `tools/recon/dump_templates.py` uses the pure Python reader by default (`--native-reader` opts in). A full run over the visual tree and table factory bundles takes about two minutes.
- `AttributesTableSmall` binds `player.AttributesTechnical`, as K-roll93's notes say. `AttributesTableTemplate` binds `Person.AttributesTechnical`. Both are player views that already show numbers.
- Staff profile: the template `NonPlayerAttributesBlock` lists staff attributes through `StreamedObjectList` elements bound to `Person.AttributesCoaching`, `Person.AttributesCoachingMental`, `Person.AttributesCoachingKnowledge`, `Person.AttributesScouting` and `Person.AttributesMedical`. Each row uses the cell `NonPlayerAttributeCell`, whose parameter is `attributebind`:
  - the attribute name is an `SIText` named `attribute-name`, bound to `attributebind.Name`;
  - the word is an `SIText` named `attribute-value`, bound to `attributebind.DisplayString`;
  - its colour class (`coaching-rating-unsuited` up to `coaching-rating-elite`) is chosen from `attributebind.PropertyValue` through the data collection `NonPlayerAttributeDataCollection`, whose bands end at 0, 3, 6, 9, 11, 14, 17, 19 and 999. So `PropertyValue` is the 1 to 20 number, and the word is made from it, not the other way round.
- Staff tables: the table factory `NonPlayerTableFactory` defines 22 staff attribute columns (for example `attackingcoachingattribute`, bound to `binding.Attacking`). Each has a word cell (`NonPlayerAttributeTableCell`, which maps the number to a word) and a number cell (`NonPlayerAttributeNumberTableCell`, column id with `-number` added). The staff search views (`NonPlayerSearchResultsViewCollection`: Contract, Rating, Coaching, Medical, Mental and others) use the word columns only.
- Recruitment: `RecruitmentFocusStaffTableFactory` shows five scouting attributes with the same word cell.
- Squad table (`PlayerTableFactory`): Condition is drawn as an icon from `player.Condition` (bands -1 for injured, then 50, 65, 75, 85, 95, 100); Match Sharpness as an icon from `binding.Sharpness`; Morale as an icon plus `binding.MoraleString`; fatigue from `binding.Fatigue` (bands 0, 399, 599, 799, 1000, from "fresh" to "exhausted", shown as "Energy" in the condition tooltip).
- Jadedness: no template binds anything named jaded or jadedness.
- FM27 hardly uses Unity's own data binding. Elements bind through SI's binding layer: `SIText` has a text binding, lists and tables have a list binding, and a binding is either a direct path or a visual function (for example `BindAndMapToText`, which maps a number to a word through a data collection).

## 2. Interop inspection (Task 3), 2026-11-26

(a) Staff attribute numbers. There is no direct getter. Values reach the UI through the binding tree `SI.Bindable.Bindings` (runtime object `BindingSubsystem`): an element binds a path relative to its scope key, and `FM.UI.InteropDataHandler` asks the game for the value through a channel and fills the tree when the answer arrives. The property names are registered at runtime and can be listed (section 3).

(b) Jadedness. No numeric jadedness property exists. `FM.UI.PlayerStatusFlag` has `Tired` and `Jaded` as yes or no flags. Numeric candidates: `Fatigue`, `MatchLoad`, `MatchWorkload`.

(c) How an element finds its data. A bindable element asks its view for the scope key (`IBindableComponent.GetView()`, `IView.Key`) and binds its path under that key (`Bindings.Bind(root, path, owner, callback)`). The callback runs when the value arrives and again whenever it changes.

(d) Row recycling. `SI.UI.VirtualisedList` pools the row elements. `SI.Bindable.StreamedListView` and its subclasses `StreamedTable` and `StreamedObjectList` wire the bind, rebind and unbind calls: `OnBindItem(VisualElement element, int index)`, `OnRebindItem(...)` and `OnUnbindItem(...)`. The FM2FC plugin's patch targets include `StreamedTable.OnBindItem` and `OnRebindItem`, and both exist with native code on this game build. FM2FC itself is not installed here, so whether they fire, and which one fires on scrolling, is not confirmed in game.

(e) The words. No game C# turns 1 to 20 into a word; the word comes from the data collection's translations, keyed by the number.

## 3. In-game UI tree dumps (Task 4), 2026-11-26

T7SEN set `Dev.DumpKey = PageUp`, loaded the test save and dumped five screens: the main menu, a staff profile at another club (Godwin Ababio), staff search, the squad screen and Training, Coach Assignments. The log shows the load line, one "dump written" line per press and no T7UI warning or error; `ErrorLog.log` stayed empty.

- Live panels: the `UIDocument` scan finds 7 documents and 5 panels; Unity's runtime panel list holds the same 5 panels. The game UI is in the document `MainUIDocument`.
- Staff profile: 19 attribute cells, each an `SIText` named `attribute-value` bound directly to `attributebind.DisplayString`, inside a recycled row (`BindingRoot`) of a `StreamedObjectList` bound to `Person.AttributesCoaching`, `Person.AttributesCoachingMental` or `Person.AttributesCoachingKnowledge`. The text is the word (for example "Average") and the classes include the band (for example `coaching-rating-average`). This confirms the template findings in game.
- Coach Assignments uses the same cell: 13 `attribute-value` elements bound to `attributebind.DisplayString`, listed through `selectedcoach.AttributesCoachingMental`.
- Staff search: a `StreamedTable` named `nonplayertable` bound to `personsearch.PersonList`. The view in use was Contract (columns Status, Person, Age, Club Job, Preferred Job, Club, Division, F/PT, Salary, Expires), so no attribute cell was on screen; the Coaching view shows them. Table cells bind their text through visual functions, not direct paths.
- Squad screen: a `StreamedTable` named `playertable` bound to `team.FilteredPlayers`, 22 rows on screen.
- Person properties (from `PersonReference`, `IPersonBaseReference`, `IPlayerReference` and `INonPlayerReference`, 3,211 entries): every staff attribute is a property of `INonPlayerReference` (`Attacking`, `Defending`, `CoachingFitness`, `GoalkeepingCoaching`, `Possession`, `Technical`, `Tactical`, `SetPieces`, `WorkingWithYoungster`, `PeopleManagement`, `Authority`, `Motivating`, `Adaptability`, `Determination`, `TacticalKnowledge`, `JudgingPlayerAbility`, `JudgingPlayerPotential`, `JudgingStaffAbility`, `AnalysingData`, `Negotiating`, `Physiotherapy`, `SportsScience`). Players have `Fatigue` (Int16), `Condition` (Int16), `Sharpness` (SByte), `MatchWorkload` (SByte) and `MatchLoad`; no property is named jaded or jadedness.

## 4. Proof A, staff profile numbers (Task 5)

Hook choice (step 1): a Harmony prefix on `SI.Bindable.SIText.BindToData()`. For a text element named `attribute-value` whose binding is the direct path `attributebind.DisplayString`, it points the binding at `attributebind.PropertyValue` before the element binds, both in the element's own field and in its binding handler's copy. The game then binds the number itself and keeps it current as rows recycle, so T7UI holds no per-person state. Why: the number sits next to the word in the same row (section 1), the game's own player cell `AttributesValueCell` binds a text directly to a `PropertyValue` and shows a plain number, and no per-row work is needed. A per-frame tick logs three samples, a band check against the colour class and a summary, and puts the words back when the switch goes off or the fail-safe stops the proof (decision D-016).

Results (2026-11-26, round 2): the three profiles checked show 19 numbers each in the game's band colours, and all 57 match FMLibreEditor. The proof's own check agreed: every retargeted cell fit the band class of the word it replaced, none showed 0. Coach Assignments shows numbers in the same cell. Forced-error test, save and load: passed. Evidence: docs/results/2026-11-26-spotcheck-staff-profile.md and 2026-11-26-p1-ingame.md.

## 5. Proof B, staff table numbers (Task 6)

Hook choice: a Harmony postfix on `SI.Bindable.StreamedTable.CreateRowCell(string columnID, ...)`, which runs once per cell when the table builds it. For the 27 staff attribute word columns (the only columns that use the word cell, in any table factory), the cell's text binding changes from the word visual function to the direct path `binding`, the same shape as the game's own Age cell (`WhiteTextCell`). Recycling stays the game's job: a reused cell rebinds `binding` for its new row. Postfixes on `OnBindItem`, `OnRebindItem` and `OnUnbindItem` only count calls for the staff table, to answer question (d). Swapping the column ids for the game's own `-number` columns was rejected, because the table saves custom views and sorted columns, and nothing in the interop shows those ids are never saved (decision D-016).

Results (2026-11-26, round 2): in Staff Recruitment, Coaching view (10,000 rows shown), every attribute column showed numbers in the band colours after the view was rebuilt. While scrolling, rows were reused through `OnUnbindItem` then `OnBindItem` (about 10,000 of each); `OnRebindItem` ran only when the view changed; no cell was created during scrolling. After scrolling to the end and back, 45 of 45 cells of five rows matched FMLibreEditor. Frame time while scrolling: +3.5% with this proof, -0.6% with both staff proofs, no stutter, under the game's 60 fps cap. Forced-error test, save and load: passed. Evidence: docs/results/2026-11-26-spotcheck-staff-table.md, 2026-11-26-frames-staff-table.md and 2026-11-26-p1-ingame.md.

## 6. Proof C, jadedness (Task 7)

Hook choice: postfixes on `StreamedTable.OnBindItem` and `OnRebindItem` and a prefix on `OnUnbindItem`, filtered to the squad table (list binding `team.FilteredPlayers`). For each new player row, the proof binds `binding.Name`, `binding.Fatigue`, `binding.MatchLoad`, `binding.MatchWorkload`, `binding.Condition` and `binding.Sharpness` under the row's scope key with its own callback, logs one line when all have arrived (`?` for any value missing after 3 s), then unbinds. Because the generated wrapper for `Bindings.Bind(in Key, in ReadOnlySpan<char>, ...)` passes the span wrongly, the proof calls that method through `il2cpp_runtime_invoke`, as ManagerLife and FM2FC do on this install. Every candidate is logged because no property is named jaded; the FMLibreEditor comparison decides which one it is.

Results (2026-11-26, round 2): on the squad screen every value arrived for all rows (22, then 26 after scrolling); fatigue -125 for every player, matchload and workload 0, condition 100 (95 for one, -1 for two injured players), sharpness 61 to 67 (35 for three). FMLibreEditor's jadedness column is -125 for every player, so `Fatigue` is jadedness. Scale and direction: about -500 (fully rested) to 1000, higher is more jaded (FMLibreEditor's tooltip and the game's fatigue bands); not yet seen at any value but -125. The name in each log line is an encoded text, not the player's name, because the bound `Name` value is not plain text. Forced-error test, save and load: passed. Evidence: docs/results/2026-11-26-spotcheck-jadedness.md and 2026-11-26-p1-ingame.md.

## 7. Coexistence and decision (Task 8)

With all three proofs on, ManagerLife (F10 panel, save tracking) and Ewige Tabelle (its window from the settings cog) worked, a save and a load completed, and no plugin logged an error. Every Dev setting went back to its default afterwards. The decision, GO, is in docs/m0-findings.md.
