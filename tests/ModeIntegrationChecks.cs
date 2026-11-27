using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

internal static class ModeIntegrationChecks
{
 static string gameDir = "";
 static int Main(string[] args)
 {
  gameDir = args[0];
  AssemblyLoadContext.Default.Resolving += (_, name) => {
   var path = Path.Combine(gameDir, name.Name + ".dll");
   return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
  };
  try { Run(args[1]); return 0; }
  catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
 }
 static void Check(bool condition, string message) { if(!condition) throw new Exception(message); Console.WriteLine("PASS " + message); }
 static void Run(string modPath)
 {
  var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(modPath));
  var state = (RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
  var act = (Glory)RuntimeHelpers.GetUninitializedObject(typeof(Glory));
  typeof(ActModel).GetField("_rooms", BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(act, new RoomSet());
  typeof(RunState).GetField("<Acts>k__BackingField", BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(state, new ActModel[]{act,act,act,act});
  typeof(RunState).GetProperty("GameMode")!.SetValue(state, GameMode.Blitz);
  typeof(RunState).GetField("_currentActIndex", BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(state, 3);
  var map = new BlitzActMap(state);
  var patch = mod.GetType("Act4Placeholder.HookModifyGeneratedMapPatch")!.GetMethod("Postfix",BindingFlags.Static|BindingFlags.NonPublic)!;
  var args = new object[]{state,3,map};
  patch.Invoke(null,args);
  Check(ReferenceEquals(args[2],map), "Blitz retains its native BlitzActMap");
  Check(map.GetMapPoints().Count == BlitzActMap.pointTypes.Length + 2, "Blitz route includes its native start, six stops, and boss");
  Check(map.GetMapPoints().Skip(1).Take(6).Select(p=>p.PointType).SequenceEqual(BlitzActMap.pointTypes), "Blitz keeps native combat, merchant, elite, treasure, and rest ordering");
  Check(map.GetMapPoints().Last() == map.BossMapPoint, "Blitz route terminates at its boss");
  var saved=SerializableActMap.FromActMap(map);
  var reloaded = new BlitzActMap(saved,state);
  Check(reloaded.GetMapPoints().Select(p=>p.PointType).SequenceEqual(map.GetMapPoints().Select(p=>p.PointType)), "Saved Blitz routes reload without switching map type");
  var support=mod.GetType("Act4Placeholder.ModSupport")!;
  var snapshot=support.GetMethod("CreateRunHistoryFromSerializable",BindingFlags.Static|BindingFlags.NonPublic)!;
  var run=new SerializableRun {GameMode=GameMode.Blitz};
  var history=(RunHistory)snapshot.Invoke(null,new object[]{run,true,false})!;
  Check(history.GameMode==GameMode.Blitz,"Act 3 history snapshots preserve Blitz mode");
  var label=mod.GetType("Act4Placeholder.SingleplayerRunSlotsPatches")!.GetMethod("GetRunTypeLabel",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((string)label.Invoke(null,new object[]{run})! == "Blitz Run","Saved Blitz runs are labelled correctly");
 }
}
