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

    private const string FlickerShaderFunctions = """
        float flicker_hash(float time_cell, float seed) {
            return fract(sin(time_cell * 127.1 + seed * 311.7) * 43758.5453);
        }

        float flicker_noise(float time, float seed) {
            float cell = floor(time);
            float blend = smoothstep(0.0, 1.0, fract(time));
            return mix(flicker_hash(cell, seed), flicker_hash(cell + 1.0, seed), blend);
        }
        """;

    private const string KilnShaderCode = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform bool throne = false;
        """ + "\n" + FlickerShaderFunctions + "\n" + """

        void fragment() {
            vec4 art = texture(TEXTURE, UV);
            // Sample the painted openings so moving fire stays behind the grate and vent rims.
            float amber = smoothstep(0.07, 0.19, art.r - art.b)
                        * smoothstep(0.025, 0.11, art.g - art.b);
            float heat;
            if (throne) {
                heat = amber * 0.085;
            } else {
                vec2 hearth = (UV - vec2(0.094, 0.684)) / vec2(0.041, 0.121);
                heat = amber * (1.0 - smoothstep(0.88, 1.12, length(hearth))) * 0.21;
            }
            // Rising bands drift sideways independently and change width as the draft varies.
            float seed = throne ? 39.0 : 14.0;
            float rise = UV.y * 57.0 + TIME * 2.6;
            float sway = flicker_noise(rise, seed);
            float strip = UV.x * 105.0 + sway * 1.7;
            float tongues = mix(flicker_noise(rise, floor(strip) + seed),
                                flicker_noise(rise, floor(strip) + seed + 1.0),
                                smoothstep(0.0, 1.0, fract(strip)));
            art.rgb += vec3(1.0, 0.54, 0.13) * heat * (tongues - 0.38);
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
        """ + "\n" + FlickerShaderFunctions + "\n" + """

        void vertex() {
            layer_tint = COLOR;
        }

        void fragment() {
            vec4 art = texture(TEXTURE, UV);
            // Neighbouring light sources vary separately, with smooth transitions between regions.
            float column = UV.x * 8.0;
            float left = floor(column);
            float blend = smoothstep(0.0, 1.0, fract(column));
            float draft = mix(flicker_noise(TIME * 0.9, left + 51.0),
                              flicker_noise(TIME * 0.9, left + 52.0), blend);
            float shimmer = mix(flicker_noise(TIME * 2.1, left + 81.0),
                                flicker_noise(TIME * 2.1, left + 82.0), blend);
            float flicker = 0.72 + 0.25 * draft + 0.09 * shimmer;
            vec3 light = art.rgb * flicker;
            if (baked_lighting) {
                // The alternate arena paints its lights into the backdrop.
                // Bright amber pixels contribute light, while cool stone and red fabric do not.
                float amber = smoothstep(0.10, 0.40, art.r - art.b)
                            * smoothstep(0.05, 0.21, art.g - art.b)
                            * smoothstep(0.36, 0.70, art.r)
                            * smoothstep(0.20, 0.42, art.g / max(art.r, 0.01));
                light = art.rgb * amber * (0.006 + 0.020 * draft + 0.007 * shimmer);
            }
            COLOR = vec4(light, art.a) * layer_tint;
        }
        """;

    internal static ShaderMaterial FirelightMaterial(bool bakedLighting)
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
        using var image=PackedArt.LoadImage(path);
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
        baseLayer.StretchMode = TextureRect.StretchModeEnum.Scale;
        // The painted variant uses its own amber highlights as the light mask.
        var glow = Layer(useAiArt ? style + ".png" : style + "-glow.png");
        glow.Name = "ArenaFirelight";
        glow.Material = FirelightMaterial(useAiArt);
        background.AddChild(glow);
        if (useAiArt && throne != null)
            background.MoveChild(glow, baseLayer.GetIndex() + 1);
        glow.StretchMode = TextureRect.StretchModeEnum.Scale;
        background.Ready+=()=>{
            // BgContainer's origin is in the middle of combat, not the viewport's corner.
            // FullRect anchors alone therefore draw only in the lower-right quadrant.
            void Fit()
            {
                var parent=background.GetParent() as CanvasItem;
                var rect=ViewportInParent(background.GetViewportRect(),parent?.GetGlobalTransformWithCanvas()??Transform2D.Identity);
                background.Position=rect.Position;background.Size=rect.Size;
                if (throne != null)
                    throne.Fit(rect.Size, baseLayer, glow);
                else
                {
                    var source = baseLayer.Texture.GetSize();
                    var art = source * Math.Max(rect.Size.X / source.X, rect.Size.Y / source.Y);
                    // Anchor the floor seam when a wide screen crops the sky and foreground.
                    baseLayer.Size = glow.Size = art;
                    baseLayer.Position = glow.Position = (rect.Size - art) * new Vector2(.5f, .625f);
                }
            }
            Fit();
            var viewport=background.GetViewport();viewport.SizeChanged+=Fit;
            background.TreeExiting+=()=>viewport.SizeChanged-=Fit;
        };
        return background;
    }
}
