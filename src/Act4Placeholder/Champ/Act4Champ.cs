using System;
using System.IO;
using System.Text.Json;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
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

public sealed class Act4ChampEncounter : ClassicMidbossEncounter
{
    // Mid-act boss difficulty, elite route/reward semantics: never ends the act.
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => new[]{ModelDb.Monster<Act4Champ>()}.Concat(ClassicEncorePool.AllPossible());
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters() =>
        new (MonsterModel,string?)[]{(ModelDb.Monster<Act4Champ>().ToMutable(),null)};
}

public sealed class Act4Champ : MonsterModel
{
    private bool _enraged;
    private int _stances;
    private int _cycle;
    private int _executeDamageRemaining;
    private AnimatedSprite2D? _sprite;
    // Native visual scaffold supplies targeting, hitboxes and death effects. Its body is hidden.
    protected override string VisualsPath => "res://scenes/creature_visuals/ironclad.tscn";
    private bool Blitz => RunManager.Instance?.DebugOnlyGetState()?.GameMode==GameMode.Blitz;
    public override bool HasDeathSfx => false;
    public override int MinInitialHp => ClassicMidbossTuning.Hp(Blitz ? 495 : 550, ClassicMidbossTuning.Role.Boss);
    public override int MaxInitialHp => MinInitialHp;
    private int SlashDamage => ClassicMidbossTuning.Attack(Blitz ? 24 : 26, 4);
    private int SlapDamage => ClassicMidbossTuning.Attack(Blitz ? 10 : 12, 2);
    private int ExecuteDamage => ClassicMidbossTuning.Attack(Blitz ? 13 : 14, 2);
    internal static void EnsureLocalization()
    {
        LocManager.Instance.GetTable("monsters").MergeWith(new Dictionary<string,string>{
            ["ACT4_CHAMP.name"]=ModLoc.T("The Champ","冠军勇士"),
            ["ACT4_CHAMP.moves.HEAVY_SLASH.title"]=ModLoc.T("Heavy Slash","重斩"),
            ["ACT4_CHAMP.moves.FACE_SLAP.title"]=ModLoc.T("Face Slap","扇耳光"),
            ["ACT4_CHAMP.moves.DEFENSIVE_STANCE.title"]=ModLoc.T("Defensive Stance","防御姿态"),
            ["ACT4_CHAMP.moves.GLOAT.title"]=ModLoc.T("Gloat","得意"),
            ["ACT4_CHAMP.moves.TAUNT.title"]=ModLoc.T("Taunt","嘲讽"),
            ["ACT4_CHAMP.moves.ANGER.title"]=ModLoc.T("Anger","愤怒"),
            ["ACT4_CHAMP.moves.EXECUTE.title"]=ModLoc.T("Execute","处决"),
            ["ACT4_CHAMP.moves.TELEGRAPHED_EXECUTE.title"]=ModLoc.T("Execute","处决")});
        MidbossWarningIntent.EnsureLocalization();
        LocManager.Instance.GetTable("encounters").MergeWith(new Dictionary<string,string>{
            ["ACT4_CHAMP_ENCOUNTER.title"]=ModLoc.T("The Champ","冠军勇士"),
            ["ACT4_CHAMP_ENCOUNTER.loss"]=ModLoc.T("{character} was defeated by [gold]{encounter}[/gold].","{character}被[gold]{encounter}[/gold]击败了。")});
    }
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        EnsureLocalization();
        if (ClassicMidbossTuning.IsBrutal)
            await PowerCmd.Apply<Act4BrutalEncorePower>(new BlockingPlayerChoiceContext(),Creature,1,Creature,null);
        var node=NCombatRoom.Instance?.GetCreatureNode(Creature);
        if(node?.Visuals==null)return;
        var frames=new SpriteFrames();frames.RemoveAnimation("default");
        string metadata=Act4ArtSettings.AssetPath("champ","clips.json");
        var clips=PackedArt.Exists(metadata)?JsonSerializer.Deserialize<Dictionary<string,int>>(PackedArt.ReadText(metadata))!:new Dictionary<string,int>();
        int width=clips.GetValueOrDefault("_width",640),height=clips.GetValueOrDefault("_height",512);
        foreach(var clip in new[]{("Idle",39), ("Attack",32), ("Hit",11)})
        {
            string path=Act4ArtSettings.AssetPath("champ",clip.Item1+".png");
            using var image=PackedArt.LoadImage(path);
            if(image==null || image.IsEmpty())throw new InvalidDataException("Missing Champ animation: "+path);
            // The shipped classic sheets include an opaque grayscale oval at the floor line.
            if (width == 640 && height == 512 && !metadata.Contains("ai-art", StringComparison.OrdinalIgnoreCase))
                SoftenFloorShadow(image);
            var sheet=ImageTexture.CreateFromImage(image);
            frames.AddAnimation(clip.Item1);frames.SetAnimationSpeed(clip.Item1,clips.GetValueOrDefault("_fps",30));frames.SetAnimationLoop(clip.Item1,clip.Item1=="Idle");
            for(int i=0;i<clips.GetValueOrDefault(clip.Item1,clip.Item2);i++)frames.AddFrame(clip.Item1,new AtlasTexture{Atlas=sheet,Region=new Rect2((i%8)*width,(i/8)*height,width,height)});
        }
        _sprite=new AnimatedSprite2D{SpriteFrames=frames,Position=SpriteOrigin(width,height,clips.GetValueOrDefault("_origin_x",320),clips.GetValueOrDefault("_origin_y",488))};
        node.Visuals.AddChild(_sprite);
        node.Visuals.Body.Visible=false;
        ClassicCreatureLayout.Fit(node,_sprite,"Idle",new Vector2(320,360));
        ClassicBossShadow.AddSoftShadow(node.Visuals,_sprite,new Vector2(320,360));
        ClassicMidbossPartyLayoutPatch.BindEnemy(node, .735f);
        _sprite.AnimationFinished+=()=>{if(GodotObject.IsInstanceValid(_sprite))_sprite.Play("Idle");};
        _sprite.Play("Idle");
    }
    private static void SoftenFloorShadow(Image image)
    {
        image.Convert(Image.Format.Rgba8);
        var pixels = image.GetData();
        int width = image.GetWidth();
        for (int row = 0; row < image.GetHeight(); row++)
        {
            if (row % 512 is < 377 or > 423) continue;
            for (int i = 4 * row * width; i < 4 * (row + 1) * width; i += 4)
            {
                if (pixels[i] <= 14 && pixels[i] == pixels[i + 1] && pixels[i] == pixels[i + 2])
                    pixels[i + 3] = (byte)(pixels[i + 3] * .24f);
            }
        }
        image.SetData(width, image.GetHeight(), false, Image.Format.Rgba8, pixels);
    }

    internal static Vector2 SpriteOrigin(int width,int height,int x,int y)=>new Vector2(width/2f-x,height/2f-y);
    private void Animate(string clip){if(GodotObject.IsInstanceValid(_sprite))_sprite!.Play(clip);}
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash=new MoveState("HEAVY_SLASH",Slash,new SingleAttackIntent(()=>SlashDamage));
        var slap=new MoveState("FACE_SLAP",Slap,new SingleAttackIntent(()=>SlapDamage),new DebuffIntent());
        var stance=ClassicMidbossTuning.IsVeteranBrutal
            ? new MoveState("DEFENSIVE_STANCE",Stance,new DefendIntent(),new BuffIntent(),new DebuffIntent(),new SingleAttackIntent(() => SlapDamage))
            : new MoveState("DEFENSIVE_STANCE",Stance,new DefendIntent(),new BuffIntent(),new DebuffIntent());
        var gloat=ClassicMidbossTuning.IsVeteranBrutal
            ? new MoveState("GLOAT",Gloat,new BuffIntent(),new SingleAttackIntent(() => SlapDamage))
            : new MoveState("GLOAT",Gloat,new BuffIntent());
        // Keep the legacy state so a save made while Taunt was queued can resume.
        var taunt=new MoveState("TAUNT",Taunt,new DebuffIntent());
        var anger = new MoveState("ANGER", Anger, new SingleAttackIntent(() => SlashDamage), new BuffIntent(), new DefendIntent());
        var execute=new MoveState("EXECUTE",Execute,new DynamicMultiAttackIntent(()=>ExecuteDamage,()=>2));
        var telegraphedExecute = new MoveState("TELEGRAPHED_EXECUTE", Execute,
            new DynamicMultiAttackIntent(() => ExecuteDamage, () => 2),
            new MidbossWarningIntent("ACT4_EXECUTE_WARNING", () => _executeDamageRemaining));
        var choose=new ConditionalBranchState("CHOOSE");
        choose.AddState(anger,()=>!_enraged && IsAngerThreshold(Creature.CurrentHp, Creature.MaxHp));
        choose.AddState(execute,()=>_enraged && _cycle%3==0);
        choose.AddState(slap,()=>_enraged ? _cycle%3==2 : _cycle%5==1);
        choose.AddState(stance,()=>!_enraged && _stances<2 && _cycle%5==2);
        choose.AddState(gloat,()=>!_enraged && _cycle%5==4);
        choose.AddState(slash,()=>true);
        foreach(var move in new[]{slash,slap,stance,gloat,taunt,execute,telegraphedExecute})move.FollowUpState=choose;
        anger.FollowUpState=telegraphedExecute;
        return new MonsterMoveStateMachine(new MonsterState[]{slash,slap,stance,gloat,taunt,anger,execute,telegraphedExecute,choose},slash);
    }
    private async Task Strike(int damage, int hits = 1, string hitEffect = "vfx/vfx_giant_horizontal_slash")
    {
        Animate("Attack");
        ClassicBossVfx.Flash(Creature,"champ-slash.png",1.8f,new Color(1f,.78f,.3f));
        await DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this).WithHitFx(hitEffect).Execute(new BlockingPlayerChoiceContext());
        _cycle++;
    }
    private Task Slash(IReadOnlyList<Creature> _) => Strike(SlashDamage);
    private Task Execute(IReadOnlyList<Creature> _)
    {
        _executeDamageRemaining = 0;
        return Strike(ExecuteDamage, 2, "vfx/vfx_attack_slash");
    }

    private async Task Slap(IReadOnlyList<Creature> targets)
    {
        await Strike(SlapDamage, hitEffect: "vfx/vfx_attack_blunt");
        foreach(var target in targets){await PowerCmd.Apply<FrailPower>(new BlockingPlayerChoiceContext(),target,2,Creature,null);await PowerCmd.Apply<VulnerablePower>(new BlockingPlayerChoiceContext(),target,2,Creature,null);}
    }
    private async Task Taunt(IReadOnlyList<Creature> targets)
    {
        _cycle++;
        await ApplyTauntDebuffs(targets);
    }

    private async Task ApplyTauntDebuffs(IReadOnlyList<Creature> targets)
    {
        VfxCmd.PlayOnCreatureCenter(Creature, "vfx/vfx_gaze");
        foreach (var target in targets)
        {
            var context = new BlockingPlayerChoiceContext();
            await PowerCmd.Apply<WeakPower>(context, target, 2, Creature, null);
            await PowerCmd.Apply<VulnerablePower>(context, target, 2, Creature, null);
        }
    }
    private async Task Stance(IReadOnlyList<Creature> targets)
    {
        _stances++;if (!ClassicMidbossTuning.IsVeteranBrutal) _cycle++;
        if (ClassicMidbossTuning.IsVeteranBrutal) await Strike(SlapDamage, hitEffect: "vfx/vfx_attack_blunt");
        await CreatureCmd.GainBlock(Creature,Blitz?12:15,ValueProp.Unpowered,null);
        await PowerCmd.Apply<PlatingPower>(new BlockingPlayerChoiceContext(),Creature,Blitz?3:5,Creature,null);
        await ApplyTauntDebuffs(targets);
    }
    private async Task Gloat(IReadOnlyList<Creature> _)
    {
        if (!ClassicMidbossTuning.IsVeteranBrutal) _cycle++;
        await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(),Creature,2,Creature,null);
        if (ClassicMidbossTuning.IsVeteranBrutal) await Strike(SlapDamage, hitEffect: "vfx/vfx_attack_blunt");
    }
    private async Task Anger(IReadOnlyList<Creature> _)
    {
        _enraged = true;
        await CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null);
        await Strike(SlashDamage);
        _cycle = 0;
        foreach(var power in Creature.Powers.Where(p=>p.Type==PowerType.Debuff).ToArray())await PowerCmd.Remove(power);
        int strength = (ClassicMidbossTuning.LighterSupport ? (Blitz ? 3 : 4) : (Blitz ? 4 : 6)) +
            (ClassicMidbossTuning.IsVeteranBrutal ? 1 : 0);
        await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(),Creature,strength,Creature,null);
        _executeDamageRemaining = ExecuteInterruptThreshold(Creature.MaxHp);
    }

    internal static bool IsAngerThreshold(decimal hp, decimal maxHp) => hp <= maxHp * 0.60m;
    internal static int ExecuteInterruptThreshold(decimal maxHp) => (int)Math.Ceiling(maxHp * 0.15m);

    public override async Task AfterCurrentHpChanged(Creature creature,decimal delta)
    {
        if (creature != Creature || delta >= 0 || !Creature.IsAlive)
            return;

        Animate("Hit");
        if (IsPerformingMove || MoveStateMachine is not { } moves)
            return;

        if (!_enraged && IsAngerThreshold(Creature.CurrentHp, Creature.MaxHp) && NextMove.Id != "ANGER")
            SetMoveImmediate((MoveState)moves.States["ANGER"], true);

        if (_executeDamageRemaining > 0 && NextMove.Id == "TELEGRAPHED_EXECUTE")
        {
            _executeDamageRemaining = Math.Max(0, _executeDamageRemaining + (int)delta);
            if (_executeDamageRemaining == 0)
                SetMoveImmediate((MoveState)moves.States["HEAVY_SLASH"], true);
            else if (NCombatRoom.Instance?.GetCreatureNode(Creature) is { } node)
                await node.RefreshIntents();
        }
    }
}
