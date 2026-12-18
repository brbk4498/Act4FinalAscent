//=============================================================================
// NBossMapPointReadyPatch.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Patches NBossMapPoint._Ready to offset the Architect boss icon's sprite container position when the custom Act 4 architect icon texture is detected on the map.
// ZH: 补丁修改NBossMapPoint._Ready，当检测到地图上使用自定义建筑师图标时，微调Boss地图节点的精灵容器位置。
//=============================================================================
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NBossMapPoint), "_Ready")]
internal static class NBossMapPointReadyPatch
{
	private const string ArchitectBossEncounterId = "ACT4_ARCHITECT_BOSS_ENCOUNTER";

	private static readonly AccessTools.FieldRef<NBossMapPoint, IRunState> RunStateField = AccessTools.FieldRefAccess<NBossMapPoint, IRunState>("_runState");

	internal static bool IsArchitectPoint(NBossMapPoint point)
	{
		IRunState? runState = RunStateField(point);
		return runState?.CurrentActIndex == 3 &&
			runState.Act?.BossEncounter?.Id.Entry == ArchitectBossEncounterId &&
			point.Point == runState.Map.BossMapPoint;
	}

	private static void Postfix(NBossMapPoint __instance)
	{
		if (!IsArchitectPoint(__instance))
			return;

		TextureRect placeholderImage = __instance.GetNodeOrNull<TextureRect>("%PlaceholderImage");
		TextureRect placeholderOutline = __instance.GetNodeOrNull<TextureRect>("%PlaceholderOutline");
		if (placeholderImage == null || placeholderOutline == null)
		{
			return;
		}
		ClassicMinibossIcons.ApplyTextures(placeholderImage,placeholderOutline,"architect-boss.png");
	}
}

[HarmonyPatch(typeof(NBossMapPoint), "RefreshColorInstantly")]
internal static class ArchitectMapIconColorPatch
{
	private static void Postfix(NBossMapPoint __instance)
	{
		if (!NBossMapPointReadyPatch.IsArchitectPoint(__instance) ||
			__instance.GetNodeOrNull<TextureRect>("%PlaceholderImage") is not { Visible: true } icon)
			return;

		// The original tint is designed for a monochrome silhouette, not full-color artwork.
		icon.SelfModulate = __instance.State == MapPointState.Untravelable
			? new Color(0.75f, 0.75f, 0.75f)
			: Colors.White;
	}
}
