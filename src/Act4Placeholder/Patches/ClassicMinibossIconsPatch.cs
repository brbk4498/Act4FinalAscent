using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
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
        // Native question-mark sprite occupies 73 pixels on a 128-pixel canvas.
        const int extent = 146;
        double ratio = (double)extent / Math.Max(sourceSize.X, sourceSize.Y);
        int width = Math.Clamp((int)Math.Round(sourceSize.X * ratio), 1, extent);
        int height = Math.Clamp((int)Math.Round(sourceSize.Y * ratio), 1, extent);
        return new Rect2I((IconCanvasSize - width) / 2, (IconCanvasSize - height) / 2, width, height);
    }
    private static Image Normalize(Image source,bool architect,bool topBar)
    {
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
    private static string AssetPath(string file)=>Path.Combine(Path.GetDirectoryName(typeof(ClassicMinibossIcons).Assembly.Location)!,"classicIcons",file);
    internal static Texture2D LoadOutline(string file)
    {
        Load(file);return Textures[AssetPath(file)+"#outline"];
    }
    internal static Texture2D Load(string file)
    {
        // Approved map symbols apply to both model-art styles.
        string path=AssetPath(file);
        if(Textures.TryGetValue(path,out var texture))return texture;
        using var image=Image.LoadFromFile(path);
        if(image==null || image.IsEmpty())throw new InvalidDataException("Missing classic boss map icon: "+path);
        using var normalized=Normalize(image,file=="architect-boss.png",file=="architect-topbar.png");
        texture=ImageTexture.CreateFromImage(normalized);
        using var mask=Image.CreateFromData(IconCanvasSize,IconCanvasSize,false,Image.Format.Rgba8,OutlinePixels(normalized.GetData(),IconCanvasSize,IconCanvasSize,6));
        mask.GenerateMipmaps();
        Textures.Add(path+"#outline",ImageTexture.CreateFromImage(mask));
        Textures.Add(path,texture);return texture;
    }
    internal static (float Anchor,float Offset) OutlineEdge(bool child,Side side,float anchor,float offset)=>
        child?((side==Side.Left || side==Side.Top)?0f:1f,0f):(anchor,offset);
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
