using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Act4Placeholder;

// Use the game's concrete BlitzActMap so its native proceed, top bar and save logic work.
internal static class BlitzAscentRoute
{
 // Follow saved topology rather than current-version row numbers. This also supports older routes.
 internal static int SupplyEventIndex(IRunState state)
 {
  int row = state.ActFloor - 1;
  if (state.GameMode != GameMode.Blitz)
   return row switch { 1 => 0, 5 => 1, 8 => 2, _ => -1 };
  if (state.Map is not BlitzActMap map) return -1;
  var events = map.GetMapPoints().Where(p => p.PointType == MapPointType.Unknown).Take(3).ToList();
  return events.FindIndex(p => p.coord.row == row);
 }
 internal static BlitzActMap Create(IRunState state)
 {
  var types = new[] { MapPointType.Unknown, MapPointType.Monster, MapPointType.Monster,
   MapPointType.Shop, MapPointType.Shop, MapPointType.Elite, MapPointType.Unknown,
   MapPointType.RestSite, MapPointType.Unknown };
  var points = new List<MapPoint>();
  var start = new MapPoint(3, 0) { PointType = MapPointType.Ancient, CanBeModified = false };
  var last = start;
  for (int i = 0; i < types.Length; i++)
  {
   var point = new MapPoint(3, i + 1) { PointType = types[i], CanBeModified = false };
   last.AddChildPoint(point);
   points.Add(point);
   last = point;
  }
  var boss = new MapPoint(3, types.Length + 1) { PointType = MapPointType.Boss, CanBeModified = false };
  last.AddChildPoint(boss);
  var saved = new SerializableActMap {
   GridWidth = 7, GridHeight = types.Length + 1,
   StartingPoint = SerializableMapPoint.FromMapPoint(start),
   BossPoint = SerializableMapPoint.FromMapPoint(boss),
   StartMapPointCoords = new List<MapCoord> { points[0].coord }
  };
  foreach (var point in points) saved.Points.Add(SerializableMapPoint.FromMapPoint(point));
  return new BlitzActMap(saved, state);
 }
}
