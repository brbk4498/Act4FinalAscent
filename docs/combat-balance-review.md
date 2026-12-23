# Final Ascent combat and balance review

This is a source and regression review for 0.3.86. The managed checks exercise route generation, save and reload, encounter logic, reward rules, and the co-op action queue. They do not measure win rates, frame times, or behavior across two live clients.

| Mode | Current incentives | First change to test |
| --- | --- | --- |
| Standard solo | One guaranteed normal fight, a branch, and a +50% HP Wager. The Treasury lets the player choose recovery, +15% Max HP with matching healing, or a card copy. | Reduce repeated Cache picks to one supply choice. Keep the Treasury tradeoff. |
| Standard co-op | Same route, +25% HP Wager with a rare relic per player. The Treasury can stack a card copy, +50% Max HP, and full healing. | Make recovery, Max HP, and a card copy separate per-player choices. Keep the final campfire relevant. |
| Blitz solo | Two guaranteed normal fights, one shop before the midboss, no Act 4 combat gold, +50% HP Wager. The Treasury can stack a card copy, +50% Max HP, and full healing. | Stock combat supplies that work without gold and separate healing from deck improvements. |
| Blitz co-op | Same Blitz route, +25% HP Wager per encounter, +25% Max HP and a full heal at the Treasury. | Test two and four players separately. Offer different personal supplies with one shared route decision. |

Brutal reduces reward stages and increases pressure through HP, damage, and resistance. Check Normal and Brutal separately before tuning either. Preserve older saved maps and Wager versions.

## Fights

- **Normal encounters and Dominion.** Champ rewards focusing one target at a time. Collector changes kill order. Automaton rewards bringing a cheap debuff. Test the rules with a single enemy, simultaneous kills, summons, and a party with limited debuffs. The Decree should show the active rule and which enemies remain eligible.
- **Champ.** Armor and the 60% enrage make sense as a short runway into Execute. Before adjusting HP, measure how often he reaches Execute and whether the pressure window appears under strong solo and co-op decks. Make the damage required to downgrade Execute visible on the intent.
- **Collector.** Keep the Torch Head you can kill to interrupt Rally. Measure whether buffs and Block turn into idle turns once the party controls the adds. If so, alternate summon/setup and direct pressure sooner, especially when no Torch Heads survive. Leave the opening summon and team debuff distinct.
- **Bronze Automaton.** Keep Artifact, Orb Stasis, and a predictable Hyper Beam followed by recovery. Show the Beam countdown and preview exactly what an Orb still carrying Artifact will grant. Test that stolen cards return when both Orbs die and when the boss dies first. Measure rounds to Beam before adding health.
- **Architect.** Preserve each phase’s job. Phase 1 establishes the defenses, Phase 2 asks the party to commit damage or hold it, Phase 3 tests the Judgment threshold, and Phase 4 gives shadow kills a clear payoff. Keep one safe turn after a major escalation. Start performance measurement around damage hooks, power/intent updates, and the synchronized action queue. Test a remote discard or grid picker as the boss crosses half HP, and compare host/client action timing with fast effects and a large multi-hit turn.

## Cache, events, and challenges

The first game's [The Ending](https://slaythespire.wiki.gg/wiki/The_Ending) makes entry a run-long choice through three keys, then gives players a rest site and shop followed by an elite and the Heart. [The Corrupt Heart](https://slaythespire.wiki.gg/wiki/Corrupt_Heart) pressures decks that play many cards and limits damage per turn. The useful lesson is preparation and readable pressure. Final Ascent can apply those principles with its own encounters and rules.

1. **Empyreal Cache.** Reveal the midboss, Dominion, and route on one screen. Let each player pick one supply: recover 20% missing HP, take one useful potion, or prepare a one-fight defensive boon. Keep the Wager as a separate shared opt-in. Replace the lowest-damage catch-up bonus with a support-friendly choice available to everyone. Test that in co-op first because raw damage undervalues defense and utility.
2. **Royal Treasury.** Use three mutually exclusive offers in all modes. One rescue option, one deck option, and one small permanent benefit. Keep a last campfire useful for players who skip the rescue. Start by testing this alone before buffing the Architect.
3. **Grand Library.** Give each book a one-line benefit, drawback, and affected phase. Show the selected book on the boss preview. Let players inspect all books before committing.
4. **Optional contracts.** Try *Lean Ascent* (one Cache pick and no Treasury blessing), *Trial of Dominion* (take a stronger, visible midboss rule), or *No Second Chances* (clear without a full heal). Record them in run history. Keep them opt-in and validate party consent before starting.
5. **Quality of life.** Put the Wager status and Dominion on the map, show progress toward Judgment and Execute in the intent tooltip, and record per-phase fight time and deaths locally. Use that data to compare all four mode combinations at low and high ascension rather than tuning from one winning run.
