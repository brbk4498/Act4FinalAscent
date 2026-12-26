using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Act4Placeholder;

internal static class ClassicEncoreBackground
{
    internal const string NodeName = "ClassicEncoreStage";
    private static readonly Dictionary<string, Texture2D> Textures = new();

    internal static string StageFor(int choice) => choice < 3 ? "beyond" : "bottom";

    internal static string? StageFor(ClassicEncoreBoss boss) => boss switch
    {
        Act4AwakenedOne or Act4AwakenedOneReborn or Act4TimeEater or Act4Donu or Act4Deca => "beyond",
        _ => null
    };

    internal static string StagePath(string arenas, string stage, bool alternate)
    {
        var cellar = Act4ArtSettings.ArtPath(Path.Combine(arenas, CinderCellar.Folder, CinderCellar.Art));
        return stage == "beyond" && alternate && PackedArt.Exists(cellar)
            ? cellar : Act4ArtSettings.ArtPath(Path.Combine(arenas, "sts1", stage + ".png"));
    }

    internal static Rect2 FitStage(Vector2 source, Vector2 view, bool cellar)
    {
        var size = source * Math.Max(view.X / source.X, view.Y / source.Y);
        // Keep the broken ceiling above the intents and the back edge behind the
        // fighters, even on ultrawide screens. The layers share these coordinates.
        if (cellar) size.Y = Math.Min(size.Y, view.Y * 1.12f);
        return new Rect2((view - size) * new Vector2(.5f, cellar ? .48f : .625f), size);
    }

    internal static Texture2D LoadTexture(string path)
    {
        if (Textures.TryGetValue(path, out var texture)) return texture;
        using var image = PackedArt.LoadImage(path);
        if (image == null || image.IsEmpty()) throw new InvalidDataException("Missing arena art: " + path);
        image.GenerateMipmaps();
        texture = ImageTexture.CreateFromImage(image);
        Textures.Add(path, texture);
        return texture;
    }

    internal static NCombatBackground Create(string stage)
    {
        var background = new NCombatBackground
        {
            Name = NodeName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipContents = true
        };
        var arenas = Path.Combine(Path.GetDirectoryName(typeof(ClassicEncoreBackground).Assembly.Location)!, "assets", "arenas");
        string path = StagePath(arenas, stage, Act4ArtSettings.UseAiBackgrounds);
        var art = new TextureRect
        {
            Name = "StageArt",
            Texture = LoadTexture(path),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
        };
        background.AddChild(art);
        bool cellar = Path.GetFileNameWithoutExtension(path) == CinderCellar.Folder;
        if (cellar)
            CinderCellar.Attach(art, arenas);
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
                var placement = FitStage(source, rect.Size, cellar);
                art.Size = placement.Size;
                art.Position = placement.Position;
                if (NCombatRoom.Instance is { } room)
                    ClassicEncoreLayout.Queue(room, background);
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
        if (stage == null || NCombatRoom.Instance is not { } room || room.Background?.GetParent() is not Control container)
            return;

        if (FindIn(room) is not { } background)
        {
            background = Create(stage);
            container.AddChild(background);
        }
        ClassicEncoreLayout.Queue(room, background);
    }

    internal static NCombatBackground? FindIn(NCombatRoom room) =>
        room.Background?.GetParent()?.GetNodeOrNull<NCombatBackground>(NodeName);
}
