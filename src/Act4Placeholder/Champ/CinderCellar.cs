using System.IO;
using Godot;

namespace Act4Placeholder;

// Effect positions use pixels in the unlit 1672 x 941 painting. Anchor every
// layer to StageArt so cover cropping and camera motion cannot split the seam.
internal static class CinderCellar
{
    internal const string Folder = "cinder-cellar";
    internal const string Art = "cinder-cellar.png";
    private static Shader? _smoke, _light;

    internal const string SmokeCode = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform float phase;
        void fragment() {
            float t = TIME * 0.53 + phase;
            vec2 p = UV;
            p.x += 0.039 * sin(t + p.y * 3.0);
            p.y += 0.056 * sin(9.0 * p.x - t) + 0.027 * sin(17.0 * p.x - 1.57 * t);
            vec4 soot = texture(TEXTURE, p);
            float edge = smoothstep(0.0, 0.09, UV.x) * (1.0 - smoothstep(0.91, 1.0, UV.x));
            COLOR = vec4(soot.rgb * vec3(0.68,0.65,0.77), soot.a * edge * (0.34 + 0.065 * sin(t)));
        }
        """;

    internal const string LightCode = """
        shader_type canvas_item;
        render_mode unshaded, blend_add;
        uniform float phase;
        uniform float intensity;
        void fragment() {
            float distance_from_center = length((UV - vec2(0.5)) * 2.0);
            float edge = 1.0 - smoothstep(0.0, 1.0, distance_from_center);
            float drift = 0.72 + 0.17 * sin(TIME * 0.47 + phase) + 0.11 * sin(TIME * 0.83 + phase * 2.5);
            COLOR = vec4(vec3(0.32, 0.58, 0.78), intensity * edge * edge * drift);
        }
        """;

    private static void Layer(TextureRect art, string name, Texture2D texture, ShaderMaterial material,
        float x, float y, float width, float height)
    {
        var layer = new TextureRect
        {
            Name = name,
            Texture = texture,
            Material = material,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            AnchorLeft = (x - width / 2f) / 1672f,
            AnchorRight = (x + width / 2f) / 1672f,
            AnchorTop = (y - height / 2f) / 941f,
            AnchorBottom = (y + height / 2f) / 941f
        };
        art.AddChild(layer);
    }

    internal static void Attach(TextureRect art, string arenas)
    {
        string folder = Path.Combine(arenas, Folder);
        string smoke = Act4ArtSettings.ArtPath(Path.Combine(folder, "smoke.png"));
        if (!PackedArt.Exists(smoke)) return;
        var soot = ClassicEncoreBackground.LoadTexture(smoke);
        var lighting = _light ??= new Shader { Code = LightCode };
        _smoke ??= new Shader { Code = SmokeCode };

        static ShaderMaterial Material(Shader shader, float phase)
        {
            var material = new ShaderMaterial { Shader = shader };
            material.SetShaderParameter("phase", phase);
            return material;
        }
        void Glow(string name, float x, float y, float width, float height, float strength, float phase)
        {
            var glow = Material(lighting, phase);
            glow.SetShaderParameter("intensity", strength);
            Layer(art, name, art.Texture, glow, x, y, width, height);
        }
        Layer(art, "WestSmoke", soot, Material(_smoke, 0.7f), 453, 163, 792, 164);
        Layer(art, "EastSmoke", soot, Material(_smoke, 3.9f), 1234, 218, 718, 202);
        Glow("VaultLight", 881, 206, 1050, 385, .067f, 2.4f);
        Glow("BraceLight", 1135, 330, 348, 312, .054f, 6.1f);
        Glow("RubbleLight", 1094, 515, 460, 240, .066f, 6.1f);
    }
}
