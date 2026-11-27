using System.Collections.Generic;
using HarmonyLib;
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
  AuditPatchTargets(mod);
  AuditReconnectTrailer(mod);
  AuditProgressBackup(mod);
    var initializer=mod.GetType("Act4Placeholder.ModEntry")!.GetMethod("Init",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)!;
  var bytes=initializer.GetMethodBody()!.GetILAsByteArray()!;
  var iconType=mod.GetType("Act4Placeholder.BlitzAscentIconsPatch")!;
  bool registered=false;
  for(int i=0;i<bytes.Length-4;i++) if(bytes[i]==0xd0) {
   try { if(initializer.Module.ResolveType(BitConverter.ToInt32(bytes,i+1))==iconType)registered=true; } catch(ArgumentException){} catch(BadImageFormatException){}
  }
  Check(registered,"Blitz icon patch is referenced by the explicit runtime initializer");
  var state = (RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
  var historyFor=mod.GetType("Act4Placeholder.Act4RewardEventBase")!.GetMethod("OfferHistoryFor",BindingFlags.Static|BindingFlags.NonPublic)!;
  var offerHistory=(HashSet<string>)historyFor.Invoke(null,new object[]{state,"same-seed:same-player"})!;
  offerHistory.Add("chosen-relic");
  var repeated=(HashSet<string>)historyFor.Invoke(null,new object[]{state,"same-seed:same-player"})!;
  var newRun=(RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
  var separate=(HashSet<string>)historyFor.Invoke(null,new object[]{newRun,"same-seed:same-player"})!;
  Check(ReferenceEquals(offerHistory,repeated) && repeated.Contains("chosen-relic"),"Supply choice history is retained within one run");
  Check(separate.Count==0 && !ReferenceEquals(offerHistory,separate),"Replaying the same seed cannot inherit old supply choices");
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
  state.Map = map;
  var expected = new[] {MapPointType.Ancient, MapPointType.Unknown, MapPointType.Monster,
    MapPointType.Monster, MapPointType.Shop, MapPointType.Shop, MapPointType.Elite, MapPointType.Unknown,
    MapPointType.RestSite, MapPointType.Unknown, MapPointType.Boss};
  Check(map.GetMapPoints().Select(p=>p.PointType).SequenceEqual(expected), "Blitz Ascent contains supplies, two shops, elite, rest and final boss in order");
  Check(map.GetMapPoints().Count(p=>p.PointType == MapPointType.Shop) == 2, "Two shops are available only in Ascent");
  Check(map.GetMapPoints().Last() == map.BossMapPoint, "Blitz route terminates at its boss");
  Check(map.GetMapPoints().TakeWhile(p=>p.PointType!=MapPointType.Elite).Count(p=>p.PointType==MapPointType.Shop)==2,"Both Blitz shops precede the first elite");
  Check(map.GetMapPoints().Count(p=>p.PointType==MapPointType.Monster)==2,"Both normal fights exist in the Blitz route");
  var unknownPatch=mod.GetType("Act4Placeholder.HookModifyUnknownMapPointRoomTypesAct4RewardPatch")!.GetMethod("Postfix",BindingFlags.Static|BindingFlags.NonPublic)!;
  foreach(int row in new[]{1,7,9}) {
   state.ActFloor=row+1;
   var unknownArgs=new object[]{state,new HashSet<MegaCrit.Sts2.Core.Rooms.RoomType>()};
   unknownPatch.Invoke(null,unknownArgs);
   Check(((IReadOnlySet<MegaCrit.Sts2.Core.Rooms.RoomType>)unknownArgs[1]).SetEquals(new[]{MegaCrit.Sts2.Core.Rooms.RoomType.Event}),"Incoming Blitz event resolves by act floor at row "+row);
  }
  var restFilter=mod.GetType("Act4Placeholder.Act4RewardEventBase")!.GetMethod("IsRestSiteRelic",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((bool)restFilter.Invoke(null,new object[]{"MeatCleaver"})! && !(bool)restFilter.Invoke(null,new object[]{"MusicBox"})!,"Blitz supply filter rejects rest-site relics while keeping combat relics");
  var economic=mod.GetType("Act4Placeholder.Act4RewardEventBase")!.GetMethod("IsGoldRelic",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((bool)economic.Invoke(null,new object[]{"TheCourier"})! && (bool)economic.Invoke(null,new object[]{"OldCoin"})! && !(bool)economic.Invoke(null,new object[]{"MusicBox"})!,"Gold-only relic filter excludes Courier and Old Coin, keeps combat relics");

  var saved=SerializableActMap.FromActMap(map);
  var reloaded = new BlitzActMap(saved,state);
  Check(reloaded.GetMapPoints().Select(p=>p.PointType).SequenceEqual(expected), "Extended Blitz route survives save/reload");
  Check(reloaded.GetMapPoints().Select(p=>p.coord).SequenceEqual(map.GetMapPoints().Select(p=>p.coord)), "Supply-event row coordinates survive save/reload");
  var eventIndex=mod.GetType("Act4Placeholder.BlitzAscentRoute")!.GetMethod("SupplyEventIndex",BindingFlags.Static|BindingFlags.NonPublic)!;
  var legacyTypes=new[]{MapPointType.Ancient,MapPointType.Unknown,MapPointType.Monster,MapPointType.Shop,MapPointType.Elite,MapPointType.Unknown,MapPointType.Shop,MapPointType.RestSite,MapPointType.Unknown,MapPointType.Boss};
  var legacyPoints=legacyTypes.Select((t,i)=>new MapPoint(3,i){PointType=t}).ToArray();
  for(int i=0;i<legacyPoints.Length-1;i++)legacyPoints[i].AddChildPoint(legacyPoints[i+1]);
  var oldSave=new SerializableActMap {GridWidth=7,GridHeight=9,StartingPoint=SerializableMapPoint.FromMapPoint(legacyPoints[0]),BossPoint=SerializableMapPoint.FromMapPoint(legacyPoints[^1]),StartMapPointCoords=new List<MapCoord>{legacyPoints[1].coord}};
  foreach(var point in legacyPoints.Skip(1).SkipLast(1))oldSave.Points.Add(SerializableMapPoint.FromMapPoint(point));
  state.Map=new BlitzActMap(oldSave,state);
  foreach(var pair in new[]{(1,0),(5,1),(8,2),(4,-1)}) {
   state.ActFloor=pair.Item1+1;
   Check((int)eventIndex.Invoke(null,new object[]{state})! == pair.Item2,"Legacy saved Blitz event identity at row "+pair.Item1);
  }
  state.Map=map;
  AuditLogger(mod);
  var balance = mod.GetType("Act4Placeholder.AscentBalance")!;
  var phase=balance.GetMethod("PhaseHpMultiplier",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((decimal)phase.Invoke(null,new object[]{state,4,4.5m})! == 2.5m,"Blitz fourth phase uses reduced HP scaling");
  typeof(RunState).GetProperty("GameMode")!.SetValue(state,GameMode.Standard);
  Check((decimal)phase.Invoke(null,new object[]{state,4,4.5m})! == 4.5m,"Standard fourth-phase HP remains unchanged");
  typeof(RunState).GetProperty("GameMode")!.SetValue(state,GameMode.Blitz);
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
  var missingSnapshotArgs=new object?[]{null,null};
  var trySnapshot=support.GetMethod("TryGetAct3Snapshot",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check(!(bool)trySnapshot.Invoke(null,missingSnapshotArgs)! && missingSnapshotArgs[1]==null,"Missing run history returns no snapshot safely");
  var slotsType=mod.GetType("Act4Placeholder.SingleplayerRunSlotsPatches")!;
  var slotType=slotsType.GetNestedType("RunSlotEntry",BindingFlags.NonPublic)!;
  var emptySlots=Activator.CreateInstance(typeof(List<>).MakeGenericType(slotType))!;
  var preferred=slotsType.GetMethod("GetPreferredSlot",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check(preferred.Invoke(null,new object[]{emptySlots,"unused-empty-profile"})==null,"Empty save-slot list has no preferred slot without throwing");
  var snapshot=support.GetMethod("CreateRunHistoryFromSerializable",BindingFlags.Static|BindingFlags.NonPublic)!;
  var run=new SerializableRun {GameMode=GameMode.Blitz};
  var history=(RunHistory)snapshot.Invoke(null,new object[]{run,true,false})!;
  Check(history.GameMode==GameMode.Blitz,"Act 3 history snapshots preserve Blitz mode");
  var label=mod.GetType("Act4Placeholder.SingleplayerRunSlotsPatches")!.GetMethod("GetRunTypeLabel",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((string)label.Invoke(null,new object[]{run})! == "Blitz Run","Saved Blitz runs are labelled correctly");
 }

 static void AuditPatchTargets(Assembly mod)
 {
  var resolver=typeof(Harmony).Assembly.GetType("HarmonyLib.PatchTools")!.GetMethod("GetOriginalMethod",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)!;
  int resolved=0;
  foreach(var type in mod.GetTypes()) {
   var attributes=type.GetCustomAttributes(typeof(HarmonyPatch),false).Cast<HarmonyPatch>().ToArray();
   if(attributes.Length==0)continue;
   var info=HarmonyMethod.Merge(attributes.Select(a=>a.info).ToList());
   info.methodType ??= MethodType.Normal;
   if(info.declaringType==null || info.methodName==null) {
    var custom=type.GetMethod("TargetMethod",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
    if(custom!=null) {Check(custom.Invoke(null,null) is MethodBase,"Custom Harmony target resolves: "+type.Name);resolved++;}
    continue;
   }
   try {
    var target=(MethodBase?)resolver.Invoke(null,new object[]{info});
    Check(target!=null,"Harmony target resolves: "+type.Name);
    resolved++;
   } catch(TargetInvocationException ex) { throw new Exception("Harmony target failed: "+type.FullName,ex.InnerException); }
  }
  Check(resolved>40,"Broad Harmony target audit covers the installed game API");
 }

 static void AuditLogger(Assembly mod)
 {
  var logger=mod.GetType("Act4Placeholder.Act4Logger")!;
  var flags=BindingFlags.Static|BindingFlags.NonPublic;
  var pathField=logger.GetField("_logPath",flags)!;
  var sourceField=logger.GetField("_godotLogPath",flags)!;
  var offset=logger.GetProperty("GodotLogOffset",flags)!;
  var previousPath=pathField.GetValue(null);var previousSource=sourceField.GetValue(null);var previousOffset=offset.GetValue(null);
  string path=Path.Combine(AppContext.BaseDirectory,"review-mod.log");
  string engine=Path.Combine(AppContext.BaseDirectory,"review-engine.log");
  try {
   pathField.SetValue(null,path);File.WriteAllText(path,"  Run: initial\n");
   var append=logger.GetMethod("Append",flags)!;
   var header=logger.GetMethod("UpdateRunInfoHeader",flags)!;
   System.Threading.Tasks.Task.WaitAll(
    System.Threading.Tasks.Task.Run(()=>{for(int i=0;i<200;i++)append.Invoke(null,new object[]{"REVIEW-LINE-"+i});}),
    System.Threading.Tasks.Task.Run(()=>{for(int i=0;i<200;i++)header.Invoke(null,new object[]{"run-"+i});}));
   var lines=File.ReadAllLines(path);
   Check(Enumerable.Range(0,200).All(i=>lines.Contains("REVIEW-LINE-"+i)),"Concurrent log header updates preserve every appended line");
   File.WriteAllText(engine,"ERROR: [Act4Placeholder] REVIEW-ROTATED-LOG\n");
   sourceField.SetValue(null,engine);offset.SetValue(null,4096L);
   logger.GetMethod("FlushGodotLog",flags)!.Invoke(null,null);
   Check(File.ReadAllText(path).Contains("REVIEW-ROTATED-LOG"),"Engine log capture recovers after truncation");
  } finally {pathField.SetValue(null,previousPath);sourceField.SetValue(null,previousSource);offset.SetValue(null,previousOffset);}
 }

 static void AuditReconnectTrailer(Assembly mod)
 {
  var type=mod.GetType("Act4Placeholder.ClientLoadJoinResponseMessageDeserializePatch")!;
  var probe=type.GetMethod("HasAct4Trailer",BindingFlags.Static|BindingFlags.NonPublic)!;
  var require=type.GetMethod("RequireBits",BindingFlags.Static|BindingFlags.NonPublic)!;
  var reader=new MegaCrit.Sts2.Core.Multiplayer.Serialization.PacketReader();
  foreach(var pair in new[]{(0,new byte[]{0xc4,0xa4,0}),(3,new byte[]{0x20,0x26,0x05}),(7,new byte[]{0,0x62,0x52})}) {
   reader.Reset(pair.Item2);typeof(MegaCrit.Sts2.Core.Multiplayer.Serialization.PacketReader).GetProperty("BitPosition")!.SetValue(reader,pair.Item1);
   Check((bool)probe.Invoke(null,new object[]{reader})! && reader.BitPosition==pair.Item1,"Reconnect marker detected without consuming data at bit offset "+pair.Item1);
  }
  reader.Reset(new byte[]{0x12,0x34,0x56});
  Check(!(bool)probe.Invoke(null,new object[]{reader})! && reader.BitPosition==0,"Other mods' reconnect trailers remain untouched");
  reader.Reset(new byte[]{0xc4});
  Check(!(bool)probe.Invoke(null,new object[]{reader})! && reader.BitPosition==0,"Incomplete reconnect marker is ignored without reading past buffer");
  bool rejected=false;
  try {require.Invoke(null,new object[]{reader,64});} catch(TargetInvocationException ex) when(ex.InnerException is InvalidDataException){rejected=true;}
  Check(rejected,"Truncated reconnect player data is rejected before reading");
 }

 static void AuditProgressBackup(Assembly mod)
 {
  var backup=mod.GetType("Act4Placeholder.ProgressSaveManagerLoadProgressSanitizePatch")!.GetMethod("BackupProgress",BindingFlags.Static|BindingFlags.NonPublic)!;
  string folder=Path.Combine(AppContext.BaseDirectory,"review-progress-backups-"+Guid.NewGuid().ToString("N"));
  const string original="{\"UnknownOptionalModId\":\"keep-me\",\"CurrentScore\":321}";
  string first=(string)backup.Invoke(null,new object[]{folder,original})!;
  Check(File.ReadAllText(first)==original,"Progress safety backup preserves original unknown-mod data");
  string second=(string)backup.Invoke(null,new object[]{folder,original})!;
  Check(first==second && Directory.GetFiles(folder).Length==1,"Identical progress backups are deduplicated without overwriting");
  bool rejected=false;
  try {backup.Invoke(null,new object[]{folder,"not-json"});}catch(TargetInvocationException ex)when(ex.InnerException is System.Text.Json.JsonException){rejected=true;}
  Check(rejected,"Invalid progress data cannot be reported as successfully backed up");
 }
}
