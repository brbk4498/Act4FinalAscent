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
    private static Shader? _firelightShader;
    private static Shader? _kilnShader;

    private const string KilnShaderCode = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform bool throne = false;

        vec3 animate_arena(sampler2D backdrop, vec2 uv) {
            vec3 art = texture(backdrop, uv).rgb;

            // Keep the furnace grate and masonry fixed. Move light inside the opening.
            vec2 opening = (uv - vec2(0.095, 0.603)) / vec2(0.033, 0.111);
            float fire = 1.0 - smoothstep(0.65, 1.0, length(opening));
            float hot = smoothstep(0.56, 0.89, art.r) * smoothstep(0.22, 0.49, art.g - art.b);
            float lick = sin(uv.y * 154.0 + TIME * 13.0 + sin(uv.x * 193.0 - TIME * 5.0) * 1.5);
            float ember = sin(uv.y * 331.0 + uv.x * 453.0 + TIME * 8.0);
            art += vec3(1.0, 0.64, 0.23) * hot * fire * (lick * 0.075 + ember * 0.025);
            return art;
        }

        void fragment() {
            vec4 art = texture(TEXTURE, UV);
            if (throne) {
                float hot = smoothstep(0.54, 0.88, art.r) * smoothstep(0.23, 0.46, art.g - art.b);
                float pulse = sin(TIME * 6.4 + UV.x * 21.0 + UV.y * 15.0) * 0.05
                            + sin(TIME * 10.8 + UV.y * 33.0) * 0.025;
                art.rgb += vec3(1.0, 0.66, 0.27) * hot * pulse;
            } else {
                art.rgb = animate_arena(TEXTURE, UV);
            }
            COLOR = art;
        }
        """;

    internal static ShaderMaterial KilnMaterial(bool throne)
    {
        _kilnShader ??= new Shader { Code = KilnShaderCode };
        var material = new ShaderMaterial { Shader = _kilnShader };
        material.SetShaderParameter("throne", throne);
        return material;
    }

    internal const string FirelightShaderCode = """
        shader_type canvas_item;
        render_mode unshaded, blend_add;

        uniform bool baked_lighting = false;
        varying vec4 layer_tint;

        float hash_cell(vec2 cell) {
            return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.5453);
        }

        float smooth_noise(vec2 position) {
            vec2 cell = floor(position);
            vec2 blend = smoothstep(vec2(0.0), vec2(1.0), fract(position));
            return mix(
                mix(hash_cell(cell), hash_cell(cell + vec2(1.0, 0.0)), blend.x),
                mix(hash_cell(cell + vec2(0.0, 1.0)), hash_cell(cell + vec2(1.0, 1.0)), blend.x),
                blend.y);
        }

        void vertex() {
            layer_tint = COLOR;
        }

        void fragment() {
            vec4 art = texture(TEXTURE, UV);
            // Nearby windows and the floor beneath them share the slow variation.
            // A finer layer lets individual flames shimmer between gusts.
            float column = UV.x * 7.0 + UV.y * 1.3;
            float draft = smooth_noise(vec2(column, TIME * 2.4));
            float shimmer = smooth_noise(vec2(UV.x * 15.0 - UV.y * 2.0, TIME * 7.1 + column));
            float flicker = 0.72 + 0.25 * draft + 0.09 * shimmer;
            vec3 light = art.rgb * flicker;
            if (baked_lighting) {
                // The alternate arena paints its lights into the backdrop.
                // Bright amber pixels contribute light, while cool stone and red fabric do not.
                float amber = smoothstep(0.10, 0.40, art.r - art.b)
                            * smoothstep(0.05, 0.21, art.g - art.b)
                            * smoothstep(0.36, 0.70, art.r)
                            * smoothstep(0.20, 0.42, art.g / max(art.r, 0.01));
                light = art.rgb * amber * (0.012 + 0.035 * draft + 0.012 * shimmer);
            }
            COLOR = vec4(light, art.a) * layer_tint;
        }
        """;

    private static ShaderMaterial FirelightMaterial(bool bakedLighting)
    {
        _firelightShader ??= new Shader { Code = FirelightShaderCode };
        var material = new ShaderMaterial { Shader = _firelightShader };
        material.SetShaderParameter("baked_lighting", bakedLighting);
        return material;
    }
    internal static string? StyleFor(EncounterModel encounter)=>encounter switch {
        Act4CollectorEncounter=>"collector",Act4ChampEncounter or Act4BronzeAutomatonEncounter=>"city",_=>null};
    private static Texture2D Texture(string file)
    {
        string path=Act4ArtSettings.BackgroundPath(file);
        if(Textures.TryGetValue(path,out var texture))return texture;
        using var image=Image.LoadFromFile(path);
        if(image==null || image.IsEmpty())throw new InvalidDataException("Missing classic arena layer: "+path);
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
        var baseLayer=Layer(style+".png");background.AddChild(baseLayer);
        bool useAiArt = Act4ArtSettings.UseAiBackgrounds;
        if (useAiArt)
            baseLayer.Material = KilnMaterial(throne: false);
        CollectorThroneLayout? throne = null;
        if (style == "collector")
        {
            var matte = new ColorRect { Color = new Color(.035f, .047f, .05f), MouseFilter = Control.MouseFilterEnum.Ignore };
            background.AddChild(matte);
            background.MoveChild(matte, 0);
            matte.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            baseLayer.StretchMode = TextureRect.StretchModeEnum.Scale;
            throne = new CollectorThroneLayout(background, baseLayer.Texture,
                useAiArt ? Texture("collector-throne.png") : null);
        }
        else
            baseLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        // The painted variant uses its own amber highlights as the light mask.
        var glow = Layer(useAiArt ? style + ".png" : style + "-glow.png");
        glow.Name = "ArenaFirelight";
        glow.Material = FirelightMaterial(useAiArt);
        background.AddChild(glow);
        if (useAiArt && throne != null)
            background.MoveChild(glow, baseLayer.GetIndex() + 1);
        if (throne == null)
            glow.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        else
            glow.StretchMode = TextureRect.StretchModeEnum.Scale;
        background.Ready+=()=>{
            // BgContainer's origin is in the middle of combat, not the viewport's corner.
            // FullRect anchors alone therefore draw only in the lower-right quadrant.
            void Fit()
            {
                var parent=background.GetParent() as CanvasItem;
                var rect=ViewportInParent(background.GetViewportRect(),parent?.GetGlobalTransformWithCanvas()??Transform2D.Identity);
                background.Position=rect.Position;background.Size=rect.Size;
                throne?.Fit(rect.Size, baseLayer, glow);
            }
            Fit();
            var viewport=background.GetViewport();viewport.SizeChanged+=Fit;
            background.TreeExiting+=()=>viewport.SizeChanged-=Fit;
        };
        return background;
    }
}
