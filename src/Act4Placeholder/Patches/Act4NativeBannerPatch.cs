using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.addons.mega_text;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NActBanner), nameof(NActBanner._Ready))]
internal static class Act4NativeBannerPatch
{
    internal const string VictoryBannerMeta = "final_ascent_victory_banner";

    internal static void EnsureTitle()
    {
        LocTable? table = LocManager.Instance?.GetTable("acts");
        if (table != null && !table.HasEntry("ACT4_PLACEHOLDER_MAP_TEMPLATE.title"))
        {
            table.MergeWith(new Dictionary<string, string>
            {
                ["ACT4_PLACEHOLDER_MAP_TEMPLATE.title"] = ModLoc.T("The Final Ascent", "最终攀登")
            });
        }
    }

    private static void Prefix() => EnsureTitle();

    private static void Postfix(NActBanner __instance, int ____actIndex, ActModel ____act,
        MegaLabel ____actName, MegaLabel ____actNumber)
    {
        if (__instance.HasMeta(VictoryBannerMeta))
        {
            ____actNumber.Hide();
            ____actName.SetTextAutoSize("THE ARCHITECT FALLS");
            return;
        }

        if (____actIndex == 3 && (____act is Act4PlaceholderMapTemplate ||
            ____act.BossEncounter?.Id.Entry == ModSupport.ArchitectBossEncounterId))
        {
            ____actName.SetTextAutoSize(ModLoc.T("The Final Ascent", "最终攀登"));
        }
    }
}
