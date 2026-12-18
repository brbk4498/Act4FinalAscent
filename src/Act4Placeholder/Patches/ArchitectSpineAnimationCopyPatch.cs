using HarmonyLib;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NSpineSpriteCopier), "OnAnimationStart")]
internal static class ArchitectSpineAnimationCopyPatch
{
    private static bool Prefix(MegaSprite? ____selfSpineSprite, MegaSprite? ____targetSpineSprite)
    {
        if (RunManager.Instance?.DebugOnlyGetState()?.CurrentRoom is not CombatRoom
            { Encounter: Act4ArchitectBossEncounter })
            return true;

        // A skin can swap the source skeleton after the copy is created. The copy still
        // uses the old skeleton, which may not have the newly selected animation.
        var animation = ____targetSpineSprite?.TryGetAnimationState()?.GetCurrentAnimationName();
        return !string.IsNullOrEmpty(animation) && ____selfSpineSprite?.HasAnimation(animation) == true;
    }
}
