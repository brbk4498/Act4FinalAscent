//=============================================================================
// ImageHelperRoomIconPatch.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Patches ImageHelper.GetRoomIconPath and GetRoomIconOutlinePath to return custom icon and outline image paths for the Architect boss encounter map node.
// ZH: 补丁修改ImageHelper.GetRoomIconPath和GetRoomIconOutlinePath，为建筑师Boss遭遇地图节点返回自定义图标和描边图像路径。
//=============================================================================
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace Act4Placeholder;

[HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.MapNodeAssetPaths), MethodType.Getter)]
internal static class ArchitectMapAssetsPatch
{
	internal const string HistoryIcon = "res://images/ui/run_history/act4_architect_boss_encounter.png";
	internal const string HistoryOutline = "res://images/ui/run_history/act4_architect_boss_encounter_outline.png";

	private static void Postfix(EncounterModel __instance, ref IEnumerable<string> __result)
	{
		if (__instance is Act4ArchitectBossEncounter)
			__result = __result.Append(HistoryIcon).Append(HistoryOutline);
	}
}

[HarmonyPatch(typeof(ImageHelper), nameof(ImageHelper.GetRoomIconPath))]
internal static class ImageHelperGetRoomIconPathPatch
{
	private static bool Prefix(MapPointType mapPointType, RoomType roomType, ModelId? modelId, ref string? __result)
	{
		if (modelId != null && modelId.Entry == "ACT4_ARCHITECT_BOSS_ENCOUNTER")
		{
			__result = ArchitectMapAssetsPatch.HistoryIcon;
			return false;
		}
		return true;
	}
}

[HarmonyPatch(typeof(ImageHelper), nameof(ImageHelper.GetRoomIconOutlinePath))]
internal static class ImageHelperGetRoomIconOutlinePathPatch
{
	private static bool Prefix(MapPointType mapPointType, RoomType roomType, ModelId? modelId, ref string? __result)
	{
		if (modelId != null && modelId.Entry == "ACT4_ARCHITECT_BOSS_ENCOUNTER")
		{
			__result = ArchitectMapAssetsPatch.HistoryOutline;
			return false;
		}
		return true;
	}
}
