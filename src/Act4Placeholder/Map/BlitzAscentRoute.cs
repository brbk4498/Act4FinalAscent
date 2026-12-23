using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Act4Placeholder;

// Use the game's concrete BlitzActMap so its native proceed, top bar and save logic work.
internal static class BlitzAscentRoute
{
 // Legacy solo saves can still contain two shops before the elite.
 internal static MapPoint? LegacySoloRestSwapCandidate(RunState state)
 {
  if (state.GameMode != GameMode.Blitz || state.CurrentActIndex != 3 || state.Players.Count != 1 ||
      state.Map is not BlitzActMap map || state.CurrentMapCoord is not { } current)
   return null;

  var points = map.GetMapPoints();
  var elite = points.FirstOrDefault(point => point.coord.row > current.row && point.PointType == MapPointType.Elite);
  if (elite == null) return null;

  var shops = points.Where(point => point.coord.row > current.row && point.coord.row < elite.coord.row &&
   point.PointType == MapPointType.Shop).ToArray();
  return shops.Length >= 2 ? shops[^1] : null;
 }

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
 internal static BlitzActMap Create(RunState state)
 {
  var types = new List<MapPointType> { MapPointType.Unknown, MapPointType.Monster, MapPointType.Monster, MapPointType.Shop };
  types.AddRange([MapPointType.Elite, MapPointType.Unknown, MapPointType.RestSite, MapPointType.Unknown]);
  var points = new List<MapPoint>();
  var start = new MapPoint(3, 0) { PointType = MapPointType.Ancient, CanBeModified = false };
  var last = start;
  for (int i = 0; i < types.Count; i++)
  {
   var point = new MapPoint(3, i + 1) { PointType = types[i], CanBeModified = false };
   last.AddChildPoint(point);
   points.Add(point);
   last = point;
  }
  var boss = new MapPoint(3, types.Count + 1) { PointType = MapPointType.Boss, CanBeModified = false };
  last.AddChildPoint(boss);
  var saved = new SerializableActMap {
   GridWidth = 7, GridHeight = types.Count + 1,
   StartingPoint = SerializableMapPoint.FromMapPoint(start),
   BossPoint = SerializableMapPoint.FromMapPoint(boss),
   StartMapPointCoords = new List<MapCoord> { points[0].coord }
  };
  foreach (var point in points) saved.Points.Add(SerializableMapPoint.FromMapPoint(point));
  return new BlitzActMap(saved, state);
 }
}
