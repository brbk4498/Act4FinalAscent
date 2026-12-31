using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Act4Placeholder;

internal sealed class CollectorThroneLayout
{
    private const string AnchorName = "CollectorSeatAnchor";
    // Contact point at the hips in the 384 x 448 Collector idle frame.
    private static readonly Vector2 IdleSeatContact = new(210, 287);
    internal static readonly Vector2 ArenaSeat = new(.795f, .446f);
    internal static readonly Vector2 KilnSeatContact = new(.54f, .548f);
    private readonly TextureRect _prop;
    private readonly Marker2D _anchor;
    private readonly Vector2 _sourceSize;
    private readonly Rect2 _region;
    private readonly Vector2 _seat;

    internal CollectorThroneLayout(Control background, Texture2D arena, Texture2D? kilnThrone)
    {
        _sourceSize = arena.GetSize();
        _seat = _sourceSize * ArenaSeat;
        _region = kilnThrone == null
            ? new Rect2(_sourceSize * new Vector2(.66f, .08f), _sourceSize * new Vector2(.28f, .70f))
            : KilnThroneRegion(_sourceSize, kilnThrone.GetSize());
        _prop = new TextureRect
        {
            Name = "CollectorThrone",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            Texture = kilnThrone ?? new AtlasTexture { Atlas = arena, Region = _region },
        };
        if (kilnThrone != null)
            _prop.Material = ClassicCityBackground.KilnMaterial(throne: true);
        _anchor = new Marker2D { Name = AnchorName };
        background.AddChild(_prop);
        background.AddChild(_anchor);
    }

    internal static Rect2 KilnThroneRegion(Vector2 arena, Vector2 throne)
    {
        Vector2 size = throne * (arena.Y * .66f / throne.Y);
        return new Rect2(arena * ArenaSeat - size * KilnSeatContact, size);
    }

    internal static (Rect2 Art, Vector2 Seat, float Scale) Calculate(Vector2 view, Vector2 source, Vector2 seat)
    {
        float cover = Math.Max(view.X / source.X, view.Y / source.Y);
        // Extreme aspect ratios can letterbox before the throne or combatants are cropped out.
        float limit = Math.Min(view.X / (source.X * .75f), view.Y / (source.Y * .80f));
        float scale = Math.Min(cover, limit);
        Vector2 size = source * scale;
        Vector2 target = view * new Vector2(.78f, .46f) - seat * scale;
        float Align(float available, float image, float offset) =>
            image <= available ? (available - image) / 2f : Math.Clamp(offset, available - image, 0f);
        Vector2 position = new(Align(view.X, size.X, target.X), Align(view.Y, size.Y, target.Y));
        return (new Rect2(position, size), position + seat * scale, scale);
    }

    internal void Fit(Vector2 size, TextureRect backdrop, TextureRect glow)
    {
        var layout = Calculate(size, _sourceSize, _seat);
        backdrop.Position = layout.Art.Position;
        backdrop.Size = layout.Art.Size;
        _prop.Position = layout.Art.Position + _region.Position * layout.Scale;
        _prop.Size = _region.Size * layout.Scale;
        _anchor.Position = layout.Seat;
        _anchor.Scale = Vector2.One * (layout.Scale * _sourceSize.Y / 1080f);
        glow.Position = backdrop.Position;
        glow.Size = backdrop.Size;

    }

    internal static void BindCollector(NCombatRoom room, NCreature node, AnimatedSprite2D sprite)
    {
        Vector2 frameCenter = sprite.SpriteFrames.GetFrameTexture("idle", 0).GetSize() / 2f;
        Vector2 seatContact = sprite.Position + (IdleSeatContact - frameCenter) * sprite.Scale;
        FollowViewport(node, () =>
        {
            if (room.Background?.GetNodeOrNull<Marker2D>(AnchorName) is not { } anchor ||
                node.GetParent() is not CanvasItem parent)
                return;

            Transform2D anchorTransform = anchor.GetGlobalTransformWithCanvas();
            Transform2D parentTransform = parent.GetGlobalTransformWithCanvas();
            node.Scale = Vector2.One * (anchorTransform.X.Length() / parentTransform.X.Length());
            node.Position = parentTransform.AffineInverse() * anchorTransform.Origin - seatContact * node.Scale;
            ClassicCreatureLayout.Refresh(node);
        });
    }

    internal static Vector2 TorchPosition(Vector2 viewport, Rect2 arena, int slot)
    {
        // Leave room for the right Torch Head's axe, feet and HP bar at the throne ramp.
        float floor = arena.Position.Y + arena.Size.Y * (slot == 0 ? .665f : .70f);
        return new Vector2(viewport.X * (slot == 0 ? .535f : .615f), Math.Min(floor, viewport.Y * (slot == 0 ? .70f : .735f)));
    }

    internal static void BindTorch(NCombatRoom room, NCreature node, int slot)
    {
        FollowViewport(node, () =>
        {
            if (node.GetParent() is not CanvasItem parent)
                return;
            var rect = node.GetViewportRect();
            if (room.Background?.GetNodeOrNull<TextureRect>("collector_png") is not { } art)
                return;

            var artTransform = art.GetGlobalTransformWithCanvas();
            var arena = new Rect2(artTransform.Origin - rect.Position, artTransform.BasisXform(art.Size));
            Transform2D transform = parent.GetGlobalTransformWithCanvas();
            float scale = Math.Min(1f, Math.Min(rect.Size.X / 1600f, rect.Size.Y / 900f));
            node.Scale = Vector2.One * (scale / transform.X.Length());
            node.Position = transform.AffineInverse() * (rect.Position + TorchPosition(rect.Size, arena, slot));
            ClassicCreatureLayout.Refresh(node);
        });
    }

    internal static void FollowViewport(NCreature node, Action align)
    {
        var viewport = node.GetViewport();
        void Reposition() => Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(node) && node.IsInsideTree())
                align();
        }).CallDeferred();
        Reposition();
        viewport.SizeChanged += Reposition;
        node.TreeExiting += () => viewport.SizeChanged -= Reposition;
    }
}
