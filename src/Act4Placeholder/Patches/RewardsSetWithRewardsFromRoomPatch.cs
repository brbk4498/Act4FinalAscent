//=============================================================================
// RewardsSetWithRewardsFromRoomPatch.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Patches RewardsSet.WithRewardsFromRoom to append gold rewards to Act 4 non-boss combat rooms: 55-90 gold for normal fights and 110-160 gold for elite fights.
// ZH: 补丁修改RewardsSet.WithRewardsFromRoom，在第四幕非Boss战斗奖励中追加金币：普通战55-90金，精英战110-160金。
//=============================================================================
using System;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

[HarmonyPatch(typeof(RewardsSet), "WithRewardsFromRoom")]
internal static class RewardsSetWithRewardsFromRoomPatch
{
	private static void Postfix(RewardsSet __instance, AbstractRoom room)
	{
		ArchitectFinalRewardsPatch.RemoveCardRewards(__instance, room);
		IRunState runState = __instance.Player.RunState;
		RunState? val = runState as RunState;
		if (AscentBalance.IsBlitzAscent(val))
		{
			if (room is CombatRoom combat && ClassicMinibossRewardsPatch.Applies(val!.CurrentActIndex, combat.Encounter))
				__instance.Rewards.Add(new RelicReward(__instance.Player));
			__instance.Rewards.RemoveAll(reward => reward is GoldReward);
		}
		else if (val != null && ModSupport.IsAct4Placeholder(val) && room is CombatRoom && (int)room.RoomType != 3)
		{
			RoomType roomType = room.RoomType;
			ValueTuple<int, int> val2 = (((int)roomType == 1) ? new ValueTuple<int, int>(55, 90) : (((int)roomType != 2) ? new ValueTuple<int, int>(0, 0) : new ValueTuple<int, int>(110, 160)));
			ValueTuple<int, int> val3 = val2;
			if (val3.Item1 > 0)
			{
				__instance.Rewards.Add((Reward)new GoldReward(val3.Item1, val3.Item2, __instance.Player, false));
			}
		}

		if (val == null || room is not CombatRoom { IsPreFinished: true } wagerRoom)
			return;

		int wagerBonus = ArchitectWager.AcceptedHpBonus(val, wagerRoom);
		if (wagerBonus == 0)
			return;
		if (wagerBonus is ArchitectWager.CurrentHpBonusPercent or ArchitectWager.LegacyRareRelicHpBonusPercent)
			__instance.Rewards.Add(new RelicReward(RelicRarity.Rare, __instance.Player));
		if (wagerBonus != ArchitectWager.CurrentHpBonusPercent && __instance.Player.Deck.Cards.Any(card => card.IsUpgradable))
			__instance.Rewards.Add(new CardUpgradeReward(__instance.Player));
	}
}

// Apply after reward hooks too: modifiers and relics may append card rewards during generation.
[HarmonyPatch(typeof(RewardsSet), nameof(RewardsSet.GenerateWithoutOffering))]
internal static class ArchitectFinalRewardsPatch
{
	internal static void RemoveCardRewards(RewardsSet rewards, AbstractRoom? room)
	{
		FilterRewards(rewards.Rewards, (room as CombatRoom)?.Encounter);
	}
	internal static void FilterRewards(System.Collections.Generic.List<Reward> rewards, MegaCrit.Sts2.Core.Models.EncounterModel? encounter)
	{
		if (encounter is Act4ArchitectBossEncounter) rewards.RemoveAll(reward => reward is CardReward);
	}
	private static void Postfix(RewardsSet __instance, ref Task __result)
	{
		__result = AfterGeneration(__instance, __result);
	}
	private static async Task AfterGeneration(RewardsSet rewards, Task generation)
	{
		await generation;
		RemoveCardRewards(rewards, rewards.Room);
		if (AscentBalance.IsBlitzAscent(rewards.Player.RunState as RunState))
			rewards.Rewards.RemoveAll(reward=>reward is GoldReward);
	}
}
