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

    private sealed class CombatEffects(Rule rule, GameMode mode, bool veteran)
    {
        internal Rule Rule { get; } = rule;
        internal (int Strength, int Block) Bonus { get; } = FightBonus(mode, rule, veteran);
        internal HashSet<Creature> AffectedEnemies { get; } = new();
        internal bool CollectorTriggered { get; set; }
        internal bool ArtifactGranted { get; set; }
        internal bool ArtifactChecked { get; set; }
    }

    private static readonly ConditionalWeakTable<ICombatState, CombatEffects> ActiveEffects = new();

    internal static bool SupportsMode(GameMode mode) => mode is GameMode.Standard or GameMode.Blitz;

    internal static bool AppliesToRoom(CombatRoom? room) => room is { RoomType: RoomType.Monster, IsPreFinished: false };

    internal static (int Strength, int Block) FightBonus(GameMode mode, Rule rule, bool veteran = false)
    {
        var baseline = (mode == GameMode.Blitz, rule) switch
    {
        (true, Rule.Champ) => (2, 6),
        (true, Rule.Collector) => (3, 8),
        (true, Rule.Automaton) => (1, 5),
        (false, Rule.Champ) => (3, 8),
        (false, Rule.Collector) => (4, 10),
        _ => (2, 6)
    };
        return veteran ? (baseline.Item1 + 1, baseline.Item2 + (rule == Rule.Automaton ? 2 : 3)) : baseline;
    }

    internal static string Describe(Rule rule, RunState state)
    {
        bool veteran = AscentBalance.IsBrutal(state);
        var (strength, block) = FightBonus(state.GameMode, rule, veteran);
        int orbStrength = ClassicMidbossTuning.OrbStrength(state) + (veteran ? 1 : 0);
        return rule switch
        {
            Rule.Champ => ModLoc.T(
                $"The first time each enemy in a normal fight drops below half HP, it gains [blue]{strength}[/blue] Strength and [blue]{block}[/blue] Block. The Champ gains [blue]8[/blue] Block{(veteran ? " and [blue]1[/blue] Strength" : "")} when he becomes Angry.",
                $"普通战斗中，每个敌人的生命值首次低于一半时，获得 [blue]{strength}[/blue] 点力量和 [blue]{block}[/blue] 点格挡。冠军勇士愤怒时获得 [blue]8[/blue] 点格挡{(veteran ? "和 [blue]1[/blue] 点力量" : "")}。"),
            Rule.Collector => ModLoc.T(
                $"When the first enemy in a normal fight dies, the surviving enemy with the most Max HP gains [blue]{strength}[/blue] Strength and [blue]{block}[/blue] Block. The Collector gains [blue]8[/blue] Block{(veteran ? " and [blue]1[/blue] Strength" : "")} whenever a Torch Head dies.",
                $"普通战斗中，第一个敌人死亡时，最大生命值最高的存活敌人获得 [blue]{strength}[/blue] 点力量和 [blue]{block}[/blue] 点格挡。火炬头死亡时，收藏家获得 [blue]8[/blue] 点格挡{(veteran ? "和 [blue]1[/blue] 点力量" : "")}。"),
            _ => ModLoc.T(
                $"Enemies start normal fights with [blue]1[/blue] Artifact. At the end of your second turn, enemies with Artifact gain [blue]{strength}[/blue] Strength and [blue]{block}[/blue] Block. At the end of your turn after the Bronze Orbs appear, each surviving Orb with Artifact grants the Automaton [blue]{orbStrength}[/blue] Strength.",
                $"普通战斗开始时，敌人获得 [blue]1[/blue] 层人工制品。你的第二回合结束时，仍有人工制品的敌人获得 [blue]{strength}[/blue] 点力量和 [blue]{block}[/blue] 点格挡。铜球出现后的下一个玩家回合结束时，每个仍有人工制品的存活铜球使铜制机械人偶获得 [blue]{orbStrength}[/blue] 点力量。"),
        };
    }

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
            ActiveEffects.GetValue(combatState, _ => new CombatEffects(rule, state.GameMode, AscentBalance.IsBrutal(state)));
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
                __result = GiveBonusAsync(__result, creature, effects.Bonus);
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
            if (__state && combatState != null && ActiveEffects.TryGetValue(combatState, out var effects))
                __result = RewardSurvivorAsync(__result, combatState, creature, effects.Bonus);
        }

        private static async Task RewardSurvivorAsync(Task original, ICombatState combatState, Creature defeated, (int Strength, int Block) bonus)
        {
            await original;
            if (ToughestSurvivor(combatState.Enemies, defeated) is { } survivor)
                await GiveBonusAsync(Task.CompletedTask, survivor, bonus);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
    internal static class RoundEndPatch
    {
        private static void Postfix(ICombatState combatState, CombatSide side, ref Task __result)
        {
            if (side != CombatSide.Player || combatState.RoundNumber != 2 ||
                !ActiveEffects.TryGetValue(combatState, out var effects) || effects.Rule != Rule.Automaton ||
                effects.ArtifactChecked)
                return;

            effects.ArtifactChecked = true;
            __result = RewardArtifactAsync(__result, combatState, effects);
        }

        private static async Task RewardArtifactAsync(Task original, ICombatState combatState, CombatEffects effects)
        {
            await original;
            foreach (var enemy in combatState.Enemies.Where(enemy => enemy.IsAlive &&
                         effects.AffectedEnemies.Contains(enemy) && enemy.HasPower<ArtifactPower>()).ToArray())
                await GiveBonusAsync(Task.CompletedTask, enemy, effects.Bonus);
        }
    }

    private static async Task GiveBonusAsync(Task original, Creature enemy, (int Strength, int Block) bonus)
    {
        await original;
        if (enemy.IsAlive)
            {
            await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(), enemy, bonus.Strength, null, null);
            await CreatureCmd.GainBlock(enemy, bonus.Block, ValueProp.Unpowered, null);
        }
    }
}
