using System.Collections.Generic;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Act4Placeholder;

// Use the game's concrete BlitzActMap so its native proceed, top bar and save logic work.
internal static class BlitzAscentRoute
{
 internal static BlitzActMap Create(IRunState state)
 {
  var types = new[] { MapPointType.Unknown, MapPointType.Monster, MapPointType.Shop,
   MapPointType.Elite, MapPointType.Unknown, MapPointType.Shop,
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
  var boss = new MapPoint(3, 9) { PointType = MapPointType.Boss, CanBeModified = false };
  last.AddChildPoint(boss);
  var saved = new SerializableActMap {
   GridWidth = 7, GridHeight = 9,
   StartingPoint = SerializableMapPoint.FromMapPoint(start),
   BossPoint = SerializableMapPoint.FromMapPoint(boss),
   StartMapPointCoords = new List<MapCoord> { points[0].coord }
  };
  foreach (var point in points) saved.Points.Add(SerializableMapPoint.FromMapPoint(point));
  return new BlitzActMap(saved, state);
 }
}
