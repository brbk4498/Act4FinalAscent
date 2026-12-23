using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Act4Placeholder;

internal static class ClassicEncoreBackground
{
    private static readonly Dictionary<string, Texture2D> Textures = new();

    internal static string StageFor(int choice) => choice < 3 ? "beyond" : "bottom";

    internal static string? StageFor(ClassicEncoreBoss boss) => boss switch
    {
        Act4AwakenedOne or Act4AwakenedOneReborn or Act4TimeEater or Act4Donu or Act4Deca => "beyond",
        _ => null
    };

    internal static NCombatBackground Create(string stage)
    {
        var background = new NCombatBackground
        {
            Name = "ClassicEncoreStage",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipContents = true
        };
        var path = Path.Combine(Path.GetDirectoryName(typeof(ClassicEncoreBackground).Assembly.Location)!,
            "assets", "arenas", "sts1", stage + ".png");
        if (!Textures.TryGetValue(path, out var texture))
        {
            using var image = Image.LoadFromFile(path);
            if (image == null || image.IsEmpty()) throw new InvalidDataException("Missing classic stage: " + path);
            image.GenerateMipmaps();
            texture = ImageTexture.CreateFromImage(image);
            Textures.Add(path, texture);
        }
        var art = new TextureRect
        {
            Name = "StageArt",
            Texture = texture,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
        };
        background.AddChild(art);
        background.Ready += () =>
        {
            void Fit()
            {
                var parent = background.GetParent() as CanvasItem;
                var rect = ClassicCityBackground.ViewportInParent(background.GetViewportRect(),
                    parent?.GetGlobalTransformWithCanvas() ?? Transform2D.Identity);
                background.Position = rect.Position;
                background.Size = rect.Size;
                var source = art.Texture.GetSize();
                var size = source * Math.Max(rect.Size.X / source.X, rect.Size.Y / source.Y);
                art.Size = size;
                art.Position = (rect.Size - size) * new Vector2(.5f, .625f);
            }
            Fit();
            var viewport = background.GetViewport();
            viewport.SizeChanged += Fit;
            background.TreeExiting += () => viewport.SizeChanged -= Fit;
        };
        return background;
    }

    internal static void ShowFor(ClassicEncoreBoss boss)
    {
        var stage = StageFor(boss);
        var container = NCombatRoom.Instance?.Background?.GetParent() as Control;
        if (stage == null || container == null || container.GetNodeOrNull<NCombatBackground>("ClassicEncoreStage") != null) return;
        container.AddChild(Create(stage));
    }
}
