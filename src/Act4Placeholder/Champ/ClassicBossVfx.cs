using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Act4Placeholder;

// STS1's boss effects are mostly procedural. These are the original atlas
// regions, played as brief local overlays without affecting combat state.
internal static class ClassicBossVfx
{
    private static readonly Dictionary<string,Texture2D> Textures=new();
    private static readonly string Root=Path.Combine(
        Path.GetDirectoryName(typeof(ClassicBossVfx).Assembly.Location)!,"assets","vfx","classic");

    internal static string AssetPath(string name)=>Path.Combine(Root,name);

    internal static void Flash(Creature creature,string file,float scale=1f,Color? tint=null)
    {
        var visuals=NCombatRoom.Instance?.GetCreatureNode(creature)?.Visuals;
        if(visuals==null)return;
        if(!Textures.TryGetValue(file,out var texture))
        {
            string path=AssetPath(file);
            if(!PackedArt.Exists(path))return;
            using var image=PackedArt.LoadImage(path);
            if(image==null || image.IsEmpty())return;
            texture=ImageTexture.CreateFromImage(image);
            Textures.Add(file,texture);
        }
        var color=tint??Colors.White;
        var overlay=new Sprite2D{
            Texture=texture,
            Position=visuals.VfxSpawnPosition.Position,
            Scale=Vector2.One*scale*.7f,
            Modulate=new Color(color.R,color.G,color.B,0),
            ZIndex=10};
        visuals.AddChild(overlay);
        var tween=overlay.CreateTween();
        tween.TweenProperty(overlay,"modulate:a",.8f,.08f);
        tween.Parallel().TweenProperty(overlay,"scale",Vector2.One*scale, .28f);
        tween.TweenProperty(overlay,"modulate:a",0f,.25f);
        tween.TweenCallback(Callable.From(() => {if(GodotObject.IsInstanceValid(overlay))overlay.QueueFree();}));
    }
}
