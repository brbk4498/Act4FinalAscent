using System;
using System.IO;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Act4Placeholder;
internal static class ClassicCityBackground
{
    private static readonly Dictionary<string,Texture2D> Textures=new();
    internal static string? StyleFor(EncounterModel encounter)=>encounter switch {
        Act4CollectorEncounter=>"collector",Act4ChampEncounter or Act4BronzeAutomatonEncounter=>"city",_=>null};
    private static Texture2D Texture(string file)
    {
        string path=Act4ArtSettings.BackgroundPath(file);
        if(Textures.TryGetValue(path,out var texture))return texture;
        using var image=Image.LoadFromFile(path);
        if(image==null || image.IsEmpty())throw new InvalidDataException("Missing original STS1 arena layer: "+path);
        image.GenerateMipmaps();
        texture=ImageTexture.CreateFromImage(image);Textures.Add(path,texture);return texture;
    }
    private static TextureRect Layer(string file)
    {
        var layer=new TextureRect{Name=file.Replace('.','_'),Texture=Texture(file),MouseFilter=Control.MouseFilterEnum.Ignore,ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCovered,TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps};
        return layer;
    }
    internal static Rect2 ViewportInParent(Rect2 viewport,Transform2D parentTransform)
    {
        var inverse=parentTransform.AffineInverse();
        var start=inverse*viewport.Position;
        return new Rect2(start,inverse*viewport.End-start);
    }
    internal static NCombatBackground Create(string style)
    {
        var background=new NCombatBackground{Name="OriginalCityArena",MouseFilter=Control.MouseFilterEnum.Ignore,ClipContents=true};
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        var baseLayer=Layer(style+".png");background.AddChild(baseLayer);baseLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        // AI backgrounds contain their own painted lighting. The original glow
        // mask would illuminate the wrong pixels after the faithful redraw.
        TextureRect? glow=null;
        if(!Act4ArtSettings.UseAiBackgrounds)
        {
            glow=Layer(style+"-glow.png");glow.Material=new CanvasItemMaterial{BlendMode=CanvasItemMaterial.BlendModeEnum.Add};
            background.AddChild(glow);glow.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        background.Ready+=()=>{
            // BgContainer's origin is in the middle of combat, not the viewport's corner.
            // FullRect anchors alone therefore draw only in the lower-right quadrant.
            void Fit()
            {
                var parent=background.GetParent() as CanvasItem;
                var rect=ViewportInParent(background.GetViewportRect(),parent?.GetGlobalTransformWithCanvas()??Transform2D.Identity);
                background.Position=rect.Position;background.Size=rect.Size;
            }
            Fit();
            var viewport=background.GetViewport();viewport.SizeChanged+=Fit;
            background.TreeExiting+=()=>viewport.SizeChanged-=Fit;
            if(glow!=null)
            {
                var pulse=glow.CreateTween().SetLoops();
                pulse.TweenProperty(glow,"modulate:a",0.7f,3).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                pulse.TweenProperty(glow,"modulate:a",1f,3).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            }
        };
        return background;
    }
}
