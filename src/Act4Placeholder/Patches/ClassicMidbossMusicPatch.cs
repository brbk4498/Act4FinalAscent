using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
internal static class ClassicMidbossMusicPatch
{
    private static void Prefix(IRunState runState)
    {
        if (runState.CurrentActIndex != 3 ||
            runState.CurrentRoom is not CombatRoom { Encounter: ClassicMidbossEncounter } ||
            NRunMusicController.Instance is not { } music)
            return;

        // Refresh the native act track and restart playback if a previous room left it silent.
        // CombatManager applies the elite music cue immediately after this hook.
        music.UpdateMusic();
        music.StopCustomMusic();
    }
}
