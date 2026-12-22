# Settings

Back to the [README](../README.md).

The first start writes `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg`, with a comment above every key. Open it in any text editor while the game runs; your change applies when you save the file, without a restart. The one exception is `Dev.SimulateMissingAnchors`, which applies at the next start (see [Dev](#dev)). A value T7UI cannot use is ignored: the last good value stays and one line in `LogOutput.log` names the key.

## General

| Key | Default | Meaning |
| --- | --- | --- |
| Enabled | true | Master switch. `false` removes every T7UI change at once |
| DebugLog | false | Extra lines in `LogOutput.log` for issue reports |

## Features

Every key defaults to `true`. `false` switches the feature off and takes its changes out.

| Key | Feature |
| --- | --- |
| SquadCondition | Condition, Sharpness, injury icon, Morale word, full headers |
| Jadedness | Jadedness in the Fatigue column |
| MergedTechnicals | Technical and Set Pieces in one list |
| MatchTiles | Condition % in the match squad bar |
| TeamFixtures | The next match of the club's reserve team and top two youth teams, two rows at most, in a small box next to the badge in the game's top bar |
| HealthBadge | The badge on the main menu and top bar |

## Screens

Every key defaults to `true`. A screen switch works only while its feature is on. A feature whose screens are all off counts as off. Team fixtures has no screen switch, only its own switch above. Places marked * are mapped from the game's screens but not checked in game yet.

| Key | Where |
| --- | --- |
| SquadTable | The Squad table |
| TacticsTable | The Tactics table and pre-match team selection |
| PlayerProfile | Player profile, individual training*, match player report* |
| PlayerTooltip | Player attributes hover tooltip on the Squad and Tactics screens, and on other screens* |
| MatchScreen | Squad bar of the live match screen |

## Colours

Every key is empty by default, which means the game's own bands and colours. Set a pair together to use your own bands for one value.

| Key pair | Value |
| --- | --- |
| ConditionThresholds, ConditionColours | Condition % (0 to 100) |
| SharpnessThresholds, SharpnessColours | Match Sharpness % (0 to 100) |
| JadednessThresholds, JadednessColours | Jadedness (-500 to 1000) |

A Thresholds key takes 1 to 10 whole numbers going up, separated by commas. Each must be above the lowest value of the scale and no higher than its top value. A Colours key takes one `#RRGGBBAA` colour per band, so one more colour than there are thresholds.

For example, Condition red below 60, orange from 60, white from 80 and green from 95:

```
ConditionThresholds = 60, 80, 95
ConditionColours = #E5484DFF, #F58207FF, #FFFFFFFF, #4EEB3DFF
```

For jadedness a higher number is more jaded. A valid pair replaces the game's bands for that value.

The game's own player and staff attribute numbers are not coloured by T7UI. They keep the colours chosen in the game's Preferences.

## Badge

| Key | Default | Meaning |
| --- | --- | --- |
| ShowOnMainMenu | true | The badge on the main menu |
| ShowInGame | true | The badge in the game's top bar |

## Dev

For diagnostics only; leave these at their defaults unless an issue report asks you to change one. Keys: `DumpKey` and `SimulateMissingAnchors` (empty), `ThrowInHook`, `FrameTimer` and `SimulateAllDisabled` (`false`).

`SimulateMissingAnchors` is a patch-day dry run: it takes feature ids separated by commas, from `squad-condition`, `jadedness`, `merged-technicals`, `match-tiles` and `team-fixtures`, and each listed feature switches itself off as after a game patch. It is read at start, so a change applies at the next start, not on save. A self-check report written while `SimulateMissingAnchors` or `SimulateAllDisabled` is in use, or after `ThrowInHook` has thrown its test error, carries a `Dev:` line, and the next start writes the report again.
