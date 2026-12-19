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
        if (RunManager.Instance?.DebugOnlyGetState()?.CurrentRoom is not CombatRoom { Encounter: ClassicMidbossEncounter })
            return;

        // Keep the native front/back order and draw order, including each player's pets.
        var rows = creatureNodes.Where(n => n.Entity.IsPlayer)
            .GroupBy(n => n.Position.Y).OrderBy(row => row.Key)
            .Select(row => row.OrderBy(n => n.Position.X)
                .SelectMany(player => creatureNodes.Where(n => n == player ||
                    n.Entity.IsPet && n.Entity.PetOwner == player.Entity.Player))
                .ToArray()).ToArray();
        if (rows.Length == 0)
            return;
        float Width(NCreature n) => Math.Max(175f, n.Visuals.Bounds.Size.X);
        const float gap = 24f;
        var widths = rows.Select(row => row.Sum(Width) + (row.Length - 1) * gap).ToArray();
        float widest = widths.Max();
        for (int r = 0; r < rows.Length; r++)
        {
            float cursor = -widths[r] / 2f;
            foreach (var node in rows[r])
            {
                float width = Width(node);
                float offset = cursor + width / 2f - node.Visuals.Bounds.GetRect().GetCenter().X;
                cursor += width + gap;
                bool back = r < rows.Length - 1;
                Bind(node, view =>
                {
                    float scale = Math.Min(Math.Min(view.Y / 1080f, view.X / 1920f), view.X * .36f / widest);
                    float center = rows.Length == 1 ? .30f : back ? .277f : .308f;
                    float baseline = rows.Length == 1 ? .705f : back ? .676f : .745f;
                    return (new Vector2(view.X * center + offset * scale, view.Y * baseline), scale);
                });
            }
        }
    }

    internal static void Bind(NCreature node, Func<Vector2,(Vector2 Position,float Scale)> placement)
    {
        CollectorThroneLayout.FollowViewport(node, () =>
        {
            if (node.GetParent() is not CanvasItem parent) return;
            var view = node.GetViewportRect();
            var (position, scale) = placement(view.Size);
            var transform = parent.GetGlobalTransformWithCanvas();
            node.Position = transform.AffineInverse() * (view.Position + position);
            node.Scale = Vector2.One * (scale / transform.X.Length());
        });
    }

    internal static void BindEnemy(NCreature node, float horizontal, bool hovering = false)
    {
        Bind(node, view =>
        {
            float scale = Math.Min(view.Y / 1080f, view.X / 1920f);
            float y = view.Y * .705f;
            if (hovering) y -= 80f * scale;
            return (new Vector2(view.X * horizontal, y), scale);
        });
    }
}
