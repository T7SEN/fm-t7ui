# Spot-check: jadedness (M0 proof C), 2026-11-26

Machine and builds as in the staff table spot-check of the same day. T7UI 0.0.1 Release build with `Dev.ProofJadedness = true`. Test save only, in-game date 13 Jul 2026 (pre-season, 14 days before the first match). FMLibreEditor 0.5.5, read only, same save and date.

Steps: T7SEN opened the first-team Squad screen and waited before scrolling. The proof logged one line per player with the candidate values. He then opened FMLibreEditor's My club view.

Result:

- The proof read all 22 rows on screen, then all 26 after scrolling, with no value missing. Every player: Fatigue -125, MatchLoad 0, MatchWorkload 0. Condition 100 for most, 95 for one player, -1 for two (the game's injured value). Sharpness 61 to 67, and 35 for three players.
- FMLibreEditor's JADED. column reads -125 for every first-team player shown (19 on screen). Its Sharpness column shows 35% for the same three players and 62% to 67% for the rest.
- So the game's player property `Fatigue` is the value FMLibreEditor shows as jadedness: 5 of 5 compared players match (all of them do).

Scale and direction: FMLibreEditor's tooltip for Jadedness says -500 is fully rested and higher means the player needs a rest more. The game's own fatigue bands end at 0 (fresh), 399, 599 (becoming fatigued), 799 (fatigued) and 1000 (exhausted). So the value runs from about -500 to 1000, and higher is more jaded. Not seen on this date: a value other than -125, because every player was rested; P4 saw others (2026-11-27-p4-ingame.md). Where the game starts its own jaded warning is not found, and P4 did not check it (see 2026-11-27-p4-ingame.md, Not checked).

Limit: the proof's log line carries an encoded text in place of the player's name (the bound `Name` value is not plain text), so the lines could not be matched to players by name. With every value the same, the comparison does not depend on it.

Screenshots are kept with the project notes, outside the repository.
