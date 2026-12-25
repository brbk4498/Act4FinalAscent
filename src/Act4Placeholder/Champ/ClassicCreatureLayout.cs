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

        var party = creatureNodes.Where(n => n.Entity.IsPlayer || n.Entity.IsPet).ToArray();
        if (party.Length == 0) return;
        CollectorThroneLayout.FollowViewport(party[0], () =>
        {
            if (NCombatRoom.Instance is { } current && ClassicEncoreBackground.FindIn(current) != null) return;
            PositionParty(party, party[0].GetViewportRect(), false);
        });
    }

    // Shift the native formation as a unit. Leave model scale, animation
    // offsets, pet placement and row spacing under the game's control.
    internal static void PositionParty(IEnumerable<NCreature> nodes, Rect2 view, bool encore)
    {
        var party = nodes.Where(n => GodotObject.IsInstanceValid(n) && n.IsInsideTree() &&
            (n.Entity.IsPlayer || n.Entity.IsPet) && n.Visuals?.Bounds != null).ToArray();
        if (party.Length == 0 || view.Size.X <= 0f) return;
        var bounds = party.Select(n => n.GetGlobalTransformWithCanvas() * n.Visuals.Bounds.GetRect())
            .Aggregate((a, b) => a.Merge(b));
        float shift = PartyShift(bounds, view, encore);
        if (Math.Abs(shift) < .01f) return;
        foreach (var node in party)
        {
            if (node.GetParent() is not CanvasItem parent) continue;
            var inverse = parent.GetGlobalTransformWithCanvas().AffineInverse();
            node.Position += inverse.BasisXform(new Vector2(shift, 0f));
        }
    }

    internal static float PartyShift(Rect2 bounds, Rect2 view, bool encore)
    {
        float center = view.Position.X + view.Size.X * (encore ? .272f : .303f);
        float right = view.Position.X + view.Size.X * (encore ? .517f : .48f);
        float preferred = center - bounds.GetCenter().X;
        return Math.Max(view.Position.X - bounds.Position.X, Math.Min(preferred, right - bounds.End.X));
    }

    internal static void PlaceEnemy(NCreature node, Vector2 screenPosition, float scale)
    {
        if (node.GetParent() is not CanvasItem parent) return;
        var transform = parent.GetGlobalTransformWithCanvas();
        node.Position = transform.AffineInverse() * screenPosition;
        node.Scale = Vector2.One * (scale / transform.X.Length());
    }

    internal static void BindEnemy(NCreature node, float horizontal, bool hovering = false)
    {
        CollectorThroneLayout.FollowViewport(node, () =>
        {
            var rect = node.GetViewportRect();
            var view = rect.Size;
            float scale = Math.Min(view.Y / 1080f, view.X / 1920f) * (hovering ? 1.08f : 1.13f);
            float y = view.Y * .705f;
            if (hovering) y -= 80f * scale;
            PlaceEnemy(node, rect.Position + new Vector2(view.X * horizontal, y), scale);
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
        ClassicMidbossPartyLayoutPatch.PositionParty(nodes, view, true);

        foreach (var boss in nodes.Where(n => n.Entity.Monster is ClassicEncoreBoss))
        {
            var placement = FitBoss(boss.Visuals.Bounds.GetRect(), view.Size, boss.Entity.Monster!);
            ClassicMidbossPartyLayoutPatch.PlaceEnemy(boss, view.Position + placement.Position, placement.Scale);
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
        float scale = Math.Min(1.4f * Math.Min(view.X / 1920f, view.Y / 1080f),
            Math.Min(view.X * width / Math.Max(150f, bounds.Size.X), view.Y * .49f / Math.Max(1f, bounds.Size.Y)));
        var feet = new Vector2(bounds.GetCenter().X, bounds.End.Y);
        return (view * new Vector2(center, .71f) - feet * scale, scale);
    }
}
