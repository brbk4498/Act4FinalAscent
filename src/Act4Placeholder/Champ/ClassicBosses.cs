using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace Act4Placeholder;

internal static class ClassicMidbossTuning
{
    internal enum Role { Boss, Summon, FollowUp }

    private static RunState? ActiveAscent
    {
        get
        {
            var state = RunManager.Instance?.DebugOnlyGetState();
            return AscentBalance.OwnsAct(state, state?.CurrentActIndex ?? -1) ? state : null;
        }
    }

    internal static bool IsBrutal => AscentBalance.UsesLegacyBrutalCombat(ActiveAscent);
    internal static bool IsVeteranBrutal => AscentBalance.IsBrutal(ActiveAscent);
    internal static bool UsesLighterSupport(RunState? state) =>
        state != null && (state.GameMode == GameMode.Blitz || (state.Players.Count > 1 && AscentBalance.UsesLegacyBrutalCombat(state)));
    internal static bool LighterSupport => UsesLighterSupport(ActiveAscent);

    internal static bool IsClassicEnemy(MonsterModel? monster) =>
        monster is Act4Champ or ClassicSummoner or ClassicMinion or ClassicEncoreBoss;

    internal static int Hp(int baseHp, Role role) => ScaleHp(baseHp, role, ActiveAscent);

    // These are solo values. The game scales them for the party before the Wager applies.
    internal static int ScaleHp(int baseHp, Role role, RunState? state)
    {
        if (state == null || !AscentBalance.UsesAscensionTuning(state))
            return (int)Math.Ceiling(baseHp * (role == Role.Boss && AscentBalance.IsBrutal(state) ? 1.15m : 1m));

        bool brutal = AscentBalance.UsesLegacyBrutalCombat(state);
        bool blitz = state.GameMode == GameMode.Blitz;
        bool coOp = state.Players.Count > 1;
        decimal taper = AscentBalance.BrutalAscensionTaper(state);
        decimal factor = role switch
        {
            Role.Boss => 1m + (brutal ? (coOp ? 0.05m : 0.10m) - 0.05m * taper : 0m)
                - (blitz ? 0.05m * taper : 0m),
            Role.Summon => (brutal ? (coOp ? 0.80m : 0.90m) : 1m) - (blitz ? 0.05m : 0m),
            // The party brings its established powers and scaling into the same combat.
            Role.FollowUp => 0.95m + 0.05m * Math.Clamp(state.Players.Count - 1, 0, 3)
                - (blitz ? 0.05m : 0m) - 0.05m * taper,
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };
        if (role is Role.Boss or Role.FollowUp)
            factor *= AscentBalance.VeteranBossHpFactor(state);
        return Math.Max(1, (int)Math.Ceiling(baseHp * factor));
    }

    internal static int Attack(int baseDamage, int brutalBonus) =>
        ScaleAttack(baseDamage, brutalBonus, ActiveAscent);

    internal static int ScaleAttack(int baseDamage, int brutalBonus, RunState? state) =>
        baseDamage + (AscentBalance.UsesLegacyBrutalCombat(state) ? Math.Max(0, brutalBonus - (UsesLighterSupport(state) ? 1 : 0)) : 0);

    internal static decimal BrutalAttackFactor(RunState state, bool followUp)
    {
        bool coOp = state.Players.Count > 1;
        decimal initial = coOp ? 1.05m : 1.10m;
        if (followUp) initial -= 0.05m;
        return initial - AscentBalance.BrutalAscensionTaper(state) * (coOp ? 0.10m : 0.05m);
    }

    internal static int OrbStrength(RunState? state) => UsesLighterSupport(state) ? 1 : 2;
    internal static int OrbStrengthPerSurvivor => OrbStrength(ActiveAscent);
}

public abstract class ClassicMidbossEncounter : EncounterModel
{
    private static bool IsCoOp => RunManager.Instance?.DebugOnlyGetState()?.Players.Count > 1;

    public override float GetCameraScaling() => IsCoOp ? 0.82f : base.GetCameraScaling();
    public override Vector2 GetCameraOffset() => IsCoOp ? Vector2.Down * 35f : base.GetCameraOffset();
}

public sealed class Act4CollectorEncounter : ClassicMidbossEncounter
{
    public override RoomType RoomType=>RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters=>new MonsterModel[]{ModelDb.Monster<Act4Collector>(),ModelDb.Monster<Act4TorchHead>()}.Concat(ClassicEncorePool.AllPossible());
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()=>new (MonsterModel,string?)[]{(ModelDb.Monster<Act4Collector>().ToMutable(),null)};
}
public sealed class Act4BronzeAutomatonEncounter : ClassicMidbossEncounter
{
    public override RoomType RoomType=>RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters=>new MonsterModel[]{ModelDb.Monster<Act4BronzeAutomaton>(),ModelDb.Monster<Act4BronzeOrb>()}.Concat(ClassicEncorePool.AllPossible());
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()=>new (MonsterModel,string?)[]{(ModelDb.Monster<Act4BronzeAutomaton>().ToMutable(),null)};
}
public abstract class ClassicSummoner : ClassicAnimatedMonster
{
    protected int LivingMinions<T>() where T:ClassicMinion => CombatState.Enemies.Count(c=>c.IsAlive && c.Monster is T);
    protected async Task FillMinions<T>() where T:ClassicMinion
    {
        foreach(int slot in Enumerable.Range(0,2))
        {
            if(CombatState.Enemies.Any(c=>c.IsAlive && c.Monster is T minion && minion.SlotIndex==slot))continue;
            var monster=(T)ModelDb.Monster<T>().ToMutable();monster.SlotIndex=slot;
            var creature=await CreatureCmd.Add(monster,CombatState,CombatSide.Enemy);
            var room = NCombatRoom.Instance;
            var node=room?.GetCreatureNode(creature);
            if (monster is Act4TorchHead && room != null && node != null)
                CollectorThroneLayout.BindTorch(room, node, slot);
            else if (node != null && monster is Act4BronzeOrb)
                ClassicMidbossPartyLayoutPatch.BindEnemy(node, slot == 0 ? .60f : .89f, hovering: true);
        }
    }
}
public sealed class Act4Collector : ClassicSummoner
{
    private int _turn;
    private Act4TorchHead? _markedTorch;
    protected override string ClassicFolder=>"collector";
    public override int MinInitialHp => ClassicMidbossTuning.Hp(IsBlitz ? 375 : 420, ClassicMidbossTuning.Role.Boss);
    private int Damage => ClassicMidbossTuning.Attack(IsBlitz ? 24 : 28, 4);
    private int SpawnDamage => ClassicMidbossTuning.Attack(IsBlitz ? 10 : 12, 3);
    private int SupportDamage => ClassicMidbossTuning.Attack(IsBlitz ? 12 : 15, 3);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spawn=new MoveState("SPAWN",Spawn,new SummonIntent(),new SingleAttackIntent(()=>SpawnDamage));
        var fireball=new MoveState("FIREBALL",Fireball,new SingleAttackIntent(()=>Damage));
        var buff=new MoveState("BUFF",Buff,new SingleAttackIntent(()=>SupportDamage),new DefendIntent(),new BuffIntent());
        var debuff=ClassicMidbossTuning.IsVeteranBrutal
            ? new MoveState("MEGA_DEBUFF",MegaDebuff,new DebuffIntent(),new SingleAttackIntent(()=>SupportDamage))
            : new MoveState("MEGA_DEBUFF",MegaDebuff,new DebuffIntent());
        var mark = new MoveState("MARK_TORCH", MarkTorch, new SingleAttackIntent(()=>SupportDamage), new DefendIntent(), new MidbossWarningIntent("ACT4_TORCH_MARK_SETUP"));
        var rally = new MoveState("TORCH_RALLY", TorchRally, new MidbossWarningIntent("ACT4_TORCH_RALLY"));
        var rallyInterrupted = new MoveState("TORCH_RALLY_INTERRUPTED", TorchRally, new StunIntent());
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(mark,()=>_turn==2 && LivingMinions<Act4TorchHead>()>0);
        choose.AddState(debuff,()=>_turn==4);
        choose.AddState(spawn,()=>_turn%3==0 && LivingMinions<Act4TorchHead>()<2);
        choose.AddState(buff,()=>_turn%3==2);
        choose.AddState(fireball,()=>true);
        foreach(var move in new[]{spawn,fireball,buff,debuff,rally,rallyInterrupted})move.FollowUpState=choose;
        mark.FollowUpState=rally;
        debuff.FollowUpState=fireball;
        return new MonsterMoveStateMachine(new MonsterState[]{spawn,fireball,buff,debuff,mark,rally,rallyInterrupted,choose},spawn);
    }
    private async Task MarkTorch(IReadOnlyList<Creature> _)
    {
        _turn++;
        _markedTorch = LivingTorchHeads().OrderBy(torch => torch.SlotIndex).FirstOrDefault();
        _markedTorch?.SetMarked(true);
        await CreatureCmd.GainBlock(Creature, IsBlitz ? 10 : 15, ValueProp.Unpowered, null);
        await Strike(SupportDamage, hitEffect: "vfx/vfx_starry_impact", animate: false);
    }

    private async Task TorchRally(IReadOnlyList<Creature> _)
    {
        _turn++;
        var marked = _markedTorch;
        _markedTorch = null;
        if (marked?.Creature.IsAlive != true)
            return;

        marked.SetMarked(false);
        await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(), Creature, IsBlitz ? 3 : 4, Creature, null);
        foreach (var torch in LivingTorchHeads().OrderBy(torch => torch.SlotIndex).ToArray())
        {
            if ((!ClassicMidbossTuning.LighterSupport || torch == marked) &&
                torch.Creature.IsAlive && CombatState.PlayerCreatures.Any(player => player.IsAlive))
                await torch.RallyAttack();
        }
    }

    private IEnumerable<Act4TorchHead> LivingTorchHeads() =>
        CombatState.Enemies.Where(enemy => enemy.IsAlive).Select(enemy => enemy.Monster).OfType<Act4TorchHead>();

    public override async Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source, bool prevented, float duration)
    {
        if (!prevented && Creature.IsAlive && creature.Monster is Act4TorchHead)
        {
            await CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null);
            if (ClassicMidbossTuning.IsVeteranBrutal)
                await PowerCmd.Apply<StrengthPower>(context, Creature, 1, Creature, null);
        }

        if (!prevented && Creature.IsAlive && _markedTorch != null && creature == _markedTorch.Creature &&
            NextMove.Id == "TORCH_RALLY" && MoveStateMachine is { } moves)
        {
            _markedTorch = null;
            SetMoveImmediate((MoveState)moves.States["TORCH_RALLY_INTERRUPTED"], true);
        }
    }

    private async Task Spawn(IReadOnlyList<Creature> _)
    {
        _turn++;
        VfxCmd.PlayOnCreatureCenter(Creature, "vfx/vfx_gaze");
        await FillMinions<Act4TorchHead>();
        await Strike(SpawnDamage, hitEffect: "vfx/vfx_starry_impact", animate: false);
    }

    private async Task Fireball(IReadOnlyList<Creature> _)
    {
        _turn++;
        ClassicBossVfx.Flash(Creature,"attack-fire.png",1.2f);
        await Strike(Damage, hitEffect: "vfx/monsters/kaiser_crab_boss_explosion", animate: false);
    }
    private async Task Buff(IReadOnlyList<Creature> _)
    {
        _turn++;
        await Strike(SupportDamage, hitEffect: "vfx/vfx_starry_impact", animate: false);
        if (!Creature.IsAlive) return;
        await CreatureCmd.GainBlock(Creature,IsBlitz?10:15,ValueProp.Unpowered,null);
        foreach(var ally in CombatState.Enemies.Where(c=>c.IsAlive && (c.Monster is Act4Collector or Act4TorchHead)).ToArray())
            await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(),ally,IsBlitz?2:3,Creature,null);
    }
    private async Task MegaDebuff(IReadOnlyList<Creature> targets)
    {
        _turn++;
        if (ClassicMidbossTuning.IsVeteranBrutal)
            await Strike(SupportDamage, hitEffect: "vfx/vfx_starry_impact", animate: false);
        ClassicBossVfx.Flash(Creature,"attack-poison.png",1.4f,new Color(.6f,.35f,.8f));
        ClassicBossVfx.Flash(Creature,"combat-stake.png",1.2f,new Color(.8f,.5f,.85f));
        VfxCmd.PlayOnCreatureCenter(Creature, "vfx/vfx_gaze");
        foreach(var target in targets){var ctx=new BlockingPlayerChoiceContext();int turns=IsBlitz?2:3;
            await PowerCmd.Apply<WeakPower>(ctx,target,turns,Creature,null);await PowerCmd.Apply<VulnerablePower>(ctx,target,ClassicMidbossTuning.LighterSupport ? 1 : turns,Creature,null);await PowerCmd.Apply<FrailPower>(ctx,target,turns,Creature,null);}
    }
}
public sealed class Act4BronzeAutomaton : ClassicSummoner
{
    private bool _orbDominionChecked;
    protected override string ClassicFolder=>"automaton";
    protected override Vector2 BodyDimensions=>new Vector2(245,396);
    public override int MinInitialHp => ClassicMidbossTuning.Hp(IsBlitz ? 396 : 440, ClassicMidbossTuning.Role.Boss);
    private int FlailDamage => ClassicMidbossTuning.Attack(IsBlitz ? 7 : 9, 2);
    private int HyperDamage => ClassicMidbossTuning.Attack(IsBlitz ? 14 : 18, 3);
    private int HyperHits => HyperBeamHits(LivingMinions<Act4BronzeOrb>());

    // Two initial orbs each contribute one hit. The core beam always fires once.
    internal static int HyperBeamHits(int livingOrbs) => 1 + Math.Clamp(livingOrbs, 0, 2);
    public override async Task AfterAddedToRoom(){await base.AfterAddedToRoom();await PowerCmd.Apply<ArtifactPower>(new BlockingPlayerChoiceContext(),Creature,3,Creature,null);}
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spawn=new MoveState("SPAWN_ORBS",Spawn,new SummonIntent(),new SingleAttackIntent(()=>FlailDamage),new MidbossWarningIntent("ACT4_HYPER_BEAM_CHARGE"));
        var flail=new MoveState("FLAIL",Flail,new DynamicMultiAttackIntent(()=>FlailDamage,()=>2),new MidbossWarningIntent("ACT4_HYPER_BEAM_CHARGE"));
        var boost=ClassicMidbossTuning.IsVeteranBrutal
            ? new MoveState("BOOST",Boost,new DefendIntent(),new BuffIntent(),new SingleAttackIntent(()=>FlailDamage),new MidbossWarningIntent("ACT4_HYPER_BEAM_CHARGE"))
            : new MoveState("BOOST",Boost,new DefendIntent(),new BuffIntent(),new MidbossWarningIntent("ACT4_HYPER_BEAM_CHARGE"));
        var hyper=new MoveState("HYPER_BEAM",HyperBeam,new DynamicMultiAttackIntent(()=>HyperDamage,()=>HyperHits),
            new MidbossWarningIntent("ACT4_HYPER_BEAM_CHARGE"));
        var recover=new MoveState("RECOVER",_=>Task.CompletedTask,new StunIntent());
        spawn.FollowUpState=ClassicMidbossTuning.IsVeteranBrutal ? boost : flail;
        flail.FollowUpState=boost;boost.FollowUpState=hyper;hyper.FollowUpState=recover;recover.FollowUpState=flail;
        return new MonsterMoveStateMachine(new MonsterState[]{spawn,flail,boost,hyper,recover},spawn);
    }
    private async Task Spawn(IReadOnlyList<Creature> _)
    {
        await FillMinions<Act4BronzeOrb>();
        foreach (var orb in CombatState.Enemies.Where(enemy => enemy.IsAlive && enemy.Monster is Act4BronzeOrb).ToArray())
            await PowerCmd.Apply<ArtifactPower>(new BlockingPlayerChoiceContext(), orb, 1, Creature, null);
        await Strike(FlailDamage, 1);
    }
    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEnd(context, side, participants);
        if (_orbDominionChecked || side != CombatSide.Player || CombatState.RoundNumber < 2 || !Creature.IsAlive)
            return;

        _orbDominionChecked = true;
        int protectedOrbs = CombatState.Enemies.Count(enemy =>
            enemy.IsAlive && enemy.Monster is Act4BronzeOrb && enemy.HasPower<ArtifactPower>());
        if (protectedOrbs > 0)
            await PowerCmd.Apply<StrengthPower>(context, Creature,
                protectedOrbs * (ClassicMidbossTuning.OrbStrengthPerSurvivor + (ClassicMidbossTuning.IsVeteranBrutal ? 1 : 0)), Creature, null);
    }

    private Task Flail(IReadOnlyList<Creature> _)=>Strike(FlailDamage,2);
    private Task HyperBeam(IReadOnlyList<Creature> _) =>
        HyperBeamWithVfx();

    private Task HyperBeamWithVfx()
    {
        ClassicBossVfx.Flash(Creature,"combat-laserThick.png",1f,new Color(.65f,.85f,1f));
        return Strike(HyperDamage, HyperHits, "vfx/vfx_attack_lightning", animate: false);
    }

    public override async Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source, bool prevented, float duration)
    {
        if (!prevented && creature.Monster is Act4BronzeOrb && Creature.IsAlive &&
            NextMove.Id == "HYPER_BEAM" && !IsPerformingMove &&
            NCombatRoom.Instance?.GetCreatureNode(Creature) is { } node)
            await node.RefreshIntents();
    }
    private async Task Boost(IReadOnlyList<Creature> _)
    {
        VfxCmd.PlayOnCreatureCenter(Creature, "vfx/vfx_starry_impact");
        await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(),Creature,IsBlitz?2:3,Creature,null);
        await CreatureCmd.GainBlock(Creature,IsBlitz?8:12,ValueProp.Unpowered,null);
        if (ClassicMidbossTuning.IsVeteranBrutal)
            await Strike(FlailDamage, 1);
    }
}
public abstract class ClassicMinion : ClassicAnimatedMonster
{
    public int SlotIndex {get;set;}
    public override async Task AfterAddedToRoom(){await base.AfterAddedToRoom();await PowerCmd.Apply<MinionPower>(new BlockingPlayerChoiceContext(),Creature,1,Creature,null);}
}
public sealed class Act4TorchHead : ClassicMinion
{
    protected override string ClassicFolder=>"torchHead";
    protected override Vector2 BodyDimensions=>new Vector2(150,218);
    public override int MinInitialHp => ClassicMidbossTuning.Hp(IsBlitz ? 28 : 38, ClassicMidbossTuning.Role.Summon);
    private int Damage => ClassicMidbossTuning.Attack(IsBlitz ? 6 : 8, 2);
    private bool _marked;
    internal Task RallyAttack() => Strike(Damage, hitEffect: "vfx/vfx_attack_slash");

    internal void SetMarked(bool marked)
    {
        _marked = marked;
        if (NextMove.Id is "TACKLE" or "MARKED_TACKLE" && MoveStateMachine is { } moves)
            SetMoveImmediate((MoveState)moves.States[marked ? "MARKED_TACKLE" : "TACKLE"], true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var tackle=new MoveState("TACKLE",_=>RallyAttack(),new SingleAttackIntent(()=>Damage));
        var marked = new MoveState("MARKED_TACKLE", _ => RallyAttack(), new SingleAttackIntent(() => Damage),
            new MidbossWarningIntent("ACT4_TORCH_MARK"));
        var choose = new ConditionalBranchState("CHOOSE");
        choose.AddState(marked, () => _marked);
        choose.AddState(tackle, () => true);
        tackle.FollowUpState = choose;
        marked.FollowUpState = choose;
        return new MonsterMoveStateMachine(new MonsterState[]{tackle,marked,choose},tackle);
    }
}
public sealed class Act4BronzeOrb : ClassicMinion
{
    private CardModel? _captured;
    protected override string ClassicFolder=>"bronzeOrb";
    protected override Vector2 BodyDimensions=>new Vector2(140,155);
    public override int MinInitialHp => ClassicMidbossTuning.Hp(IsBlitz ? 30 : 45, ClassicMidbossTuning.Role.Summon);
    private int Damage => ClassicMidbossTuning.Attack(IsBlitz ? 4 : 6, 1);

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> creatures, ICombatState combatState)
    {
        await base.AfterSideTurnStart(side, creatures, combatState);
        if (side == CombatSide.Player && Creature.IsAlive && ClassicMidbossTuning.LighterSupport && NextMove.Id == "BEAM" &&
            combatState.Enemies.Any(c => c.IsAlive && c.Monster is Act4BronzeAutomaton { NextMove.Id: "HYPER_BEAM" }) &&
            MoveStateMachine?.States["SUPPORT_BEAM"] is MoveState support)
            SetMoveImmediate(support, true);
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var stasis=new MoveState("STASIS",Stasis,new DebuffIntent());
        var beam=new MoveState("BEAM",_=>Strike(Damage, hitEffect: "vfx/vfx_attack_lightning", animate: false),new SingleAttackIntent(()=>Damage));
        var support=new MoveState("SUPPORT_BEAM",Support,new DefendIntent());
        stasis.FollowUpState=support;support.FollowUpState=beam;beam.FollowUpState=support;
        return new MonsterMoveStateMachine(new[]{stasis,beam,support},stasis);
    }
    private async Task Stasis(IReadOnlyList<Creature> _)
    {
        var candidates = CombatState.Players.Where(p => p.Creature.IsAlive && p.PlayerCombatState is { } piles &&
            (piles.DrawPile.Cards.Count > 0 || piles.DiscardPile.Cards.Count > 0)).ToArray();
        if (candidates.Length == 0)
            return;

        var alreadyCaptured = CombatState.Enemies.Where(enemy => enemy.IsAlive).Select(enemy => enemy.Monster)
            .OfType<Act4BronzeOrb>().Where(orb => orb._captured != null).Select(orb => orb._captured!.Owner).ToHashSet();
        var untouched = candidates.Where(player => !alreadyCaptured.Contains(player)).ToArray();
        var players = untouched.Length > 0 ? untouched : candidates;
        var player=players[RunRng.MonsterAi.NextInt(players.Length)];
        var cards=player.PlayerCombatState!.DrawPile.Cards;
        if(cards.Count==0)cards=player.PlayerCombatState.DiscardPile.Cards;
        var eligible = cards.OrderBy(c => c.Id.Entry, StringComparer.Ordinal).ToArray();
        if (eligible.Length == 0)
            return;
        int highest = eligible.Max(card => StasisPriority(card.Rarity));
        var best = eligible.Where(card => StasisPriority(card.Rarity) == highest).ToArray();
        _captured = best[RunRng.MonsterAi.NextInt(best.Length)];
        VfxCmd.PlayOnCreatureCenter(Creature, "vfx/vfx_gaze");
        await CardPileCmd.RemoveFromCombat(_captured);
    }
    internal static int StasisPriority(CardRarity rarity) => rarity switch
    {
        CardRarity.Rare => 3,
        CardRarity.Uncommon => 2,
        CardRarity.Common => 1,
        _ => 0
    };

    private async Task Support(IReadOnlyList<Creature> _)
    {
        var boss=CombatState.Enemies.FirstOrDefault(c=>c.IsAlive && c.Monster is Act4BronzeAutomaton);
        if(boss!=null)await CreatureCmd.GainBlock(boss,IsBlitz?6:8,ValueProp.Unpowered,null);
    }
    public override async Task AfterDeath(PlayerChoiceContext context,Creature creature,CardModel? source,bool prevented,float duration)
    {
        if(creature!=Creature || prevented || _captured==null)return;
        var card=_captured;_captured=null;
        if(card.Owner.Creature.IsAlive && card.Owner.PlayerCombatState!=null)await CardPileCmd.Add(card,PileType.Hand);
    }
}
internal static class ClassicBossLocalization
{
    internal static void Ensure()
    {
        Act4Champ.EnsureLocalization();
        var monsters=new Dictionary<string,string>();var encounters=new Dictionary<string,string>();
        foreach(var boss in new[]{("ACT4_COLLECTOR",ModLoc.T("The Collector","收藏家")), ("ACT4_BRONZE_AUTOMATON",ModLoc.T("Bronze Automaton","铜制机械人偶")), ("ACT4_TORCH_HEAD",ModLoc.T("Torch Head","火炬头")), ("ACT4_BRONZE_ORB",ModLoc.T("Bronze Orb","铜制球体"))})
        {
            monsters[boss.Item1+".name"]=boss.Item2;
            foreach(var move in new[]{("SPAWN",ModLoc.T("Spawn","召唤")),("FIREBALL",ModLoc.T("Fireball","火球")),("BUFF",ModLoc.T("Rally","集结")),("MEGA_DEBUFF",ModLoc.T("Mega Debuff","强力弱化")),("SPAWN_ORBS",ModLoc.T("Spawn Orbs","召唤球体")),("FLAIL",ModLoc.T("Flail","乱击")),("BOOST",ModLoc.T("Boost","强化")),("HYPER_BEAM",ModLoc.T("Hyper Beam","超级光束")),("RECOVER",ModLoc.T("Recover","恢复")),("TACKLE",ModLoc.T("Tackle","冲撞")),("STASIS",ModLoc.T("Stasis","静滞")),("BEAM",ModLoc.T("Beam","光束")),("SUPPORT_BEAM",ModLoc.T("Support Beam","支援光束"))})monsters[boss.Item1+".moves."+move.Item1+".title"]=move.Item2;
            if(boss.Item1 is "ACT4_COLLECTOR" or "ACT4_BRONZE_AUTOMATON")
            {
                encounters[boss.Item1+"_ENCOUNTER.title"]=boss.Item2;
                encounters[boss.Item1+"_ENCOUNTER.loss"]=ModLoc.T("{character} was defeated by [gold]{encounter}[/gold].","{character}被[gold]{encounter}[/gold]击败了。");
            }
        }
        monsters["ACT4_COLLECTOR.moves.MARK_TORCH.title"] = ModLoc.T("Mark Torch Head", "标记火炬头");
        monsters["ACT4_COLLECTOR.moves.TORCH_RALLY.title"] = ModLoc.T("Torch Rally", "火炬集结");
        monsters["ACT4_COLLECTOR.moves.TORCH_RALLY_INTERRUPTED.title"] = ModLoc.T("Torch Rally Interrupted", "火炬集结被打断");
        monsters["ACT4_TORCH_HEAD.moves.MARKED_TACKLE.title"] = ModLoc.T("Marked Tackle", "标记冲撞");
        LocManager.Instance.GetTable("monsters").MergeWith(monsters);LocManager.Instance.GetTable("encounters").MergeWith(encounters);
    }
}
