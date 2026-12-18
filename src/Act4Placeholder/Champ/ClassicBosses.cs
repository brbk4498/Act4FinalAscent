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

public abstract class ClassicMidbossEncounter : EncounterModel
{
    private static bool IsCoOp => RunManager.Instance?.DebugOnlyGetState()?.Players.Count > 1;

    public override float GetCameraScaling() => IsCoOp ? 0.82f : base.GetCameraScaling();
    public override Vector2 GetCameraOffset() => IsCoOp ? Vector2.Down * 35f : base.GetCameraOffset();
}

public sealed class Act4CollectorEncounter : ClassicMidbossEncounter
{
    public override RoomType RoomType=>RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters=>new MonsterModel[]{ModelDb.Monster<Act4Collector>(),ModelDb.Monster<Act4TorchHead>()};
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()=>new (MonsterModel,string?)[]{(ModelDb.Monster<Act4Collector>().ToMutable(),null)};
}
public sealed class Act4BronzeAutomatonEncounter : ClassicMidbossEncounter
{
    public override RoomType RoomType=>RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters=>new MonsterModel[]{ModelDb.Monster<Act4BronzeAutomaton>(),ModelDb.Monster<Act4BronzeOrb>()};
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
            var boss=NCombatRoom.Instance?.GetCreatureNode(Creature);var node=NCombatRoom.Instance?.GetCreatureNode(creature);
            if(boss!=null && node!=null)
            {
                var position=boss.GlobalPosition+ClassicCreatureLayout.MinionOffset(slot,monster is Act4BronzeOrb);
                var viewport=node.GetViewportRect();
                float inset = Math.Min(100f, viewport.Size.X * 0.12f);
                position.X=Math.Clamp(position.X,viewport.GetCenter().X+inset,viewport.End.X-inset);
                node.GlobalPosition=position;
                ClassicCreatureLayout.Refresh(node);
            }
        }
    }
    protected async Task Strike(int damage,int hits=1)
    {
        AttackAnimation();await DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(new BlockingPlayerChoiceContext());
    }
}
public sealed class Act4Collector : ClassicSummoner
{
    private int _turn;
    protected override string ClassicFolder=>"collector";
    public override int MinInitialHp=>IsBlitz?270:300;
    private int Damage=>IsBlitz?16:20;
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spawn=new MoveState("SPAWN",Spawn,new SummonIntent());
        var fireball=new MoveState("FIREBALL",Fireball,new SingleAttackIntent(()=>Damage));
        var buff=new MoveState("BUFF",Buff,new DefendIntent(),new BuffIntent());
        var debuff=new MoveState("MEGA_DEBUFF",MegaDebuff,new DebuffIntent());
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(debuff,()=>_turn==3);
        choose.AddState(spawn,()=>LivingMinions<Act4TorchHead>()<2 && _turn%3==0);
        choose.AddState(buff,()=>_turn%3==2);
        choose.AddState(fireball,()=>true);
        foreach(var move in new[]{spawn,fireball,buff,debuff})move.FollowUpState=choose;
        return new MonsterMoveStateMachine(new MonsterState[]{spawn,fireball,buff,debuff,choose},spawn);
    }
    private async Task Spawn(IReadOnlyList<Creature> _){_turn++;await FillMinions<Act4TorchHead>();}
    private async Task Fireball(IReadOnlyList<Creature> _){_turn++;await Strike(Damage);}
    private async Task Buff(IReadOnlyList<Creature> _)
    {
        _turn++;await CreatureCmd.GainBlock(Creature,IsBlitz?10:15,ValueProp.Unpowered,null);
        foreach(var ally in CombatState.Enemies.Where(c=>c.IsAlive && (c.Monster is Act4Collector or Act4TorchHead)).ToArray())
            await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(),ally,IsBlitz?1:2,Creature,null);
    }
    private async Task MegaDebuff(IReadOnlyList<Creature> targets)
    {
        _turn++;
        foreach(var target in targets){var ctx=new BlockingPlayerChoiceContext();int turns=IsBlitz?2:3;
            await PowerCmd.Apply<WeakPower>(ctx,target,turns,Creature,null);await PowerCmd.Apply<VulnerablePower>(ctx,target,turns,Creature,null);await PowerCmd.Apply<FrailPower>(ctx,target,turns,Creature,null);}
    }
}
public sealed class Act4BronzeAutomaton : ClassicSummoner
{
    protected override string ClassicFolder=>"automaton";
    protected override Vector2 BodyDimensions=>new Vector2(245,396);
    public override int MinInitialHp=>IsBlitz?288:320;
    private int FlailDamage=>IsBlitz?5:7;
    private int HyperDamage=>IsBlitz?28:40;
    public override async Task AfterAddedToRoom(){await base.AfterAddedToRoom();await PowerCmd.Apply<ArtifactPower>(new BlockingPlayerChoiceContext(),Creature,3,Creature,null);}
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spawn=new MoveState("SPAWN_ORBS",Spawn,new SummonIntent());
        var flail=new MoveState("FLAIL",Flail,new DynamicMultiAttackIntent(()=>FlailDamage,()=>2));
        var boost=new MoveState("BOOST",Boost,new DefendIntent(),new BuffIntent());
        var flail2=new MoveState("FLAIL_SECOND",Flail,new DynamicMultiAttackIntent(()=>FlailDamage,()=>2));
        var boost2=new MoveState("BOOST_SECOND",Boost,new DefendIntent(),new BuffIntent());
        var hyper=new MoveState("HYPER_BEAM",HyperBeam,new SingleAttackIntent(()=>HyperDamage));
        var recover=new MoveState("RECOVER",_=>Task.CompletedTask,new StunIntent());
        spawn.FollowUpState=flail;flail.FollowUpState=boost;boost.FollowUpState=flail2;flail2.FollowUpState=boost2;boost2.FollowUpState=hyper;hyper.FollowUpState=recover;recover.FollowUpState=flail;
        return new MonsterMoveStateMachine(new MonsterState[]{spawn,flail,boost,flail2,boost2,hyper,recover},spawn);
    }
    private Task Spawn(IReadOnlyList<Creature> _)=>FillMinions<Act4BronzeOrb>();
    private Task Flail(IReadOnlyList<Creature> _)=>Strike(FlailDamage,2);
    private Task HyperBeam(IReadOnlyList<Creature> _)=>Strike(HyperDamage);
    private async Task Boost(IReadOnlyList<Creature> _)
    {
        await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(),Creature,IsBlitz?2:3,Creature,null);
        await CreatureCmd.GainBlock(Creature,IsBlitz?8:12,ValueProp.Unpowered,null);
    }
}
public abstract class ClassicMinion : ClassicAnimatedMonster
{
    public int SlotIndex {get;set;}
    public override async Task AfterAddedToRoom(){await base.AfterAddedToRoom();await PowerCmd.Apply<MinionPower>(new BlockingPlayerChoiceContext(),Creature,1,Creature,null);}
    protected async Task Strike(int damage){AttackAnimation();await DamageCmd.Attack(damage).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(new BlockingPlayerChoiceContext());}
}
public sealed class Act4TorchHead : ClassicMinion
{
    protected override string ClassicFolder=>"torchHead";
    protected override Vector2 BodyDimensions=>new Vector2(150,218);
    public override int MinInitialHp=>IsBlitz?28:38;
    private int Damage=>IsBlitz?5:7;
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var tackle=new MoveState("TACKLE",_=>Strike(Damage),new SingleAttackIntent(()=>Damage));tackle.FollowUpState=tackle;
        return new MonsterMoveStateMachine(new[]{tackle},tackle);
    }
}
public sealed class Act4BronzeOrb : ClassicMinion
{
    private CardModel? _captured;
    protected override string ClassicFolder=>"bronzeOrb";
    protected override Vector2 BodyDimensions=>new Vector2(140,155);
    public override int MinInitialHp=>IsBlitz?30:45;
    private int Damage=>IsBlitz?4:6;
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var stasis=new MoveState("STASIS",Stasis,new DebuffIntent());
        var beam=new MoveState("BEAM",_=>Strike(Damage),new SingleAttackIntent(()=>Damage));
        var support=new MoveState("SUPPORT_BEAM",Support,new DefendIntent());
        stasis.FollowUpState=support;support.FollowUpState=beam;beam.FollowUpState=support;
        return new MonsterMoveStateMachine(new[]{stasis,beam,support},stasis);
    }
    private async Task Stasis(IReadOnlyList<Creature> _)
    {
        var players=CombatState.Players.Where(p=>p.Creature.IsAlive && p.PlayerCombatState!=null).ToArray();if(players.Length==0)return;
        var player=players[RunRng.MonsterAi.NextInt(players.Length)];
        var cards=player.PlayerCombatState!.DrawPile.Cards;
        if(cards.Count==0)cards=player.PlayerCombatState.DiscardPile.Cards;
        var card=cards.OrderByDescending(c=>c.Rarity).ThenBy(c=>c.Id.Entry,StringComparer.Ordinal).FirstOrDefault();if(card==null)return;
        _captured=card;await CardPileCmd.RemoveFromCombat(card);
    }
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
        foreach(var boss in new[]{("ACT4_COLLECTOR","The Collector"), ("ACT4_BRONZE_AUTOMATON","Bronze Automaton"), ("ACT4_TORCH_HEAD","Torch Head"), ("ACT4_BRONZE_ORB","Bronze Orb")})
        {
            monsters[boss.Item1+".name"]=boss.Item2;
            foreach(var move in new[]{("SPAWN","Spawn"),("FIREBALL","Fireball"),("BUFF","Rally"),("MEGA_DEBUFF","Mega Debuff"),("SPAWN_ORBS","Spawn Orbs"),("FLAIL","Flail"),("FLAIL_SECOND","Flail"),("BOOST","Boost"),("BOOST_SECOND","Boost"),("HYPER_BEAM","Hyper Beam"),("RECOVER","Recover"),("TACKLE","Tackle"),("STASIS","Stasis"),("BEAM","Beam"),("SUPPORT_BEAM","Support Beam")})monsters[boss.Item1+".moves."+move.Item1+".title"]=move.Item2;
            if(boss.Item1 is "ACT4_COLLECTOR" or "ACT4_BRONZE_AUTOMATON")
            {
                encounters[boss.Item1+"_ENCOUNTER.title"]=boss.Item2;
                encounters[boss.Item1+"_ENCOUNTER.loss"]="{character} was defeated by [gold]{encounter}[/gold].";
            }
        }
        LocManager.Instance.GetTable("monsters").MergeWith(monsters);LocManager.Instance.GetTable("encounters").MergeWith(encounters);
    }
}
