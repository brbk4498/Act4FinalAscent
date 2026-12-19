using Godot;
using HarmonyLib;
using MegaCrit.sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NTopBarBossIcon), "RefreshBossIcon")]
internal static class ArchitectTopBarIconPatch
{
    internal static bool IsArchitectAct(IRunState? state) =>
        state?.CurrentActIndex == 3 &&
        state.Act?.BossEncounter?.Id.Entry == "ACT4_ARCHITECT_BOSS_ENCOUNTER";

    private static void Postfix(IRunState? ____runState, TextureRect? ____bossIcon, TextureRect? ____bossIconOutline)
    {
        if (!IsArchitectAct(____runState) || ____bossIcon == null)
            return;

        ClassicMinibossIcons.ApplyTextures(____bossIcon, ____bossIconOutline, "architect-boss.png");
        ____bossIcon.SelfModulate = Colors.White;
    }
}
