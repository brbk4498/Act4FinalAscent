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
        (AscentBalance.OwnsAct(state, 3) ||
         state.Act?.BossEncounter?.Id.Entry == "ACT4_ARCHITECT_BOSS_ENCOUNTER");

    private static void Postfix(IRunState? ____runState, TextureRect? ____bossIcon, TextureRect? ____bossIconOutline)
    {
        if (____bossIcon == null)
            return;

        ClassicMinibossIcons.ResizeTopBarIcon(____bossIcon, ____bossIconOutline, IsArchitectAct(____runState));
        if (!IsArchitectAct(____runState)) return;

        ClassicMinibossIcons.ApplyTextures(____bossIcon, ____bossIconOutline, "architect-topbar.png");
        ____bossIcon.SelfModulate = Colors.White;
    }
}

// Native calls can bypass a patch on RefreshBossIcon when the method is inlined.
// Reapply on room entry and initialization, after the top bar has its current state.
[HarmonyPatch(typeof(NTopBarBossIcon), "OnRoomEntered")]
internal static class ArchitectTopBarRoomPatch
{
    private static void Postfix(IRunState? ____runState, TextureRect? ____bossIcon, TextureRect? ____bossIconOutline)
    {
        if (____bossIcon == null) return;
        ClassicMinibossIcons.ResizeTopBarIcon(____bossIcon, ____bossIconOutline, ArchitectTopBarIconPatch.IsArchitectAct(____runState));
        if (ArchitectTopBarIconPatch.IsArchitectAct(____runState))
            ClassicMinibossIcons.ApplyTextures(____bossIcon, ____bossIconOutline, "architect-topbar.png");
    }
}

[HarmonyPatch(typeof(NTopBarBossIcon), nameof(NTopBarBossIcon.Initialize))]
internal static class ArchitectTopBarInitializePatch
{
    private static void Postfix(IRunState runState, TextureRect? ____bossIcon, TextureRect? ____bossIconOutline)
    {
        if (____bossIcon == null) return;
        ClassicMinibossIcons.ResizeTopBarIcon(____bossIcon, ____bossIconOutline, ArchitectTopBarIconPatch.IsArchitectAct(runState));
        if (ArchitectTopBarIconPatch.IsArchitectAct(runState))
            ClassicMinibossIcons.ApplyTextures(____bossIcon, ____bossIconOutline, "architect-topbar.png");
    }
}
