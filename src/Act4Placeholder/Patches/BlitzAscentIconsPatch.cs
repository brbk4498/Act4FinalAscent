using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NBlitzTopBarMapPoint), "UpdateIcon")]
internal static class BlitzAscentIconsPatch
{
 private static void Postfix(NBlitzTopBarMapPoint __instance)
 {
  var state = RunManager.Instance?.DebugOnlyGetState();
  var point = __instance.Point;
  var icon = __instance.GetNodeOrNull<TextureRect>("%Icon");
  var outline = __instance.GetNodeOrNull<TextureRect>("%Outline");
  if (icon == null) return;
  bool architect = AscentBalance.IsBlitzAscent(state) && ModSupport.IsAct4Placeholder(state) && point == state!.Map.BossMapPoint;
  ClassicMinibossIcons.ResizeTopBarIcon(icon,outline,architect);
  if (!AscentBalance.IsBlitzAscent(state) || !ModSupport.IsAct4Placeholder(state)) return;
  if(point.PointType==MapPointType.Elite) {
   ClassicMinibossIcons.Apply(state,point,icon,outline);
   return;
  }
  if (point.PointType == MapPointType.Unknown) {
   icon.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.IconPath(NNormalMapPoint.IconName(MapPointType.Unknown)));
   if (outline != null) outline.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.OutlinePath(NNormalMapPoint.IconName(MapPointType.Unknown)));
  } else if (point == state!.Map.BossMapPoint) {
   ClassicMinibossIcons.ApplyTextures(icon,outline,"architect-topbar.png");
   icon.SelfModulate = Colors.White;
  }
 }
}
