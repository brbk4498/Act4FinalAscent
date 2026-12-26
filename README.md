# Act 4: Final Ascent — Compatibility Fork

> **Slay the Spire 2 is developed by [Mega Crit](https://www.megacrit.com/).**
>
> **This repository is a fork of the [Act 4: Final Ascent mod by kphxgames](https://github.com/kphxgames/Act4FinalAscent). Credit for the original Ascent mod and its custom Architect boss fight belongs to kphxgames and the original mod contributors.** This fork maintains compatibility fixes, integrated Blitz support, and the changes listed in the changelog. It is not an official upstream release.

**Current version: 0.3.116 · Target game: STS2 Public Beta v0.115.0 on Windows.**

The maintained branch is [`compat-0.114-blitz`](https://github.com/brbk4498/Act4FinalAscent/tree/compat-0.114-blitz).

[Full changelog](CHANGELOG.md) · [Original project](https://github.com/kphxgames/Act4FinalAscent) · [Original NexusMods page](https://www.nexusmods.com/slaythespire2/mods/37)

![Original Final Ascent preview](docs/images/modimg_1.png)

## What this fork changes

- Supports STS2 Public Beta v0.115.0 and integrates Standard and Blitz into one mod.
- Adds a Blitz Act 4 route with supply events and one shop before the midboss.
- Filters unsuitable Blitz rewards and provides preliminary Architect tuning.
- Corrects event/map icons, save/history handling, reconnect parsing, and logging.
- Builds with zero warnings and zero errors, nullable checking, and warnings-as-errors.
- Includes isolated checks for Harmony targets, routing, rewards, Ancient selection, library-book restoration, classic monster behavior, and safe removal.
- Provides a backup-first [safe removal tool](docs/UNINSTALL.md) that preserves native progress and archives mod-dependent runs.

The original project supplies the custom Act 4, multi-phase Architect boss, summons, powers, reward events, Grand Library books, and original presentation. [CHANGELOG.md](CHANGELOG.md) distinguishes those foundations from fork maintenance.

## Routes and balance

Only Final Ascent's fourth act uses this Blitz route:

**Ancient → Empyreal Cache → fight → fight → shop → elite → Royal Treasury → rest → Grand Library → Architect.** Existing saved routes retain their layout.

Final Ascent’s custom route starts in Act 4. Standard uses a branching route with one guaranteed normal fight before the midboss. Shops use native Blitz merchants; combat rewards retain native Blitz rarity rules.

Blitz supply choices exclude gold-dependent and rest-site relics. Direct combat gold rewards are removed in Blitz Act 4. Previously gold-based supply fallbacks grant 3 Max HP; potion choices explain this fallback when a potion cannot be added.

Solo level-zero, non-Brutal Blitz Architect phase HP targets are **240 / 336 / 384 / 600**. Powered boss-encounter attack damage receives a 0.80 factor before existing reductions. These are preliminary tuning targets, not a measured win-rate guarantee.

Existing saves keep their saved route. Older Blitz layouts resolve supply events from saved node order. Generate a new Act 4 to receive the latest layout.

The Champ, Collector and Bronze Automaton use the Act 4 midboss reward structure, including relics, a rare card choice, and a chance at a potion. The Architect finale awards no card reward.

See the [combat and balance review](docs/combat-balance-review.md) for mode differences, proposed event changes, and live test scenarios. Historical encounter notes are in [development docs](docs/development/Champ-history.md).

## Install

Close STS2, extract the built `Act4FinalAscent` folder into the game's `mods` directory, then enable **Act 4: Final Ascent** in Installed Mods.

```text
C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\Act4FinalAscent
```

The folder needs `Act4FinalAscent.dll`, `Act4FinalAscent.json`, and `Act4FinalAscent.pck`. Back up an existing installation before replacing it. Use one active copy and check the loader's displayed version if a Workshop copy is also installed.

## Artwork settings

Open the built-in Act 4 settings panel on the main menu to choose the classic bosses' and arenas' artwork. **AI background** is the default for new settings. The three classic midbosses share Kiln District, with a matching throne for the Collector. The Brutal follow-up takes place in Cinder Cellar, with drifting smoke and soft blue light on the broken masonry. It keeps the original animated boss models. **Original STS1 art** restores the original arenas and Collector throne. Existing artwork choices are preserved. AI model art is unavailable until a finished animation pack is installed. Preferences are local to this device and apply to the next encounter. The separately approved C1/L1/B1/A1 map icons apply to all settings.

If [ModConfig](https://github.com/xhyrzldf/ModConfig-STS2) is installed, the same artwork selector appears in **Settings → Mods → Act 4: Final Ascent**. ModConfig is optional. Removing it keeps your saved artwork preference and the built-in menu working. RitsuLib is not required or integrated.

## Remove safely

Close the game and follow [UNINSTALL.md](docs/UNINSTALL.md) before removing the mod. The included script previews changes by default. Applying it backs up affected files, removes exact mod-owned progress entries, and archives dependent runs/history. Active custom Act 4 runs require the mod to continue; they cannot be converted into vanilla runs. Unsubscribe from the Workshop copy separately if subscribed.

## Repository layout

- `src/` contains the mod code. `pack/` contains the Godot resources and translations.
- `assets/` contains external artwork used by the release package.
- `tools/` contains development helpers. `tests/` contains integration checks.
- `docs/` contains current guides. `docs/history/` preserves older port notes.
- `artifacts/` and `test_build/` are local build output.

## Build and validate

Run these commands in PowerShell from the repository root. You need Windows, an installed Slay the Spire 2 **Public Beta v0.115.0**, a .NET SDK, and the .NET 9 runtime. The build was verified using SDK 8.0.422 and runtime 9.0.22.

### Compile and run checks

```powershell
.\build_current.ps1 -RunChecks
```

This writes the mod DLL to `artifacts\Act4FinalAscent.dll`. It uses game assemblies from the default Steam installation. For another library, add `-GameDir 'D:\SteamLibrary\steamapps\common\Slay the Spire 2'` to the build command.

### Create an installable ZIP

Use an installed or extracted Final Ascent release as the asset source. Point `$releaseAssets` at the installed Workshop item's folder or the extracted release folder that directly contains `Act4FinalAscent.pck` and the asset subfolders. In the default Steam library, the Workshop folder is `C:\Program Files (x86)\Steam\steamapps\workshop\content\2868840\3846899355`. The checkout needs the folders as well as the PCK.

```powershell
$releaseAssets = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\2868840\3846899355'
$assetPack = Join-Path $releaseAssets 'Act4FinalAscent.pck'
$folders = @{
    champ = 'assets/models/champ'; collector = 'assets/models/collector'
    automaton = 'assets/models/automaton'; torchHead = 'assets/models/torchHead'
    bronzeOrb = 'assets/models/bronzeOrb'; classicIcons = 'assets/icons/map'
    classicArenas = 'assets/arenas/original'
}

if (-not (Test-Path -LiteralPath $assetPack -PathType Leaf)) {
    throw "No Act4FinalAscent.pck in $releaseAssets"
}

New-Item -ItemType Directory -Path '.\artifacts' -Force | Out-Null
foreach ($folder in $folders.Keys) {
    $source = Join-Path $releaseAssets $folders[$folder]
    if (-not (Test-Path -LiteralPath $source -PathType Container)) {
        $source = Join-Path $releaseAssets $folder # Older releases use flat folders.
    }
    if (-not (Test-Path -LiteralPath $source -PathType Container)) {
        throw "Missing release asset folder: $source"
    }
    $destination = Join-Path '.\artifacts' $folder
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    Get-ChildItem -LiteralPath $source -Force | Copy-Item -Destination $destination -Recurse -Force -ErrorAction Stop
}

.\build_current.ps1 -RunChecks -AssetPack $assetPack -LosslessArt
```

The optional `-LosslessArt` switch requires Python 3.9+ and Pillow with WebP support on the build machine. It compresses staged model sheets and arenas, checks every decoded channel including transparency, and keeps PNGs with metadata or no size savings. The mod loads both formats directly.

The ZIP is written to `artifacts\Act4FinalAscent-<version>.zip`. The build leaves the game installation and saves alone. Game assemblies are compile-time references and stay out of the package. `build_mod.ps1` is the original Godot 4.5 Mono workflow for rebuilding the PCK from source. The ZIP recipe above is the verified release workflow.

For local builds, run `powershell -File .\tools\ExportClassicEncore.ps1 -Sts1Jar 'E:\GOG Games\Slay the Spire\desktop-1.0.jar'` before packaging. It extracts the additional boss art, map icons, VFX textures, and classic combat backgrounds, and bakes available Spine clips into ignored `artifacts` folders. The Act 2 bosses' available clips are already included: Champ has Attack, Hit, and Idle; Collector and Automaton have Idle; Torch Head has Idle and halberd slam.

## Workshop releases

Use the current [Mega Crit Workshop uploader](https://github.com/megacrit/sts2-mod-uploader/releases) and set both `minBranch` and `maxBranch` to `public-beta` in `workshop.json`. Start each Workshop change note with the mod version and link the exact Slay the Spire 2 Public Beta patch it targets. Include the same game patch link in the GitHub changelog. After uploading, have Steam download the item on `public-beta` and compare the downloaded package with the local release.

## Test shortcuts

Use a disposable singleplayer run and open the console with backtick.

| Command | Effect |
| --- | --- |
| `ascent route` | Rebuild Act 4 and enter its Ancient |
| `ascent cache` | Enter the Empyreal Cache |
| `ascent treasury` | Enter the Royal Treasury |
| `ascent library` | Enter the Grand Library |
| `ascent shop` | Enter a merchant room |
| `ascent boss` | Enter a fresh Architect fight with the current deck/items |
| `ascent midboss <champ\|collector\|automaton>` | Enter the chosen Act 4 midboss fight with your current deck and relics |
| `ascent intervene [awakened\|time\|donudeca]` | During any Final Ascent midboss fight, force the Architect interruption; optionally choose the follow-up boss |
| `ascent encore <awakened\|time\|donudeca>` | Test one Brutal follow-up boss directly |
| `ascent admin` | Enable the original mod's administrator test boosts |

Commands modify the active run and mark it custom. They reject transitions and multiplayer; only `ascent intervene` works during combat. Repeating supply commands can grant repeated rewards. Only `ascent admin` grants cheat boosts: at least 6 energy, +50 max/current HP, combat powers, and test cards. Repeated administrator activation does not stack its initial bonus.

## Mod compatibility

Final Ascent runs on its own and uses the native modded save directory. Vanilla saves stay separate during normal play. The built-in Save Sync panel copies between profiles only when you explicitly request a transfer.

When Unified Save Path or Unified Save Path Forked is loaded, the built-in Save Sync tab is disabled and Act 4 settings remain available. At startup, Final Ascent warns when another loaded mod may override a route, save, or reconnect hook that Final Ascent patches. The Final Ascent log lists the detected overlap.

**Dismiss** closes the warning for this session. **Never show again** remembers the listed overlaps for those mod versions. A changed version or a new overlap can produce a new warning. To reset saved choices on Windows, delete `%APPDATA%\SlayTheSpire2\Act4FinalAscent\ignored-mod-conflicts.txt`.

The detection covers known save-path replacements and selected Harmony patches. Compatibility with a particular set of mods still depends on testing the relevant gameplay.

## Validation limits

The build treats warnings as errors. Run `.\build_current.ps1 -RunChecks` for the current checks covering route and save behavior, hook targets, localization fallback, and removal safety.

Complete boss combat, victory/save-resume, live multiplayer, controller navigation, and Steam Link layout still require gameplay testing. Passing these checks does not establish that every runtime path is correct.

## Source layout

| Path | Purpose |
| --- | --- |
| `src/Act4Placeholder/Architect/` | Boss phases, summons, powers |
| `src/Act4Placeholder/Rewards/` | Supply events and book choices |
| `src/Act4Placeholder/Patches/` | Runtime and compatibility hooks |
| `src/Act4Placeholder/UI/` | Menus and save tools |
| `src/Act4Placeholder/Map/` | Standard and Blitz routes |
| `pack/` | Assets and localization |
| `tests/` | Managed regression checks |

The internal `Act4Placeholder` name is retained for compatibility.

## Credits and license

- **Games and original game artwork:** [Mega Crit](https://www.megacrit.com/) developed Slay the Spire and Slay the Spire 2. Credit for the original characters, enemy designs, sprites, animations, arena artwork, and UI artwork used or referenced here belongs to Mega Crit and the original game artists.
- **Original Final Ascent:** [kphxgames and the original Act 4: Final Ascent contributors](https://github.com/kphxgames/Act4FinalAscent) created the original mod, its custom Architect encounter, and the original mod artwork and effects carried forward in this fork.
- **Compatibility and Blitz fork:** brbk4498 maintains the fork. Its optional AI-enhanced arena backgrounds and AI-assisted map icons are based on Mega Crit’s original designs.
- The upstream [MIT license and copyright notices](LICENSE) are preserved. Game-derived artwork remains the property of its respective rights holders.
- This is an unofficial fan project. Mega Crit and the upstream maintainers do not endorse it.

Upstream documents GitHub Copilot assistance in developing the original mod. This fork also uses AI-assisted coding and review.
