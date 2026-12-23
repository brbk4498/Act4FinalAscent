# The Champ: local animated encounter

## Version 0.3.17: sprite and intent layout

Champ, Collector, Automaton, Torch Head and Bronze Orb sprites now derive their ground position and scale from actual idle-frame artwork bounds. Explicit target dimensions replace the extra minion shrink. Native cached hitbox/reticle/intent/health-bar geometry is refreshed after fitting and repositioning, and later hidden-scaffold bound changes keep using the custom geometry. All 21 moves have intent-type regression coverage. Bronze Orbs have a larger, raised floating row; Torch Heads remain grounded. The original City arena uses explicit linear mipmap sampling. The original textures still limit its detail; no AI arena/model replacements are installed. Live in-game layout verification remains outstanding.

## Version 0.3.15: restore elite rewards

All three classic minibosses now award one normal-pool relic, a three-card rare choice and the native elite potion chance. Standard retains native elite gold plus the original mod's extra 110–160 gold. Blitz gives no gold and uses this one-relic structure instead of its native two-relic/no-potion replacement. The former classic-only relic whitelist and Circlet fallback are removed. The Architect finale still has no card reward. Native card-generation flags, pool modifiers and reroll behavior are preserved, with rare-only boss rarity odds forced in both modes for these fights.

## Version 0.3.14: visual corrections and Ancient variety

Approved C1/L1/B1/A1 map symbols replace the old emblems/mask on Standard and Blitz maps independently of the model-art preference. The City backdrop now compensates for its centered parent and scale, and resizes with the viewport. Champ sheets have been re-exported with corrected rotated atlas handling and explicit skeleton-origin metadata, restoring the disconnected shield-side arm. Classic sprites/minions stop animation and fade downward on death; the original Champ has only Idle/Attack/Hit clips, so this is a Godot effect rather than an original death clip.

New Act 4 generation draws from all unlocked Ancient pools, including shared Ancients, excluding prior-act history and scheduled Ancients. The draw uses the run seed and survives save/resume without rerolling. Existing generated Act 4s keep their saved Ancient.

## Version 0.3.13: artwork preference

The built-in Act 4 panel and optional ModConfig integration share a machine-local artwork preference. Original STS1 art is the default. AI model art remains unavailable until the reviewed models, full animation sheets and arena textures are approved and installed together under `ai-art/`; generated model concept previews are not installed. A missing/incomplete pack falls back to original artwork. Approved map icons are shared between styles. RitsuLib is not a dependency or integration.

## Version 0.3.12: original City arena

The three classic miniboss fights use artwork from STS1's `cityScene/scene.atlas` and its page textures. The converter in `tools/ExportCity.java` rebuilds the backdrop at its original 1920x1080 screen offsets, then emits `classicArenas/city.png`, `city-glow.png`, `collector.png`, and `collector-glow.png`. The Collector variant includes its original throne. The regular City variant is shared by Champ and Automaton. Glow is additive and pulses in Godot. Static original foreground art is kept behind actors so it cannot block targeting or card UI. STS1's randomized pillars/fireflies are not recreated. The Architect retains its existing arena. Source assets remain local game-derived content, outside version control; no Workshop upload is performed.

## Version 0.3.10: three-boss pool

The mid-act slot now selects The Champ, The Collector, or Bronze Automaton with equal seeded odds. The selection uses a dedicated seed derived from the run seed and map coordinate, so retries do not reroll it. Saved combat rooms use their serialized encounter IDs. Each encounter retains elite room semantics and awards exactly one unowned returning STS1 relic from 21 classics already implemented by STS2. Card, gold, potion and extra relic rewards are removed at creation and after reward hooks. Circlet is the repeatable classic fallback if the whole eligible set is owned.

Collector: 230 HP Blitz / 300 Standard; summons up to two Torch Heads (28 / 38 HP), buffs allies, and applies Weak/Vulnerable/Frail on turn four. Bronze Automaton: 240 / 320 HP, starts with 3 Artifact, summons two Bronze Orbs (30 / 45 HP), then cycles Flail, Boost, Flail, Boost, Hyper Beam, Recover. Bronze Orbs capture a card from a living player's draw/discard pile and return it to hand when killed; otherwise they alternate support block and beam attacks. Both boss patterns are adaptations, not exact STS1 AI copies. Original Collector and Automaton skeletons supply idle animation; attack motion and hit feedback are implemented in Godot. Torch Head uses its original idle/slam animations plus recreated green particles. Bronze Orb uses its original still texture with a hover motion.

The compact animation converter now handles rotated atlas regions correctly and fits all sampled poses within the frame. Converted local game assets remain outside source control. This package contains no uninstall scripts or helper executables. Gameplay, live multiplayer, card capture/return, and balance still need in-game testing.

The mid-act elite in Final Ascent now becomes The Champ in Standard and Blitz. The room remains an elite so its victory continues the route and gives the usual elite rewards. The Architect is still the final boss.

This is an adapted encounter, not a claim of a frame-perfect STS1 port. It uses Heavy Slash, Face Slap, Defensive Stance, Gloat, Anger, and Execute in a predictable rotation. At half health Anger replaces the current intent, cleanses debuffs and gains Strength; Execute follows on the next turn. Later Executes have two other moves between them. Native Plating replaces STS1 Metallicize. Initial HP is 300 in Blitz and 420 in Standard, before existing multiplayer scaling. Live balance testing remains outstanding.

The Idle, Attack and Hit sprite sheets come from the original Champ skeleton, atlas and texture in the user's installed STS1 `desktop-1.0.jar`. `tools/ExportChamp.java` uses that game's own animation runtime to bake mesh deformation and bone animations at 30 FPS. This avoids loading legacy Spine 3.4 files into the newer STS2 Spine runtime. The rendered sheets belong in `mods/Act4FinalAscent/champ/{Idle,Attack,Hit}.png`. They are local derived game assets, remain the property of Mega Crit, and are not in the source repository. No original game JAR/runtime is bundled.

The encounter uses the native Ironclad visual scaffold for targeting and death effects, hides that scaffold's artwork, and displays the original animated Champ in its place. This still needs in-game checks for targeting, hit/death effects, multiplayer, and save/resume. All combat moves, encounter routing, and compile checks have isolated coverage; this is not a completed gameplay playthrough.

To reproduce the local sheets, compile `tools/ExportChamp.java` with the installed game's JAR on the classpath and run `ExportChamp <extracted-champ-directory> <output-directory>`. It expects `Champ.png`, `skeleton.json`, and `skeleton.atlas` extracted from `images/monsters/theCity/champ/`. Java annotation processing should be disabled with `-proc:none`. The supplied STS1 runtime remains a local tool dependency only.
