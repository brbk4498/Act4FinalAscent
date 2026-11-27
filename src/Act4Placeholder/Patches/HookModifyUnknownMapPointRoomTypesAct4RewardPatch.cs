//=============================================================================
// HookModifyUnknownMapPointRoomTypesAct4RewardPatch.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Patches Hook.ModifyUnknownMapPointRoomTypes to mark Act 4 map rows 1 and 5 as event-only rooms, ensuring those nodes always resolve to the Act 4 reward events.
// ZH: 补丁修改Hook.ModifyUnknownMapPointRoomTypes，将第四幕地图第1行和第5行的未知房间强制设为纯事件房间，确保其始终指向第四幕奖励事件。
//=============================================================================
using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

[HarmonyPatch(typeof(Hook), "ModifyUnknownMapPointRoomTypes")]
internal static class HookModifyUnknownMapPointRoomTypesAct4RewardPatch
{
	private static void Postfix(IRunState runState, ref IReadOnlySet<RoomType> __result)
	{
		if (runState is RunState state && ModSupport.IsAct4Placeholder(state)
			&& BlitzAscentRoute.SupplyEventIndex(state) >= 0)
			__result = new HashSet<RoomType> { RoomType.Event };
	}
}
