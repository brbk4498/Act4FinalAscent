using System;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;
public abstract class ClassicAnimatedMonster : MonsterModel
{
    private static readonly Dictionary<string,WeakReference<SpriteFrames>> Cache=new();
    private AnimatedSprite2D? _sprite;
    protected AnimatedSprite2D? ClassicSprite => _sprite;
    private Vector2 _restPosition;
    protected abstract string ClassicFolder {get;}
    protected virtual Vector2 BodyDimensions => new Vector2(290,360);
    protected virtual string IdleClip => "idle";
    protected virtual string? AttackClip => null;
    protected bool IsBlitz => RunManager.Instance?.DebugOnlyGetState()?.GameMode==GameMode.Blitz;
    protected override string VisualsPath => "res://scenes/creature_visuals/ironclad.tscn";
    public override bool HasDeathSfx => false;
    public override int MaxInitialHp => MinInitialHp;
    internal static string AssetEntryFor(string folder)=>folder switch {"bronzeOrb"=>"orb.png","hexaghost"=>"core.png",_=>"clips.json"};
    private SpriteFrames Frames()
    {
        string folder=Path.GetDirectoryName(Act4ArtSettings.AssetPath(ClassicFolder,AssetEntryFor(ClassicFolder)))!;
        if(Cache.TryGetValue(folder,out var cached) && cached.TryGetTarget(out var frames) && GodotObject.IsInstanceValid(frames))return frames;
        frames=new SpriteFrames();frames.RemoveAnimation("default");
        if(ClassicFolder is "bronzeOrb" or "hexaghost")
        {
            using var image=Image.LoadFromFile(Path.Combine(folder,AssetEntryFor(ClassicFolder)));
            if(image==null || image.IsEmpty())throw new InvalidDataException("Missing classic monster artwork: "+folder);
            frames.AddAnimation("idle");frames.AddFrame("idle",ImageTexture.CreateFromImage(image));
        }
        else
        {
            var clips=JsonSerializer.Deserialize<Dictionary<string,int>>(File.ReadAllText(Path.Combine(folder,"clips.json")))!;
            foreach(var clip in clips)
            {
                if(clip.Key.StartsWith('_'))continue;
                using var image=Image.LoadFromFile(Path.Combine(folder,clip.Key+".png"));
                if(image==null || image.IsEmpty())throw new InvalidDataException("Missing animation "+clip.Key);
                ClassicBossShadow.SoftenBaked(image,ClassicFolder,clips["_height"]);
                var sheet=ImageTexture.CreateFromImage(image);frames.AddAnimation(clip.Key);frames.SetAnimationSpeed(clip.Key,clips["_fps"]);frames.SetAnimationLoop(clip.Key,clip.Key==IdleClip);
                for(int i=0;i<clip.Value;i++)frames.AddFrame(clip.Key,new AtlasTexture{Atlas=sheet,Region=new Rect2((i%8)*clips["_width"],(i/8)*clips["_height"],clips["_width"],clips["_height"])});
            }
        }
        Cache[folder]=new WeakReference<SpriteFrames>(frames);return frames;
    }
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();ClassicBossLocalization.Ensure();
        if (this is Act4Collector or Act4BronzeAutomaton && ClassicMidbossTuning.IsBrutal)
            await PowerCmd.Apply<Act4BrutalEncorePower>(new BlockingPlayerChoiceContext(),Creature,1,Creature,null);
        var node=NCombatRoom.Instance?.GetCreatureNode(Creature);if(node?.Visuals==null)return;
        _sprite=new AnimatedSprite2D{SpriteFrames=Frames(),Position=ClassicFolder=="bronzeOrb"?new Vector2(0,-70):new Vector2(0,-200)};
        node.Visuals.AddChild(_sprite);node.Visuals.Body.Visible=false;
        ClassicCreatureLayout.Fit(node,_sprite,IdleClip,BodyDimensions);
        _restPosition=_sprite.Position;
        _sprite.AnimationFinished+=()=>{if(GodotObject.IsInstanceValid(_sprite))_sprite.Play(IdleClip);};_sprite.Play(IdleClip);
        if (this is Act4Collector && NCombatRoom.Instance is { } room)
            CollectorThroneLayout.BindCollector(room, node, _sprite);
        if (this is Act4BronzeAutomaton)
            ClassicMidbossPartyLayoutPatch.BindEnemy(node, .748f);
        if (this is Act4Donu)
            ClassicMidbossPartyLayoutPatch.BindEnemy(node, .63f);
        else if (this is Act4Deca)
            ClassicMidbossPartyLayoutPatch.BindEnemy(node, .84f);
        else if (this is ClassicEncoreBoss)
            ClassicMidbossPartyLayoutPatch.BindEnemy(node, .73f);
        // STS1 draws Torch Head fire as particles outside its Spine skeleton.
        if(ClassicFolder=="torchHead")
        {
            var glow=new GradientTexture2D{Width=32,Height=32,Fill=GradientTexture2D.FillEnum.Radial,FillFrom=new Vector2(0.5f,0.5f),FillTo=new Vector2(1,0.5f),Gradient=new Gradient{Colors=new[]{new Color(0.9f,1f,0.25f,0.9f),new Color(0.1f,0.9f,0.3f,0)},Offsets=new[]{0f,1f}}};
            node.Visuals.AddChild(new CpuParticles2D{Position=new Vector2(0,-185),Amount=14,Lifetime=0.7,Texture=glow,Direction=new Vector2(0,-1),Spread=18,Gravity=new Vector2(0,-20),InitialVelocityMin=25,InitialVelocityMax=55,ScaleAmountMin=0.3f,ScaleAmountMax=0.7f});
        }
        if(ClassicFolder=="bronzeOrb")
        {
            var hover=_sprite.CreateTween().SetLoops();
            hover.TweenProperty(_sprite,"position:y",_restPosition.Y-8f,1.2).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            hover.TweenProperty(_sprite,"position:y",_restPosition.Y+8f,1.2).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }
    }
    protected Task Strike(int damage, int hits = 1, string hitEffect = "vfx/vfx_attack_blunt", bool animate = true)
    {
        if (animate)
            AttackAnimation();
        return DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this)
            .WithHitFx(hitEffect).Execute(new BlockingPlayerChoiceContext());
    }

    private void AttackAnimation()
    {
        if(!GodotObject.IsInstanceValid(_sprite))return;
        if(AttackClip is { } clip && _sprite!.SpriteFrames.HasAnimation(clip))_sprite.Play(clip);
        else if(_sprite!.SpriteFrames.HasAnimation("halberd_slam"))_sprite.Play("halberd_slam");
        else
        {
            var tween=_sprite.CreateTween();tween.TweenProperty(_sprite,"position:x",_restPosition.X-22f,0.12);tween.TweenProperty(_sprite,"position:x",_restPosition.X,0.18);
        }
    }
    protected void PlayVisual(string animation)
    {
        if (GodotObject.IsInstanceValid(_sprite) && _sprite!.SpriteFrames.HasAnimation(animation))
            _sprite.Play(animation);
    }
    public override Task AfterCurrentHpChanged(Creature creature,decimal delta)
    {
        if(creature==Creature && delta<0 && GodotObject.IsInstanceValid(_sprite))
        {
            _sprite!.Modulate=new Color(1f,0.6f,0.6f);_sprite.CreateTween().TweenProperty(_sprite,"modulate",Colors.White,0.2);
        }
        return Task.CompletedTask;
    }
}
