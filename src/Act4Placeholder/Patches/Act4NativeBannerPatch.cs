using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.addons.mega_text;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NActBanner), nameof(NActBanner._Ready))]
internal static class Act4NativeBannerPatch
{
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

    private static void Postfix(int ____actIndex, ActModel ____act, MegaLabel ____actName)
    {
        if (____actIndex == 3 && (____act is Act4PlaceholderMapTemplate ||
            ____act.BossEncounter?.Id.Entry == ModSupport.ArchitectBossEncounterId))
        {
            ____actName.SetTextAutoSize(ModLoc.T("The Final Ascent", "最终攀登"));
        }
    }
}
