using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace Act4Placeholder;

internal static class Act4MidbossDominion
{
    internal enum Rule
    {
        Champ = 0,
        Collector = 1,
        Automaton = 2,
    }

    private sealed class CombatEffects(Rule rule)
    {
        internal Rule Rule { get; } = rule;
        internal HashSet<Creature> AffectedEnemies { get; } = new();
        internal bool CollectorTriggered { get; set; }
        internal bool ArtifactGranted { get; set; }
        internal bool ArtifactChecked { get; set; }
    }

    private static readonly ConditionalWeakTable<ICombatState, CombatEffects> ActiveEffects = new();

    internal static bool SupportsMode(GameMode mode) => mode is GameMode.Standard or GameMode.Blitz;

    internal static bool AppliesToRoom(CombatRoom? room) => room is { RoomType: RoomType.Monster, IsPreFinished: false };

    internal static string Describe(Rule rule) => rule switch
    {
        Rule.Champ => ModLoc.T(
            "The first time each enemy in a normal fight drops below half HP, it gains [blue]4[/blue] Strength and [blue]8[/blue] Block. The Champ gains [blue]8[/blue] Block when he becomes Angry.",
            "普通战斗中，每个敌人的生命值首次低于一半时，获得 [blue]4[/blue] 点力量和 [blue]8[/blue] 点格挡。冠军勇士愤怒时获得 [blue]8[/blue] 点格挡。"),
        Rule.Collector => ModLoc.T(
            "When the first enemy in a normal fight dies, the surviving enemy with the most Max HP gains [blue]5[/blue] Strength and [blue]12[/blue] Block. The Collector gains [blue]8[/blue] Block whenever a Torch Head dies.",
            "普通战斗中，第一个敌人死亡时，最大生命值最高的存活敌人获得 [blue]5[/blue] 点力量和 [blue]12[/blue] 点格挡。火炬头死亡时，收藏家获得 [blue]8[/blue] 点格挡。"),
        _ => ModLoc.T(
            "Enemies start normal fights with [blue]1[/blue] Artifact. At the end of round [blue]1[/blue], enemies with Artifact gain [blue]3[/blue] Strength and [blue]8[/blue] Block. Bronze Orbs gain Artifact when summoned. At the end of your next turn, each surviving Orb with Artifact grants the Automaton [blue]2[/blue] Strength.",
            "普通战斗开始时，敌人获得 [blue]1[/blue] 层人工制品。第 [blue]1[/blue] 回合结束时，仍有人工制品的敌人获得 [blue]3[/blue] 点力量和 [blue]8[/blue] 点格挡。铜球被召唤时获得人工制品。在你的下一回合结束时，每个仍有人工制品的存活铜球使铜制机械人偶获得 [blue]2[/blue] 点力量。"),
    };

    internal static bool CrossedHalfHp(decimal currentHp, decimal maxHp, decimal delta) =>
        currentHp > 0 && currentHp < maxHp / 2m && currentHp - delta >= maxHp / 2m;

    internal static Creature? ToughestSurvivor(IEnumerable<Creature> enemies, Creature defeated) =>
        enemies.Where(enemy => enemy != defeated && enemy.IsAlive)
            .OrderByDescending(enemy => enemy.MaxHp)
            .ThenBy(enemy => enemy.CombatId)
            .FirstOrDefault();

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
    internal static class CombatStartPatch
    {
        private static void Prefix(IRunState runState, ICombatState? combatState)
        {
            if (runState is not RunState state || !SupportsMode(state.GameMode) ||
                !AppliesToRoom(state.CurrentRoom as CombatRoom) || combatState == null ||
                ArchitectWager.UpcomingElite(state) is not { } elite)
                return;

            var rule = (Rule)ClassicMinibossPool.SeededIndexForPoint(state, elite.coord);
            ActiveEffects.GetValue(combatState, _ => new CombatEffects(rule));
        }

        private static void Postfix(ICombatState? combatState, ref Task __result)
        {
            if (combatState != null && ActiveEffects.TryGetValue(combatState, out var effects) &&
                effects.Rule == Rule.Automaton && !effects.ArtifactGranted)
            {
                effects.ArtifactGranted = true;
                __result = GrantArtifactAsync(__result, combatState, effects);
            }
        }

        private static async Task GrantArtifactAsync(Task original, ICombatState combatState, CombatEffects effects)
        {
            await original;
            var context = new BlockingPlayerChoiceContext();
            foreach (var enemy in combatState.Enemies.Where(enemy => enemy.IsAlive).ToArray())
            {
                await PowerCmd.Apply<ArtifactPower>(context, enemy, 1, null, null);
                effects.AffectedEnemies.Add(enemy);
            }
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCurrentHpChanged))]
    internal static class HpChangedPatch
    {
        private static void Postfix(ICombatState? combatState, Creature creature, decimal delta, ref Task __result)
        {
            if (creature.IsEnemy && combatState != null && ActiveEffects.TryGetValue(combatState, out var effects) &&
                effects.Rule == Rule.Champ && CrossedHalfHp(creature.CurrentHp, creature.MaxHp, delta) &&
                effects.AffectedEnemies.Add(creature))
                __result = GiveStrengthAsync(__result, creature, 4);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterDeath))]
    internal static class DeathPatch
    {
        private static void Prefix(ICombatState? combatState, Creature creature, bool wasRemovalPrevented, out bool __state)
        {
            __state = false;
            if (creature.IsEnemy && !wasRemovalPrevented && combatState != null &&
                ActiveEffects.TryGetValue(combatState, out var effects) && effects.Rule == Rule.Collector &&
                !effects.CollectorTriggered)
            {
                effects.CollectorTriggered = true;
                __state = true;
            }
        }

        private static void Postfix(ICombatState? combatState, Creature creature, bool __state, ref Task __result)
        {
            if (__state && combatState != null)
                __result = RewardSurvivorAsync(__result, combatState, creature);
        }

        private static async Task RewardSurvivorAsync(Task original, ICombatState combatState, Creature defeated)
        {
            await original;
            if (ToughestSurvivor(combatState.Enemies, defeated) is { } survivor)
            {
                await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(), survivor, 5, null, null);
                await CreatureCmd.GainBlock(survivor, 12, ValueProp.Unpowered, null);
            }
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
    internal static class RoundEndPatch
    {
        private static void Postfix(ICombatState combatState, CombatSide side, ref Task __result)
        {
            if (side != CombatSide.Enemy || combatState.RoundNumber != 1 ||
                !ActiveEffects.TryGetValue(combatState, out var effects) || effects.Rule != Rule.Automaton ||
                effects.ArtifactChecked)
                return;

            effects.ArtifactChecked = true;
            __result = RewardArtifactAsync(__result, combatState, effects);
        }

        private static async Task RewardArtifactAsync(Task original, ICombatState combatState, CombatEffects effects)
        {
            await original;
            var context = new BlockingPlayerChoiceContext();
            foreach (var enemy in combatState.Enemies.Where(enemy => enemy.IsAlive &&
                         effects.AffectedEnemies.Contains(enemy) && enemy.HasPower<ArtifactPower>()).ToArray())
                {
                await PowerCmd.Apply<StrengthPower>(context, enemy, 3, null, null);
                await CreatureCmd.GainBlock(enemy, 8, ValueProp.Unpowered, null);
            }
        }
    }

    private static async Task GiveStrengthAsync(Task original, Creature enemy, int amount)
    {
        await original;
        if (enemy.IsAlive)
            {
            await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(), enemy, amount, null, null);
            await CreatureCmd.GainBlock(enemy, 8, ValueProp.Unpowered, null);
        }
    }
}
