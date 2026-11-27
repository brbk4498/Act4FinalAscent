using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

// Native-sized, two-tone boss portrait; generated once, without replacing base-game assets.
internal static class ArchitectMapPortrait
{
 private static Texture2D? _texture;
 internal static Texture2D Texture {
  get {
   if (_texture != null) return _texture;
   var image = new Image();
   image.LoadSvgFromString("<svg xmlns='http://www.w3.org/2000/svg' width='96' height='96' viewBox='0 0 96 96'><path fill='#231e22' stroke='#453b35' stroke-width='5' stroke-linejoin='round' d='M21 25L15 9 36 18 48 5 60 18 81 9 75 25 84 48 76 73 61 88 35 88 20 73 12 48Z'/><path fill='#b7a28b' d='M26 29L39 24 48 13 57 24 70 29 65 43 70 62 59 77 48 84 37 77 26 62 31 43Z'/><path fill='#392a2c' d='M31 40L45 47 39 54 29 49ZM65 40L51 47 57 54 67 49ZM48 48L40 64 48 72 56 64ZM35 65L41 76 48 80 55 76 61 65 54 69 48 75 42 69Z'/><path fill='none' stroke='#e2ccb1' stroke-width='4' stroke-linecap='round' d='M25 24L36 30M71 24L60 30M48 16V32'/></svg>");
   _texture = ImageTexture.CreateFromImage(image);
   return _texture;
  }
 }
}

[HarmonyPatch(typeof(NBlitzTopBarMapPoint), "UpdateIcon")]
internal static class BlitzAscentIconsPatch
{
 private static void Postfix(NBlitzTopBarMapPoint __instance)
 {
  var state = RunManager.Instance?.DebugOnlyGetState();
  if (!AscentBalance.IsBlitzAscent(state) || !ModSupport.IsAct4Placeholder(state)) return;
  var point = __instance.Point;
  var icon = __instance.GetNodeOrNull<TextureRect>("%Icon");
  var outline = __instance.GetNodeOrNull<TextureRect>("%Outline");
  if (icon == null) return;
  if (point.PointType == MapPointType.Unknown) {
   icon.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.IconPath(NNormalMapPoint.IconName(MapPointType.Unknown)));
   if (outline != null) outline.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.OutlinePath(NNormalMapPoint.IconName(MapPointType.Unknown)));
  } else if (point == state!.Map.BossMapPoint) {
   icon.Texture = ArchitectMapPortrait.Texture;
   if (outline != null) outline.Texture = null;
  }
 }
}
