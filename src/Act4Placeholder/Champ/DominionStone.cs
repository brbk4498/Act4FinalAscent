using System;
using System.IO;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Localization;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

public sealed class DominionStone : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override LocString Title
    {
        get
        {
            EnsureLocalization();
            return base.Title;
        }
    }

    internal static void EnsureLocalization()
    {
        LocManager.Instance.GetTable("relics").MergeWith(new Dictionary<string, string>
        {
            ["DOMINION_STONE.title"] = ModLoc.T("Architect’s Decree", "建筑师的敕令"),
            ["DOMINION_STONE.description"] = ModLoc.T("Shows the upcoming midboss's Dominion rule.", "显示即将遭遇的中途首领的统御规则。"),
            ["DOMINION_STONE.flavor"] = ModLoc.T("Three marks, one fate.", "三道刻痕，一种命运。")
        });
    }

    internal static string IconPathFor(string root)
    {
        string grouped = Path.Combine(root, "assets", "icons", "relics", "architects-decree.png");
        return PackedArt.Exists(grouped) ? grouped : Path.Combine(root, "dominion-stone.png");
    }

    private static Texture2D? _icon;
    internal static Texture2D GetIcon()
    {
        if (_icon != null && GodotObject.IsInstanceValid(_icon)) return _icon;
        string root = Path.GetDirectoryName(typeof(DominionStone).Assembly.Location)!;
        using var image = PackedArt.LoadImage(IconPathFor(root));
        if (image == null || image.IsEmpty()) throw new InvalidDataException("Missing Dominion Stone icon.");
        _icon = ImageTexture.CreateFromImage(image);
        return _icon;
    }

    [HarmonyPatch(typeof(NRelic), "Reload")]
    internal static class DisplayPatch
    {
        private static void Postfix(NRelic __instance, RelicModel? ____model)
        {
            if (!__instance.IsNodeReady() || __instance.Icon == null ||
                __instance.Outline == null || ____model is not DominionStone)
                return;

            Texture2D texture = GetIcon();
            __instance.Icon.Texture = texture;
            __instance.Outline.Texture = texture;
        }
    }

    [HarmonyPatch(typeof(RelicModel), "get_Icon")]
    internal static class IconPatch
    {
        private static bool Prefix(RelicModel __instance, ref Texture2D __result)
        {
            if (__instance is not DominionStone) return true;
            __result = GetIcon();
            return false;
        }
    }

    [HarmonyPatch(typeof(RelicModel), "get_IconOutline")]
    internal static class OutlinePatch
    {
        private static bool Prefix(RelicModel __instance, ref Texture2D __result)
        {
            if (__instance is not DominionStone) return true;
            __result = GetIcon();
            return false;
        }
    }

    [HarmonyPatch(typeof(RelicModel), "get_BigIcon")]
    internal static class BigIconPatch
    {
        private static bool Prefix(RelicModel __instance, ref Texture2D __result)
        {
            if (__instance is not DominionStone) return true;
            __result = GetIcon();
            return false;
        }
    }

    [HarmonyPatch(typeof(RelicModel), "get_HoverTip")]
    internal static class HoverPatch
    {
        private static bool Prefix(RelicModel __instance, ref HoverTip __result)
        {
            if (__instance is not DominionStone stone) return true;
            string text;
            if (stone.Owner?.RunState is RunState state && ArchitectWager.UpcomingElite(state) is { } elite)
            {
                var rule = (Act4MidbossDominion.Rule)ClassicMinibossPool.SeededIndexForPoint(state, elite.coord);
                text = Act4MidbossDominion.Describe(rule, state);
            }
            else if (stone.Owner?.RunState is RunState current &&
                     current.CurrentRoom is MegaCrit.Sts2.Core.Rooms.CombatRoom room &&
                     room.Encounter is ClassicMidbossEncounter)
            {
                var rule = room.Encounter switch
                {
                    Act4ChampEncounter => Act4MidbossDominion.Rule.Champ,
                    Act4CollectorEncounter => Act4MidbossDominion.Rule.Collector,
                    _ => Act4MidbossDominion.Rule.Automaton
                };
                text = Act4MidbossDominion.Describe(rule, current);
            }
            else
                text = ModLoc.T("The Dominion affects normal fights and the Act 4 midboss.", "统御规则影响第四幕普通战斗和中途首领。");
            __result = new HoverTip(Act4RewardEventBase.PlainText(ModLoc.T("Architect’s Decree", "建筑师的敕令")), text);
            return false;
        }
    }
}
