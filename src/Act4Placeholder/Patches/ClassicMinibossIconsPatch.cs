using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;
internal static class ClassicMinibossIcons
{
    private static readonly Dictionary<string,Texture2D> Textures=new();
    // Calibrated against the actual top bar, whose final-boss slot is smaller
    // than the ordinary encounter slots. Keep padding without over-shrinking.
    internal const int IconCanvasSize=256;
    internal const int IconArtworkExtent=176;
    internal const int ArchitectArtworkExtent=224;
    internal static Rect2I ArtworkRect(Vector2I sourceSize)=>ArtworkRectFor(sourceSize,false);
    internal static Rect2I ArtworkRectFor(Vector2I sourceSize,bool architect)
    {
        if(sourceSize.X<=0 || sourceSize.Y<=0)throw new ArgumentOutOfRangeException(nameof(sourceSize));
        int extent=architect?ArchitectArtworkExtent:IconArtworkExtent;
        double ratio=(double)extent/Math.Max(sourceSize.X,sourceSize.Y);
        int width=Math.Clamp((int)Math.Round(sourceSize.X*ratio),1,extent);
        int height=Math.Clamp((int)Math.Round(sourceSize.Y*ratio),1,extent);
        return new Rect2I((IconCanvasSize-width)/2,(IconCanvasSize-height)/2,width,height);
    }
    internal static Rect2I TopBarArtworkRect(Vector2I sourceSize)
    {
        if (sourceSize.X <= 0 || sourceSize.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceSize));
        // The boss slot itself is smaller than the normal encounter slots.
        // Fill more of its texture canvas so the symbol remains legible there.
        const int extent = 240;
        double ratio = (double)extent / Math.Max(sourceSize.X, sourceSize.Y);
        int width = Math.Clamp((int)Math.Round(sourceSize.X * ratio), 1, extent);
        int height = Math.Clamp((int)Math.Round(sourceSize.Y * ratio), 1, extent);
        return new Rect2I((IconCanvasSize - width) / 2, (IconCanvasSize - height) / 2, width, height);
    }
    private static Image Normalize(Image source,bool architect,bool topBar)
    {
        // Ignore almost transparent specks around the generated top-bar art;
        // GetUsedRect otherwise includes them and shrinks the visible symbol.
        if (topBar)
        {
            source.Convert(Image.Format.Rgba8);
            var pixels = source.GetData();
            for (int i = 3; i < pixels.Length; i += 4)
                if (pixels[i] <= 1) pixels[i] = 0;
            source.SetData(source.GetWidth(), source.GetHeight(), false, Image.Format.Rgba8, pixels);
        }
        var used=source.GetUsedRect();
        var target=topBar ? TopBarArtworkRect(used.Size) : ArtworkRectFor(used.Size,architect);
        using var artwork=source.GetRegion(used);
        artwork.Resize(target.Size.X,target.Size.Y,Image.Interpolation.Lanczos);
        var result=Image.CreateEmpty(IconCanvasSize,IconCanvasSize,false,Image.Format.Rgba8);
        result.Fill(Colors.Transparent);
        result.BlitRect(artwork,new Rect2I(Vector2I.Zero,target.Size),target.Position);
        result.GenerateMipmaps();
        return result;
    }
    internal static string IconStem(int index)=>index switch {0=>"champ",1=>"collector",2=>"automaton",_=>""};
    // Native outline assets are white, slightly expanded silhouette masks.
    // Their color is supplied by the existing map-control modulation/tweens.
    internal static byte[] OutlinePixels(byte[] rgba,int width,int height,int radius)
    {
        if(width<=0 || height<=0 || radius<0 || rgba.Length<checked(width*height*4))throw new ArgumentException("Invalid outline image");
        var horizontal=new byte[width*height];var output=new byte[width*height*4];
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            byte alpha=0;
            for(int dx=Math.Max(0,x-radius);dx<=Math.Min(width-1,x+radius);dx++)alpha=Math.Max(alpha,rgba[(y*width+dx)*4+3]);
            horizontal[y*width+x]=alpha;
        }
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            byte alpha=0;
            for(int dy=Math.Max(0,y-radius);dy<=Math.Min(height-1,y+radius);dy++)alpha=Math.Max(alpha,horizontal[dy*width+x]);
            int i=(y*width+x)*4;output[i]=output[i+1]=output[i+2]=255;output[i+3]=alpha;
        }
        return output;
    }
    internal static string IconPathFor(string root,string file)
    {
        if(file.StartsWith("classic/",StringComparison.Ordinal))
            return Path.Combine(root,"assets","icons",file);
        string grouped=Path.Combine(root,"assets","icons","map",file);
        return PackedArt.Exists(grouped)?grouped:Path.Combine(root,"classicIcons",file);
    }
    private static string AssetPath(string file)=>IconPathFor(Path.GetDirectoryName(typeof(ClassicMinibossIcons).Assembly.Location)!,file);
    internal static Texture2D LoadOutline(string file)
    {
        Load(file);return Textures[AssetPath(file)+"#outline"];
    }
    internal static Texture2D Load(string file)
    {
        // Approved map symbols apply to both model-art styles.
        string path=AssetPath(file);
        if(Textures.TryGetValue(path,out var texture))return texture;
        using var image=PackedArt.LoadImage(path);
        if(image==null || image.IsEmpty())throw new InvalidDataException("Missing classic boss map icon: "+path);
        using var normalized=Normalize(image,file=="architect-boss.png",file=="architect-topbar.png");
        texture=ImageTexture.CreateFromImage(normalized);
        string outlinePath=Path.Combine(Path.GetDirectoryName(path)!,Path.GetFileNameWithoutExtension(file)+"Outline.png");
        using var mask=(file=="architect-boss.png" || file=="architect-topbar.png") && PackedArt.Exists(outlinePath)
            ? PackedArt.LoadImage(outlinePath)
            : Image.CreateFromData(IconCanvasSize,IconCanvasSize,false,Image.Format.Rgba8,OutlinePixels(normalized.GetData(),IconCanvasSize,IconCanvasSize,6));
        if(mask==null || mask.IsEmpty() || mask.GetWidth()!=IconCanvasSize || mask.GetHeight()!=IconCanvasSize)
            throw new InvalidDataException("Invalid boss outline: "+outlinePath);
        mask.GenerateMipmaps();
        Textures.Add(path+"#outline",ImageTexture.CreateFromImage(mask));
        Textures.Add(path,texture);return texture;
    }
    internal static (float Anchor,float Offset) OutlineEdge(bool child,Side side,float anchor,float offset)=>
        child?((side==Side.Left || side==Side.Top)?0f:1f,0f):(anchor,offset);
    internal static void ResizeTopBarIcon(TextureRect icon, TextureRect? outline, bool enabled)
    {
        ResizeTopBarControl(icon, enabled);
        if (outline != null && outline.GetParent() != icon)
            ResizeTopBarControl(outline, enabled);
    }
    private static void ResizeTopBarControl(TextureRect control, bool enabled)
    {
        const string scaleKey = "act4_original_topbar_scale";
        const string pivotKey = "act4_original_topbar_pivot";
        if (enabled)
        {
            if (!control.HasMeta(scaleKey))
            {
                control.SetMeta(scaleKey, control.Scale);
                control.SetMeta(pivotKey, control.PivotOffset);
            }
            control.PivotOffset = control.Size / 2f;
            // The native question-mark icon is about 46 pixels tall in the
            // reference Blitz screenshot; 1.5 made this icon about 61 pixels.
            control.Scale = control.GetMeta(scaleKey).AsVector2() * 1.125f;
        }
        else if (control.HasMeta(scaleKey))
        {
            control.Scale = control.GetMeta(scaleKey).AsVector2();
            control.PivotOffset = control.GetMeta(pivotKey).AsVector2();
            control.RemoveMeta(scaleKey);
            control.RemoveMeta(pivotKey);
        }
    }
    internal static void ApplyTextures(TextureRect icon,TextureRect? outline,string file)
    {
        icon.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;
        icon.StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered;
        icon.Texture=Load(file);
        if(outline==null)return;
        outline.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;
        outline.StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered;
        bool child=outline.GetParent()==icon;
        foreach(var side in new[]{Side.Left,Side.Top,Side.Right,Side.Bottom})
        {
            // All native map scenes parent Outline under Icon. Copying Icon's
            // outer offsets into that child enlarges/translates the mask twice.
            var edge=OutlineEdge(child,side,icon.GetAnchor(side),icon.GetOffset(side));
            outline.SetAnchorAndOffset(side,edge.Anchor,edge.Offset);
        }
        outline.Texture=LoadOutline(file);
    }
    internal static void Apply(RunState? state,MapPoint point,TextureRect? icon,TextureRect? outline)
    {
        if(state==null || state.CurrentActIndex!=3 || point.PointType!=MapPointType.Elite || icon==null)return;
        if(!ModSupport.IsAct4Placeholder(state) && !ModSupport.IsAct4ArchitectConfigured(state,3))return;
        if(state.CurrentRoom is CombatRoom { Encounter: Act4EncoreTestEncounter })
        {
            string encore=Act4EncoreTestEncounter.Choice switch {
                0=>"awakened",1=>"timeeater",2=>"donu",3=>"slime",4=>"guardian",_=>"hexaghost"};
            ApplyTextures(icon,outline,"classic/"+encore+"-boss.png");
            return;
        }
        string stem=IconStem(ClassicMinibossPool.IndexForPoint(state,point.coord));
        if(stem.Length==0)return; // A previously visited vanilla elite keeps its own icon.
        ApplyTextures(icon,outline,stem+"-boss.png");
    }
}
[HarmonyPatch(typeof(NNormalMapPoint),"UpdateIcon")]
internal static class ClassicMinibossIconsPatch
{
    private static void Postfix(NNormalMapPoint __instance)
    {
        ClassicMinibossIcons.Apply(RunManager.Instance?.DebugOnlyGetState(),__instance.Point,
            __instance.GetNodeOrNull<TextureRect>("%Icon"),__instance.GetNodeOrNull<TextureRect>("%Outline"));
    }
}
