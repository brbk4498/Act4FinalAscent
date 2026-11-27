# STS2 0.114 compatibility fork

This fork keeps the original Act4FinalAscent mod ID and integrates Standard and Blitz into one mod. It targets the installed Windows game API, version 0.114.0.

## Routes

Standard retains Final Ascent's branching map and extra reward events.

Blitz retains the game's native `BlitzActMap`: Ancient/start, two combats, shop, elite, treasure, rest, then the Architect boss. Standard-only row-based reward replacements and rarity changes do not run in Blitz. Act 4 room generation uses the current game mode, and saved route topology and history keep Blitz identity.

## Build

Use PowerShell with a .NET SDK and the .NET 9 runtime installed:

```powershell
.\build_current.ps1 -RunChecks
```

Supply `-GameDir` if Steam is installed elsewhere. Compilation references locally installed game assemblies; it does not copy them into the output or repository. The SDK project is for IDE use; this script also permits compilation with an installed .NET 8 SDK compiler against the game's .NET 9 assemblies.

For a runnable local package, supply the unchanged asset pack from your existing Final Ascent installation:

```powershell
.\build_current.ps1 -RunChecks -AssetPack 'C:\path\to\Act4FinalAscent.pck'
```

The ZIP appears under `artifacts`. No Workshop files or saves are changed by this script. The original Godot asset-building workflow remains in `build_mod.ps1`.

## Validation and limits

The source compiles against 0.114.0. Isolated managed checks cover native Blitz map preservation, node ordering, boss termination, map save/reload, history mode, and save-slot labels. They use synthetic state and do not load or modify player saves.

This is an experimental compatibility port, not a completed in-game certification. Combat balance, multiplayer synchronization, the Act 3 transition, and a complete victory/save/resume run still need gameplay testing. The inherited code has nullable compiler warnings; a successful build does not prove every runtime path is correct. Avoid loading an important existing run for the first trial.
