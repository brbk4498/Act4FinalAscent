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
  var patch = mod.GetType("Act4Placeholder.HookModifyGeneratedMapPatch")!.GetMethod("Postfix",BindingFlags.Static|BindingFlags.NonPublic)!;
  var currentAct = typeof(RunState).GetField("_currentActIndex", BindingFlags.Instance|BindingFlags.NonPublic)!;
  for (int index = 0; index < 3; index++) {
   currentAct.SetValue(state,index);
   var original = new BlitzActMap(state);
   var untouched = new object[]{state,index,original};
   patch.Invoke(null,untouched);
   Check(ReferenceEquals(untouched[2], original) && original.GetMapPoints().Skip(1).Take(6).Select(p=>p.PointType).SequenceEqual(BlitzActMap.pointTypes), "Normal Blitz act " + (index+1) + " map stays unchanged");
  }
  currentAct.SetValue(state,3);
  var args = new object[]{state,3,new BlitzActMap(state)};
  patch.Invoke(null,args);
  var map = (BlitzActMap)args[2];
  var expected = new[] {MapPointType.Ancient, MapPointType.Unknown, MapPointType.Monster,
    MapPointType.Shop, MapPointType.Elite, MapPointType.Unknown, MapPointType.Shop,
    MapPointType.RestSite, MapPointType.Unknown, MapPointType.Boss};
  Check(map.GetMapPoints().Select(p=>p.PointType).SequenceEqual(expected), "Blitz Ascent contains supplies, two shops, elite, rest and final boss in order");
  Check(map.GetMapPoints().Count(p=>p.PointType == MapPointType.Shop) == 2, "Two shops are available only in Ascent");
  Check(map.GetMapPoints().Last() == map.BossMapPoint, "Blitz route terminates at its boss");
  var saved=SerializableActMap.FromActMap(map);
  var reloaded = new BlitzActMap(saved,state);
  Check(reloaded.GetMapPoints().Select(p=>p.PointType).SequenceEqual(expected), "Extended Blitz route survives save/reload");
  Check(reloaded.GetMapPoints().Select(p=>p.coord).SequenceEqual(map.GetMapPoints().Select(p=>p.coord)), "Supply-event row coordinates survive save/reload");
  var balance = mod.GetType("Act4Placeholder.AscentBalance")!;
  var scope = balance.GetMethod("IsBlitzAscent",BindingFlags.Static|BindingFlags.NonPublic)!;
  var tough = balance.GetMethod("HasToughEnemies",BindingFlags.Static|BindingFlags.NonPublic)!;
  var deadly = balance.GetMethod("HasDeadlyEnemies",BindingFlags.Static|BindingFlags.NonPublic)!;
  foreach (var mode in new[]{GameMode.Blitz,GameMode.Standard}) {
   typeof(RunState).GetProperty("GameMode")!.SetValue(state,mode);
   for(int index=0;index<4;index++) {
    currentAct.SetValue(state,index);
    Check((bool)scope.Invoke(null,new object[]{state})! == (mode==GameMode.Blitz && index==3), "Balance scope: " + mode + " act " + (index+1));
   }
   for(int level=0;level <= (mode==GameMode.Blitz ? 5 : 10);level++) {
    typeof(RunState).GetProperty("AscensionLevel")!.SetValue(state,level);
    Check((bool)tough.Invoke(null,new object[]{state})! == (level >= (mode==GameMode.Blitz ? 3 : 8)) &&
     (bool)deadly.Invoke(null,new object[]{state})! == (level >= (mode==GameMode.Blitz ? 4 : 9)), "Ascent ascension mapping: " + mode + " " + level);
   }
  }
  var command=(MegaCrit.Sts2.Core.DevConsole.ConsoleCommands.AbstractConsoleCmd)Activator.CreateInstance(mod.GetType("Act4Placeholder.AscentTestConsoleCmd")!)!;
  Check(!command.Process(null,Array.Empty<string>()).success && !command.Process(null,new[]{"invalid"}).success,
   "Test shortcuts reject missing or invalid targets without changing a run");
  var support=mod.GetType("Act4Placeholder.ModSupport")!;
  var snapshot=support.GetMethod("CreateRunHistoryFromSerializable",BindingFlags.Static|BindingFlags.NonPublic)!;
  var run=new SerializableRun {GameMode=GameMode.Blitz};
  var history=(RunHistory)snapshot.Invoke(null,new object[]{run,true,false})!;
  Check(history.GameMode==GameMode.Blitz,"Act 3 history snapshots preserve Blitz mode");
  var label=mod.GetType("Act4Placeholder.SingleplayerRunSlotsPatches")!.GetMethod("GetRunTypeLabel",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((string)label.Invoke(null,new object[]{run})! == "Blitz Run","Saved Blitz runs are labelled correctly");
 }
}
