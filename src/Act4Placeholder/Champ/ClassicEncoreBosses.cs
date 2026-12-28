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
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace Act4Placeholder;

public abstract class ClassicEncoreBoss : ClassicAnimatedMonster
{
    protected int ScaleHp(int hp) => ClassicMidbossTuning.Hp(IsBlitz ? (int)Math.Ceiling(hp * .9m) : hp, ClassicMidbossTuning.Role.FollowUp);
    protected int ScaleDamage(int damage) => (int)Math.Ceiling(damage * (IsBlitz ? 1.0m : 1.12m));
    protected async Task WeakAll(int turns)
    {
        foreach (var player in CombatState.PlayerCreatures.Where(p => p.IsAlive))
            await PowerCmd.Apply<WeakPower>(new BlockingPlayerChoiceContext(),player,turns,Creature,null);
    }
    protected async Task VulnerableAll(int turns)
    {
        foreach (var player in CombatState.PlayerCreatures.Where(p => p.IsAlive))
            await PowerCmd.Apply<VulnerablePower>(new BlockingPlayerChoiceContext(),player,turns,Creature,null);
    }
    protected async Task AddStatuses<T>(int count) where T:CardModel
    {
        await CardPileCmd.AddToCombatAndPreview<T>(CombatState.Players.Where(p=>p.Creature.IsAlive).Select(p=>p.Creature),PileType.Discard,count,null);
    }
    protected async Task AddStatusesToDraw<T>(int count) where T:CardModel
    {
        await CardPileCmd.AddToCombatAndPreview<T>(CombatState.Players.Where(p=>p.Creature.IsAlive).Select(p=>p.Creature),PileType.Draw,count,null);
    }
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        ClassicEncoreLocalization.Ensure();
        ClassicEncoreBackground.ShowFor(this);
        // This is still the same combat. Give the new boss a buffer against
        // leftover attacks without clearing the party's powers or debuffs.
        if (this is Act4AwakenedOne or Act4TimeEater or Act4Donu or Act4Deca)
        {
            int block = OpeningBlock(CombatState.Players.Count, IsBlitz, this is Act4Donu or Act4Deca);
            await CreatureCmd.GainBlock(Creature, block, ValueProp.Unpowered, null);
            if (this is Act4AwakenedOne or Act4TimeEater)
                await PowerCmd.Apply<ArtifactPower>(new BlockingPlayerChoiceContext(), Creature, 1, Creature, null);
        }
    }

    internal static int OpeningBlock(int players, bool blitz, bool twins)
    {
        int budget = (blitz ? 24 : 30) + (blitz ? 12 : 14) * Math.Clamp(players - 1, 0, 3);
        return twins ? budget / 2 : budget;
    }
}

// Act 3: its first form gains Strength when players play powers. The hidden
// rebirth guard spawns the second form after this health bar dies.
public sealed class Act4AwakenedOne : ClassicEncoreBoss
{
    private int _turn;
    protected override string ClassicFolder => "awakenedOne";
    protected override string IdleClip => "Idle_1";
    protected override string? AttackClip => "Attack_1";
    protected override Vector2 BodyDimensions => new(430,480);
    public override int MinInitialHp => ScaleHp(360);
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<Act4AwakenedCuriosityPower>(new BlockingPlayerChoiceContext(),Creature,1,Creature,null);
        await PowerCmd.Apply<Act4AwakenedRegeneratePower>(new BlockingPlayerChoiceContext(),Creature,6,Creature,null);
        await PowerCmd.Apply<Act4AwakenedRebirthPower>(new BlockingPlayerChoiceContext(),Creature,1,Creature,null);
    }
    private int Slash => ScaleDamage(27);
    private int Soul => ScaleDamage(8);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash=new MoveState("SLASH",async _=>{_turn++;ClassicBossVfx.Flash(Creature,"combat-spike2.png",1.5f);await Strike(Slash,hitEffect:"vfx/vfx_attack_slash");},new SingleAttackIntent(()=>Slash));
        var soul=new MoveState("SOUL_STRIKE",async _=>{_turn++;await Strike(Soul,4,"vfx/vfx_attack_blunt");},new DynamicMultiAttackIntent(()=>Soul,()=>4));
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(soul,()=>_turn%3==1);
        choose.AddState(slash,()=>true);
        slash.FollowUpState=choose;soul.FollowUpState=choose;
        return new MonsterMoveStateMachine(new MonsterState[]{slash,soul,choose},slash);
    }
}

public sealed class Act4AwakenedOneReborn : ClassicEncoreBoss
{
    private int _turn;
    protected override string ClassicFolder => "awakenedOne";
    protected override string IdleClip => "Idle_2";
    protected override string? AttackClip => "Attack_2";
    protected override Vector2 BodyDimensions => new(430,480);
    public override int MinInitialHp => ScaleHp(360);
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        if (ClassicSprite is not { } sprite) return;
        var fullScale = sprite.Scale;
        sprite.Modulate = new Color(1f, 1f, 1f, 0f);
        sprite.Scale = fullScale * .9f;
        var reveal = sprite.CreateTween();
        reveal.SetParallel();
        reveal.TweenProperty(sprite, "modulate:a", 1f, .55f);
        reveal.TweenProperty(sprite, "scale", fullScale, .55f);
        ClassicBossVfx.Flash(Creature, "shine2.png", 1.5f);
    }
    private int EchoDamage => ScaleDamage(36);
    private int SludgeDamage => ScaleDamage(18);
    private int TackleDamage => ScaleDamage(10);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var echo=new MoveState("DARK_ECHO",async _=>{_turn++;ClassicBossVfx.Flash(Creature,"attack-poison.png");await Strike(EchoDamage,hitEffect:"vfx/vfx_attack_lightning");},new SingleAttackIntent(()=>EchoDamage));
        var sludge=new MoveState("SLUDGE",async _=>{_turn++;await Strike(SludgeDamage,hitEffect:"vfx/vfx_attack_blunt");await AddStatusesToDraw<MegaCrit.Sts2.Core.Models.Cards.Void>(1);},new SingleAttackIntent(()=>SludgeDamage),new DebuffIntent());
        var tackle=new MoveState("TACKLE",async _=>{_turn++;await Strike(TackleDamage,3,"vfx/vfx_attack_blunt");},new DynamicMultiAttackIntent(()=>TackleDamage,()=>3));
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(sludge,()=>_turn%2==1);
        choose.AddState(tackle,()=>true);
        echo.FollowUpState=choose;sludge.FollowUpState=choose;tackle.FollowUpState=choose;
        return new MonsterMoveStateMachine(new MonsterState[]{echo,sludge,tackle,choose},echo);
    }
}

// Act 3: the shared card clock defers the turn end until co-op actions resolve.
public sealed class Act4TimeEater : ClassicEncoreBoss
{
    private bool _hasted;
    private int _turn;
    protected override string ClassicFolder => "timeEater";
    protected override string IdleClip => "Idle";
    protected override string? AttackClip => "Attack";
    protected override Vector2 BodyDimensions => new(350,420);
    public override int MinInitialHp => ScaleHp(560);
    private int ReverbDamage => ScaleDamage(9);
    private int SlamDamage => ScaleDamage(32);
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<Act4TimeEaterClockPower>(new BlockingPlayerChoiceContext(),Creature,1,Creature,null);
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var reverb=new MoveState("REVERBERATE",async _=>{_turn++;await Strike(ReverbDamage,3);},new DynamicMultiAttackIntent(()=>ReverbDamage,()=>3));
        var slam=new MoveState("HEAD_SLAM",HeadSlam,new SingleAttackIntent(()=>SlamDamage),new DebuffIntent());
        var ripple=ClassicMidbossTuning.IsVeteranBrutal
            ? new MoveState("RIPPLE",Ripple,new DefendIntent(),new DebuffIntent(),new SingleAttackIntent(()=>ReverbDamage))
            : new MoveState("RIPPLE",Ripple,new DefendIntent(),new DebuffIntent());
        var haste=ClassicMidbossTuning.IsVeteranBrutal
            ? new MoveState("HASTE",Haste,new DefendIntent(),new BuffIntent(),new SingleAttackIntent(()=>ReverbDamage))
            : new MoveState("HASTE",Haste,new DefendIntent(),new BuffIntent());
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(haste,()=>!_hasted && Creature.CurrentHp<=Creature.MaxHp/2);
        choose.AddState(ripple,()=>_turn%3==2);
        choose.AddState(slam,()=>_turn%3==1);
        choose.AddState(reverb,()=>true);
        foreach(var move in new[]{reverb,slam,ripple,haste})move.FollowUpState=choose;
        return new MonsterMoveStateMachine(new MonsterState[]{reverb,slam,ripple,haste,choose},reverb);
    }
    private async Task Ripple(IReadOnlyList<Creature> _)
    {
        _turn++;
        ClassicBossVfx.Flash(Creature,"combat-blurWave.png",2f);
        await CreatureCmd.GainBlock(Creature,20,ValueProp.Unpowered,null);
        await VulnerableAll(1);
        await WeakAll(1);
        if (ClassicMidbossTuning.IsVeteranBrutal) await Strike(ReverbDamage);
    }
    private async Task HeadSlam(IReadOnlyList<Creature> _)
    {
        _turn++;
        ClassicBossVfx.Flash(Creature,"combat-weightyImpact.png",1.3f);
        await Strike(SlamDamage);
        var living=CombatState.Players.Where(p=>p.Creature.IsAlive).ToArray();
        if(living.Length>0)
        {
            int target=RunRng.MonsterAi.NextInt(living.Length);
            await PowerCmd.Apply<Act4TimeEaterDrawReductionPower>(new BlockingPlayerChoiceContext(),living[target].Creature,1,Creature,null);
        }
    }
    private async Task Haste(IReadOnlyList<Creature> _)
    {
        _turn++;
        ClassicBossVfx.Flash(Creature,"shine2.png",1.6f);
        _hasted=true;
        foreach(var power in Creature.Powers.Where(p=>p.Type==PowerType.Debuff).ToArray()) await PowerCmd.Remove(power);
        decimal healing = Math.Max(0m, Math.Ceiling(Creature.MaxHp * 0.5m) - Creature.CurrentHp);
        if (ClassicMidbossTuning.LighterSupport)
            healing = Math.Min(healing, Math.Ceiling(Creature.MaxHp * 0.10m));
        if (healing > 0m)
            await CreatureCmd.Heal(Creature, healing, true);
        if (ClassicMidbossTuning.IsVeteranBrutal) await Strike(ReverbDamage);
    }
}

public sealed class Act4Donu : ClassicEncoreBoss
{
    private int _turn;
    protected override string ClassicFolder => "donu";
    protected override string IdleClip => "Idle";
    protected override string? AttackClip => "Attack_1";
    protected override Vector2 BodyDimensions => new(290,340);
    public override int MinInitialHp => ScaleHp(350);
    private int BeamDamage => ScaleDamage(13);
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<ArtifactPower>(new BlockingPlayerChoiceContext(),Creature,2,Creature,null);
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var beam=new MoveState("BEAM",async _=>{_turn++;ClassicBossVfx.Flash(Creature,"attack-fire.png");await Strike(BeamDamage,2,"vfx/vfx_attack_lightning");},new DynamicMultiAttackIntent(()=>BeamDamage,()=>2));
        var circle=ClassicMidbossTuning.IsVeteranBrutal
            ? new MoveState("CIRCLE_OF_PROTECTION",Circle,new BuffIntent(),new SingleAttackIntent(()=>BeamDamage))
            : new MoveState("CIRCLE_OF_PROTECTION",Circle,new BuffIntent());
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(circle,()=>_turn%2==0);
        choose.AddState(beam,()=>true);
        beam.FollowUpState=choose;circle.FollowUpState=choose;
        return new MonsterMoveStateMachine(new MonsterState[]{beam,circle,choose},circle);
    }
    private async Task Circle(IReadOnlyList<Creature> _)
    {
        _turn++;
        ClassicBossVfx.Flash(Creature,"attack-shield.png",1.5f);
        foreach(var ally in CombatState.Enemies.Where(c=>c.IsAlive && c.Monster is Act4Donu or Act4Deca))
            await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(),ally,ClassicMidbossTuning.LighterSupport ? 1 : 2,Creature,null);
        if (ClassicMidbossTuning.IsVeteranBrutal) await Strike(BeamDamage,1,"vfx/vfx_attack_lightning");
    }
}

public sealed class Act4Deca : ClassicEncoreBoss
{
    private int _turn;
    protected override string ClassicFolder => "deca";
    protected override string IdleClip => "Idle";
    protected override string? AttackClip => "Attack_1";
    protected override Vector2 BodyDimensions => new(290,340);
    public override int MinInitialHp => ScaleHp(350);
    private int BeamDamage => ScaleDamage(13);
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<ArtifactPower>(new BlockingPlayerChoiceContext(),Creature,2,Creature,null);
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var beam=new MoveState("BEAM",Beam,new DynamicMultiAttackIntent(()=>BeamDamage,()=>2),new DebuffIntent());
        var square=ClassicMidbossTuning.IsVeteranBrutal
            ? new MoveState("SQUARE_OF_PROTECTION",Square,new DefendIntent(),new SingleAttackIntent(()=>BeamDamage))
            : new MoveState("SQUARE_OF_PROTECTION",Square,new DefendIntent());
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(beam,()=>_turn%2==0);
        choose.AddState(square,()=>true);
        beam.FollowUpState=choose;square.FollowUpState=choose;
        return new MonsterMoveStateMachine(new MonsterState[]{beam,square,choose},beam);
    }
    private async Task Beam(IReadOnlyList<Creature> _)
    {
        _turn++;
        ClassicBossVfx.Flash(Creature,"attack-fire.png");
        await Strike(BeamDamage,2,"vfx/vfx_attack_lightning");
        await AddStatuses<Dazed>(ClassicMidbossTuning.LighterSupport ? 1 : 2);
    }
    private async Task Square(IReadOnlyList<Creature> _)
    {
        _turn++;
        ClassicBossVfx.Flash(Creature,"attack-shield.png",1.5f);
        foreach(var ally in CombatState.Enemies.Where(c=>c.IsAlive && c.Monster is Act4Donu or Act4Deca))
            await CreatureCmd.GainBlock(ally,18,ValueProp.Unpowered,null);
        if (ClassicMidbossTuning.IsVeteranBrutal) await Strike(BeamDamage,1,"vfx/vfx_attack_lightning");
    }
}

#if ACT4_INCLUDE_ACT1_BOSSES
// Act 1: The split preserves the original boss's defining timing. The two
// halves are new combatants, so an early split remains a real second wave.
public sealed class Act4SlimeBoss : ClassicEncoreBoss
{
    private int _turn;
    private bool _split;
    protected override string ClassicFolder => "slimeBoss";
    protected override Vector2 BodyDimensions => new(370,260);
    public override int MinInitialHp => ScaleHp(380);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var goop=new MoveState("GOOP_SPRAY",async _=>{_turn++;await AddStatuses<Slimed>(4);},new DebuffIntent());
        var prep=new MoveState("PREP_SLAM",_=>{_turn++;return Task.CompletedTask;},new BuffIntent());
        var slam=new MoveState("SLAM",async _=>{_turn++;ClassicBossVfx.Flash(Creature,"combat-weightyImpact.png",1.4f);await Strike(ScaleDamage(42));},new SingleAttackIntent(()=>ScaleDamage(42)));
        var split=new MoveState("SPLIT",Split,new SummonIntent());
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(split,()=>!_split && Creature.CurrentHp<=Creature.MaxHp/2);
        choose.AddState(goop,()=>_turn%3==0);
        choose.AddState(prep,()=>_turn%3==1);
        choose.AddState(slam,()=>true);
        foreach(var move in new[]{goop,prep,slam})move.FollowUpState=choose;
        return new MonsterMoveStateMachine(new MonsterState[]{goop,prep,slam,split,choose},goop);
    }
    private async Task Split(IReadOnlyList<Creature> _)
    {
        _split=true;
        for(int i=0;i<2;i++)
        {
            var slime=(Act4LargeSlime)ModelDb.Monster<Act4LargeSlime>().ToMutable();
            slime.SlotIndex=i;
            await CreatureCmd.Add(slime,CombatState,CombatSide.Enemy);
        }
        await CreatureCmd.Kill(Creature,false);
    }
    public override async Task AfterCurrentHpChanged(Creature creature,decimal delta)
    {
        await base.AfterCurrentHpChanged(creature,delta);
        if(creature==Creature && delta<0 && !_split && Creature.IsAlive && Creature.CurrentHp<=Creature.MaxHp/2 && MoveStateMachine is { } moves)
            SetMoveImmediate((MoveState)moves.States["SPLIT"],true);
    }
}

public sealed class Act4LargeSlime : ClassicEncoreBoss
{
    public int SlotIndex {get;set;}
    protected override string ClassicFolder => SlotIndex==0 ? "slimeL" : "slimeAltL";
    protected override string IdleClip => SlotIndex==0 ? "Idle" : "idle";
    protected override Vector2 BodyDimensions => new(220,160);
    public override int MinInitialHp => ScaleHp(120);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var tackle=new MoveState("TACKLE",_=>Strike(ScaleDamage(17)),new SingleAttackIntent(()=>ScaleDamage(17)));
        var lick=new MoveState("LICK",async _=>await WeakAll(1),new DebuffIntent());
        tackle.FollowUpState=lick;lick.FollowUpState=tackle;
        return new MonsterMoveStateMachine(new MonsterState[]{tackle,lick},tackle);
    }
}

// Guardian flips into defense when burst damage crosses its threshold, then
// rolls and twin-slams before returning to offense.
public sealed class Act4Guardian : ClassicEncoreBoss
{
    private bool _defending;
    private int _threshold=65;
    private int _defenseCycles;
    protected override string ClassicFolder => "guardian";
    protected override string IdleClip => _defending ? "defensive" : "idle";
    protected override Vector2 BodyDimensions => new(320,340);
    public override int MinInitialHp => ScaleHp(460);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var charge=new MoveState("CHARGE_UP",_=>Task.CompletedTask,new BuffIntent());
        var bash=new MoveState("FIERCE_BASH",_=>Strike(ScaleDamage(42)),new SingleAttackIntent(()=>ScaleDamage(42)));
        var vent=new MoveState("VENT_STEAM",async _=>await WeakAll(2),new DebuffIntent());
        var whirlwind=new MoveState("WHIRLWIND",_=>{ClassicBossVfx.Flash(Creature,"combat-blurWave.png",2f);return Strike(ScaleDamage(7),5);},new DynamicMultiAttackIntent(()=>ScaleDamage(7),()=>5));
        var close=new MoveState("CLOSE_UP",CloseUp,new DefendIntent(),new BuffIntent());
        var roll=new MoveState("ROLL_ATTACK",_=>Strike(ScaleDamage(16)),new SingleAttackIntent(()=>ScaleDamage(16)));
        var twin=new MoveState("TWIN_SLAM",Twin,new DynamicMultiAttackIntent(()=>ScaleDamage(14),()=>2));
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(close,()=>_defending);
        choose.AddState(charge,()=>true);
        charge.FollowUpState=bash;bash.FollowUpState=vent;vent.FollowUpState=whirlwind;whirlwind.FollowUpState=choose;
        close.FollowUpState=roll;roll.FollowUpState=twin;twin.FollowUpState=choose;
        return new MonsterMoveStateMachine(new MonsterState[]{charge,bash,vent,whirlwind,close,roll,twin,choose},charge);
    }
    private async Task CloseUp(IReadOnlyList<Creature> _)
    {
        PlayVisual("transition");
        ClassicBossVfx.Flash(Creature,"attack-shield.png",1.5f);
        await CreatureCmd.GainBlock(Creature,30,ValueProp.Unpowered,null);
        await PowerCmd.Apply<ThornsPower>(new BlockingPlayerChoiceContext(),Creature,4,Creature,null);
    }
    private async Task Twin(IReadOnlyList<Creature> _)
    {
        await Strike(ScaleDamage(14),2);
        _defending=false;_threshold=65+25*++_defenseCycles;
        PlayVisual("idle");
        if(Creature.HasPower<ThornsPower>())await PowerCmd.Remove<ThornsPower>(Creature);
    }
    public override async Task AfterCurrentHpChanged(Creature creature,decimal delta)
    {
        await base.AfterCurrentHpChanged(creature,delta);
        if(creature!=Creature || delta>=0 || !Creature.IsAlive || _defending)return;
        _threshold+=(int)delta;
        if(_threshold>0 || MoveStateMachine is not { } moves)return;
        _defending=true;
        SetMoveImmediate((MoveState)moves.States["CLOSE_UP"],true);
    }
}

// Hexaghost has no Spine skeleton in STS1. Its core and plasma are separate
// textures; the static core is supplemented by game VFX as each orb ignites.
public sealed class Act4Hexaghost : ClassicEncoreBoss
{
    private Node2D? _orbit;
    protected override string ClassicFolder => "hexaghost";
    protected override Vector2 BodyDimensions => new(270,290);
    public override int MinInitialHp => ScaleHp(430);
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var sprite=ClassicSprite;
        if(sprite?.GetParent() is not Node2D parent)return;
        string folder=System.IO.Path.GetDirectoryName(Act4ArtSettings.AssetPath("hexaghost","core.png"))!;
        ClassicBossShadow.AddSoftShadow(parent,sprite,BodyDimensions);
        _orbit=new Node2D{Position=sprite.Position};
        parent.AddChild(_orbit);
        for(int i=0;i<6;i++)
        {
            string path=System.IO.Path.Combine(folder,"plasma"+(i%3+1)+".png");
            using var image=PackedArt.LoadImage(path);
            if(image==null || image.IsEmpty())continue;
            float angle=i*Mathf.Tau/6f;
            _orbit.AddChild(new Sprite2D{Texture=ImageTexture.CreateFromImage(image),Position=new Vector2(Mathf.Cos(angle)*112,Mathf.Sin(angle)*95),Scale=Vector2.One*.28f});
        }
        _orbit.CreateTween().SetLoops().TweenProperty(_orbit,"rotation",Mathf.Tau,14).From(0f);
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var activate=new MoveState("ACTIVATE",Activate,new BuffIntent());
        var divider=new MoveState("DIVIDER",_=>Strike(ScaleDamage(8),6,"vfx/vfx_starry_impact",false),new DynamicMultiAttackIntent(()=>ScaleDamage(8),()=>6));
        var sear=new MoveState("SEAR",Sear,new SingleAttackIntent(()=>ScaleDamage(24)),new DebuffIntent());
        var tackle=new MoveState("TACKLE",_=>Strike(ScaleDamage(17),2,"vfx/vfx_starry_impact",false),new DynamicMultiAttackIntent(()=>ScaleDamage(17),()=>2));
        var inflame=new MoveState("INFLAME",Inflame,new BuffIntent(),new DefendIntent());
        var inferno=new MoveState("INFERNO",Inferno,new DynamicMultiAttackIntent(()=>ScaleDamage(10),()=>6),new DebuffIntent());
        activate.FollowUpState=divider;divider.FollowUpState=sear;
        sear.FollowUpState=tackle;tackle.FollowUpState=inflame;inflame.FollowUpState=inferno;inferno.FollowUpState=sear;
        return new MonsterMoveStateMachine(new MonsterState[]{activate,divider,sear,tackle,inflame,inferno},activate);
    }
    private Task Activate(IReadOnlyList<Creature> _){VfxCmd.PlayOnCreatureCenter(Creature,"vfx/vfx_gaze");return Task.CompletedTask;}
    private async Task Sear(IReadOnlyList<Creature> _){ClassicBossVfx.Flash(Creature,"attack-fire.png",1.3f);await Strike(ScaleDamage(24),hitEffect:"vfx/vfx_starry_impact",animate:false);await AddStatuses<Burn>(2);}
    private async Task Inflame(IReadOnlyList<Creature> _)
    {
        ClassicBossVfx.Flash(Creature,"combat-flame5.png",1.5f);
        await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(),Creature,3,Creature,null);
        await CreatureCmd.GainBlock(Creature,18,ValueProp.Unpowered,null);
    }
    private async Task Inferno(IReadOnlyList<Creature> _){ClassicBossVfx.Flash(Creature,"attack-fire.png",2f);await Strike(ScaleDamage(10),6,"vfx/monsters/kaiser_crab_boss_explosion",false);await AddStatuses<Burn>(3);}
}

#endif
internal static class ClassicEncoreLocalization
{
    internal static void Ensure()
    {
        var names=new Dictionary<string,(string English,string Chinese)>{
            ["ACT4_AWAKENED_ONE"]=("Awakened One","觉醒者"),
            ["ACT4_AWAKENED_ONE_REBORN"]=("Awakened One","觉醒者"),["ACT4_TIME_EATER"]=("Time Eater","时间吞噬者"),
            ["ACT4_DONU"]=("Donu","多努"),["ACT4_DECA"]=("Deca","德卡"),["ACT4_SLIME_BOSS"]=("Slime Boss","史莱姆首领"),
            ["ACT4_LARGE_SLIME"]=("Large Slime","大型史莱姆"),["ACT4_GUARDIAN"]=("The Guardian","守护者"),
            ["ACT4_HEXAGHOST"]=("Hexaghost","六火亡魂")};
        var moves=new Dictionary<string,string[]>{
            ["ACT4_AWAKENED_ONE"]=["SLASH","SOUL_STRIKE"],
            ["ACT4_AWAKENED_ONE_REBORN"]=["REBIRTH","DARK_ECHO","SLUDGE","TACKLE"],
            ["ACT4_TIME_EATER"]=["REVERBERATE","HEAD_SLAM","RIPPLE","HASTE"],
            ["ACT4_DONU"]=["BEAM","CIRCLE_OF_PROTECTION"],
            ["ACT4_DECA"]=["BEAM","SQUARE_OF_PROTECTION"],
            ["ACT4_SLIME_BOSS"]=["GOOP_SPRAY","PREP_SLAM","SLAM","SPLIT"],
            ["ACT4_LARGE_SLIME"]=["TACKLE","LICK"],
            ["ACT4_GUARDIAN"]=["CHARGE_UP","FIERCE_BASH","VENT_STEAM","WHIRLWIND","CLOSE_UP","ROLL_ATTACK","TWIN_SLAM"],
            ["ACT4_HEXAGHOST"]=["ACTIVATE","DIVIDER","SEAR","TACKLE","INFLAME","INFERNO"]};
        var moveChinese=new Dictionary<string,string>{
            ["SLASH"]="斩击",["SOUL_STRIKE"]="灵魂打击",["REBIRTH"]="重生",["DARK_ECHO"]="黑暗回响",
            ["SLUDGE"]="污泥",["TACKLE"]="冲撞",["REVERBERATE"]="回响",["HEAD_SLAM"]="头槌",
            ["RIPPLE"]="涟漪",["HASTE"]="急速",["BEAM"]="光束",["CIRCLE_OF_PROTECTION"]="庇护之环",
            ["SQUARE_OF_PROTECTION"]="庇护方阵",["GOOP_SPRAY"]="黏液喷射",["PREP_SLAM"]="蓄力",
            ["SLAM"]="猛击",["SPLIT"]="分裂",["LICK"]="舔舐",["CHARGE_UP"]="蓄能",
            ["FIERCE_BASH"]="猛烈撞击",["VENT_STEAM"]="排出蒸汽",["WHIRLWIND"]="旋风",
            ["CLOSE_UP"]="收拢",["ROLL_ATTACK"]="翻滚攻击",["TWIN_SLAM"]="双重猛击",
            ["ACTIVATE"]="激活",["DIVIDER"]="分割",["SEAR"]="灼烧",["INFLAME"]="焚燃",["INFERNO"]="炼狱"};
        var table=new Dictionary<string,string>();
        foreach(var (key,name) in names)
        {
            table[key+".name"]=ModLoc.T(name.English,name.Chinese);
            foreach(var move in moves[key])table[key+".moves."+move+".title"]=ModLoc.T(move.Replace('_',' '),moveChinese[move]);
        }
        LocManager.Instance.GetTable("monsters").MergeWith(table);
        LocManager.Instance.GetTable("encounters").MergeWith(new Dictionary<string,string>{
            ["ACT4_ENCORE_TEST_ENCOUNTER.title"]=ModLoc.T("Classic Boss Test","经典首领测试"),
            ["ACT4_ENCORE_TEST_ENCOUNTER.loss"]=ModLoc.T("{character} was defeated by [gold]{encounter}[/gold].","{character}被[gold]{encounter}[/gold]击败了。")});
    }
}
