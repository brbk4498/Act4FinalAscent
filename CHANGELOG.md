# Fork changelog

Maintenance changes in the `compat-0.114-blitz` fork of [kphxgames/Act4FinalAscent](https://github.com/kphxgames/Act4FinalAscent). Slay the Spire 2 is developed by Mega Crit. Credit for the original Final Ascent mod and its custom Architect boss fight belongs to kphxgames and the original mod contributors. This is not a complete upstream release history.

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
