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
        var state = RunManager.Instance?.DebugOnlyGetState();
        if (state?.Players.Count <= 1 ||
            state?.CurrentRoom is not CombatRoom { Encounter: ClassicMidbossEncounter } ||
            creatureNodes.Count == 0)
            return;

        float left = creatureNodes.Min(node => node.Position.X + node.Visuals.Bounds.Position.X);
        float right = creatureNodes.Max(node => node.Position.X + node.Visuals.Bounds.Position.X +
            node.Visuals.Bounds.Size.X);
        // Shift the native formation as a group so pets stay with their players.
        float shift = Math.Max(0f, Math.Min(-585f - left, -105f - right));
        foreach (var node in creatureNodes)
            node.Position += Vector2.Right * shift;
    }
}
