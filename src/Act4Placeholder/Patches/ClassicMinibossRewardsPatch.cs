using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Blitz;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

// The original Act 4 elite payout: one native relic, a potion roll and a card
// choice. Let RewardsSet generate that payout instead of Blitz's two-relic one.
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
