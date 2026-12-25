using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

internal static class ClassicCreatureLayout
{
    private static readonly MethodInfo RefreshMethod=AccessTools.Method(typeof(NCreature),"UpdateBounds",new[]{typeof(Node)});
    internal static bool Applies(MonsterModel? monster)=>monster is Act4Champ or ClassicAnimatedMonster;
    internal static (float Scale,Vector2 Position,Rect2 Bounds) Geometry(Rect2 artwork,Vector2 canvas,Vector2 target)
    {
        if(artwork.Size.X<=0 || artwork.Size.Y<=0 || target.X<=0 || target.Y<=0)throw new ArgumentOutOfRangeException(nameof(artwork));
        float scale=Math.Min(target.X/artwork.Size.X,target.Y/artwork.Size.Y);
        var size=artwork.Size*scale;
        var position=new Vector2(-(artwork.GetCenter().X-canvas.X/2)*scale,-(artwork.End.Y-canvas.Y/2)*scale);
        return (scale,position,new Rect2(-target.X/2,-size.Y,target.X,size.Y));
    }
    internal static Vector2 IntentAnchor(Rect2 bounds)=>new Vector2(bounds.GetCenter().X,bounds.Position.Y-44);
    internal static Vector2 MinionOffset(int slot,bool orb)=>new Vector2(slot==0?-220:220,orb?-80:20);
    internal static void Fit(NCreature node,AnimatedSprite2D sprite,string idle,Vector2 target)
    {
        using var image=sprite.SpriteFrames.GetFrameTexture(idle,0).GetImage();
        var used=image.GetUsedRect();
        var geometry=Geometry(new Rect2(used.Position,used.Size),image.GetSize(),target);
        sprite.Position=geometry.Position;sprite.Scale=Vector2.One*geometry.Scale;
        var visuals=node.Visuals;
        visuals.Bounds.Position=geometry.Bounds.Position;visuals.Bounds.Size=geometry.Bounds.Size;
        visuals.IntentPosition.Position=IntentAnchor(geometry.Bounds);
        visuals.VfxSpawnPosition.Position=geometry.Bounds.GetCenter();
        visuals.SetMeta("act4_classic_layout",true);
        Refresh(node);
    }
    internal static void Refresh(NCreature node)=>RefreshMethod.Invoke(node,new object[]{node.Visuals});
}

// Idle/attack animations on the hidden native scaffold can request their own
// old bounds. Keep UI anchors attached to the replacement sprite's geometry.
[HarmonyPatch(typeof(NCreature),"UpdateBounds",new[]{typeof(Node)})]
internal static class ClassicCreatureBoundsPatch
{
    private static void Prefix(NCreature __instance,ref Node boundsContainer)
    {
        if(ClassicCreatureLayout.Applies(__instance.Entity.Monster) && __instance.Visuals?.HasMeta("act4_classic_layout")==true)
            boundsContainer=__instance.Visuals;
    }
}

[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.PositionPlayersAndPets))]
internal static class ClassicMidbossPartyLayoutPatch
{
    private static void Postfix(List<NCreature> creatureNodes)
    {
        if (RunManager.Instance?.DebugOnlyGetState()?.CurrentRoom is not CombatRoom { Encounter: ClassicMidbossEncounter and not Act4EncoreTestEncounter })
            return;

        if (NCombatRoom.Instance is { } room && ClassicEncoreBackground.FindIn(room) is { } stage)
        {
            ClassicEncoreLayout.Queue(room, stage);
            return;
        }

        // Preserve native draw order. Keep each pet beside its owner on both stages.
        var groups = creatureNodes.Where(n => n.Entity.IsPlayer)
            .OrderBy(n => n.Position.Y).ThenBy(n => n.Position.X)
            .Select(player => creatureNodes.Where(n => n == player ||
                n.Entity.IsPet && n.Entity.PetOwner == player.Entity.Player).ToArray()).ToArray();
        var bounds = groups.Select(group => group.Select(n => n.Visuals.Bounds.GetRect()).ToArray()).ToArray();
        int index = 0;
        foreach (var node in groups.SelectMany(group => group))
        {
            int slot = index++;
            Bind(node, view => ClassicEncoreLayout.FitParty(bounds, view, false)[slot], stopAtEncore: true);
        }
    }

    internal static void Bind(NCreature node, Func<Vector2,(Vector2 Position,float Scale)> placement, bool stopAtEncore = false)
    {
        CollectorThroneLayout.FollowViewport(node, () =>
        {
            if (stopAtEncore && NCombatRoom.Instance is { } room && ClassicEncoreBackground.FindIn(room) != null)
                return;
            var view = node.GetViewportRect();
            var (position, scale) = placement(view.Size);
            Place(node, view.Position + position, scale);
        });
    }

    internal static void Place(NCreature node, Vector2 screenPosition, float scale)
    {
        if (node.GetParent() is not CanvasItem parent) return;
        var transform = parent.GetGlobalTransformWithCanvas();
        node.Position = transform.AffineInverse() * screenPosition;
        node.Scale = Vector2.One * (scale / transform.X.Length());
    }

    internal static void BindEnemy(NCreature node, float horizontal, bool hovering = false)
    {
        Bind(node, view =>
        {
            float scale = Math.Min(view.Y / 1080f, view.X / 1920f) * (hovering ? 1.08f : 1.13f);
            float y = view.Y * .705f;
            if (hovering) y -= 80f * scale;
            return (new Vector2(view.X * horizontal, y), scale);
        });
    }
}

[HarmonyPatch]
internal static class ClassicEncoreLayout
{
    private const string QueuedKey = "act4_encore_layout_queued";

    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature));
        yield return AccessTools.Method(typeof(NCombatRoom), nameof(NCombatRoom.RemoveCreatureNode));
    }

    private static void Postfix(NCombatRoom __instance)
    {
        if (ClassicEncoreBackground.FindIn(__instance) is { } background)
            Queue(__instance, background);
    }

    internal static void Queue(NCombatRoom room, NCombatBackground background)
    {
        if (background.HasMeta(QueuedKey)) return;
        background.SetMeta(QueuedKey, true);
        Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(background) || !background.IsInsideTree()) return;
            background.RemoveMeta(QueuedKey);
            if (GodotObject.IsInstanceValid(room) && room.IsInsideTree()) Layout(room);
        }).CallDeferred();
    }

    private static void Layout(NCombatRoom room)
    {
        var view = room.GetViewportRect();
        if (view.Size.X <= 0f || view.Size.Y <= 0f) return;
        var nodes = room.CreatureNodes.Where(n => GodotObject.IsInstanceValid(n) && n.IsInsideTree() && n.Visuals?.Bounds != null).ToArray();
        var groups = nodes.Where(n => n.Entity.IsPlayer)
            .Select(player => nodes.Where(n => n == player ||
                n.Entity.IsPet && n.Entity.PetOwner == player.Entity.Player).ToArray()).ToArray();
        var party = groups.SelectMany(group => group).ToArray();
        var bounds = groups.Select(group => group.Select(n => n.Visuals.Bounds.GetRect()).ToArray()).ToArray();
        var layout = FitParty(bounds, view.Size, true);
        for (int i = 0; i < party.Length; i++)
            ClassicMidbossPartyLayoutPatch.Place(party[i], view.Position + layout[i].Position, layout[i].Scale);

        foreach (var boss in nodes.Where(n => n.Entity.Monster is ClassicEncoreBoss))
        {
            var placement = FitBoss(boss.Visuals.Bounds.GetRect(), view.Size, boss.Entity.Monster!);
            ClassicMidbossPartyLayoutPatch.Place(boss, view.Position + placement.Position, placement.Scale);
        }
    }

    internal static (Vector2 Position, float Scale) FitBoss(Rect2 bounds, Vector2 view, MonsterModel boss)
    {
        var (center, width) = boss switch
        {
            Act4Donu => (.628f, .208f),
            Act4Deca => (.856f, .208f),
            _ => (.742f, .425f)
        };
        return FitRow(new[] { bounds }, view, center, width, .71f, .49f)[0];
    }

    internal static (Vector2 Position, float Scale)[] FitParty(Rect2[][] groups, Vector2 view, bool encore)
    {
        if (groups.Length == 0) return Array.Empty<(Vector2, float)>();
        float center = encore ? .272f : .303f;
        float width = encore ? .47f : .335f;
        var all = groups.SelectMany(group => group).ToArray();
        var single = FitRow(all, view, center, width, .705f, .355f);
        // Three players and one pet often fit across the floor. Reserve the
        // second row for crowded parties, with space below each row for HP.
        if (groups.Length <= 1 || (all.Length <= 4 && single[0].Scale >= view.Y / 1080f * .62f))
            return single;

        var rows = groups.Chunk((groups.Length + 1) / 2).ToArray();
        return rows.SelectMany((row, i) =>
            FitRow(row.SelectMany(group => group).ToArray(), view, center + (i == 0 ? -.01f : .01f),
                width, i == 0 ? .53f : .755f, .18f)).ToArray();
    }


    internal static (Vector2 Position, float Scale)[] FitRow(
        Rect2[] bounds, Vector2 view, float center, float width, float baseline, float maxHeight)
    {
        if (bounds.Length == 0) return Array.Empty<(Vector2, float)>();
        const float gap = 30f;
        var widths = bounds.Select(b => Math.Max(150f, b.Size.X)).ToArray();
        float totalWidth = widths.Sum() + gap * (bounds.Length - 1);
        float tallest = bounds.Max(b => Math.Max(1f, b.Size.Y));
        float scale = Math.Min(1.4f * Math.Min(view.X / 1920f, view.Y / 1080f),
            Math.Min(view.X * width / totalWidth, view.Y * maxHeight / tallest));
        float cursor = view.X * center - totalWidth * scale / 2f;
        var placements = new (Vector2 Position, float Scale)[bounds.Length];
        for (int i = 0; i < bounds.Length; i++)
        {
            float x = cursor + (widths[i] / 2f - bounds[i].GetCenter().X) * scale;
            float y = view.Y * baseline - bounds[i].End.Y * scale;
            placements[i] = (new Vector2(x, y), scale);
            cursor += (widths[i] + gap) * scale;
        }
        return placements;
    }
}
