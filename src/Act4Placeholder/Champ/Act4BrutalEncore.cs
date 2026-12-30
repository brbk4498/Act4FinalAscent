using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.GameActions;

namespace Act4Placeholder;

// A Brutal midboss is held at ten percent HP. Once the triggering card and
// already queued actions resolve, end the player turn and call in the follow-up.
internal sealed class Act4BrutalEncorePower : PowerModel
{
    private const int TransitionImpactCount = 10;
    private const string TransitionImpactSfx = "event:/sfx/characters/defect/defect_lightning_evoke";
    private bool _spawned;
    private bool _transitioning;
    private bool _pending;
    private bool _turnEndRequested;
    private int _barrierRound = -1;
    private readonly HashSet<ulong> _turnEndAcknowledgments = new();
    private bool _forcedForTest;
    private int _forcedBossChoice = -1;
    private CanvasLayer? _judgmentLayer;
    private ColorRect? _judgmentCurtain;
    private bool Eligible => !_spawned && Owner.Monster is Act4Champ or Act4Collector or Act4BronzeAutomaton &&
        ClassicMidbossTuning.IsBrutal;
    private decimal Threshold => Math.Max(1m, Math.Ceiling(Owner.MaxHp * .10m));
    internal bool IsInterventionInputBlocked => _pending && !_spawned &&
        Owner.CombatState is { CurrentSide: CombatSide.Player } combat &&
        _barrierRound == combat.RoundNumber;
    internal static decimal CappedHpLoss(decimal currentHp, decimal maxHp, decimal amount) =>
        Math.Min(amount, Math.Max(0m, currentHp - Math.Max(1m, Math.Ceiling(maxHp * .10m))));
    public override PowerType Type => (PowerType)1;
    public override PowerStackType StackType => (PowerStackType)2;
    protected override bool IsVisibleInternal => false;
    public override bool ShouldStopCombatFromEnding() => Eligible || _pending || _transitioning;
    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature) => true;
    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (!Eligible || target != Owner || amount <= 0m) return amount;
        return CappedHpLoss(Owner.CurrentHp, Owner.MaxHp, amount);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        await base.AfterDamageReceived(context, target, result, props, dealer, cardSource);
        if (Eligible && target == Owner && Owner.IsAlive && Owner.CurrentHp <= Threshold)
            MarkPendingAndRequestTurnEnd();
    }

    // HP changes from effects such as Poison need the same transition as direct attacks.
    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        await base.AfterCurrentHpChanged(creature, delta);
        if (Eligible && creature == Owner && delta < 0m && Owner.IsAlive && Owner.CurrentHp <= Threshold)
            MarkPendingAndRequestTurnEnd();
    }

    private void MarkPendingAndRequestTurnEnd()
    {
        _pending = true;
        RequestTurnEndIfHost();
    }

    private void RequestTurnEndIfHost()
    {
        var combat = Owner.CombatState;
        var run = RunManager.Instance;
        if (!_pending || _turnEndRequested || combat?.CurrentSide != CombatSide.Player ||
            run == null || run.NetService.Type == NetGameType.Client ||
            run.ActionQueueSet == null || run.ActionQueueSynchronizer == null ||
            LocalContext.GetMe(combat) is not { } host) return;
        _turnEndRequested = true;
        _ = TaskHelper.RunSafely(EnqueueTurnEndWhenClearAsync(run, combat, host, combat.RoundNumber));
    }

    private async Task EnqueueTurnEndWhenClearAsync(RunManager run, ICombatState combat, Player host, int round)
    {
        try
        {
            var queues = run.ActionQueueSet;
            await Act4ArchitectBoss.WaitForRetaliationQueueAsync(() => queues.IsEmpty, () => queues.BecameEmpty());
            while (combat.Players.Count == 1 && NPlayerHand.Instance?.IsInCardSelection == true &&
                IsCurrentPlayerTurn(run, combat, round))
                await Cmd.Wait(.05f, false);
            if (!IsCurrentPlayerTurn(run, combat, round)) { _turnEndRequested = false; return; }
            run.ActionQueueSynchronizer.RequestEnqueue(new Act4MidbossInterventionAction(host, InterventionStep.Begin, round));
        }
        catch (Exception ex)
        {
            _turnEndRequested = false;
            Act4Logger.Warn($"Midboss intervention turn-end queue failed: {ex.Message}");
        }
    }

    private bool IsCurrentPlayerTurn(RunManager run, ICombatState combat, int round) =>
        _pending && !_spawned && Owner.IsAlive && ReferenceEquals(RunManager.Instance, run) &&
        ReferenceEquals(Owner.CombatState, combat) && CombatManager.Instance.IsInProgress &&
        combat.CurrentSide == CombatSide.Player && combat.RoundNumber == round;

    internal Task ExecuteInterventionStepAsync(GameAction action, InterventionStep step, int round)
    {
        var run = RunManager.Instance;
        var combat = Owner.CombatState;
        if (run == null || combat == null || !IsCurrentPlayerTurn(run, combat, round)) return Task.CompletedTask;

        if (step == InterventionStep.Begin)
        {
            _turnEndRequested = false;
            if (combat.Players.Count == 1 &&
                (!Act4ArchitectBoss.TryGetOtherQueuedActions(run.ActionQueueSet, action, out bool busy) || busy))
            {
                RequestTurnEndIfHost();
                return Task.CompletedTask;
            }
            if (combat.Players.Count == 1)
            {
                EndPlayerTurn(combat);
                return Task.CompletedTask;
            }
            if (_barrierRound == round) return Task.CompletedTask;
            _barrierRound = round;
            _turnEndAcknowledgments.Clear();
            if (LocalContext.GetMe(combat) is { } local && local.Creature.IsAlive)
                run.ActionQueueSynchronizer.RequestEnqueue(new Act4MidbossInterventionAction(local, InterventionStep.Acknowledge, round));
            return Task.CompletedTask;
        }

        if (_barrierRound != round) return Task.CompletedTask;
        if (step == InterventionStep.Acknowledge)
        {
            if (!_turnEndAcknowledgments.Add(action.OwnerId) || run.NetService.Type == NetGameType.Client ||
                combat.Players.Any(player => player.Creature.IsAlive && !_turnEndAcknowledgments.Contains(player.NetId)))
                return Task.CompletedTask;
            if (LocalContext.GetMe(combat) is { } host)
                _ = TaskHelper.RunSafely(FinishTurnEndBarrierAsync(run, combat, host, round));
            return Task.CompletedTask;
        }

        if (step == InterventionStep.Commit)
        {
            _barrierRound = -1;
            _turnEndAcknowledgments.Clear();
            EndPlayerTurn(combat);
        }
        return Task.CompletedTask;
    }

    private async Task FinishTurnEndBarrierAsync(RunManager run, ICombatState combat, Player host, int round)
    {
        try
        {
            var queues = run.ActionQueueSet;
            await Act4ArchitectBoss.WaitForRetaliationQueueAsync(() => queues.IsEmpty, () => queues.BecameEmpty());
            if (IsCurrentPlayerTurn(run, combat, round) && _barrierRound == round)
                run.ActionQueueSynchronizer.RequestEnqueue(new Act4MidbossInterventionAction(host, InterventionStep.Commit, round));
        }
        catch (Exception ex)
        {
            Act4Logger.Warn($"Midboss intervention co-op barrier failed: {ex.Message}");
        }
    }

    private static void EndPlayerTurn(ICombatState combat)
    {
        var manager = CombatManager.Instance;
        NPlayerHand.Instance?.CancelAllCardPlay();
        foreach (var player in combat.Players)
            if (player.Creature.IsAlive && !manager.IsPlayerReadyToEndTurn(player))
                PlayerCmd.EndTurn(player, canBackOut: false);
    }

    internal async Task TriggerForTest(int bossChoice = -1)
    {
        if (_spawned || _transitioning || !Owner.IsAlive) return;
        _forcedForTest = true;
        _forcedBossChoice = bossChoice;
        // Leave time to close the developer console so the entrance is visible.
        await Cmd.Wait(1.2f, false);
        if (_spawned || !Owner.IsAlive) return;
        _pending = true;
        await Intervene();
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEnd(context, side, participants);
        if (_pending) await Intervene();
    }

    private async Task Intervene()
    {
        if (!_pending || _spawned || _transitioning || (!ClassicMidbossTuning.IsBrutal && !_forcedForTest)) return;
        _pending = false;
        _turnEndRequested = false;
        _barrierRound = -1;
        _turnEndAcknowledgments.Clear();
        _transitioning = true;
        _spawned = true;
        try
        {
            await ShowArchitectBlast();
            await TransitionStage(finishMidboss: true);
        }
        catch (Exception ex)
        {
            Act4Logger.Warn($"Architect follow-up failed; ending the midboss fight normally: {ex}");
            _pending = false;
            _transitioning = false;
            if (Owner.IsAlive) await CreatureCmd.Kill(Owner, false);
        }
        finally { _transitioning = false; }
    }

    private async Task ShowArchitectBlast()
    {
        CanvasLayer? layer = null;
        try
        {
            var room = NCombatRoom.Instance;
            var targetNode = room?.GetCreatureNode(Owner);
            if (targetNode != null && room != null && NGame.Instance is { } game)
            {
                layer = new CanvasLayer { Layer = 85 };
                game.AddChild(layer);
                var veil = new ColorRect { Size = room.GetViewportRect().Size, Color = new Color(.03f,.02f,.04f,0f), MouseFilter = Control.MouseFilterEnum.Ignore };
                layer.AddChild(veil);
                _judgmentLayer = layer;
                _judgmentCurtain = veil;
                var dim = veil.CreateTween();
                dim.TweenProperty(veil, "color:a", .60f, .7f);
                string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Act4BrutalEncorePower).Assembly.Location)!, "assets", "icons", "map", "architect-boss.png");
                using var image = PackedArt.LoadImage(path);
                Sprite2D? symbol = null;
                if (image != null && !image.IsEmpty())
                {
                    symbol = new Sprite2D { Texture = ImageTexture.CreateFromImage(image), Position = room.GetViewportRect().Size * .5f, Scale = Vector2.One * .8f, Modulate = new Color(1f,.82f,.46f,0f) };
                    layer.AddChild(symbol);
                    var appear = symbol.CreateTween();
                    appear.TweenProperty(symbol, "modulate:a", 1f, .65f);
                    appear.Parallel().TweenProperty(symbol, "scale", Vector2.One * 1.15f, .9f);
                }
                SfxCmd.Play("event:/sfx/characters/defect/defect_dark_channel");
                await Cmd.Wait(1.4f, false);
                var darken = veil.CreateTween();
                darken.TweenProperty(veil, "color", Colors.Black, .6f);
                if (symbol != null)
                    darken.Parallel().TweenProperty(symbol, "modulate:a", 0f, .55f);
                await veil.ToSignal(darken, Tween.SignalName.Finished);
                symbol?.QueueFree();
                return;
            }
        }
        catch (Exception ex) { Act4Logger.Warn($"Architect judgment visual fell back to impact effect: {ex.Message}"); }
        finally { if (_judgmentLayer != layer) layer?.QueueFree(); }
        VfxCmd.PlayOnCreatureCenter(Owner, "vfx/vfx_starry_impact");
    }

    private async Task SpawnActThreeBoss(bool finishMidboss)
    {
        var combat = Owner.Monster?.CombatState ?? CombatManager.Instance.DebugOnlyGetState()
            ?? throw new InvalidOperationException("The midboss combat ended before the Architect could summon a follow-up.");
        var run = RunManager.Instance?.DebugOnlyGetState();
        var coord = run?.CurrentMapCoord ?? new MegaCrit.Sts2.Core.Map.MapCoord(0, 0);
        if (_forcedBossChoice < 0 && run == null)
            throw new InvalidOperationException("Cannot choose a follow-up without the synchronized run state.");
        int choice = _forcedBossChoice >= 0 ? _forcedBossChoice : ClassicMinibossPool.SeededIndex("encore|" + run!.Rng.StringSeed, coord.row, coord.col, 3);
        ClassicEncoreLocalization.Ensure();
        var priorEnemies = combat.Enemies.ToHashSet();
        try
        {
            foreach (var monster in ClassicEncorePool.CreateActThree(choice))
                await CreatureCmd.Add(monster, combat, CombatSide.Enemy);
        }
        catch
        {
            foreach (var added in combat.Enemies.Where(enemy => !priorEnemies.Contains(enemy) && enemy.IsAlive).ToArray())
            {
                try {
                    if (added.GetPower<Act4AwakenedRebirthPower>() is { } rebirth) await PowerCmd.Remove(rebirth);
                    await CreatureCmd.Kill(added, false);
                }
                catch (Exception cleanupError) { Act4Logger.Warn($"Failed to remove incomplete follow-up: {cleanupError.Message}"); }
            }
            throw;
        }
        string bossName = choice switch { 0 => "Awakened One", 1 => "Time Eater", _ => "Donu and Deca" };
        Act4Logger.Info($"Architect encore follow-up spawned: {bossName} (choice {choice}).");
        if (finishMidboss)
            await CreatureCmd.Kill(Owner, false);
        foreach (var minion in combat.Enemies.Where(enemy => enemy.IsAlive && enemy.Monster is Act4TorchHead or Act4BronzeOrb).ToArray())
            await CreatureCmd.Kill(minion, false);
        decimal healRatio = ClassicMidbossTuning.IsVeteranBrutal ? Act4Config.VeteranEncoreHealRatio : Act4Config.NormalEncoreHealRatio;
        foreach (var player in combat.PlayerCreatures.Where(p => p.IsAlive))
            await CreatureCmd.Heal(player, Math.Max(1m, Math.Ceiling(player.MaxHp * healRatio)), true);
    }

    private async Task TransitionStage(bool finishMidboss)
    {
        CanvasLayer? layer = null;
        try
        {
            if (NGame.Instance is { } game && NCombatRoom.Instance is { } room)
            {
                layer = _judgmentLayer ?? new CanvasLayer { Layer = 90 };
                if (layer.GetParent() == null) game.AddChild(layer);
                var curtain = _judgmentCurtain ?? new ColorRect
                {
                    Size = room.GetViewportRect().Size,
                    Color = new Color(.015f, .012f, .035f, 0f),
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                if (curtain.GetParent() == null) layer.AddChild(curtain);
                if (curtain.Color != Colors.Black)
                {
                    var darken = curtain.CreateTween();
                    darken.TweenProperty(curtain, "color", Colors.Black, .25f);
                    await curtain.ToSignal(darken, Tween.SignalName.Finished);
                }
                await PlayBlackoutImpacts(game);
                await SpawnActThreeBoss(finishMidboss);
                if (!finishMidboss)
                    room.GetCreatureNode(Owner)?.Hide();
                await Cmd.Wait(.7f, false);
                var reveal = curtain.CreateTween();
                reveal.TweenProperty(curtain, "color:a", 0f, .7f);
                await curtain.ToSignal(reveal, Tween.SignalName.Finished);
            }
            else await SpawnActThreeBoss(finishMidboss);
        }
        finally { layer?.QueueFree(); _judgmentLayer = null; _judgmentCurtain = null; }
    }

    // The ten impacts are presentation only. The existing synchronized
    // transition still defeats the midboss and spawns the follow-up once.
    private static async Task PlayBlackoutImpacts(NGame game)
    {
        await Cmd.Wait(.12f, false);
        for (int hit = 1; hit <= TransitionImpactCount; hit++)
        {
            bool finalHit = hit == TransitionImpactCount;
            SfxCmd.Play(TransitionImpactSfx);
            if (hit == 1 || hit == 6 || finalHit)
                game.ScreenShake(finalHit ? ShakeStrength.Strong : ShakeStrength.Weak, ShakeDuration.Short, 180f);
            if (!finalHit)
                await Cmd.Wait(hit == TransitionImpactCount - 1 ? .20f : .10f, false);
        }
    }

    public override async Task BeforeDeath(Creature creature)
    {
        if (creature != Owner || !Eligible || _spawned || _transitioning) return;
        _transitioning = true;
        _spawned = true;
        try
        {
            await ShowArchitectBlast();
            await TransitionStage(finishMidboss: false);
        }
        catch (Exception ex) { Act4Logger.Warn($"Architect follow-up failed during death; continuing the normal defeat: {ex}"); }
        finally { _transitioning = false; }
    }

    public override async Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool prevented, float duration)
    {
        if (prevented || creature != Owner || !Eligible || _spawned) return;
        // Set before awaiting commands, so a second death callback cannot spawn a second boss.
        _transitioning = true;
        _spawned = true;
        try
        {
            await ShowArchitectBlast();
            await TransitionStage(finishMidboss: false);
        }
        catch (Exception ex) { Act4Logger.Warn($"Architect follow-up failed after death; continuing the normal defeat: {ex}"); }
        finally { _transitioning = false; }
    }
}

internal static class ClassicEncorePool
{
    internal static IEnumerable<MonsterModel> CreateActThree(int choice) => choice switch {
        0 => new[]{ModelDb.Monster<Act4AwakenedOne>().ToMutable()},
        1 => new[]{ModelDb.Monster<Act4TimeEater>().ToMutable()},
        _ => new[]{ModelDb.Monster<Act4Donu>().ToMutable(),ModelDb.Monster<Act4Deca>().ToMutable()}
    };
    internal static IEnumerable<MonsterModel> AllPossible() => new MonsterModel[] {
        ModelDb.Monster<Act4AwakenedOne>(), ModelDb.Monster<Act4AwakenedOneReborn>(), ModelDb.Monster<Act4TimeEater>(),
        ModelDb.Monster<Act4Donu>(), ModelDb.Monster<Act4Deca>() };
    internal static IEnumerable<MonsterModel> Create(int choice) => choice switch {
        0 => new[]{ModelDb.Monster<Act4AwakenedOne>().ToMutable()},
        1 => new[]{ModelDb.Monster<Act4TimeEater>().ToMutable()},
        _ => new[]{ModelDb.Monster<Act4Donu>().ToMutable(),ModelDb.Monster<Act4Deca>().ToMutable()}
    };
}

public sealed class Act4EncoreTestEncounter : ClassicMidbossEncounter
{
    internal static int Choice {get;set;}
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => ClassicEncorePool.AllPossible();
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters() =>
        ClassicEncorePool.Create(Choice).Select(monster => (monster,(string?)null)).ToArray();
}

internal sealed class Act4TimeEaterClockPower : PowerModel
{
    private int _cards;
    private bool _pendingTurnEnd;
    private bool _queueRequested;
    internal static int CardLimitForPlayers(int players) => Math.Clamp(players, 1, 4) switch { 1 => 12, 2 => 18, 3 => 23, _ => 28 };
    private int CardLimit => CardLimitForPlayers(Owner?.CombatState?.Players.Count ?? 1);
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => _cards;
    public override LocString Title => ClassicEncorePowerText.Make("Time Warp", "时间扭曲");
    public override LocString Description => ClassicEncorePowerText.Make(
        $"{_cards}/{CardLimit} cards played by the team. At {CardLimit}, end the players' turn and Time Eater gains 2 Strength. The count carries between turns.",
        $"队伍已打出 {_cards}/{CardLimit} 张牌。达到 {CardLimit} 张时，结束玩家回合，时间吞噬者获得 2 点力量。计数会跨回合保留。");
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (Owner.IsDead || _pendingTurnEnd || play.Card.Owner?.Creature is not { } player || player.Side==Owner.Side)return;
        _cards++;
        InvokeDisplayAmountChanged();
        if (_cards < CardLimit)return;
        _cards=0;
        InvokeDisplayAmountChanged();
        await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(context,Owner,2,Owner,null);
        _pendingTurnEnd=true;
        RequestTurnEnd();
    }

    private void RequestTurnEnd()
    {
        var manager=RunManager.Instance;
        var combat=Owner.CombatState;
        if (_queueRequested || !_pendingTurnEnd || manager == null || combat == null ||
            manager.NetService.Type == NetGameType.Client || manager.ActionQueueSet == null || manager.ActionQueueSynchronizer == null) return;
        var player=LocalContext.GetMe(combat);
        if (player == null) return;
        _queueRequested=true;
        _ = TaskHelper.RunSafely(EnqueueWhenClear(manager,combat,player));
    }

    private async Task EnqueueWhenClear(RunManager manager,ICombatState combat,Player player)
    {
        try {
            var queues=manager.ActionQueueSet;
            await Act4ArchitectBoss.WaitForRetaliationQueueAsync(()=>queues.IsEmpty,()=>queues.BecameEmpty());
            if (!_pendingTurnEnd || Owner.IsDead || !ReferenceEquals(RunManager.Instance,manager) ||
                !CombatManager.Instance.IsInProgress ||
                !ReferenceEquals(Owner.CombatState,combat) || combat.CurrentSide != CombatSide.Player) { _queueRequested=false; return; }
            manager.ActionQueueSynchronizer.RequestEnqueue(new Act4TimeWarpEndTurnAction(player));
        } catch (Exception ex) { _queueRequested=false; Act4Logger.Warn($"Time Warp turn-end queue failed: {ex.Message}"); }
    }

    internal Task ExecuteTurnEnd()
    {
        _queueRequested=false;
        var combat=Owner.CombatState;
        var manager=CombatManager.Instance;
        if (Owner.IsDead || combat == null || !manager.IsInProgress || combat.CurrentSide != CombatSide.Player) return Task.CompletedTask;
        // The host has already waited for its queued cards and choices before
        // broadcasting this action. A client may receive one more card while
        // the message is in flight, so its local pending flag/queue must not
        // veto the authoritative turn end and diverge from the host.
        _pendingTurnEnd=false;
        _cards=0;
        InvokeDisplayAmountChanged();
        foreach (var player in combat.Players)
            if (player.Creature.IsAlive && !manager.IsPlayerReadyToEndTurn(player)) PlayerCmd.EndTurn(player,false);
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player) { _pendingTurnEnd=false; _queueRequested=false; }
        return Task.CompletedTask;
    }
}

internal sealed class Act4AwakenedCuriosityPower : PowerModel
{
    private int _lastRound = -1;
    private int _strengthGranted;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override LocString Title => ClassicEncorePowerText.Make("Curiosity", "好奇心");
    public override LocString Description => ClassicMidbossTuning.LighterSupport
        ? ClassicEncorePowerText.Make(
            "Gains 1 Strength for each of the first 2 Power cards the team plays per round in the first phase.",
            "第一阶段，每回合队伍打出的前 2 张能力牌各使其获得 1 点力量。")
        : ClassicEncorePowerText.Make(
            "Gains 1 Strength whenever a player plays a Power card in the first phase.",
            "第一阶段中，每当玩家打出一张能力牌，获得 1 点力量。");
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (Owner.Monster is not Act4AwakenedOne || Owner.IsDead ||
            play.Card.Type != CardType.Power || play.Card.Owner?.Creature?.Side==Owner.Side)return;
        if (ClassicMidbossTuning.LighterSupport && Owner.CombatState is { } combat)
        {
            if (_lastRound != combat.RoundNumber)
            {
                _lastRound = combat.RoundNumber;
                _strengthGranted = 0;
            }
            if (_strengthGranted >= 2) return;
            _strengthGranted++;
        }
        await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(context,Owner,1,Owner,null);
    }
}

internal sealed class Act4AwakenedRegeneratePower : PowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override LocString Title => ClassicEncorePowerText.Make("Regenerate", "再生");
    public override LocString Description => ClassicEncorePowerText.Make(
        "Heals 6 HP at the end of each enemy turn in the first phase.",
        "第一阶段中，每个敌方回合结束时恢复 6 点生命值。");
    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side==CombatSide.Enemy && Owner.IsAlive)
            await CreatureCmd.Heal(Owner,6m,true);
    }
}

internal sealed class Act4TimeEaterDrawReductionPower : PowerModel
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override LocString Title => ClassicEncorePowerText.Make("Draw Reduction", "抽牌减少");
    public override LocString Description => ClassicEncorePowerText.Make(
        "Draw 1 fewer card at the start of your next turn.",
        "下回合开始时少抽 1 张牌。");
    public override decimal ModifyHandDraw(Player player,decimal count) =>
        player==Owner.Player ? Math.Max(0m,count-1m) : count;
    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if(side==CombatSide.Player) await PowerCmd.Remove(this);
    }
}

internal static class ClassicEncorePowerText
{
    internal static LocString Make(string english,string chinese)
    {
        ModSupport.EnsureAct4DynamicTextLocalizationReady();
        var text=new LocString("events","ACT4_DYNAMIC_TEXT");
        text.Add("text",ModLoc.T(english,chinese));
        return text;
    }
}

internal sealed class Act4AwakenedRebirthPower : PowerModel
{
    private bool _spawned;
    private bool _transitioning;
    private int _carriedStrength;
    public override PowerType Type => (PowerType)1;
    public override PowerStackType StackType => (PowerStackType)2;
    protected override bool IsVisibleInternal => false;
    public override bool ShouldStopCombatFromEnding() => !_spawned || _transitioning;
    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature) => true;
    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;
    public override Task BeforeDeath(Creature creature)
    {
        if(creature==Owner)
            _carriedStrength=Math.Max(0,Owner.GetPower<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>()?.Amount ?? 0);
        return Task.CompletedTask;
    }
    public override async Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool prevented, float duration)
    {
        if(prevented || creature!=Owner || _spawned)return;
        _spawned=true;
        _transitioning=true;
        try
        {
            VfxCmd.PlayOnCreatureCenter(creature,"vfx/vfx_starry_impact");
            var reborn=ModelDb.Monster<Act4AwakenedOneReborn>().ToMutable();
            await CreatureCmd.Add(reborn,creature.Monster!.CombatState,CombatSide.Enemy);
            int strength=Math.Max(_carriedStrength,Owner.GetPower<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>()?.Amount ?? 0);
            if (ClassicMidbossTuning.LighterSupport) strength = Math.Min(strength, 4);
            if(strength>0)
                await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(context,reborn.Creature,strength,Owner,null);
        }
        finally{_transitioning=false;}
    }
}
