using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;

namespace Act4Placeholder;

// Preserve optional source labels while making this mod's ID readable.
[HarmonyPatch(typeof(NCreatureStateDisplay), "RefreshValues")]
internal static class ClassicBossNameplatePatch
{
    internal static string FriendlySource(string text) =>
        text.EndsWith("\nAct4FinalAscent", StringComparison.Ordinal)
            ? text[..^"Act4FinalAscent".Length] + "Act 4: Final Ascent"
            : text;

    [HarmonyPriority(Priority.Last)]
    private static void Postfix(Creature? ____creature, MegaLabel? ____nameplateLabel, Control? ____nameplateContainer)
    {
        var monster = ____creature?.Monster;
        if (monster == null || monster.GetType().Assembly != typeof(ClassicBossNameplatePatch).Assembly || ____nameplateLabel == null)
            return;

        string readable = FriendlySource(____nameplateLabel.Text);
        if (readable != ____nameplateLabel.Text)
            ____nameplateLabel.SetTextAutoSize(readable);

        if (monster is Act4Collector or ClassicEncoreBoss && ____nameplateContainer != null && !____nameplateContainer.HasMeta("act4_nameplate_offset"))
        {
            ____nameplateContainer.Position += new Vector2(0, monster is ClassicEncoreBoss ? 34 : 16);
            ____nameplateContainer.SetMeta("act4_nameplate_offset", true);
        }
    }
}
