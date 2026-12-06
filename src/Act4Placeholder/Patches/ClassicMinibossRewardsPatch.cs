using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Blitz;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

// Generate native elite rewards so the potion roll and encounter card hooks apply.
// The Act 4 Blitz reward patch adds the second relic afterward.
[HarmonyPatch(typeof(BlitzRunModel),nameof(BlitzRunModel.TryReplaceDefaultRoomRewards))]
internal static class ClassicMinibossRewardsPatch
{
    internal static bool Applies(int actIndex,EncounterModel? encounter)=>actIndex==3 && ClassicMinibossPool.IsMiniboss(encounter);
    internal static bool IsRareCardReward(int actIndex,EncounterModel? encounter,CardCreationSource source)=>
        Applies(actIndex,encounter) && source==CardCreationSource.Encounter;
    internal static CardCreationOptions RareOptions(CardCreationOptions options)=>options.WithRarityOdds(CardRarityOddsType.BossEncounter);

    private static bool Prefix(Player player,AbstractRoom room,ref bool __result)
    {
        if(room is not CombatRoom combat || !Applies(player.RunState.CurrentActIndex,combat.Encounter))return true;
        __result=false;return false;
    }
}
