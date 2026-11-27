# STS2 0.114 compatibility fork

One integrated Act4FinalAscent mod supports Standard and Blitz. This is an experimental port targeting the installed Windows game API, version 0.114.0.

## Routes and balance scope

Only Final Ascent's fourth act receives these changes. Vanilla Blitz Acts 1-3, their maps, merchants, monsters and bosses are unchanged. Standard Ascent keeps its branching map and original boss numbers.

Blitz Ascent uses the native concrete BlitzActMap with a custom linear sequence:

Ancient → Empyreal Cache → fight → fight → shop → shop → elite → Royal Treasury → rest → Grand Library → Architect.

The supply rooms reuse Standard Ascent's existing events, including the opening relic/potion choices and library book buffs. Gold-dependent and rest-site-dependent rewards are filtered out in Blitz; direct combat gold is removed in Blitz Act 4. Both shops occur before the elite. Both shops use native Blitz merchants; combat rewards keep native Blitz rarity rules.

Existing saves keep their saved map topology, with supply events resolved from saved Blitz node order. Start a new Act 4, or use `ascent route` in a disposable test run, to receive the new rooms.

## Initial tuning

Inspection of the installed 0.114 game code found no general Blitz-only reduction in vanilla boss HP/damage. Blitz changes preparation/rewards and maps Tough Enemies to Blitz 3 and Deadly Enemies to Blitz 4. Ascent's +5% HP/damage modifiers now respect those thresholds inside Act 4; Standard retains thresholds 8/9.

For Blitz Act 4 only, the Architect's initial HP is multiplied by 0.60 before taking the phase-one snapshot. Subsequent phases derive from that snapshot once. Solo level-zero phase HP without Brutal becomes 240/336/384/600, using Blitz-specific later-phase multipliers. Powered attack damage in the Architect encounter, including summons, receives a 0.80 multiplier before existing flat reductions/floors. Strength, status effects and non-attack damage are not blanket-reduced.

These are initial tuning targets, not proof of balance. Restoring the missing preparation is the primary correction. All four phases and different decks/player counts still need gameplay trials.

## Quick testing

Start a disposable singleplayer run with the mode, character, ascension and deck you want to test. Open the built-in console using backtick, next to 1 on a US keyboard.

| Command | Destination |
| --- | --- |
| `ascent route` | Rebuild Act 4 and enter its Ancient |
| `ascent cache` | Opening relic/potion choices |
| `ascent treasury` | Royal Treasury rewards |
| `ascent library` | Library book buffs |
| `ascent shop` | Merchant |
| `ascent boss` | Fresh Architect fight with your current deck/items |
| `ascent admin` | Enable the original admin HP, energy, powers and test cards |

Commands reject combat, room transitions and multiplayer. They mark the run custom before jumping, which locks base-game achievements and ascension unlocks. Only `ascent admin` grants the legacy admin boosts: at least 6 energy, +50 max/current HP, and combat powers of 90 Strength, 50 Vigor, 20 Dexterity and 20 Envenom, plus test cards. Run it once, then use `ascent boss`. Other shortcuts do not activate admin mode. Admin remains active for subsequent fights in that run. Repeating the command while already enabled does not stack the activation bonus. They modify the active run; explicitly repeating supply commands can grant repeat rewards. A starter deck alone is not a representative balance test. Build a loadout through the supply commands or use a prepared disposable run.

## Build

Install a .NET SDK and the .NET 9 runtime, then run in PowerShell:

```powershell
.\build_current.ps1 -RunChecks
```

Supply `-GameDir` for another Steam library. The script supports the installed .NET 8 SDK compiler by referencing the game's .NET 9 assemblies. The SDK project targets .NET 9 for IDE use. No game assemblies are copied into output or source control.

Package using the unchanged asset pack from an existing Final Ascent installation:

```powershell
.\build_current.ps1 -RunChecks -AssetPack 'C:\path\to\Act4FinalAscent.pck'
```

The ZIP is under `artifacts`. This script does not install the mod or alter saves. The original Godot asset-building workflow remains in `build_mod.ps1`.

## Verification limits

Compilation and isolated managed checks cover native-map compatibility, normal Blitz act preservation, Ascent room order, save/reload, balance scope, all Blitz/Standard ascension thresholds, history mode and save labels. Tests use synthetic state and do not modify player saves.

Full combat, the test-room transitions, victory/resume and multiplayer synchronization still require in-game validation. Version 0.3.6 builds with zero warnings and errors under warnings-as-errors. 128 isolated managed checks pass, including 63 declared/custom Harmony targets. Gameplay validation remains necessary; see CHANGELOG.md for all fork revisions.
