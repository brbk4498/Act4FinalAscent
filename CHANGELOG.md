# Fork changelog

Maintenance changes in the `compat-0.114-blitz` fork of [kphxgames/Act4FinalAscent](https://github.com/kphxgames/Act4FinalAscent). Slay the Spire 2 is developed by Mega Crit. Credit for the original Final Ascent mod and its custom Architect boss fight belongs to kphxgames and the original mod contributors. This is not a complete upstream release history.

## 0.3.129

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Show the Normal or Brutal choice only on the Architect's final Proceed page, so intermediate dialogue cannot display an early copy of the choice.
- Clear the visible route buttons when a co-op choice completes, including when a teammate's dialogue page is out of step.

## 0.3.128

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Center classic boss HP bars, status rows, and nameplates beneath the enlarged artwork, including after the game's deferred HP bar width update.

## 0.3.127

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Keep classic boss intent icons at normal UI size while centering them over enlarged boss artwork.

## 0.3.126

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Keep classic midboss and Brutal follow-up boss HP bars and status icons at the game's normal UI scale when their artwork is enlarged.
- Add a co-op revival safeguard for relic hooks during the Architect's final phase, with a log entry to diagnose any remaining relic issues.

## 0.3.125

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Moved Osty closer to the Necrobinder in classic midboss fights. Spaced crowded co-op characters apart and lowered the higher row, keeping the game's usual character sizes.
- Fixed a Time Eater co-op desync where a client could keep playing cards after Time Warp ended the turn on the host.
- Time Eater's Time Warp icon now shows the team's current card count during the fight.

## 0.3.124

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Brutal midboss intervention now ends the team turn automatically after the triggering card and queued actions resolve. Co-op card choices finish before the turn ends.

## 0.3.123

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Reviving a player during the Architect fight now restores relic and power effects, including Mummified Hand.

## 0.3.122

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Normal Act 4 now uses the former Brutal fights and keeps three Royal Treasury choices.
- Brutal bosses have more HP, attack during more setup turns, and deal more damage. Their Dominion effects are stronger.
- Brutal's follow-up boss now arrives after a 30% max-HP heal. Normal keeps the 50% heal.
- Guarded the co-op Architect host vote slot and deferred Time Eater turn end against stale runs.
- Reconnects can find Final Ascent's state after another mod's join data; missing Act 4 state now logs a warning.

## 0.3.121

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Fixed a co-op Act 4 entry failure when the host chose a difficulty while another player was still on an earlier Architect dialogue page.

## 0.3.120

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- The host's Act 4 choice now starts the co-op transition after the shared event finishes resolving, even when a teammate is on a different Architect dialogue page.
- Prevented duplicate Act 4 transitions and stale ready signals after leaving a run.
- Restored the previous act list if Act 4 room generation fails, and cleared pending transition state on errors.
- Updated the co-op waiting text to include the option to stop after Act 3.

## 0.3.119

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Fixed Act 4 entry waiting indefinitely when co-op players reached different Architect dialogue pages.

## 0.3.118

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Moved follow-up boss names below their HP bars.
- Increased each Brutal follow-up boss's health, damage and opening protection.
- The Architect's intervention now heals each surviving player for 50% of their maximum HP.
- The intervention waits for the current turn to finish before the follow-up boss enters.
- Champ combines Defensive Stance and Taunt into one setup turn.
- Added a short reveal when the Awakened One returns in its second form.
- Fixed Silver Tome allowing the Architect to retain Block in its last two phases.

## 0.3.117

- Moved shipped boss sheets, arena art, icons and VFX into the manifest-loaded PCK.
- Retained lossless WebP textures and support for older loose artwork packs.
- Removed the external vanilla relaunch action and moved artwork preferences to ModStorage.

## 0.3.116

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Compressed boss animations and arena artwork with lossless WebP. Original PNG packs still load.

## 0.3.115

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Restored the game's default size for players and pets in midboss and follow-up fights to keep animations aligned. Bosses and minions keep their larger size.

## 0.3.114

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Replaced Fossil Crossing with Cinder Cellar for the Brutal follow-up fight. Faint smoke drifts beneath the collapsed ceiling as cool light shifts across the brickwork.
- Enlarged the co-op party and follow-up bosses. Players and their pets now share a row when space allows.
- The Collector attacks while marking a Torch Head and buffing her team. Fireball always follows Mega Debuff.
- Brutal follow-up bosses enter with Block, hit harder and have more HP, especially in larger parties. The Awakened One and Time Eater start with 1 Artifact. The Awakened One uses Soul Strike on its second action.
- Fixed the Architect event staying open when entering Act 4 in solo and co-op.
- Matched the text size across Continue, Normal and Brutal at the Act 4 entrance. Shortened the Brutal description in Standard and Blitz.
- Moved the right Torch Head left and slightly down to clear the Collector's throne.

## 0.3.113

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Added Fossil Crossing for the Brutal follow-up fight, with subtle lantern flicker. The original arena is available through the original art setting.
- Adjusted follow-up combat placement to keep four players, their pets, and both Donu and Deca on the battle floor as the window resizes.
- Lowered Act 4 enemy HP by 4% and powered attack damage by 5%, before rounding, across all ascensions in Standard and Blitz, including Brutal.

## 0.3.112 (local test build)

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- The Architect's Brutal intervention plays ten rapid impacts during the blackout before revealing the new arena and follow-up boss.

## 0.3.111 (local test build)

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Rebalanced the Champ, Collector, Bronze Automaton, their summons, and all three Brutal follow-ups in Standard and Blitz. Classic fights use their own opening powers instead of stacking generic elite buffs.
- In Blitz and Brutal co-op, reduced the Champ's Anger Strength, the Collector's Rally burst and Vulnerable duration, and the Strength the Automaton gains from protected orbs. Orbs support on Hyper Beam turns.
- Shortened follow-up fights and reduced Curiosity's Strength ramp, Time Eater's Haste heal, and Donu and Deca's buffs or status pressure in Blitz and Brutal co-op.
- Reduced hallway Dominion bonuses, with lower values in Blitz, and give players two turns to remove Artifact before the Automaton's hallway rule checks it. The Cache and Architect's Decree show the new values.
- Eased native Act 4 hallway and elite HP at high Brutal ascensions and lowered hallway HP in Blitz.

## 0.3.110 (local test build)

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Lowered the Architect's HP and attack damage across all four phases in Brutal co-op.
- Reduced the summoned knights' HP again and capped the All or Nothing stun threshold at 15% in Brutal co-op.
- Shortened Block Piercer in phases 3 and 4 and slowed Oblivion's damage growth in Brutal co-op.

## 0.3.109 (local test build)

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Reduced the extra Brutal HP and damage scaling toward Standard A10 and Blitz A5, with a larger damage reduction for the Architect's phase 2 in co-op.
- Native enemies use their own Deadly Enemies damage changes without an additional Act 4 ascension multiplier.
- All or Nothing grants 12 Vigor instead of 50. The tooltip shows the new amount in every supported language.

## 0.3.108 (local test build)

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- In Brutal co-op phase 2, the Spectral Knight uses Hex on beam turns, and the Architect uses a setup move if his heavy attack lines up with Soul Slash.
- The Architect's phase 2 debuff keeps Weak and Chains of Binding and drops Vulnerable in Brutal co-op.
- The Spectral Knight and Magi Knight have 25% less HP when summoned in Brutal co-op phase 2.

## 0.3.107

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- The Architect waits for card plays already sent and for active card choices to finish before ending the turn in co-op.
- Fixed a duplicate Architect event choice that could arrive after the player had already finished the event.

## 0.3.106 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Skip a duplicate Architect event choice for a player whose event has already finished.
- The multiplayer retaliation timing issue is still under investigation.

## 0.3.105

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Preserve a snapshot of the current profile before Save Sync recovery and stage history before replacing it.
- Write Final Ascent's progression stores using temporary files and replace them only after the write succeeds.
- Pick the Brutal follow-up from the run seed and map position without consuming the shared combat RNG.
- Limit the rest-site exception workaround to the known unexpected-act error and correct two Korean victory lines.

## 0.3.104 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Changed the Architect's shadow-death stun to resolve inside the awaited combat death hook, addressing a co-op desync seen in 0.3.86.

## 0.3.103

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- In Brutal, the Architect interrupts the Act 4 midboss and summons an Act 3 boss. The team heals 20% of max HP before the follow-up.
- The interruption can happen on any turn. If the follow-up fails to spawn, the fight falls back to a normal midboss defeat.
- Added Awakened One, Time Eater, and Donu and Deca with their original sprites, animations, and arena.
- Time Eater's shared card limit scales with party size, and its turn end waits for co-op actions to finish.
- Updated boss presentation, power icons, shadows, and test commands.

The co-op interruption and Time Eater turn end still require live multiplayer testing.

## 0.3.102 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- The Architect's Brutal midboss interruption can occur on any turn.

## 0.3.101 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Added the Brutal Architect interruption and Act 3 boss follow-up encounters.
- Restored Time Eater's team turn-ending effect with party-size card limits and a synchronized action queue.
- Updated classic boss sizes, animations, effects, tooltip icons, and test commands.
- Kept the Act 1 boss implementations in source while excluding them from the build.

The new co-op turn-ending and transition sequences require live multiplayer testing.

## 0.3.98 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Reworked Deca's baked floor shadow across its idle, hit, and attack animation sheets.

## 0.3.96 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Slowed the Architect's judgment sequence, centered the symbol, and added a visible gold crack and a fully black stage transition.
- Adjusted classic boss shadow rendering and added the selected follow-up boss name to the log.

## 0.3.95 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Replaced the Architect's interruption beam with a judgment symbol, impact, and flash before the follow-up fight.
- Softened baked shadows on the classic bosses and restored floor shadows for Donu and Deca.

## 0.3.94 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Replaced the drawn interruption beam with the Architect fight's hyperbeam and impact effect, fired from offscreen.
- Added a brief dark transition between the midboss arena and the follow-up stage.
- Matched Donu and Deca's floor shadows while keeping their shared character scale.
- Loaded follow-up boss names before they appear to avoid missing-name warnings.

## 0.3.93 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Fixed the Architect interruption failing to summon a follow-up after the midboss died. The follow-up now joins combat before the midboss is removed.
- Made the interruption more visible with an elevated Architect entrance, a charged magenta beam, a larger impact, and screen shake. The test command pauses briefly so the console can be closed before the effect plays.
- Doom and other direct-death effects now summon the follow-up before the midboss leaves combat.

## 0.3.92 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- `ascent intervene` now works in a Final Ascent midboss fight in Standard as well as Brutal. It attaches the transition power for testing when the fight does not already have it.

## 0.3.91 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Added `ascent intervene` to test the Architect's Brutal midboss interruption. Add `awakened`, `time`, or `donudeca` to choose the follow-up.
- Poison and other HP loss can queue the interruption; Doom kills use the death fallback. The blast now charges before the Architect finishes the midboss.
- Adjusted the Act 3 follow-up bosses: Awakened One regenerates and carries Strength into phase two, Time Eater's Haste cleanses and heals to half, and Donu and Deca keep their alternating support and attack pattern at reduced damage.
- Kept the Time Eater's twelve-card Strength and Block penalty without forcibly ending a co-op player's turn.
- Attached the Brutal transition before Collector and Automaton art loads.

## 0.3.90 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- In Brutal, a midboss reduced to 10% HP within four turns is finished by an Architect blast after the current card resolves.
- The Architect calls in Awakened One, Time Eater, or Donu and Deca. Each living player heals for 20% of max HP before the next fight.
- Act 1 bosses remain available through the direct test command.

## 0.3.89 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Added the original Slay the Spire 1 Act 1 and Act 3 combat stage backgrounds for Brutal follow-up bosses and direct boss tests.
- Kept the existing Act 4 arena for the opening midboss fight.
- Added the Collector's original curse stake texture from the STS1 effects atlas.

## 0.3.88 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- Added original STS1 boss map icons and outlines, plus Curiosity, Mode Shift, Sharp Hide, and Time Warp power icons.
- Imported the classic attack, fire, beam, impact, and aura textures used by the bosses and hooked up brief combat effects.
- Added Hexaghost's shadow and the Guardian's orb textures to the asset pack.

## 0.3.87 (local test build)

Targets Slay the Spire 2 Public Beta v0.115.0.

- In Brutal, defeating the Act 4 midboss within four turns triggers an explosion and a second boss fight. Living players heal for 20% of max HP.
- Added Awakened One, Time Eater, Donu and Deca, Slime Boss, The Guardian, and Hexaghost to the possible follow-up fights.
- Added their combat moves and imported the available Slay the Spire 1 animation clips. Hexaghost uses its original layered textures.
- Gave Awakened One its second form after the first health bar falls. Time Eater's twelve-card clock grants Strength and Block without interrupting a co-op card choice.
- Added `ascent encore <boss>` shortcuts to test each follow-up fight.

## 0.3.86

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Removed the fixed five-second pause when retrying Architect retaliation and stopped local co-op timers from forcing turn end.
- Reduced per-hit counter work for All or Nothing and Judgment.
- Removed unused Treasury reward screens and updated the route and balance documentation.
- Corrected the in-game version and Chinese, Japanese, and Korean victory text.
- Made Architect retaliation wait for co-op card choices, including choices started while retaliation is being queued.
- Limited the hand-selection cancellation to solo Architect retaliation.
- Organized packaged artwork and fixed the Bronze Orb asset path. The AI arena remains the default.

## 0.3.83 - 2026-12-23

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Reduced per-hit Architect counter updates and avoided serializing the whole run for periodic log updates.
- Restored the Architect's co-op turn interruption after pending player actions and choices resolve.

## 0.3.82 - 2026-12-23

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Prevented Architect Retaliation from interrupting co-op player choices; the counterattack now waits for the enemy turn in co-op.

## 0.3.81 - 2026-12-22

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Renamed Dominion Stone to Architect’s Decree.
- Improved the Collector's nameplate spacing and made Final Ascent's monster source label easier to read.
- Reduced the Architect's Shadow Thorns from 5 to 3, or from 7 to 4 in Brutal.
- Increased the Empyreal Cache combat buff by 1 Strength and Dexterity for solo players and the eligible co-op player.
- Increased midboss health and attack damage in Brutal Act 4, including stronger Torch Head and Bronze Orb attacks.

## 0.3.80 - 2026-12-20

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Redrew the Architect's top-bar icon and adjusted its size in Standard and Blitz.

## 0.3.79 - 2026-12-19

- Updated the Architect top-bar icon with a simplified mask design.

## 0.3.78 - 2026-12-19

- Restored the colored Architect icon to the Standard and Blitz top bars.

## 0.3.77 - 2026-12-19

- Restored the Champ's Taunt and original Face Slap debuffs.
- Increased the Collector's Strength buff and made Bronze Orb Stasis choose randomly among the highest-rarity cards.

## 0.3.76 - 2026-12-19

- Tuned Act 4 normal-fight HP by monster and adjusted the knight trio's HP.
- Reduced the Empyreal Cache combat buffs in solo and co-op.

## 0.3.75 - 2026-12-19

- Increased classic midboss health and attack damage.
- Added Dominion effects to the Champ, Collector and Bronze Automaton fights.

## 0.3.74 - 2026-12-19

- Removed the second shop from newly generated Blitz Act 4 routes in solo and co-op.

## 0.3.73 - 2026-12-19

- Updated the Architect map and top-bar icon with a new mask design.

## 0.3.72 - 2026-12-19

- Redrew the Dominion Stone icon and adjusted its canvas to match the size of other relics.

## 0.3.71 - 2026-12-19

- Fixed the Standard top bar showing the wrong boss icon in Act 4.

## 0.3.70 - 2026-12-19

- Fixed the Dominion Stone icon showing the missing-art placeholder.

## 0.3.69 - 2026-12-19

- Increased classic midboss health and damage, strengthened Dominion rules and added a Dominion Stone reminder.
- Increased Architect health in phases 1–3 and heavy attack damage.

## 0.3.68 - 2026-12-19

- Increased Champ and Collector attack damage and added an attack to Collector's summon turn.
- Increased Champ and Collector Dominion Strength bonuses to 3 and 4.

## 0.3.67 - 2026-12-19

- Repositioned players, pets, bosses and summons in the classic midboss arenas. Softened the Champ's floor shadow.
- Bronze Automaton attacks once when summoning its orbs. In normal Act 4 encounters under its Dominion, enemies that keep Artifact through round one gain 2 Strength.

## 0.3.66 - 2026-12-19

- Redrew the Kiln District arena and Collector's throne. Fire moves behind the furnace grate and inside the throne vents.

## 0.3.65 - 2026-12-19

- Fixed visible flame outlines in the Kiln District tower windows.

## 0.3.64 - 2026-12-19

- Softened the Kiln District tower's window lights.

## 0.3.63 - 2026-12-19

- Made the Kiln District lighting flicker gently at irregular rates, with a livelier furnace.

## 0.3.62 - 2026-12-19

- Added subtle flame movement to the Kiln District torches and furnace.

## 0.3.61 - 2026-12-19

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Completed Simplified and Traditional Chinese text for Act 4 events, Architect powers, and artwork settings.
- Fixed classic midboss names and move descriptions appearing in English in Chinese.

## 0.3.60 - 2026-12-18

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Made the Kiln District background the default for new artwork settings.
- Choose **Original STS1 art** in the Act 4 main-menu settings for the original Slay the Spire 1 midboss arenas and Collector throne. The same choice is available under Settings → Mods → Act 4: Final Ascent when ModConfig is installed.

## 0.3.59 - 2026-12-18

- Updated the Standard-mode boss icon to use the Architect's map artwork.

## 0.3.58 - 2026-12-18

- Fixed the midboss test command sometimes loading a different boss.

## 0.3.57 - 2026-12-18

- Softened the Kiln District background, removed moving smoke, and moved the Collector's Torch Heads away from the throne and cards.

## 0.3.56 - 2026-12-18

- Replaced the optional AI arenas for all three Act 4 midbosses with Kiln District, with drifting chimney smoke and flickering furnace light.
- Added a matching Collector throne for Kiln District. Both arena styles seat the Collector on the cushion.

## 0.3.55 - 2026-12-18

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Shifted the Collector up and left to line up with the throne cushion.

## 0.3.54 - 2026-12-18

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Window light and floor reflections flicker at different rates in the classic boss arenas, with both background art settings.

## 0.3.53 - 2026-12-18

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Anchored the Collector to the throne and moved both Torch Heads onto the floor to its left.
- Breaking the Collector's Torch Rally now updates the Collector's intent.
- In co-op, Bronze Orbs prefer different players for Stasis when both players have a card available.
- Added `ascent midboss champ`, `ascent midboss collector`, and `ascent midboss automaton` for solo testing.

## 0.3.52 - 2026-12-18

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Brutal Blitz Act 4 has one shop before the midboss. Existing Act 4 saves keep their routes.

## 0.3.51 - 2026-12-18

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- The Empyreal Cache previews the upcoming midboss and its Dominion in Standard and Blitz. The rule applies to normal Act 4 fights before the midboss.
- The Champ gives enemies 2 Strength the first time they drop below half HP.
- The Collector gives the surviving enemy with the most Max HP 3 Strength when the first enemy dies.
- Bronze Automaton gives enemies 1 Artifact at the start of combat. Enemies with Artifact gain 2 Strength at the end of round 2.

## 0.3.50 - 2026-12-18

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- The Champ enrages at 60% HP. Deal 15% of his max HP before his first Execute to force Heavy Slash instead.
- The Collector marks a Torch Head on turn 3. Defeat it before her next turn to stop her Strength gain and the Torch Heads' extra attacks.
- Bronze Automaton fires Hyper Beam on turn 4. Each defeated Bronze Orb removes one of its three hits.
- New Architect’s Wagers give the midboss 50% more max HP in solo or 25% more in co-op.

## 0.3.49 - 2026-12-17

Targets [Slay the Spire 2 Public Beta v0.115.0](https://store.steampowered.com/news/app/2868840/view/737064457493021249).

- Fixed Final Ascent replacing another mod's fourth-act map and boss.
- Fixed the Architect victory banner being able to stall the end of a run.
- Fixed hovering over a power icon before it finishes loading.
- Preloaded the Architect's fight background, summons, power icons, and effects.

## 0.3.48 - 2026-12-17

- Standard solo players choose a full heal, 15% more max HP with a matching heal, or a card copy at the end of the Royal Treasury.
- In Standard co-op, the Architect delays its phase 3 multi-hit once if it lines up with Shadow Ironclad's multi-hit.
- Blitz solo players can swap the second shop for a rest site before the midboss.
- The Royal Treasury gives 25% more max HP and a full heal in Blitz co-op.

## 0.3.47 - 2026-12-17

- Increased the Champ's Blitz Heavy Slash from 14 to 16 damage and Execute from 8 to 9 damage per hit.
- The Champ now uses Heavy Slash before gaining Strength on his Anger turn.

## 0.3.46 - 2026-12-17

- Used the native act banner style and animation for the Architect victory text.

## 0.3.45 - 2026-12-16

- Reduced Architect HP by 10% in the first two phases in co-op.
- Replaced the instant phase 3 opening laser with a defensive setup turn followed by a telegraphed multi-hit.

## 0.3.44 - 2026-12-16

- Fixed Act 3 snapshot saving when entering Act 4.
- Preloaded the Architect map and run history icons.
- Fixed missing Fogmog and shadow sound references and guarded against missing copied animations during the Architect fight.

## 0.3.43 - 2026-12-16

- The Champ opens with Heavy Slash and attacks more often.
- Reduced the co-op Wager HP bonus to 20%. Solo remains at 40%.
- Restarted native elite music for the Act 4 midbosses and moved co-op players away from the edge of the arena.
- Kept the Architect map icon visible when the room is selected.

## 0.3.42 - 2026-12-16

- Fixed a Judgment badge error that could occur when power icons loaded during combat.
- Cleaned up the Act 4 difficulty choices, Empyreal Cache, and Royal Treasury text.

## 0.3.41 - 2026-12-16

- Raised the midboss HP bonus to 40% for new wagers and removed the card upgrade. The bonus rare relic remains.

## 0.3.40 - 2026-12-13

- Moved the Judgment damage counter beneath its icon and sized it to fit the power slot.

## 0.3.39 - 2026-12-13

- The first linked shadow kill delays full Oblivion by one turn. Each kill still drains 10% of the Architect's max HP.
- Judgment now shows the exact HP damage remaining before it strips player buffs.

## 0.3.38 - 2026-12-13

- Raised the Architect's heavy attacks by 2 base damage in all four phases, in Standard and Blitz.

## 0.3.37 - 2026-12-13

- Raised the midboss HP bonus for new wagers to 30% and added a bonus rare relic alongside the card upgrade.

## 0.3.36 - 2026-12-13

- Added the Architect’s Wager to the Empyreal Cache in Standard and Blitz. Accept to fight the named midboss with 15% more Max HP and earn a card upgrade on victory.

## 0.3.35 - 2026-12-13

- Fixed the Act 4 entry banner showing the act number twice.

## 0.3.34 - 2026-12-13

- Use the native act-entry banner for Final Ascent.

## 0.3.33 - 2026-12-11

- Ignore RitsuLib in the potential hook-overlap warning.

## 0.3.32 - 2026-12-11

- Update character statistics, run history and save checks for STS2 Public Beta v0.115.0.
- Recognize the reviewed RitsuLib 0.6.19 map-listener optimization in compatibility warnings.

## 0.3.31 - 2026-12-07

- Avoid a compatibility warning for the reviewed RitsuLib 0.6.17 map-listener optimization. Other overlaps remain subject to detection.

## 0.3.30 - 2026-12-06

- Remove an outdated card-return guard that failed on the current game version. The game now safely handles the hand insertion itself.

## 0.3.29 - 2026-12-06

- Blitz classic midbosses now award two relics, a choice of three rare cards, and the native elite potion chance.

## 0.3.28 - 2026-12-06

- Increase Blitz Champ, Collector, and Bronze Automaton base HP to 90% of their Standard values.

## 0.3.27 - 2026-12-06

- Move Shadow Fool away from player and pet hitboxes when the multiplayer formation overlaps it.

## 0.3.26 - 2026-11-29

- Disable the built-in Save Sync tab when Unified Save Path is loaded, while keeping Act 4 settings available.
- Remove the save-path conflict warning for this combination.

## 0.3.25 - 2026-11-29

- Move Shadow Fool to the open space to the right of the left-side shadows.

## 0.3.24 - 2026-11-29

- Show a dismissible startup warning when a loaded mod may override shared route, save, or multiplayer hooks. Players can hide the same warning permanently.
- Localize the compatibility warning and Shadow Fool in Simplified and Traditional Chinese. Use English fallback for missing translations.
- Keep vanilla and modded save paths separate. The optional Save Sync tool resolves each destination explicitly without changing the game-wide save mode.

## 0.3.23 — 2026-11-28

- Added Shadow Fool as the Architect’s sixth phase-four Linked Shadow, using the base game’s Fool model.
- Spread 685 solo HP across the six Linked Shadows. Each shadow drains 10% of the Architect's max HP when defeated.

## 0.3.22 — 2026-11-28

- Remove the full RunManager.ToSave fallback from map-ready Grand Library book restoration. Missing per-run book entries are expected before the library and now leave flags unchanged rather than snapshotting a run while its map/drawing UI is being constructed.
- Resolve restoration directly from the existing persisted run key. Defer safely when RNG, players or start time are not initialized, and retry read-only restoration when the map opens.
- Extract UI-independent book-flag application/restoration logic, preserving the existing lowest-set-bit policy. Keep book-choice file format, initial save-load restoration, multiplayer join synchronization and choice persistence intact.
- Include exception type/stack in any future unexpected restoration warning for diagnosis.
- Add 16 checks for incomplete identities, saved-key compatibility, missing choices, all four book flags, cross-run isolation, flag preservation and absence of ToSave calls from map-ready restoration.

## 0.3.21 — 2026-11-28

- Fix oversized, upward-shifted custom icon shadows. Inspection of the native Blitz, Standard and boss-map scene files showed that Outline is a child of Icon; copying Icon's outer offsets into the child applied padding twice.
- Use full-parent anchors and zero offsets for child outline controls, while retaining offset copying for sibling layouts. Keep native shadow color/opacity and all approved icon artwork/sizing unchanged.
- Add child/sibling coordinate-space regression checks.

## 0.3.20 — 2026-11-28

- Inspect the installed game's actual map_monster, map_elite, map_unknown and outline textures rather than using screenshots alone. Use native elite plum/dusty-rose color relationships for the three classic midboss emblems and the native muted-gold palette for the Architect tower, preserving their approved identities.
- Replace broad dry-brush strokes and polished shading with compact cutout-like facets, irregular chipped contours and restrained native-style texture.
- Restore outlines for all four custom boss icons. Generate a cached white silhouette expanded by six pixels at the 256-pixel working size, matching the native outline-asset convention. Preserve native map tint/hover/travel modulation rather than baking white or dark borders into that mask.
- Align outline anchors/offsets with each icon so the Architect's different Blitz slot is handled correctly. Use the same texture/outline application helper on Standard maps and the Blitz top bar.
- Add six outline tests for dilation, fill/color, transparency, antialiased alpha, source preservation and padding.

## 0.3.19 — 2026-11-28

- Revise the approved four map symbols to use muted matte paint, irregular brown contours and worn brush edges instead of the overly smooth polished finish. Preserve each selected emblem's identity.
- Increase classic miniboss visible extent from 136 to 176 pixels in the cached 256-pixel canvas. Give the Architect a separate 224-pixel extent to compensate for the smaller native final-boss slot. Keep aspect ratio, centering and transparent padding.
- Update sizing checks and add separate boss-slot/miniboss-slot regressions. Full visual comparison in the running game remains outstanding.

## 0.3.18 — 2026-11-28

- Add the user-approved C1 and T1 faithful-cleanup AI backgrounds for the shared Champ/Automaton City arena and Collector throne arena. Preserve the original files and package the enhanced pair separately under ai-art/classicArenas.
- Add an independent AI-backgrounds choice to the built-in artwork dropdown and optional ModConfig integration. Boss model animation assets remain original. The complete AI-model option still requires a finished model pack.
- Save background preference separately from model preference. Missing/incomplete enhanced arena pairs fall back to originals. Use the enhanced images' baked lighting instead of layering the original glow masks over redrawn pixels.
- Add six background pack/persistence/fallback checks.

## 0.3.17 — 2026-11-28

- Fit Champ, Collector, Automaton, Torch Head and Bronze Orb sprites from their actual idle alpha bounds to explicit model dimensions, preserving aspect ratio and placing their visible baseline on the creature origin. Keep attack lunges and Orb hover offsets relative to the fitted resting position.
- Rebuild targeting bounds, VFX center and intent anchors around the replacement artwork, then explicitly refresh NCreature's cached hitbox/reticle/intent/health-bar layout. Redirect later hidden-scaffold bound updates to the replacement geometry so intent icons no longer sit on boss faces or float far above summons.
- Remove the additional 0.75 minion shrink. Give Bronze Orbs a 155-unit target height and raise their row beside Automaton; retain grounded Torch Heads. Space summons symmetrically and clamp their spawn positions away from viewport edges.
- Generate mipmaps and explicitly enable linear mipmapped filtering on both City arena layers. Preserve the original STS1 artwork; this corrects sampling and does not claim to add detail beyond the source textures.
- Audit all 21 moves across the three bosses and two summon types, including summon/buff/debuff/stun and single/multi-hit intents. Add checks for sprite grounding, target dimensions, intent clearance, native cache refresh and summon row placement.

## 0.3.16 — 2026-11-28

- Normalize all four approved custom map symbols to the native monster icon's visible proportions: 68 pixels maximum visible extent in a 128-pixel canvas (136 in the cached 256-pixel texture). Crop source transparency, preserve aspect ratio and center the resized artwork on a transparent canvas before mipmap generation.
- Share the normalization between Champ, Collector, Bronze Automaton and Architect on both Blitz's top bar and Standard maps. Keep native controls, hitboxes and layout sizes intact; the Automaton no longer fills the entire icon slot.
- Add ten size, centering, padding and aspect-ratio regression checks.

## 0.3.15 — 2026-11-28

- Restore the original elite reward structure for Champ, Collector and Bronze Automaton: one native random relic, a card choice and the native potion roll. Remove the custom 21-relic whitelist, Circlet fallback and reward-list clearing.
- Change the card choice to three rare cards using the native boss rarity odds in both modes. Keep combat flags, character/pool modifiers and RNG intact; rerolls go through the same rarity hook. Scope this to encounter card rewards in Act 4 classic miniboss rooms.
- In Blitz, bypass its special two-relic elite replacement for these three fights so the original one-relic/potion-roll structure applies. Remove gold before offering, including gold appended by late reward hooks.
- Standard keeps native elite gold plus the original Final Ascent extra 110–160 gold. Leave ordinary fights and the Architect's no-card finale behavior in place.
- Add regression checks for all three bosses, mode/source/act scope, native Blitz override fallback, rare-generation hooks, reroll flags/RNG and preservation of relic/potion/card rewards through final filtering.

## 0.3.14 — 2026-11-28

- Replace the three classic boss symbols with the user-approved C1 Champ, L1 Collector and B1 Automaton designs, and replace the Architect mask with the approved A1 golden tower. Use transparent PNGs on Standard maps and the Blitz top bar. Remove mismatched old STS1 outlines; generate mipmaps for small-scale rendering. These approved UI icons apply to both model-art preferences.
- Choose Act 4's Ancient from all unlocked act pools plus unlocked shared Ancients, rather than Glory's three candidates alone. Exclude the first three acts' scheduled Ancients and actual Ancient room history; deduplicate and sort candidates before a separate seed-stable draw. No reroll on reload and no deliberate fallback to a seen Ancient. Existing generated Act 4s retain their saved choice.
- Fit the City arena against the actual viewport in its parent's coordinate system, compensating for the centered native background origin and parent scale. Refit on viewport resize and detach the resize handler on exit.
- Re-export the Champ using the corrected rotated-atlas converter. Restore the missing shield-side arm segment. Record the baked skeleton origin and use it when placing the sprite so its ground position stays correct across clips.
- Add a scoped fade/downward death effect for the rendered classic bosses and minions. Stop sprite playback and Torch Head particles on death. This is a Godot effect; the original Champ skeleton contains no dedicated death clip.
- Add Ancient-pool, history, backdrop transform, sprite-origin and death-effect scope regression checks.

## 0.3.13 — 2026-11-28

- Add a local, persistent Original STS1 art / AI art selector in the built-in Act 4 settings. Original art is the default. AI selection requires a complete approved animation, portrait, and arena pack; preview concepts are not installed.
- Add optional ModConfig integration for the same artwork preference through its public reflection API. ModConfig is not required and there is no RitsuLib dependency or integration.
- Keep the local preference authoritative when ModConfig is installed or removed. Missing or incomplete AI assets fall back together to the original art, avoiding mixed animation packs.

## 0.3.12 — 2026-11-28

- Reassemble the original STS1 City arena from the locally installed game's atlas, preserving layer trim offsets, floor, ceiling, midground, and foreground artwork. The Collector gets the original throne layer; Champ and Automaton share the regular City variant as in STS1.
- Add original glow artwork with subtle additive pulsing. Fit/crop the 1920x1080 composition to the background area and keep all artwork behind actors/UI. This is an adapted composition, without STS1's randomized pillars or firefly simulation.
- Limit the replacement to the three classic miniboss encounters; preserve the Architect arena and other fights. Add four scope regression checks.
- Include the four converted arena PNGs in the local package; no game archive or runtime dependency is shipped.

## 0.3.11 — 2026-11-28

- Use the original STS1 Champ, Collector, and Bronze Automaton map portraits and outlines for the mid-act encounter on both Standard maps and the Blitz top bar.
- Predict unvisited encounters using the same run seed and exact map coordinates as the encounter selector. Resolve current/visited encounters from their actual IDs so older saved Champ fights retain matching icons; leave previously visited vanilla elites alone.
- Package the six locally extracted icon textures without changing native map assets or the Architect finale icon.
- Added six icon identity/history regression checks and registered the normal-map icon patch in the explicit initializer.

## 0.3.10 — 2026-11-28

- Act 4's elite slot selects The Champ, The Collector or Bronze Automaton with equal seeded odds. Selection is stable for a run/map coordinate and does not consume gameplay RNG; saved rooms retain their encounter IDs.
- Added Collector with Torch Heads, resummoning, a turn-four Mega Debuff and team Strength buffs. Added Bronze Automaton with Artifact, two Bronze Orbs, Stasis card capture/return, and its Flail/Boost/Hyper Beam/recovery cycle. These are adapted, preliminarily tuned encounters.
- Miniboss victories give exactly one unowned returning STS1 relic from a 21-relic whitelist already present in STS2. Remove card/gold/potion/extra relic rewards, including additions from generation hooks. Circlet is the repeatable classic fallback when every eligible classic is owned.
- No gold-dependent or rest-site relics are in this reward pool. The Architect's terminal card-reward suppression is retained.
- Converted locally installed Collector, Automaton and Torch Head animation data. Bronze Orb uses its original static image with a hover effect. Recreated Torch Head fire particles. Compact 20 FPS sheets and shared weak frame caches limit duplicate texture allocations.
- Fixed rotated atlas region handling in the conversion tool and fit all animation poses inside the exported frame bounds.
- Added regression checks for deterministic/equal-weight selection, reward normalization, relic availability, and the Collector/Automaton move schedules.

## 0.3.9 — 2026-11-28

- Added The Champ as the Act 4 mid-act encounter in Standard and Blitz, retaining elite routing/rewards so he does not end the act. The Architect remains the finale.
- Added Heavy Slash, Face Slap, Defensive Stance, Gloat, Anger, and two-hit Execute. At half health he cleanses debuffs, gains Strength, and telegraphs Execute. Uses a predictable adapted rotation and native Plating rather than STS1 Metallicize.
- Initial solo HP targets: 300 Blitz / 420 Standard. These are preliminary tuning values; multiplayer uses the existing Act 4 scaling. Champ bypasses the old flat elite damage reduction so his intents remain meaningful.
- Converted original STS1 Idle, Attack, and Hit animations to 30 FPS sprite sheets using the user's locally installed game runtime. Converted assets remain local and are not added to source control or uploaded to Workshop.
- Added five encounter/state-machine checks and exact model IDs for progress cleanup.
- Corrected the internal logged version to match the manifest.

## 0.3.8 — 2026-11-28

- Suppress card rewards after the custom Architect encounter in Standard and Blitz, including card rewards added by reward-generation hooks. Preserve other encounters and non-card rewards.

## 0.3.7 — 2026-11-27

- Added an offline removal utility and PowerShell wrapper with read-only preview as the default.
- Copy and hash-verify all affected originals before cleanup; archive dependent active runs, recovery saves, and history instead of attempting unsafe conversion. Preserve unaffected runs byte-for-byte.
- Preserve native Architect IDs, other mods, unknown progress fields, and numeric precision. Replace broad Architect substring filtering with exact mod-owned model IDs.
- Reject existing backup destinations, escaping paths, linked mod folders, changed saves, malformed save JSON, and running game processes. Restore applied files if an operation fails.
- Added 12 isolated removal safety checks and documented removal/restoration. Previewed the real save tree without changing it.

## 0.3.6 — 2026-11-27

- Clarified credits: Mega Crit created Slay the Spire 2; kphxgames and the original contributors created the Final Ascent mod and its custom Architect boss fight.

- Resolved inherited compiler warning debt through accurate nullable annotations, checked reflection results, missing-object guards, and collection/out-parameter contracts.
- Guarded missing menus, popups, event layouts, players, combat state, skeletons, and optional save metadata.
- Supplied valid player-choice contexts when restoring and drawing revived players' combat decks.
- Made reward descriptor initialization requirements explicit.
- Removed unused fields/write-only state and unnecessary asynchronous wrappers; made intentional fire-and-forget tasks explicit.
- Replaced obsolete `FormatterServices.GetUninitializedObject` with `RuntimeHelpers.GetUninitializedObject`.
- Enabled warnings-as-errors in the current build script, test compilation, and SDK project. No blanket warning suppression was introduced.
- Reached zero compiler warnings and errors; 128 isolated managed checks pass, including new missing-history and empty-save-slot cases.
- Rewrote the README in English, put original-author credit at the top, added this changelog, and refreshed compatibility documentation.

## 0.3.5 — 2026-11-27

- Resolve supply events from saved Blitz node order instead of hard-coded new-route rows.
- Use the incoming act floor for event creation rather than the previous visited coordinate.
- Apply the Blitz elite damage adjustment independently of saved row position.
- Make log header rewrites atomic with concurrent appends; read game state on the game thread; recover after log truncation/rotation.
- Check reconnect markers without consuming another mod's trailer; validate player-data bounds before reading.
- Isolate offer history per run object so same-seed reruns cannot inherit stale choices and old caches can be collected.
- Avoid duplicate Vitality fallback choices; explain full-potion fallbacks in Blitz.
- Create validated, deduplicated recovery snapshots before automatic progress cleanup. Skip the rewrite if backup fails.
- Read the ZIP version from the manifest instead of hard-coding 0.3.2.
- Expanded validation to 126 checks, including 63 declared/custom Harmony target resolutions, legacy-route fixtures, reconnect parsing, logging concurrency, and backup behavior.

## 0.3.4 — 2026-11-27

- Registered the Blitz top-bar icon patch in the explicit initializer, fixing icons that had not appeared in 0.3.3.
- Selected `CombatManager.AfterCreatureAdded(Creature)` explicitly to resolve overload ambiguity and restore the combat-buff hook.
- Removed rest-site-dependent relics such as Meat Cleaver from Blitz supply choices.
- Added initializer-registration and rest-site filtering checks; 46 checks passed at this stage.

## 0.3.3 — 2026-11-27

- Corrected `ascent route` to enter the Ancient instead of bypassing it.
- Added the second normal fight and moved both shops before the first elite.
- Updated the route to Ancient, Empyreal Cache, two fights, two shops, elite, Royal Treasury, rest, Grand Library, and Architect.
- Corrected incoming-floor event routing for Blitz.
- Removed direct Blitz Act 4 combat gold and filtered custom gold choices, The Courier, Old Coin, Golden Pearl, Seal of Gold, and Glitter.
- Replaced formerly gold-based supply fallbacks with 3 Max HP in Blitz.
- Added explicit event `?` icons and a native-sized vector Architect portrait; 0.3.4 corrected the missing runtime registration.
- Changed solo level-zero, non-Brutal Blitz Architect phase HP targets from 300/501/600/1350 to 240/336/384/600.
- Changed the powered boss-encounter attack factor from 0.90 to 0.80 while retaining phase mechanics and book choices.
- Retained Standard boss values and native Blitz Acts 1–3. Reached 44 managed checks. Balance values remain preliminary, not measured win-rate targets.

## 0.3.2 — Initial compatibility/Blitz fork baseline

- Ported the inherited source to the installed STS2 0.114 APIs.
- Integrated Standard and Blitz in one mod, preserving the concrete native `BlitzActMap` needed for progression and saving.
- Preserved native Blitz Acts 1–3, merchants, and combat reward rarity behavior.
- Introduced the first linear Ascent supply route and two shops; later versions corrected their order and presentation.
- Preserved Standard's branching route and original boss values.
- Corrected Blitz run-history identity and save-slot labels.
- Mapped Tough Enemies to Blitz 3 and Deadly Enemies to Blitz 4 while retaining Standard thresholds.
- Introduced initial Blitz Architect tuning: 0.75 HP factor and 0.90 powered attack factor.
- Added singleplayer `ascent` test shortcuts, input rejection, and custom-run marking.
- Exposed the original administrator boosts through `ascent admin`, without stacking the initial activation bonus on repeated calls.
- Added the current-game build script and 36 managed checks. Game DLLs are local references, not packaged files.

The initial fork work is represented by commits `9c85275`, `a78f785`, and `ad360e7`.

## Upstream foundation

The custom Act 4, Architect and its phases, summons, powers, reward events, Grand Library, original UI/save tooling, localization, mod-created assets, and original build workflow came from [kphxgames/Act4FinalAscent](https://github.com/kphxgames/Act4FinalAscent). Refer to upstream for the original project's release history.

Slay the Spire 2 and game-derived assets remain the property of Mega Crit and their respective rights holders.
