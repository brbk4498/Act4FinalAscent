using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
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

    private static void Postfix(NCreature __instance)
    {
        if (ClassicCreatureLayout.Applies(__instance.Entity.Monster) &&
            __instance.Visuals?.HasMeta("act4_classic_layout") == true)
        {
            ClassicMidbossPartyLayoutPatch.NormalizeCombatUiScale(__instance);
            // NHealthBar defers its width update; center again after that update.
            Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(__instance) && __instance.IsInsideTree())
                    ClassicMidbossPartyLayoutPatch.NormalizeCombatUiScale(__instance);
            }).CallDeferred();
        }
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

    // Keep the game's model scale and row spacing. Anchor Osty beside its
    // owner, then shift the whole party into the clear player lane.
    internal static void PositionParty(IEnumerable<NCreature> nodes, Rect2 view, bool encore)
    {
        var party = nodes.Where(n => GodotObject.IsInstanceValid(n) && n.IsInsideTree() &&
            (n.Entity.IsPlayer || n.Entity.IsPet) && n.Visuals?.Bounds != null).ToArray();
        if (party.Length == 0 || view.Size.X <= 0f || view.Size.Y <= 0f) return;
        var players = party.Where(n => n.Entity.IsPlayer).ToArray();
        if (players.Length == 0) return;
        if (players.Length > 1) SpacePlayers(party, players, view);
        AnchorOsty(party);
        var bounds = party.Select(n => n.GetGlobalTransformWithCanvas() * n.Visuals.Bounds.GetRect())
            .Aggregate((a, b) => a.Merge(b));
        float shift = PartyShift(bounds, view, encore);
        if (Math.Abs(shift) < .01f) return;
        foreach (var node in party) ShiftNode(node, new Vector2(shift, 0f));
    }

    private static Rect2 ScreenBounds(NCreature node) =>
        node.GetGlobalTransformWithCanvas() * node.Visuals.Bounds.GetRect();

    private static void ShiftNode(NCreature node, Vector2 shift)
    {
        if (node.GetParent() is CanvasItem parent)
        {
            var inverse = parent.GetGlobalTransformWithCanvas().AffineInverse();
            node.Position += inverse.BasisXform(shift);
        }
    }

    private static void SpacePlayers(NCreature[] party, NCreature[] players, Rect2 view)
    {
        void ShiftGroup(NCreature owner, Vector2 delta)
        {
            if (delta.LengthSquared() < .0001f) return;
            ShiftNode(owner, delta);
            foreach (var pet in party.Where(n => n.Entity.IsPet && n.Entity.PetOwner?.Creature == owner.Entity))
                ShiftNode(pet, delta);
        }

        foreach (var player in players)
            ShiftGroup(player, new Vector2(0f, PartyVerticalShift(ScreenBounds(player), view, players.Length)));

        var ordered = players.OrderBy(p => ScreenBounds(p).Position.X).ToArray();
        var placed = new List<Rect2>();
        float gap = Math.Clamp(view.Size.X * .015f, 10f, 24f);
        foreach (var player in ordered)
        {
            var box = ScreenBounds(player);
            float dx = 0f;
            foreach (var prior in placed)
                dx = Math.Max(dx, PlayerSpacingShift(prior, box, gap));
            ShiftGroup(player, new Vector2(dx, 0f));
            placed.Add(ScreenBounds(player));
        }
    }

    private static void AnchorOsty(NCreature[] party)
    {
        foreach (var pet in party.Where(n => n.Entity.Monster is Osty && n.Entity.PetOwner != null))
        {
            var owner = party.FirstOrDefault(n => n.Entity == pet.Entity.PetOwner!.Creature);
            if (owner?.GetParent() is not CanvasItem ownerParent || pet.GetParent() is not CanvasItem petParent)
                continue;
            var ownerTransform = ownerParent.GetGlobalTransformWithCanvas();
            var petTransform = petParent.GetGlobalTransformWithCanvas();
            var target = ownerTransform * (owner.Position + NCreature.GetOstyOffsetFromPlayer(pet.Entity));
            pet.Position = petTransform.AffineInverse() * target;
        }
    }

    internal static float PartyShift(Rect2 bounds, Rect2 view, bool encore)
    {
        float center = view.Position.X + view.Size.X * (encore ? .272f : .303f);
        float right = view.Position.X + view.Size.X * (encore ? .517f : .48f);
        float preferred = center - bounds.GetCenter().X;
        return Math.Max(view.Position.X - bounds.Position.X, Math.Min(preferred, right - bounds.End.X));
    }

    internal static float PartyVerticalShift(Rect2 playerBounds, Rect2 view, int players)
    {
        if (players < 2) return 0f;
        float targetBottom = view.Position.Y + view.Size.Y * .75f;
        return Math.Max(0f, targetBottom - playerBounds.End.Y);
    }

    internal static float PlayerSpacingShift(Rect2 placed, Rect2 next, float gap)
    {
        float overlapY = Math.Min(placed.End.Y, next.End.Y) - Math.Max(placed.Position.Y, next.Position.Y);
        if (overlapY < Math.Min(placed.Size.Y, next.Size.Y) * .25f) return 0f;
        return Math.Max(0f, placed.End.X + gap - next.Position.X);
    }

    internal static Vector2 OstyOffset(Vector2 native) =>
        new(Math.Clamp(native.X - 110f, 210f, 310f), -10f);

    internal static void PlaceEnemy(NCreature node, Vector2 screenPosition, float scale)
    {
        if (node.GetParent() is not CanvasItem parent) return;
        var transform = parent.GetGlobalTransformWithCanvas();
        node.Position = transform.AffineInverse() * screenPosition;
        node.Scale = Vector2.One * (scale / transform.X.Length());
        ClassicCreatureLayout.Refresh(node);
    }

    // The boss node carries the sprite, hitbox, health bar and status icons.
    // Arena scaling should enlarge the artwork, not its UI typography/icons.
    internal static void NormalizeCombatUiScale(NCreature node)
    {
        float scale = node.Scale.X;
        if (scale <= 0f) return;
        var uiScale = Vector2.One / scale;
        if (node.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar") is { } stateDisplay)
        {
            stateDisplay.Scale = uiScale;
            if (stateDisplay.GetNodeOrNull<NHealthBar>("%HealthBar")?.HpBarContainer is { } hpBar)
            {
                float targetCenter = node.Hitbox.GetGlobalRect().GetCenter().X;
                float barCenter = hpBar.GetGlobalRect().GetCenter().X;
                var offset = new Vector2(targetCenter - barCenter, 0f);
                hpBar.GlobalPosition += offset;
                if (stateDisplay.GetNodeOrNull<NPowerContainer>("%PowerContainer") is { } powers)
                {
                    Vector2 before = powers.Position;
                    powers.GlobalPosition += offset;
                    if (PowerOriginalPosition?.GetValue(powers) is Vector2 original)
                        PowerOriginalPosition.SetValue(powers, (Vector2?)(original + powers.Position - before));
                }
                if (stateDisplay.GetNodeOrNull<Control>("%NameplateContainer") is { } nameplate)
                    nameplate.GlobalPosition += offset;
            }
        }
        if (node.IntentContainer is { } intents)
        {
            intents.PivotOffset = intents.Size * 0.5f;
            intents.Scale = uiScale;
        }
    }

    private static readonly FieldInfo? PowerOriginalPosition = AccessTools.Field(typeof(NPowerContainer), "_originalPosition");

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

[HarmonyPatch(typeof(NCreature), nameof(NCreature.GetOstyOffsetFromPlayer))]
internal static class ClassicMidbossOstyOffsetPatch
{
    private static void Postfix(Creature osty, ref Vector2 __result)
    {
        if (osty.Monster is Osty &&
            RunManager.Instance?.DebugOnlyGetState()?.CurrentRoom is CombatRoom { Encounter: ClassicMidbossEncounter })
            __result = ClassicMidbossPartyLayoutPatch.OstyOffset(__result);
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
