using System.Collections.Generic;
using HarmonyLib;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Entities.Powers;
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
  try { Run(args[1]); if(args.Length>2)AuditInstalledModConfig(args[2]); return 0; }
  catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
 }
 static void Check(bool condition, string message) { if(!condition) throw new Exception(message); Console.WriteLine("PASS " + message); }
 static bool SkipOriginal() => false;
 static void ObserveOriginal() { }
 static void CaptureState(out int __state) => __state = 0;
 static void ReplaceResult(ref int __result) => __result = 0;
 static void AuditLocalization(string modPath)
 {
  var root = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(modPath)))!,
      "pack", "Act4Placeholder", "localization");
  Dictionary<string, string> ReadTable(string locale, string file)
  {
   var path = Path.Combine(root, locale, file);
   return File.Exists(path)
       ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))!
       : new Dictionary<string, string>();
  }

  var locales = new[] { "eng", "ara", "zhs", "zht", "deu", "esp", "fra", "ind", "ita", "jpn", "kor", "pol", "ptb", "rus", "spa", "tha", "tur" };
  foreach (string filePath in Directory.GetFiles(Path.Combine(root, "eng"), "*.json"))
  {
   string file = Path.GetFileName(filePath);
   var english = ReadTable("eng", file);
   var fallback = new MegaCrit.Sts2.Core.Localization.LocTable(file, english);
   foreach (string locale in locales)
   {
    string source = locale switch { "esp" => "spa", "ptb" => "por", _ => locale };
    var local = ReadTable(source, file);
    var table = new MegaCrit.Sts2.Core.Localization.LocTable(file, local, fallback);
    Check(english.All(entry => !string.IsNullOrWhiteSpace(table.GetRawText(entry.Key))),
        $"{locale} resolves all Final Ascent {file} entries");
   }
  }
  foreach (string locale in new[] { "eng", "zhs", "zht" })
  {
   var events = ReadTable(locale, "events.json");
   var monsters = ReadTable(locale, "monsters.json");
   Check(events["ACT4_MOD_CONFLICT.body"].Contains("{mods}", StringComparison.Ordinal) &&
       events.ContainsKey("ACT4_MOD_CONFLICT.title") && events.ContainsKey("ACT4_MOD_CONFLICT.dismiss") &&
       events.ContainsKey("ACT4_MOD_CONFLICT.suppress"), $"{locale} has a complete compatibility popup with its mod-list placeholder");
   Check(monsters.Keys.Count(key => key.StartsWith("LINKED_SHADOW_FOOL.", StringComparison.Ordinal)) == 4,
       $"{locale} has Shadow Fool's name and all three moves");
  }
  var modAssembly = Assembly.LoadFrom(Path.GetFullPath(modPath));
  foreach (string locale in new[] { "zhs", "zht" })
  {
  var tables = new Dictionary<string, MegaCrit.Sts2.Core.Localization.LocTable>();
  foreach (string filePath in Directory.GetFiles(Path.Combine(root, "eng"), "*.json"))
  {
   string file = Path.GetFileName(filePath);
   var english = ReadTable("eng", file);
   var translated = ReadTable(locale, file);
   using var resource = modAssembly.GetManifestResourceStream($"Act4Localization.{locale}.{file}");
   var placeholders = new System.Text.RegularExpressions.Regex(@"\{[^{}]+\}");
   bool matches = english.All(entry => translated.TryGetValue(entry.Key, out var text) &&
    placeholders.Matches(entry.Value).Select(match => match.Value).OrderBy(value => value)
     .SequenceEqual(placeholders.Matches(text).Select(match => match.Value).OrderBy(value => value)));
   Check(matches && resource != null,
    $"{locale} contains and embeds every Final Ascent {file} entry");
   string name = Path.GetFileNameWithoutExtension(file);
   tables[name] = new MegaCrit.Sts2.Core.Localization.LocTable(name, english);
  }
  var prefix = modAssembly.GetType("Act4Placeholder.ChineseLocalizationPatch")!.GetMethod("Prefix",
   BindingFlags.Static | BindingFlags.NonPublic)!;
  prefix.Invoke(null, new object[] { locale, tables });
  Check(tables["events"].GetRawText("ACT4_EMPYREAL_CACHE.title") ==
   ReadTable(locale, "events.json")["ACT4_EMPYREAL_CACHE.title"] &&
   tables["powers"].GetRawText("ARCHITECT_ADAPTIVE_ARMOR_POWER.title") ==
   ReadTable(locale, "powers.json")["ARCHITECT_ADAPTIVE_ARMOR_POWER.title"],
   $"{locale} replaces English fallbacks before language-change callbacks");
  }
  var toTraditional = modAssembly.GetType("Act4Placeholder.ModLoc")!.GetMethod("ToTraditional",
   BindingFlags.Static | BindingFlags.NonPublic)!;
  string traditional = (string)toTraditional.Invoke(null, new object[] { "首领与场景美术" })!;
  Check(traditional == "首領與場景美術",
   "Dynamic Traditional Chinese text converts simplified characters: " + string.Join(",", traditional.Select(c => ((int)c).ToString("X4"))));
 }
 static void AuditConflictWarnings(Assembly mod)
 {
  const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
  var type = mod.GetType("Act4Placeholder.ModConflictWarningPatch")!;
  bool IsKnown(string id) => (bool)type.GetMethod("IsSavePathReplacement", flags)!.Invoke(null, new object[] { id })!;
  bool IsCritical(string owner, string method) => (bool)type.GetMethod("IsCriticalHook", flags)!.Invoke(null, new object[] { owner, method })!;
  bool CanReplace(string name) => (bool)type.GetMethod("CanReplaceOriginal", flags)!.Invoke(null,
      new object[] { typeof(ModeIntegrationChecks).GetMethod(name, flags)! })!;
  string Key(string id, string version, params string[] targets) => (string)type.GetMethod("WarningKey", flags)!.Invoke(null,
      new object[] { id, version, targets })!;
  Check(IsKnown("unifiedsavepathforked") && IsKnown("UnifiedSavePath") && !IsKnown("BaseLib"),
      "Save Sync identifies standalone save-path mods by ID");
  var ritsu=type.GetMethod("IsRitsuLib",flags)!;
  Check((bool)ritsu.Invoke(null,new object?[]{"sts2-ritsulib"})! &&
      !(bool)ritsu.Invoke(null,new object?[]{"OtherMod"})! &&
      !(bool)ritsu.Invoke(null,new object?[]{null})!,
      "Potential-overlap warnings ignore RitsuLib without suppressing other mods");
  Check(IsCritical("RunManager", "CreateRoom") && IsCritical("ClientLoadJoinResponseMessage", "Deserialize") &&
      !IsCritical("NMainMenu", "_Ready"), "Conflict detection covers gameplay hooks without flagging shared cosmetic UI hooks");
  Check(CanReplace(nameof(SkipOriginal)) && CanReplace(nameof(ReplaceResult)) &&
      !CanReplace(nameof(ObserveOriginal)) && !CanReplace(nameof(CaptureState)),
      "Conflict detection distinguishes replacement prefixes from passive observation");
  string key = Key("Example", "1.0", "Save", "Map");
  Check(key == Key("example", "1.0", "Map", "Save", "Save"), "Warning identity is independent of hook order and duplicate hooks");
  Check(key != Key("Example", "1.1", "Save", "Map") && key != Key("Example", "1.0", "Save"),
      "New mod versions and different overlaps get their own startup warning");
  string directory = Path.Combine(Path.GetTempPath(), "ascent-conflict-test-" + Guid.NewGuid().ToString("N"));
  string path = Path.Combine(directory, "ignored.txt");
  var read = type.GetMethod("ReadIgnoredWarnings", flags)!;
  HashSet<string> Read() => (HashSet<string>)read.Invoke(null, new object[] { path })!;
  try
  {
   Check(Read().Count == 0 && !Directory.Exists(directory), "Reading or dismissing warnings does not create preferences");
   type.GetMethod("WriteIgnoredWarnings", flags)!.Invoke(null, new object[] { path, new HashSet<string> { key } });
   File.AppendAllText(path, "invalid preference entry" + Environment.NewLine);
   Check(Read().SetEquals(new[] { key }), "Never show again persists its warning and ignores malformed entries");
  }
  finally
  {
   if (Directory.Exists(directory)) Directory.Delete(directory, true);
  }
 }
 static void AuditBookChoiceRestore(Assembly mod)
 {
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
  const BindingFlags instance=BindingFlags.NonPublic|BindingFlags.Instance;
  var support=mod.GetType("Act4Placeholder.ModSupport")!;
  var liveKey=support.GetMethod("TryBuildLiveRunKey",flags)!;
  bool Key(RunState? state,long start,out string key)
  {
   var args=new object?[]{state,start,null};bool valid=(bool)liveKey.Invoke(null,args)!;key=(string)args[2]!;return valid;
  }
  Check(!Key(null,123,out var missing) && missing=="","Book restore safely defers without an active run");
  var state=(RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
  Check(!Key(state,123,out _),"Book restore safely defers while run RNG is uninitialized");
  typeof(RunState).GetProperty("Rng")!.SetValue(state,new RunRngSet("book-restore-test"));
  Check(!Key(state,123,out _),"Book restore safely defers while player collection is uninitialized");
  var players=new List<MegaCrit.Sts2.Core.Entities.Players.Player>();
  typeof(RunState).GetField("_players",instance)!.SetValue(state,players);
  Check(!Key(state,123,out _),"Book restore waits for at least one player before resolving identity");
  players.Add((MegaCrit.Sts2.Core.Entities.Players.Player)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Entities.Players.Player)));
  Check(!Key(state,0,out _),"Book restore defers until run start time is initialized");
  typeof(RunState).GetProperty("AscensionLevel")!.SetValue(state,2);
  Check(Key(state,123456,out string runKey),"Book restore resolves a live run identity without serializing the run");
  string savedKey=(string)support.GetMethod("BuildAct3SnapshotKey",flags)!.Invoke(null,new object[]{123456L,"book-restore-test",2,1})!;
  Check(runKey==savedKey,"Live identity matches the existing persisted book-choice key format");
  Key(state,123457,out string otherRun);
  Check(otherRun!=runKey,"Replaying the same seed has a distinct book-choice identity");
  var cache=new Dictionary<string,int>();
  var settings=mod.GetType("Act4Placeholder.Act4Settings")!;
  var properties=new[]{"HolyBookChosen","ShadowBookChosen","SilverBookChosen","CursedBookChosen"}.Select(n=>settings.GetProperty(n,flags)!).ToArray();
  var before=properties.Select(p=>(bool)p.GetValue(null)!).ToArray();
  void Clear(){foreach(var p in properties)p.SetValue(null,false);}
  var restore=mod.GetType("Act4Placeholder.BookChoiceRestoration")!.GetMethod("Restore",flags)!;
  try
  {
   cache.Clear();Clear();
   Check(!(bool)restore.Invoke(null,new object?[]{null,cache})! && !(bool)restore.Invoke(null,new object[]{runKey,cache})! && properties.All(p=>!(bool)p.GetValue(null)!),"No book choice before the library is a clean no-op, not a snapshot fallback");
   for(int i=0;i<4;i++)
   {
    Clear();cache[runKey]=1<<i;
    bool restored=(bool)restore.Invoke(null,new object[]{runKey,cache})!;
    Check(restored && properties.Select(p=>(bool)p.GetValue(null)!).SequenceEqual(Enumerable.Range(0,4).Select(j=>j==i)),"Cached book choice restores exactly its saved flag: "+properties[i].Name);
   }
   Clear();
   Check(!(bool)restore.Invoke(null,new object[]{otherRun,cache})! && properties.All(p=>!(bool)p.GetValue(null)!),"A different run cannot inherit a cached library book");
   properties[0].SetValue(null,true);
   Check(!(bool)restore.Invoke(null,new object[]{"absent-key",cache})! && (bool)properties[0].GetValue(null)!,"Missing cached choices do not clear an already-restored book flag");
   var method=support.GetMethod("TryRestoreBookChoicesForActiveRun",flags)!;
   var il=method.GetMethodBody()!.GetILAsByteArray()!;bool serializes=false;
   for(int i=0;i<il.Length-4;i++)if(il[i] is 0x28 or 0x6f)
   {
    try{var called=method.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));if(called?.Name=="ToSave" && called.DeclaringType==typeof(RunManager))serializes=true;}
    catch(ArgumentException){}catch(BadImageFormatException){}
   }
   Check(!serializes,"Map-ready book restoration never calls RunManager.ToSave while UI is being constructed");
  }
  finally
  {
   for(int i=0;i<properties.Length;i++)properties[i].SetValue(null,before[i]);
  }
 }
 static void AuditInstalledModConfig(string path)
 {
  var assembly=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path));
  var api=assembly.GetType("ModConfig.ModConfigApi")!;
  var entry=assembly.GetType("ModConfig.ConfigEntry")!;
  var kind=assembly.GetType("ModConfig.ConfigType")!;
  Check(api.GetMethod("Register",new[]{typeof(string),typeof(string),entry.MakeArrayType()})!=null && api.GetMethod("SetValue",new[]{typeof(string),typeof(string),typeof(object)})!=null,"Installed ModConfig exposes the supported registration and update API");
  Check(new[]{"Key","Label","Description","Type","Options","DefaultValue","OnChanged"}.All(p=>entry.GetProperty(p)?.CanWrite==true) && Enum.GetNames(kind).Contains("Dropdown"),"Installed ModConfig exposes the expected artwork entry contract");
 }
 static void AuditClassicIntentLayout(Assembly mod)
 {
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
  var expected=new Dictionary<string,Dictionary<string,string[]>>{
   ["Act4Champ"]=new(){["HEAVY_SLASH"]=new[]{"SingleAttackIntent"},["FACE_SLAP"]=new[]{"SingleAttackIntent","DebuffIntent"},["DEFENSIVE_STANCE"]=new[]{"DefendIntent","BuffIntent","DebuffIntent"},["GLOAT"]=new[]{"BuffIntent"},["TAUNT"]=new[]{"DebuffIntent"},["ANGER"]=new[]{"SingleAttackIntent","BuffIntent","DefendIntent"},["EXECUTE"]=new[]{"DynamicMultiAttackIntent"},["TELEGRAPHED_EXECUTE"]=new[]{"DynamicMultiAttackIntent","MidbossWarningIntent"}},
   ["Act4Collector"]=new(){["SPAWN"]=new[]{"SummonIntent","SingleAttackIntent"},["FIREBALL"]=new[]{"SingleAttackIntent"},["BUFF"]=new[]{"SingleAttackIntent","DefendIntent","BuffIntent"},["MEGA_DEBUFF"]=new[]{"DebuffIntent"},["MARK_TORCH"]=new[]{"SingleAttackIntent","DefendIntent","MidbossWarningIntent"},["TORCH_RALLY"]=new[]{"MidbossWarningIntent"},["TORCH_RALLY_INTERRUPTED"]=new[]{"StunIntent"}},
   ["Act4BronzeAutomaton"]=new(){["SPAWN_ORBS"]=new[]{"SummonIntent","SingleAttackIntent","MidbossWarningIntent"},["FLAIL"]=new[]{"DynamicMultiAttackIntent","MidbossWarningIntent"},["BOOST"]=new[]{"DefendIntent","BuffIntent","MidbossWarningIntent"},["HYPER_BEAM"]=new[]{"DynamicMultiAttackIntent","MidbossWarningIntent"},["RECOVER"]=new[]{"StunIntent"}},
   ["Act4TorchHead"]=new(){["TACKLE"]=new[]{"SingleAttackIntent"},["MARKED_TACKLE"]=new[]{"SingleAttackIntent","MidbossWarningIntent"}},
   ["Act4BronzeOrb"]=new(){["STASIS"]=new[]{"DebuffIntent"},["BEAM"]=new[]{"SingleAttackIntent"},["SUPPORT_BEAM"]=new[]{"DefendIntent"}}
  };
  var layout=mod.GetType("Act4Placeholder.ClassicCreatureLayout")!;
  var geometryMethod=layout.GetMethod("Geometry",flags)!;
  var anchorMethod=layout.GetMethod("IntentAnchor",flags)!;
  foreach(var pair in expected)
  {
   var type=mod.GetType("Act4Placeholder."+pair.Key)!;
   var monster=RuntimeHelpers.GetUninitializedObject(type);
   var machine=(MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MonsterMoveStateMachine)type.GetMethod("GenerateMoveStateMachine",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(monster,null)!;
   var moves=machine.States.Values.OfType<MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState>().ToArray();
   Check(moves.Length==pair.Value.Count,"Intent audit covers every move for "+pair.Key);
   foreach(var move in moves)
    Check(pair.Value[move.Id].SequenceEqual(move.Intents.Select(i=>i.GetType().Name)),"Intent matches move behavior: "+pair.Key+" / "+move.Id);
   Check((bool)layout.GetMethod("Applies",flags)!.Invoke(null,new[]{monster})!,"Custom bounds and intent anchors cover "+pair.Key);
   var target=pair.Key=="Act4Champ"?new Godot.Vector2(320,360):(Godot.Vector2)type.GetProperty("BodyDimensions",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(monster)!;
   var artwork=new Godot.Rect2(58,22,220,390);var canvas=new Godot.Vector2(384,448);
   var geometry=((float Scale,Godot.Vector2 Position,Godot.Rect2 Bounds))geometryMethod.Invoke(null,new object[]{artwork,canvas,target})!;
   var transformedStart=(artwork.Position-canvas/2)*geometry.Scale+geometry.Position;
   var transformedEnd=(artwork.End-canvas/2)*geometry.Scale+geometry.Position;
   Check(Math.Abs(transformedEnd.Y)<0.01f && Math.Abs((transformedStart.X+transformedEnd.X)/2)<0.01f,"Replacement sprite is centered and grounded: "+pair.Key);
   Check(artwork.Size.X*geometry.Scale<=target.X+0.01f && artwork.Size.Y*geometry.Scale<=target.Y+0.01f,"Explicit sprite dimensions fit the intended boss/minion size: "+pair.Key);
   var anchor=(Godot.Vector2)anchorMethod.Invoke(null,new object[]{geometry.Bounds})!;
   Check(anchor.Y<=transformedStart.Y-43.9f && Math.Abs(anchor.X)<0.01f,"Every intent sits above the visible sprite instead of its face: "+pair.Key);
  }
  var refresh=(MethodInfo)layout.GetField("RefreshMethod",flags)!.GetValue(null)!;
  Check(refresh.DeclaringType==typeof(MegaCrit.Sts2.Core.Nodes.Combat.NCreature) && refresh.GetParameters()[0].ParameterType==typeof(Godot.Node),"Native cached intent/hitbox refresh resolves the correct overload");
  var offsets=layout.GetMethod("MinionOffset",flags)!;
  var left=(Godot.Vector2)offsets.Invoke(null,new object[]{0,true})!;var right=(Godot.Vector2)offsets.Invoke(null,new object[]{1,true})!;
  Check(left.X==-right.X && left.Y==right.Y && left.Y<0,"Bronze Orbs float symmetrically beside the boss above its baseline");
  var torch=(Godot.Vector2)offsets.Invoke(null,new object[]{0,false})!;
  Check(torch.Y>=0,"Torch Heads stay on the floor instead of inheriting the Orb hover height");
 }
 static void AuditAncientsAndVisuals(Assembly mod)
 {
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
  var pool=mod.GetType("Act4Placeholder.Act4AncientPool")!;
  var select=pool.GetMethod("Select",flags)!;
  var ids=new[]{"NEOW","OROBAS","PAEL","TEZCATARA","NONUPEIPE","TANX","VAKUU","DARV"}.Select(n=>new ModelId("EVENT",n)).ToArray();
  var seen=ids.Take(3).ToArray();
  ModelId? Pick(string seed,IEnumerable<ModelId>? available=null,IEnumerable<ModelId>? excluded=null)=>(ModelId?)select.Invoke(null,new object[]{seed,available??ids,excluded??seen});
  Check(Pick("fixed")==Pick("fixed"),"Ancient selection is stable for the same run seed");
  Check(Pick("fixed")==Pick("fixed",ids.AsEnumerable().Reverse().Concat(ids),seen.AsEnumerable().Reverse()),"Ancient selection ignores candidate ordering and duplicate pool entries");
  var counts=new Dictionary<ModelId,int>();
  for(int i=0;i<2000;i++)
  {
   var chosen=Pick("ancient-"+i)!;
   if(seen.Contains(chosen))throw new Exception("Repeated an earlier Ancient");
   counts[chosen]=counts.GetValueOrDefault(chosen)+1;
  }
  Check(counts.Count==5 && ids.Skip(3).All(counts.ContainsKey),"Every unseen Ancient, including shared Darv, can appear across run seeds");
  Check(counts.Values.All(n=>n>300 && n<500),"Unseen Ancient selection has approximately equal frequency");
  Check(Enumerable.Range(0,20).All(i=>Pick("last-"+i,ids,ids.Take(7))==ids[7]),"The sole unseen Ancient is always chosen");
  Check(Pick("all-seen",ids,ids)==null,"Exhausted Ancient pools never deliberately select a seen Ancient");
  Check(!Enumerable.Range(0,100).Select(i=>Pick("locked-"+i,ids.Take(4),Array.Empty<ModelId>())).Any(id=>ids.Skip(4).Contains(id)),"Ancients outside the unlocked pool cannot be selected");
  var state=(RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
  typeof(RunState).GetField("<Acts>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(state,Array.Empty<ActModel>());
  var history=Enumerable.Range(0,4).Select(_=>new List<MegaCrit.Sts2.Core.Runs.History.MapPointHistoryEntry>()).ToList();
  for(int i=0;i<4;i++)history[i].Add(new MegaCrit.Sts2.Core.Runs.History.MapPointHistoryEntry{MapPointType=MapPointType.Ancient,Rooms=new(){new(){RoomType=RoomType.Event,ModelId=ids[i]}}});
  history[1].Add(new MegaCrit.Sts2.Core.Runs.History.MapPointHistoryEntry{MapPointType=MapPointType.Unknown,Rooms=new(){new(){RoomType=RoomType.Event,ModelId=ids[6]}}});
  typeof(RunState).GetField("_mapPointHistory",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(state,history);
  var recorded=(HashSet<ModelId>)pool.GetMethod("Seen",flags)!.Invoke(null,new object[]{state})!;
  Check(recorded.SetEquals(ids.Take(3)),"Ancient exclusion reads actual earlier-act history and ignores ordinary events and Act 4");
  var fit=mod.GetType("Act4Placeholder.ClassicCityBackground")!.GetMethod("ViewportInParent",flags)!;
  var viewport=new Godot.Rect2(0,0,1920,1080);
  var centered=new Godot.Transform2D(0,new Godot.Vector2(960,540));
  var result=(Godot.Rect2)fit.Invoke(null,new object[]{viewport,centered})!;
  Check(result.Position==new Godot.Vector2(-960,-540) && result.Size==viewport.Size,"City backdrop compensates for the centered native background parent");
  var scaled=new Godot.Transform2D(new Godot.Vector2(1.5f,0),new Godot.Vector2(0,1.5f),new Godot.Vector2(960,540));
  var resized=(Godot.Rect2)fit.Invoke(null,new object[]{viewport,scaled})!;
  Check(resized.Position.DistanceTo(new Godot.Vector2(-640,-360))<0.01f && resized.Size.DistanceTo(new Godot.Vector2(1280,720))<0.01f,"City backdrop compensates for parent scaling without leaving an uncovered quadrant");
  var origin=mod.GetType("Act4Placeholder.Act4Champ")!.GetMethod("SpriteOrigin",flags)!;
  Check((Godot.Vector2)origin.Invoke(null,new object[]{640,512,336,404})! == new Godot.Vector2(-16,-148),"Corrected Champ sheets anchor the skeleton origin to the ground");
  var death=mod.GetType("Act4Placeholder.ClassicDeathAnimationPatch")!.GetMethod("Applies",flags)!;
  foreach(var name in new[]{"Act4Champ","Act4Collector","Act4BronzeAutomaton"})
   Check((bool)death.Invoke(null,new[]{RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder."+name)!)})!,"Death effect includes the rendered classic boss: "+name);
  Check(!(bool)death.Invoke(null,new object?[]{null})! && !(bool)death.Invoke(null,new[]{RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Models.Monsters.LouseProgenitor))})!,"Classic death effect leaves unrelated monsters alone");
 }
 static void AuditArtSettings(Assembly mod)
 {
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
  var settings=mod.GetType("Act4Placeholder.Act4ArtSettings")!;
  var parse=settings.GetMethod("ParsePreference",flags)!;
  bool Parse(string json)=>(bool)parse.Invoke(null,new object[]{json})!;
  Check(Parse("{\"art_style\":\"AI\"}"),"AI artwork preference parses");
  Check(new[]{"{}","null","[]","bad json","{\"art_style\":true}","{\"art_style\":\"OriginalST1\"}"}.All(s=>!Parse(s)),"Missing, malformed and original preferences default to original artwork");
  var root=Path.Combine(Path.GetTempPath(),"Act4ArtChecks",Guid.NewGuid().ToString("N"));
  var resolve=settings.GetMethod("ResolveFor",flags)!;
  string Resolve(bool ai)=>(string)resolve.Invoke(null,new object[]{root,"champ","Idle.png",ai})!;
  string original=Path.Combine(root,"champ","Idle.png");
  Check(Resolve(true)==original,"Missing AI pack falls back to original artwork");
  var files=(string[])settings.GetField("RequiredAiAssets",flags)!.GetValue(null)!;
  foreach(var file in files.Take(files.Length-1))
  {
   var path=Path.Combine(root,"ai-art",file);Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,"fixture");
  }
  Check(Resolve(true)==original,"Incomplete AI pack cannot mix original and AI assets");
  File.WriteAllText(Path.Combine(root,"ai-art",files[^1]),"fixture");
  Check(Resolve(true)==Path.Combine(root,"ai-art","champ","Idle.png"),"Complete AI pack resolves to the selected artwork");
  Check(Resolve(false)==original,"Original preference overrides an installed AI pack");
  var backgroundPath=settings.GetMethod("BackgroundPathFor",flags)!;
  string bgRoot=root+"-backgrounds";
  string Bg(bool ai,string file="city.png")=>(string)backgroundPath.Invoke(null,new object[]{bgRoot,file,ai})!;
  string originalBg=Path.Combine(bgRoot,"classicArenas","city.png");
  Check(Bg(true)==originalBg,"Missing AI backgrounds fall back to the original arena");
  string aiFolder=Path.Combine(bgRoot,"ai-art","classicArenas");Directory.CreateDirectory(aiFolder);
  File.WriteAllText(Path.Combine(aiFolder,"kiln-district.png"),"fixture");
  Check(Bg(true)==originalBg,"Kiln District falls back to original artwork when the throne is missing");
  File.WriteAllText(Path.Combine(aiFolder,"collector-throne.png"),"fixture");
  Check(Bg(true)==Path.Combine(aiFolder,"kiln-district.png") && Bg(true,"collector.png")==Bg(true) &&
   Bg(true,"collector-throne.png")==Path.Combine(aiFolder,"collector-throne.png"),
   "All classic bosses share the Kiln District backdrop, with a separate Collector throne");
  Check(Bg(false)==originalBg,"Original artwork selection restores the original background");

  string groupedModel=Path.Combine(root,"assets","models","champ","Idle.png");
  Directory.CreateDirectory(Path.GetDirectoryName(groupedModel)!);File.WriteAllText(groupedModel,"fixture");
  Check(Resolve(false)==groupedModel,"Grouped model takes precedence over legacy path");
  string webpModel=Path.ChangeExtension(groupedModel,".webp");
  File.Move(groupedModel,webpModel);
  Check(Resolve(false)==webpModel && Resolve(true)!=webpModel,"Lossless Champ sheet respects optional art selection");
  var imagePath=settings.GetMethod("ArtPath",flags)!;
  string ImagePath(string path)=>(string)imagePath.Invoke(null,new object[]{path})!;
  Check(ImagePath(groupedModel)==webpModel && ImagePath(Path.ChangeExtension(groupedModel,".json")).EndsWith(".json"),
   "Animation filenames can use WebP without redirecting clip metadata");
  File.Move(webpModel,groupedModel);
  Check(Resolve(false)==groupedModel,"PNG-only model packs still load");
  var entry=mod.GetType("Act4Placeholder.ClassicAnimatedMonster")!.GetMethod("AssetEntryFor",flags)!;
  string Entry(string folder)=>(string)entry.Invoke(null,new object[]{folder})!;
  Check(Entry("bronzeOrb")=="orb.png" && Entry("collector")=="clips.json" && Entry("torchHead")=="clips.json", "Orb and animated monsters resolve their real packaged entry files");
  string groupedOrb=Path.Combine(root,"assets","models","bronzeOrb","orb.png");Directory.CreateDirectory(Path.GetDirectoryName(groupedOrb)!);File.WriteAllText(groupedOrb,"fixture");
  Check((string)resolve.Invoke(null,new object[]{root,"bronzeOrb",Entry("bronzeOrb"),false})! == groupedOrb,"Bronze Orb artwork resolves in the grouped package");
  string groupedOriginal=Path.Combine(bgRoot,"assets","arenas","original","city.png");
  Directory.CreateDirectory(Path.GetDirectoryName(groupedOriginal)!);File.WriteAllText(groupedOriginal,"fixture");
  Check(Bg(false)==groupedOriginal,"Grouped original background resolves");
  var stageType=mod.GetType("Act4Placeholder.ClassicEncoreBackground")!;
  var resolveStage=stageType.GetMethod("StagePath",flags)!;
  string Stage(string stage, bool alternate) => (string)resolveStage.Invoke(null,new object[]{bgRoot,stage,alternate})!;
  string beyond=Path.Combine(bgRoot,"sts1","beyond.png");
  Check(Stage("beyond",true)==beyond,"Incomplete follow-up installation falls back to the original arena");
  var cellar=Path.Combine(bgRoot,"cinder-cellar","cinder-cellar.png");
  Directory.CreateDirectory(Path.GetDirectoryName(cellar)!);
  File.WriteAllText(cellar,"fixture");
  Check(Stage("beyond",true)==cellar && Stage("beyond",false)==beyond &&
   Stage("bottom",true)==Path.Combine(bgRoot,"sts1","bottom.png"),"Cinder Cellar is exclusive to the alternate Act 3 follow-up art");
  string cellarWebp = Path.ChangeExtension(cellar,".webp");
  File.Move(cellar,cellarWebp);
  Check(Stage("beyond",true)==cellarWebp && Stage("beyond",false)==beyond,
   "Compressed Cinder Cellar resolves without overriding the original artwork option");
  string originalWebp=Path.ChangeExtension(beyond,".webp");
  Directory.CreateDirectory(Path.GetDirectoryName(beyond)!);
  File.WriteAllText(originalWebp,"fixture");
  Check(Stage("beyond",false)==originalWebp && Stage("beyond",true)==cellarWebp,
   "Both follow-up art choices resolve independently in a compressed package");
  var fitStage=stageType.GetMethod("FitStage",flags)!;
  foreach(var view in new[]{new Godot.Vector2(800,600),new Godot.Vector2(1280,720),new Godot.Vector2(1920,1200),
   new Godot.Vector2(2560,1080),new Godot.Vector2(5120,1440)})
  {
   var rect=(Godot.Rect2)fitStage.Invoke(null,new object[]{new Godot.Vector2(1672,941),view,true})!;
   float y(float fraction)=>rect.Position.Y+rect.Size.Y*fraction;
   Check(rect.Position.X<=.01f && rect.End.X>=view.X-.01f && rect.Position.Y<=.01f && rect.End.Y>=view.Y-.01f &&
     y(.19f)>=view.Y*.12f && y(.65f)<view.Y*.70f,
     $"Cinder Cellar keeps the central fire and combat floor in view at {view.X} x {view.Y}");
  }
  string groupedKiln=Path.Combine(bgRoot,"assets","arenas","kiln");Directory.CreateDirectory(groupedKiln);
  foreach(string name in new[]{"kiln-district.png","collector-throne.png"})File.WriteAllText(Path.Combine(groupedKiln,name),"fixture");
  Check(Bg(true)==Path.Combine(groupedKiln,"kiln-district.png") && Bg(true,"collector-throne.png")==Path.Combine(groupedKiln,"collector-throne.png"),"Grouped arena and throne resolve together");
  string throneWebp=Path.Combine(groupedKiln,"collector-throne.webp");
  File.Move(Path.ChangeExtension(throneWebp,".png"),throneWebp);
  var cityWebp=Path.ChangeExtension(groupedOriginal,".webp");
  File.Move(groupedOriginal,cityWebp);
  Check(Bg(true)==Path.Combine(groupedKiln,"kiln-district.png") && Bg(true,"collector-throne.png")==throneWebp &&
   Bg(false)==cityWebp,"Kiln District, compressed throne, and classic arenas can use different formats");
  var iconPath=mod.GetType("Act4Placeholder.ClassicMinibossIcons")!.GetMethod("IconPathFor",flags)!;
  string Icon()=>(string)iconPath.Invoke(null,new object[]{root,"architect-topbar.png"})!;
  Check(Icon()==Path.Combine(root,"classicIcons","architect-topbar.png"),"Legacy map icon path remains supported");
  string groupedIcon=Path.Combine(root,"assets","icons","map","architect-topbar.png");Directory.CreateDirectory(Path.GetDirectoryName(groupedIcon)!);File.WriteAllText(groupedIcon,"fixture");
  Check(Icon()==groupedIcon,"Grouped map icon path resolves");
  var relicPath=mod.GetType("Act4Placeholder.DominionStone")!.GetMethod("IconPathFor",flags)!;
  string Relic()=>(string)relicPath.Invoke(null,new object[]{root})!;
  Check(Relic()==Path.Combine(root,"dominion-stone.png"),"Legacy relic icon path remains supported");
  string groupedRelic=Path.Combine(root,"assets","icons","relics","architects-decree.png");Directory.CreateDirectory(Path.GetDirectoryName(groupedRelic)!);File.WriteAllText(groupedRelic,"fixture");
  Check(Relic()==groupedRelic,"Grouped relic icon path resolves");

  var parseBackground=settings.GetMethod("ParseBackgroundPreference",flags)!;
  Check((bool)parseBackground.Invoke(null,new object[]{"{\"art_style\":\"OriginalST1\",\"background_style\":\"AI\"}"})!,"Background preference can enable AI arenas while preserving original models");
  Check(!(bool)parseBackground.Invoke(null,new object[]{"invalid"})!,"Malformed background preference defaults safely");
  var initialBackground=settings.GetMethod("InitialBackgroundPreference",flags)!;
  Check((bool)initialBackground.Invoke(null,new object?[]{null})! &&
   !(bool)initialBackground.Invoke(null,new object?[]{"{\"art_style\":\"OriginalST1\",\"background_style\":\"OriginalST1\"}"})! &&
   (bool)initialBackground.Invoke(null,new object?[]{"{\"art_style\":\"OriginalST1\",\"background_style\":\"AI\"}"})! &&
   (bool)initialBackground.Invoke(null,new object?[]{"{\"art_style\":\"AI\"}"})! &&
   (bool)initialBackground.Invoke(null,new object?[]{"{}"})! &&
   (bool)initialBackground.Invoke(null,new object?[]{"invalid"})! &&
   !(bool)initialBackground.Invoke(null,new object?[]{"{\"art_style\":\"AI\",\"background_style\":\"OriginalST1\"}"})!,
   "New settings default to Kiln District while saved artwork choices and legacy AI preferences are retained");
  // The integration runner has no Godot storage service. Exercise the UI bridge
  // with the in-memory preference defaults.
  settings.GetField("_loaded",flags)!.SetValue(null,true);
  var bridge=mod.GetType("Act4Placeholder.OptionalModConfig")!;
  var register=bridge.GetMethod("RegisterWith",flags)!;
  Check(!(bool)register.Invoke(null,new object?[]{null,null,null})!,"ModConfig absence is a safe no-op");
  Check(!(bool)register.Invoke(null,new object?[]{typeof(string),typeof(string),typeof(DayOfWeek)})!,"Incompatible ModConfig API is a safe no-op");
  Check((bool)register.Invoke(null,new object?[]{typeof(FakeModConfigApi),typeof(FakeConfigEntry),typeof(FakeConfigType)})!,"ModConfig public API registers through reflection");
  Check(FakeModConfigApi.Entries?.Length==1 && FakeModConfigApi.Entries[0].Key=="classicArtwork" && FakeModConfigApi.Entries[0].Type==FakeConfigType.Dropdown,"ModConfig receives the artwork dropdown contract");
  string effective=(string)FakeModConfigApi.Entries![0].DefaultValue;
  Check(FakeModConfigApi.Value==effective,"ModConfig mirrors the effective local artwork preference");
  FakeModConfigApi.Entries![0].OnChanged!("unsupported selection");
  Check(FakeModConfigApi.Value==effective,"Invalid ModConfig selection restores the effective preference without writing settings");
  Check(!mod.GetReferencedAssemblies().Any(a=>a.Name!.Contains("ModConfig",StringComparison.OrdinalIgnoreCase)||a.Name!.Contains("Ritsu",StringComparison.OrdinalIgnoreCase)),"ModConfig and RitsuLib are not assembly dependencies");
 }
 public enum FakeConfigType { Dropdown }
 public sealed class FakeConfigEntry
 {
  public string Key {get;set;}="";
  public string Label {get;set;}="";
  public string Description {get;set;}="";
  public FakeConfigType Type {get;set;}
  public string[] Options {get;set;}=Array.Empty<string>();
  public object DefaultValue {get;set;}="";
  public Action<object>? OnChanged {get;set;}
 }
 public static class FakeModConfigApi
 {
  public static FakeConfigEntry[]? Entries;
  public static string? Value;
  public static void Register(string id,string name,FakeConfigEntry[] entries)
  {
   if(id!="Act4FinalAscent")throw new Exception("Incorrect mod ID");
   Entries=entries;entries[0].OnChanged!("AI art");
  }
  public static void SetValue(string id,string key,object value)
  {
   Value=(string)value;Entries![0].OnChanged!(value);
  }
 }
 static void CheckArchitectChoice(Assembly mod)
 {
  Check(AccessTools.Method(typeof(MegaCrit.Sts2.Core.Multiplayer.Game.EventSynchronizer),
   "ChooseOptionForSharedEvent")?.ReturnType == typeof(void),
   "Shared Architect choice finishes synchronously before the Act 4 transition postfix");
  Check((bool)mod.GetType("Act4Placeholder.EventSynchronizerArchitectChoicePatch")!
   .GetProperty("CanResolveHostChoice",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!,
   "Architect host vote hook matches the installed shared-choice method and fields");
  var sharedPatch = new HarmonyLib.Harmony("act4.audit.architect-shared-choice");
  try {
   sharedPatch.CreateClassProcessor(mod.GetType("Act4Placeholder.EventSynchronizerArchitectChoiceResolutionPatch")!).Patch();
   sharedPatch.CreateClassProcessor(mod.GetType("Act4Placeholder.EventSynchronizerFinishedArchitectChoicePatch")!).Patch();
   Check(true, "Architect shared-choice prefix and postfix bind to the installed game");
  } finally { sharedPatch.UnpatchAll("act4.audit.architect-shared-choice"); }
  var playerChoicePatch = mod.GetType("Act4Placeholder.EventSynchronizerFinishedArchitectChoicePatch")!;
  var shouldResolve = playerChoicePatch.GetMethod("ShouldResolvePlayerOption", BindingFlags.NonPublic | BindingFlags.Static)!
   .CreateDelegate<Func<bool?, bool, string?, bool>>();
  Check(!shouldResolve(false, false, "THE_ARCHITECT.dialogue.0") &&
   !shouldResolve(true, false, "PROCEED") && !shouldResolve(true, false, null),
   "Architect final choice skips teammate copies on different dialogue pages");
  Check(shouldResolve(false, false, "ACT4_PLACEHOLDER.ACT4_OPTION.NORMAL") &&
   shouldResolve(true, false, "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL") &&
   !shouldResolve(false, false, "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL") &&
   !shouldResolve(true, true, "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL") &&
   shouldResolve(null, false, "THE_ARCHITECT.dialogue.0"),
   "Architect final choice resolves only the selected option and leaves ordinary dialogue intact");
  var finish = mod.GetType("Act4Placeholder.EventModelSetEventStatePatch")!
   .GetMethod("FinishArchitectChoice", BindingFlags.NonPublic | BindingFlags.Static)!
   .CreateDelegate<Func<MegaCrit.Sts2.Core.Models.Events.TheArchitect, IEnumerable<EventModel>, bool>>();
  var description = new MegaCrit.Sts2.Core.Localization.LocString("ancients", "PROCEED.description");
  var cleanup = AccessTools.Field(typeof(EventModel), "_cleanupCalled");
  MegaCrit.Sts2.Core.Models.Events.TheArchitect CreatePage(bool hasOption = true)
  {
    var page = (MegaCrit.Sts2.Core.Models.Events.TheArchitect)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Models.Events.TheArchitect));
    AccessTools.PropertySetter(typeof(AbstractModel), "IsMutable").Invoke(page, new object[] { true });
    var choice = (MegaCrit.Sts2.Core.Events.EventOption)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Events.EventOption));
    AccessTools.Method(typeof(EventModel), "SetEventState").Invoke(page, new object[] { description,
     hasOption ? new[] { choice } : Array.Empty<MegaCrit.Sts2.Core.Events.EventOption>() });
    return page;
  }
  foreach (int count in new[] { 1, 2, 3, 4 })
  {
   var copies = Enumerable.Range(0, count).Select(_ => CreatePage()).ToArray();
   int changes = 0;
   foreach (var page in copies) page.StateChanged += _ => changes++;
   // One co-op player may still be on another dialogue page when the host
   // chooses the final difficulty option. Their copy has no matching callback.
   bool ready = finish(copies[^1], copies);
   Check(ready && changes == count && copies.All(page => page.IsFinished && page.CurrentOptions.Count == 0 && (bool)cleanup.GetValue(page)!),
    $"Architect final choice closes every player copy at once ({count} players)");
   foreach (var page in copies)
    Check(!finish(page, copies), "A repeated Architect choice cannot send a second ready vote");
   Check(changes == count, $"Architect publishes one final state per player ({count} players)");
   if (count > 1)
   {
    // A player who already finished receives no callback from the synchronizer.
    copies[0] = CreatePage();
    Check(finish(copies[0], copies), $"Already finished teammates do not block Act 4 ({count} players)");
   }
  }
  var mismatchedPages = new[] { CreatePage(false), CreatePage(), CreatePage(false) };
  Check(finish(mismatchedPages[1], mismatchedPages) && mismatchedPages.All(page => page.IsFinished),
   "Architect shared choice closes teammates on different dialogue pages");
  var missingFromSynchronizer = CreatePage();
  Check(finish(missingFromSynchronizer, Array.Empty<EventModel>()) && missingFromSynchronizer.IsFinished,
   "Architect choice closes its caller when the synchronizer list is temporarily empty");
 }

 static void Run(string modPath)
 {
  var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(modPath));
  mod.GetType("Act4Placeholder.PackedArt")!.GetField("UseMountedResources",
   BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null,false);
  var atomicWrite = mod.GetType("Act4Placeholder.ModSupport")!.GetMethod("WriteTextAtomically", BindingFlags.Static | BindingFlags.NonPublic)!;
  string atomicDir = Path.Combine(Path.GetTempPath(), "ascent-atomic-" + Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(atomicDir);
  try {
   string file = Path.Combine(atomicDir, "store.json");
   File.WriteAllText(file, "old");
   atomicWrite.Invoke(null, new object[] { file, "new" });
   Check(File.ReadAllText(file) == "new" && Directory.GetFiles(atomicDir).Length == 1,
    "Atomic store replacement preserves a complete file and removes its temporary file");
  } finally { Directory.Delete(atomicDir, true); }
  AuditPatchTargets(mod);
  CheckArchitectChoice(mod);
  AuditClassicPool(mod);
  string manifestPath=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(modPath)))!, "Act4FinalAscent.json");
  using (var manifest=System.Text.Json.JsonDocument.Parse(File.ReadAllText(manifestPath)))
  {
   var version=mod.GetType("Act4Placeholder.ModEntry")!.GetField("ModVersion")!.GetRawConstantValue() as string;
   Check(version==manifest.RootElement.GetProperty("version").GetString(),"Runtime version matches the mod manifest");
  }
  AuditArtSettings(mod);
  AuditAncientsAndVisuals(mod);
  AuditClassicIntentLayout(mod);
  AuditCollectorThrone(mod);
  AuditBookChoiceRestore(mod);
  AuditConflictWarnings(mod);
  AuditLocalization(modPath);
  Check(!mod.GetReferencedAssemblies().Any(reference => reference.Name?.StartsWith("UnifiedSavePath", StringComparison.OrdinalIgnoreCase) == true),
      "Final Ascent has no Unified Save Path assembly dependency");
  var saveType = mod.GetType("Act4Placeholder.UnifiedSavePathPatches")!;
  var savePath = saveType.GetMethod("GetProfileSavesRelativePath", BindingFlags.Static | BindingFlags.NonPublic)!;
  bool originalSaveMode = UserDataPathProvider.IsRunningModded;
  try
  {
   UserDataPathProvider.IsRunningModded = true;
   Check((string)savePath.Invoke(null, new object[] { 2, false })! == "profile2/saves" &&
       UserDataPathProvider.IsRunningModded, "Vanilla save destination is explicit while modded mode stays active");
   UserDataPathProvider.IsRunningModded = false;
   Check((string)savePath.Invoke(null, new object[] { 2, true })! == "modded/profile2/saves" &&
       !UserDataPathProvider.IsRunningModded, "Modded save destination is explicit while vanilla mode stays active");
  }
  finally { UserDataPathProvider.IsRunningModded = originalSaveMode; }
  var finalRewards=mod.GetType("Act4Placeholder.ArchitectFinalRewardsPatch")!.GetMethod("FilterRewards",BindingFlags.Static|BindingFlags.NonPublic)!;
  var architect=(EncounterModel)RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder.Act4ArchitectBossEncounter")!);
  var cardReward=(MegaCrit.Sts2.Core.Rewards.CardReward)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Rewards.CardReward));
  var goldReward=(MegaCrit.Sts2.Core.Rewards.GoldReward)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Rewards.GoldReward));
  var rewards=new List<MegaCrit.Sts2.Core.Rewards.Reward>{cardReward,goldReward};
  finalRewards.Invoke(null,new object?[]{rewards,null});
  Check(rewards.Count==2,"Unrelated reward sets retain their card rewards");
  finalRewards.Invoke(null,new object?[]{rewards,architect});
  Check(rewards.Count==1 && ReferenceEquals(rewards[0],goldReward),"Architect rewards remove cards and preserve non-card rewards");
  rewards.Add(cardReward);
  finalRewards.Invoke(null,new object?[]{rewards,architect});
  Check(rewards.Count==1,"Architect filtering also removes cards appended by later reward hooks");
  var champType=mod.GetType("Act4Placeholder.Act4Champ")!;
  var champ=RuntimeHelpers.GetUninitializedObject(champType);
  var champEncounter=(EncounterModel)RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder.Act4ChampEncounter")!);
  Check(champEncounter.RoomType==RoomType.Elite,"Champ mid-act encounter retains elite routing and does not end the act");
  rewards.Add(cardReward);
  finalRewards.Invoke(null,new object?[]{rewards,champEncounter});
  Check(rewards.Count==2,"Architect-only card filter leaves miniboss reward handling to its own override");
  var machine=(MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MonsterMoveStateMachine)champType.GetMethod("GenerateMoveStateMachine",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(champ,null)!;
  Check(new[]{"HEAVY_SLASH","FACE_SLAP","DEFENSIVE_STANCE","GLOAT","ANGER","EXECUTE"}.All(machine.States.ContainsKey),"Champ state machine contains all six combat moves");
  var anger=(MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)machine.States["ANGER"];
  Check(anger.FollowUpState?.Id=="TELEGRAPHED_EXECUTE","Champ prepares the interruptible Execute after Anger");
  var angerThreshold=champType.GetMethod("IsAngerThreshold",BindingFlags.Static|BindingFlags.NonPublic)!;
  var executeThreshold=champType.GetMethod("ExecuteInterruptThreshold",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((bool)angerThreshold.Invoke(null,new object[]{252m,420m})! && !(bool)angerThreshold.Invoke(null,new object[]{253m,420m})!,
   "Champ queues Anger at 60 percent HP");
  Check((int)executeThreshold.Invoke(null,new object[]{420m})! == 63 && (int)executeThreshold.Invoke(null,new object[]{473m})! == 71,
   "Champ's interrupt threshold rounds up from 15 percent of actual max HP");
  Check(machine.States.Values.OfType<MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState>().All(m=>m.FollowUpState!=null && machine.States.ContainsKey(m.FollowUpState.Id)),"Every Champ move has a registered continuation");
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
  var foreignBoss=(EncounterModel)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Models.Encounters.TestSubjectBoss));
  typeof(ActModel).GetField("_rooms", BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(act, new RoomSet {Boss=foreignBoss});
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
  var foreignMap=new BlitzActMap(state);
  var foreignArgs=new object[]{state,3,foreignMap};
  patch.Invoke(null,foreignArgs);
  Check(ReferenceEquals(foreignArgs[2],foreignMap),"Another mod's fourth-act map stays unchanged");
  var support=mod.GetType("Act4Placeholder.ModSupport")!;
  support.GetMethod("EnsureAct4ArchitectBossConfigured",BindingFlags.Static|BindingFlags.NonPublic)!
   .Invoke(null,new object[]{state,3});
  Check(ReferenceEquals(act.BossEncounter,foreignBoss),"Opening another fourth-act map leaves its boss alone");
  var ownsSave=support.GetMethod("IsFinalAscentSave",BindingFlags.Static|BindingFlags.NonPublic)!;
  var savedForeign=new SerializableRun {
   CurrentActIndex=3,
   Acts=Enumerable.Range(0,4).Select(_=>new SerializableActModel{
    Id=new ModelId("ACT","GLORY"),
    SerializableRooms=new SerializableRoomSet {BossId=new ModelId("ENCOUNTER","OTHER_BOSS")}
   }).ToList()
  };
  Check(!(bool)ownsSave.Invoke(null,new object[]{savedForeign})!,"A fourth act alone does not identify a Final Ascent save");
  savedForeign.Acts[3].SerializableRooms.BossId=new ModelId("ENCOUNTER","ACT4_ARCHITECT_BOSS_ENCOUNTER");
  Check((bool)ownsSave.Invoke(null,new object[]{savedForeign})!,"Saved Glory-based Final Ascent runs retain their Architect identity");
  var architectEncounter = (EncounterModel)RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder.Act4ArchitectBossEncounter")!);
  var finalAct = (Glory)RuntimeHelpers.GetUninitializedObject(typeof(Glory));
  typeof(ActModel).GetField("_rooms", BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(finalAct, new RoomSet {Boss=architectEncounter});
  typeof(RunState).GetField("<Acts>k__BackingField", BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(state, new ActModel[]{act,act,act,finalAct});
  var args = new object[]{state,3,new BlitzActMap(state)};
  patch.Invoke(null,args);
  var map = (BlitzActMap)args[2];
  state.Map = map;
  var expected = new[] {MapPointType.Ancient, MapPointType.Unknown, MapPointType.Monster,
    MapPointType.Monster, MapPointType.Shop, MapPointType.Elite, MapPointType.Unknown,
    MapPointType.RestSite, MapPointType.Unknown, MapPointType.Boss};
  Check(map.GetMapPoints().Select(p=>p.PointType).SequenceEqual(expected), "Blitz Ascent contains supplies, one shop, elite, rest and final boss in order");
  Check(map.GetMapPoints().Count(p=>p.PointType == MapPointType.Shop) == 1, "Blitz Ascent has one shop");
  Check(map.GetMapPoints().Last() == map.BossMapPoint, "Blitz route terminates at its boss");
  Check(map.GetMapPoints().TakeWhile(p=>p.PointType!=MapPointType.Elite).Count(p=>p.PointType==MapPointType.Shop)==1,"The Blitz shop precedes the first elite");
  Check(map.GetMapPoints().Count(p=>p.PointType==MapPointType.Monster)==2,"Both normal fights exist in the Blitz route");
  var unknownPatch=mod.GetType("Act4Placeholder.HookModifyUnknownMapPointRoomTypesAct4RewardPatch")!.GetMethod("Postfix",BindingFlags.Static|BindingFlags.NonPublic)!;
  foreach(int row in new[]{1,6,8}) {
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
  var setBrutal=mod.GetType("Act4Placeholder.AscentBalance")!.GetMethod("SetBrutal",BindingFlags.Static|BindingFlags.NonPublic)!;
  setBrutal.Invoke(null,new object[]{state,true});
  var brutalArgs=new object[]{state,3,new BlitzActMap(state)};
  patch.Invoke(null,brutalArgs);
  var brutal=(BlitzActMap)brutalArgs[2];
  var brutalExpected=expected;
  Check(brutal.GetMapPoints().Select(p=>p.PointType).SequenceEqual(brutalExpected),"Brutal Blitz keeps the one-shop route");
  state.Map=new BlitzActMap(SerializableActMap.FromActMap(brutal),state);
  Check(((BlitzActMap)state.Map).GetMapPoints().Select(p=>p.PointType).SequenceEqual(brutalExpected),
    "Brutal Blitz's shorter route survives a save and reload");
  foreach(var pair in new[]{(1,0),(6,1),(8,2)})
  {
   state.ActFloor=pair.Item1+1;
   Check((int)eventIndex.Invoke(null,new object[]{state})! == pair.Item2,"Brutal Blitz supply event resolves at row "+pair.Item1);
  }
  setBrutal.Invoke(null,new object[]{state,false});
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
  AuditWager(mod, state, map);
  AuditMidbossDominions(mod);
  var remainingJudgmentDamage=mod.GetType("Act4Placeholder.ArchitectJudgmentPower")!
   .GetMethod("RemainingDamage",BindingFlags.NonPublic|BindingFlags.Static)!;
  int JudgmentRemaining(int hp,int damage)=>(int)remainingJudgmentDamage.Invoke(null,new object[]{hp,damage})!;
  Check(JudgmentRemaining(600,0)==121 && JudgmentRemaining(600,120)==1 && JudgmentRemaining(600,121)==0 &&
   JudgmentRemaining(603,120)==1 && JudgmentRemaining(603,130)==0,"Judgment shows the exact damage needed to exceed its threshold");
  var judgmentBadgeReady=mod.GetType("Act4Placeholder.ArchitectJudgmentBadgePatch")!
   .GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static)!;
  judgmentBadgeReady.Invoke(null,new object?[]{null,null});
  Check(typeof(MegaCrit.Sts2.Core.Nodes.Combat.NPower).GetField("_model",BindingFlags.NonPublic|BindingFlags.Instance)?.FieldType
    == judgmentBadgeReady.GetParameters()[1].ParameterType,"Judgment badge skips power tiles whose model has not been assigned");
  foreach (var patchName in new[] {"NPowerOnHoveredPatch","NPowerOnUnhoveredPatch"}) {
   var hover=initializer.DeclaringType!.GetNestedType(patchName,BindingFlags.NonPublic)!
    .GetMethod("Prefix",BindingFlags.NonPublic|BindingFlags.Static)!;
   Check(!(bool)hover.Invoke(null,new object?[]{null,null})!,patchName+" skips tiles whose model has not been assigned");
  }
  AuditLogger(mod);
  var balance = mod.GetType("Act4Placeholder.AscentBalance")!;
  var coOpPhaseHp=balance.GetMethod("ArchitectCoOpHpFactor",BindingFlags.Static|BindingFlags.NonPublic)!;
  decimal CoOpPhaseFactor(int players,int phaseNumber,bool brutal=false)=>(decimal)coOpPhaseHp.Invoke(null,new object[]{players,phaseNumber,brutal})!;
  Check(Enumerable.Range(1,4).All(p=>CoOpPhaseFactor(1,p)==1m && CoOpPhaseFactor(1,p,true)==1m) &&
   new[]{2,3,4}.All(players=>Enumerable.Range(1,4).All(p=>CoOpPhaseFactor(players,p)==(p<=2?0.9m:1m))),
   "Normal co-op retains its existing early-phase HP reductions");
  Check(new[]{2,3,4}.All(players=>Enumerable.Range(1,4).Select(p=>CoOpPhaseFactor(players,p,true))
    .SequenceEqual(new[]{0.72m,0.648m,0.78m,0.75m})),
   "Brutal co-op reduces HP independently in all four Architect phases");
  var oblivion=balance.GetMethod("OblivionBaseDamage",BindingFlags.Static|BindingFlags.NonPublic)!;
  int OblivionDamage(bool opening,int casts,bool brutal)=>(int)oblivion.Invoke(null,new object[]{opening,casts,brutal})!;
  Check(OblivionDamage(true,0,true)==3 && OblivionDamage(false,0,true)==6 && OblivionDamage(false,2,true)==8 &&
    OblivionDamage(true,0,false)==4 && OblivionDamage(false,2,false)==11,
   "Brutal co-op lowers the opening Oblivion beam and adds one damage per hit each full cast");
  var phase=balance.GetMethod("PhaseHpMultiplier",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((decimal)phase.Invoke(null,new object[]{state,4,4.5m})! == 2.5m,"Blitz fourth phase uses reduced HP scaling");
  typeof(RunState).GetProperty("GameMode")!.SetValue(state,GameMode.Standard);
  Check((decimal)phase.Invoke(null,new object[]{state,4,4.5m})! == 4.5m,"Standard fourth-phase HP remains unchanged");
  typeof(RunState).GetProperty("GameMode")!.SetValue(state,GameMode.Blitz);
  var scope = balance.GetMethod("IsBlitzAscent",BindingFlags.Static|BindingFlags.NonPublic)!;
  var tough = balance.GetMethod("HasToughEnemies",BindingFlags.Static|BindingFlags.NonPublic)!;
  var deadly = balance.GetMethod("HasDeadlyEnemies",BindingFlags.Static|BindingFlags.NonPublic)!;
  var brutalHp = balance.GetMethod("BrutalAscensionHpFactor",BindingFlags.Static|BindingFlags.NonPublic)!;
  var bossHp = balance.GetMethod("BrutalArchitectAscensionHpFactor",BindingFlags.Static|BindingFlags.NonPublic)!;
  var attack = balance.GetMethod("BrutalAttackFactor",BindingFlags.Static|BindingFlags.NonPublic)!;
  var deadlyAttack = balance.GetMethod("DeadlyAttackFactor",BindingFlags.Static|BindingFlags.NonPublic)!;
  var enemyHpFactor = balance.GetMethod("EnemyHpFactor",BindingFlags.Static|BindingFlags.NonPublic)!;
  var poweredAttackFactor = balance.GetMethod("PoweredAttackFactor",BindingFlags.Static|BindingFlags.NonPublic)!;
  var balancePlayers = new List<MegaCrit.Sts2.Core.Entities.Players.Player>();
  var balancePlayer = (MegaCrit.Sts2.Core.Entities.Players.Player)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Entities.Players.Player));
  typeof(RunState).GetField("_players",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(state,balancePlayers);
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
    int baseline = mode==GameMode.Blitz ? 2 : 3;
    int maximum = mode==GameMode.Blitz ? 5 : 10;
    decimal taper = Math.Max(0,level-baseline)/(decimal)(maximum-baseline);
    decimal expectedHp = 1m+Math.Min(level,baseline)*0.01m;
    Check((decimal)brutalHp.Invoke(null,new object[]{state})! == expectedHp &&
     (decimal)bossHp.Invoke(null,new object[]{state})! == expectedHp+taper*0.03m,
     $"Brutal HP tracks the {mode} ascension curve at A{level}");
    Check((decimal)deadlyAttack.Invoke(null,new object[]{state,true})! == 1m &&
     (decimal)deadlyAttack.Invoke(null,new object[]{state,false})! == (level >= (mode==GameMode.Blitz ? 4 : 9) ? 1.05m : 1m),
     $"Deadly Enemies layers a custom bonus only on custom attacks in {mode} A{level}");
    Check((decimal)enemyHpFactor.Invoke(null,new object[]{state})! == 0.96m &&
     (decimal)poweredAttackFactor.Invoke(null,new object[]{state})! == 0.95m,
     $"Act 4 uses the same small HP and attack reductions in {mode} A{level}");
    for(int players=1;players<=4;players++) {
     balancePlayers.Clear();
     balancePlayers.AddRange(Enumerable.Repeat(balancePlayer,players));
     decimal AttackFactor(int phaseNumber)=>(decimal)attack.Invoke(null,new object[]{state,phaseNumber})!;
     decimal otherEnemyFactor = 1.20m-taper*0.05m;
     Check(AttackFactor(0)==otherEnemyFactor && AttackFactor(1)==(players==1?otherEnemyFactor:1.05m-taper*0.05m) &&
      AttackFactor(2)==(players==1?otherEnemyFactor:1.05m-taper*0.10m) && AttackFactor(3)==AttackFactor(1) && AttackFactor(4)==AttackFactor(1),
      $"Brutal attack tuning tracks {mode} A{level} with {players} players");
    }
   }
  }
  var command=(MegaCrit.Sts2.Core.DevConsole.ConsoleCommands.AbstractConsoleCmd)Activator.CreateInstance(mod.GetType("Act4Placeholder.AscentTestConsoleCmd")!)!;
  Check(!command.Process(null,Array.Empty<string>()).success && !command.Process(null,new[]{"invalid"}).success,
   "Test shortcuts reject missing or invalid targets without changing a run");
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
  var storeType=support.GetNestedType("Act3SnapshotStore",BindingFlags.NonPublic)!;
  var entryType=support.GetNestedType("Act3SnapshotEntry",BindingFlags.NonPublic)!;
  var store=Activator.CreateInstance(storeType)!;
  var entry=Activator.CreateInstance(entryType)!;
  entryType.GetProperty("Key")!.SetValue(entry,"act3-roundtrip");
  entryType.GetProperty("Snapshot")!.SetValue(entry,history);
  var entriesProperty=storeType.GetProperty("Entries")!;
  ((System.Collections.IList)entriesProperty.GetValue(store)!).Add(entry);
  var serializedStore=System.Text.Json.JsonSerializer.Serialize(store,storeType);
  var restoredStore=System.Text.Json.JsonSerializer.Deserialize(serializedStore,storeType)!;
  var restoredEntry=((System.Collections.IList)entriesProperty.GetValue(restoredStore)!)[0];
  Check((string?)entryType.GetProperty("Key")!.GetValue(restoredEntry)=="act3-roundtrip" &&
   ((RunHistory)entryType.GetProperty("Snapshot")!.GetValue(restoredEntry)!).GameMode==GameMode.Blitz,
   "Act 3 snapshot stores preserve the key and native run history through disk serialization");
  var label=mod.GetType("Act4Placeholder.SingleplayerRunSlotsPatches")!.GetMethod("GetRunTypeLabel",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((string)label.Invoke(null,new object[]{run})! == "Blitz Run","Saved Blitz runs are labelled correctly");
 }

 static void AuditWager(Assembly mod, RunState state, BlitzActMap blitzMap)
 {
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
  var wager=mod.GetType("Act4Placeholder.ArchitectWager")!;
  var upcoming=wager.GetMethod("UpcomingElite",flags)!;
  var marker=wager.GetMethod("ChoiceMarker",flags)!;
  var coords=new List<MapCoord>{new(3,1)};
  typeof(RunState).GetField("_visitedMapCoords",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(state,coords);
  var blitzElite=(MapPoint)upcoming.Invoke(null,new object[]{state})!;
  Check(blitzElite.coord.row==5,"The Cache previews the upcoming Blitz midboss slot");

  typeof(RunState).GetField("_players",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(state,new List<MegaCrit.Sts2.Core.Entities.Players.Player>());
  state.Map=(ActMap)Activator.CreateInstance(mod.GetType("Act4Placeholder.ShortAct4Map")!,state)!;
  var standardElite=(MapPoint)upcoming.Invoke(null,new object[]{state})!;
  Check(standardElite.coord.row==4,"The Cache previews the Standard midboss after the branching paths");
  coords.Add(standardElite.coord);
  Check(upcoming.Invoke(null,new object[]{state})==null,"The wager does not offer a fight after the midboss slot");

  string key=(string)marker.Invoke(null,new object[]{standardElite.coord})!;
  var scale=wager.GetMethod("ScaleSavedBonus",flags)!;
  int SavedBonus(int amount,int count)=>(int)scale.Invoke(null,new object[]{amount,count})!;
  Check(SavedBonus(50,1)==50 && SavedBonus(50,2)==25 && SavedBonus(50,4)==25,"New wagers use 50 percent solo and 25 percent in co-op");
  Check(SavedBonus(40,1)==40 && SavedBonus(40,3)==20 && SavedBonus(30,3)==30 && SavedBonus(15,1)==15,"Accepted wagers keep their original HP bonuses");
  var choice=new MegaCrit.Sts2.Core.Runs.History.EventOptionHistoryEntry {
   Title=new MegaCrit.Sts2.Core.Localization.LocString("events","ACT4_DYNAMIC_TEXT"),
   Variables=new Dictionary<string,object>{{key,true}}
  };
  string json=System.Text.Json.JsonSerializer.Serialize(choice);
  var restored=System.Text.Json.JsonSerializer.Deserialize<MegaCrit.Sts2.Core.Runs.History.EventOptionHistoryEntry>(json);
  Check(restored.Variables?.ContainsKey(key)==true,"The wager's event-history marker survives saving and loading");
  state.Map=blitzMap;
  coords.Clear();
  coords.Add(new MapCoord(3,1));
  var shopSwap=mod.GetType("Act4Placeholder.BlitzAscentRoute")!
   .GetMethod("LegacySoloRestSwapCandidate",flags)!;
  var playersField=typeof(RunState).GetField("_players",BindingFlags.NonPublic|BindingFlags.Instance)!;
  var soloPlayer=(MegaCrit.Sts2.Core.Entities.Players.Player)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Entities.Players.Player));
  var players=new List<MegaCrit.Sts2.Core.Entities.Players.Player>{soloPlayer};
  playersField.SetValue(state,players);
  Check(shopSwap.Invoke(null,new object[]{state})==null,"New one-shop Blitz routes do not offer a shop swap");
  var changedFight=blitzMap.GetPoint(new MapCoord(3,3))!;
  changedFight.PointType=MapPointType.Shop; // Simulate a previously saved two-shop route.
  var secondShop=(MapPoint)shopSwap.Invoke(null,new object[]{state})!;
  secondShop.PointType=MapPointType.RestSite;
  var swappedMap=new BlitzActMap(SerializableActMap.FromActMap(blitzMap),state);
  Check(secondShop.coord.row==4 && swappedMap.GetPoint(secondShop.coord)?.PointType==MapPointType.RestSite &&
   swappedMap.GetPoint(new MapCoord(3,3))?.PointType==MapPointType.Shop &&
   shopSwap.Invoke(null,new object[]{state})==null,"Solo Blitz can trade only its second pre-elite shop for a saved rest site");
  secondShop.PointType=MapPointType.Shop;
  players.Add(soloPlayer);
  Check(shopSwap.Invoke(null,new object[]{state})==null,"Existing co-op Blitz routes do not offer the solo shop swap");
  changedFight.PointType=MapPointType.Monster;
  players.Clear();
  coords.Clear();
 }

 static void AuditCollectorThrone(Assembly mod)
 {
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
  var layout=mod.GetType("Act4Placeholder.CollectorThroneLayout")!;
  var fit=layout.GetMethod("Calculate",flags)!;
  var torch=layout.GetMethod("TorchPosition",flags)!;
  var propMethod=layout.GetMethod("KilnThroneRegion",flags)!;
  var arenaSeat=(Godot.Vector2)layout.GetField("ArenaSeat",flags)!.GetValue(null)!;
  var kilnSeat=(Godot.Vector2)layout.GetField("KilnSeatContact",flags)!.GetValue(null)!;
  var kilnSize=new Godot.Vector2(3840,2160);
  var throneSize=new Godot.Vector2(1101,1428);
  var prop=(Godot.Rect2)propMethod.Invoke(null,new object[]{kilnSize,throneSize})!;
  Check((prop.Position+prop.Size*kilnSeat).DistanceTo(kilnSize*arenaSeat)<.01f &&
   Math.Abs(prop.Size.X/prop.Size.Y-throneSize.X/throneSize.Y)<.001f &&
   prop.Position.X>0 && prop.Position.Y>0 && prop.End.X<kilnSize.X && prop.End.Y<kilnSize.Y,
   "Kiln District throne preserves the sprite proportions and aligns the cushion to the shared seat");
  foreach(var (source,normalizedSeat) in new[]{
   (new Godot.Vector2(1920,1080),arenaSeat),
   (kilnSize,arenaSeat)})
  foreach(var view in new[]{new Godot.Vector2(1280,960),new Godot.Vector2(1280,800),new Godot.Vector2(1920,1080),
   new Godot.Vector2(3440,1440),new Godot.Vector2(5120,1440),new Godot.Vector2(720,1280)})
  {
   var sourceSeat=source*normalizedSeat;
   var placement=((Godot.Rect2 Art,Godot.Vector2 Seat,float Scale))fit.Invoke(null,new object[]{view,source,sourceSeat})!;
   var near=(Godot.Vector2)torch.Invoke(null,new object[]{view,placement.Art,0})!;
   var far=(Godot.Vector2)torch.Invoke(null,new object[]{view,placement.Art,1})!;
   Check((placement.Art.Position+sourceSeat*placement.Scale).DistanceTo(placement.Seat)<.01f &&
    placement.Seat.X>far.X && far.X>near.X && far.Y>near.Y && near.Y>placement.Seat.Y &&
    placement.Seat.X<view.X && far.Y<view.Y && placement.Art.HasPoint(near) && placement.Art.HasPoint(far),
    "Collector remains on her seat with both Torch Heads on the floor to the left: "+source+" / "+view);
   Check(Math.Abs(near.X - view.X * .535f) < .01f && far.X <= view.X * .6151f &&
    far.X - near.X >= .0799f * view.X && far.Y <= view.Y * .7351f,
    "The right Torch Head clears the throne ramp and keeps its distance from the left summon: "+view);
  }
  var valid=mod.GetType("Act4Placeholder.AscentTestConsoleCmd")!.GetMethod("ValidArguments",flags)!;
  bool Valid(params string[] args)=>(bool)valid.Invoke(null,new object[]{args})!;
  Check(Valid("midboss","champ") && Valid("midboss","collector") && Valid("midboss","automaton") &&
   !Valid("midboss") && !Valid("midboss","architect") && !Valid("boss","collector") && Valid("boss"),
   "The Ascent test shortcut recognizes the three midbosses and rejects invalid arguments");
  Check(Valid("intervene") && Valid("intervene","awakened") && Valid("intervene","time") &&
   Valid("intervene","donudeca") && !Valid("intervene","collector") && !Valid("intervene","time","extra"),
   "Architect intervention shortcut accepts only the three Act 3 follow-up choices");
 }

 static void AuditMidbossDominions(Assembly mod)
 {
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
  const BindingFlags instance=BindingFlags.NonPublic|BindingFlags.Instance;
  var factor = mod.GetType("Act4Placeholder.ModSupport")!.GetMethod("NormalEncounterHpFactor",flags)!;
  decimal HpFactor(Type type) => (decimal)factor.Invoke(null,new object[]{RuntimeHelpers.GetUninitializedObject(type)})!;
  Check(HpFactor(typeof(MegaCrit.Sts2.Core.Models.Monsters.DevotedSculptor)) == 1.8m &&
        HpFactor(typeof(MegaCrit.Sts2.Core.Models.Monsters.SlimedBerserker)) == 1.7m &&
        HpFactor(typeof(MegaCrit.Sts2.Core.Models.Monsters.TurretOperator)) == 2.3m &&
        HpFactor(typeof(MegaCrit.Sts2.Core.Models.Monsters.ScrollOfBiting)) == 2m,
        "Normal-fight HP factors vary by monster and retain the fallback");
  var dominion=mod.GetType("Act4Placeholder.Act4MidbossDominion")!;
  var ruleType=dominion.GetNestedType("Rule",BindingFlags.NonPublic)!;
  var fightBonus=dominion.GetMethod("FightBonus",flags)!;
  foreach(var mode in new[]{GameMode.Standard,GameMode.Blitz})
  {
   var bonuses=Enum.GetValues(ruleType).Cast<object>()
    .Select(rule=>((int,int))fightBonus.Invoke(null,new object[]{mode,rule,false})!);
   Check(bonuses.SequenceEqual(mode==GameMode.Blitz ? new[]{(2,6),(3,8),(1,5)} : new[]{(3,8),(4,10),(2,6)}),
    $"Dominion bonuses use the tuned Strength and Block values in {mode}");
   var veteranBonuses=Enum.GetValues(ruleType).Cast<object>()
    .Select(rule=>((int,int))fightBonus.Invoke(null,new object[]{mode,rule,true})!);
   Check(veteranBonuses.SequenceEqual(mode==GameMode.Blitz ? new[]{(3,9),(4,11),(2,7)} : new[]{(4,11),(5,13),(3,8)}),
    $"Veteran Dominion bonuses pressure all three normal fights in {mode}");
  }
  var supports=dominion.GetMethod("SupportsMode",flags)!;
  Check(Enum.GetValues<GameMode>().All(mode=>(bool)supports.Invoke(null,new object[]{mode})! == (mode is GameMode.Standard or GameMode.Blitz)),
   "Act 4 midboss Dominions run in Standard and Blitz only");
  var applies=dominion.GetMethod("AppliesToRoom",flags)!;
  var room=(CombatRoom)RuntimeHelpers.GetUninitializedObject(typeof(CombatRoom));
  var combat=(MegaCrit.Sts2.Core.Combat.CombatState)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Combat.CombatState));
  typeof(CombatRoom).GetField("<CombatState>k__BackingField",instance)!.SetValue(room,combat);
  var encounterField=combat.GetType().GetField("_encounter",instance)!;
  foreach(var entry in new[]{
   (typeof(MegaCrit.Sts2.Core.Models.Encounters.Mocks.MockMonsterEncounter),true),
   (mod.GetType("Act4Placeholder.Act4ChampEncounter")!,false),
   (mod.GetType("Act4Placeholder.Act4ArchitectBossEncounter")!,false)})
  {
   encounterField.SetValue(combat,RuntimeHelpers.GetUninitializedObject(entry.Item1));
   Check((bool)applies.Invoke(null,new object[]{room})! == entry.Item2,"Dominion room scope: "+entry.Item1.Name);
  }
  var crossed=dominion.GetMethod("CrossedHalfHp",flags)!;
  bool Crossed(decimal hp,decimal max,decimal delta)=>(bool)crossed.Invoke(null,new object[]{hp,max,delta})!;
  Check(Crossed(49,100,-1) && Crossed(50,101,-1) && !Crossed(50,100,-1) &&
    !Crossed(45,100,-3) && !Crossed(0,100,-70),"Champ's Dominion triggers on a living enemy's crossing below half HP");

  MegaCrit.Sts2.Core.Entities.Creatures.Creature Enemy(int hp,int max,uint id)
  {
   var type=typeof(MegaCrit.Sts2.Core.Entities.Creatures.Creature);
   var enemy=(MegaCrit.Sts2.Core.Entities.Creatures.Creature)RuntimeHelpers.GetUninitializedObject(type);
   type.GetField("_currentHp",instance)!.SetValue(enemy,hp);
   type.GetField("_maxHp",instance)!.SetValue(enemy,max);
   enemy.CombatId=id;
   return enemy;
  }
  var defeated=Enemy(0,150,0);
  var lowHpStrong=Enemy(2,100,2);
  var otherStrong=Enemy(90,100,3);
  var weaker=Enemy(75,75,1);
  var toughest=dominion.GetMethod("ToughestSurvivor",flags)!;
  Check(ReferenceEquals(toughest.Invoke(null,new object[]{new[]{defeated,weaker,otherStrong,lowHpStrong},defeated}),lowHpStrong),
   "Collector's Dominion uses Max HP and breaks ties by synchronized combat ID");
  Check(toughest.Invoke(null,new object[]{new[]{defeated},defeated})==null,"Collector's Dominion skips a fight with no survivors");
 }

 static void AuditClassicPool(Assembly mod)
 {
  var pool=mod.GetType("Act4Placeholder.ClassicMinibossPool")!;
  var arena=mod.GetType("Act4Placeholder.ClassicCityBackground")!.GetMethod("StyleFor",BindingFlags.Static|BindingFlags.NonPublic)!;
  foreach(var pair in new[]{("Act4ChampEncounter","city"),("Act4CollectorEncounter","collector"),("Act4BronzeAutomatonEncounter","city"),("Act4ArchitectBossEncounter",(string?)null)})
  {
   var encounter=RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder."+pair.Item1)!);
   Check((string?)arena.Invoke(null,new[]{encounter})==pair.Item2,"Original City arena is scoped correctly: "+pair.Item1);
  }
  var index=pool.GetMethod("SeededIndex",BindingFlags.Static|BindingFlags.NonPublic)!;
  int Pick(string seed,int row=6)=>(int)index.Invoke(null,new object[]{seed,row,3,3})!;
  Check(Pick("fixed-seed")==Pick("fixed-seed"),"Classic miniboss selection is stable for the same seed and map slot");
  var recorded=pool.GetMethod("RecordedIndex",BindingFlags.Static|BindingFlags.NonPublic)!;
  var icons=mod.GetType("Act4Placeholder.ClassicMinibossIcons")!.GetMethod("IconStem",BindingFlags.Static|BindingFlags.NonPublic)!;
  var fitIcon=mod.GetType("Act4Placeholder.ClassicMinibossIcons")!.GetMethod("ArtworkRect",BindingFlags.Static|BindingFlags.NonPublic)!;
  foreach(var size in new[]{new Godot.Vector2I(1200,1200),new Godot.Vector2I(600,1200),new Godot.Vector2I(1200,600),new Godot.Vector2I(1,5000)})
  {
   var rect=(Godot.Rect2I)fitIcon.Invoke(null,new object[]{size})!;
   Check(Math.Max(rect.Size.X,rect.Size.Y)==176 && rect.Size.X>0 && rect.Size.Y>0,"Custom icon visible extent matches the revised in-game size: "+size);
   Check(Math.Abs(rect.Position.X*2+rect.Size.X-256)<=1 && Math.Abs(rect.Position.Y*2+rect.Size.Y-256)<=1,"Custom icon artwork stays centered without changing its control or hitbox: "+size);
  }
  var square=(Godot.Rect2I)fitIcon.Invoke(null,new object[]{new Godot.Vector2I(1254,1254)})!;
  Check(square==new Godot.Rect2I(40,40,176,176),"Square custom icons retain moderate transparent padding");
  var tall=(Godot.Rect2I)fitIcon.Invoke(null,new object[]{new Godot.Vector2I(600,1200)})!;
  Check(tall.Size==new Godot.Vector2I(88,176),"Tall custom symbols retain their aspect ratio");
  var fitTopBar=mod.GetType("Act4Placeholder.ClassicMinibossIcons")!.GetMethod("TopBarArtworkRect",BindingFlags.Static|BindingFlags.NonPublic)!;
  var topBarRect=(Godot.Rect2I)fitTopBar.Invoke(null,new object[]{new Godot.Vector2I(1000,1000)})!;
  Check(topBarRect==new Godot.Rect2I(8,8,240,240),"Architect top-bar artwork fills the smaller boss slot");
  var fitRole=mod.GetType("Act4Placeholder.ClassicMinibossIcons")!.GetMethod("ArtworkRectFor",BindingFlags.Static|BindingFlags.NonPublic)!;
  var architectRect=(Godot.Rect2I)fitRole.Invoke(null,new object[]{new Godot.Vector2I(1000,1254),true})!;
  Check(architectRect.Size.Y==224 && architectRect.Position.Y==16,"Architect compensates for the smaller native boss-icon slot");
  Check((Godot.Rect2I)fitRole.Invoke(null,new object[]{new Godot.Vector2I(1254,1254),false})! == square,"All three classic minibosses share the same revised sizing policy");
  var outlineMethod=mod.GetType("Act4Placeholder.ClassicMinibossIcons")!.GetMethod("OutlinePixels",BindingFlags.Static|BindingFlags.NonPublic)!;
  byte[] Mask(byte[] pixels,int radius)=>(byte[])outlineMethod.Invoke(null,new object[]{pixels,7,7,radius})!;
  var source=new byte[7*7*4];source[(3*7+3)*4+3]=255;
  var border=Mask(source,1);
  Check(Enumerable.Range(0,49).Count(i=>border[i*4+3]>0)==9 && border[(3*7+3)*4+3]==255,"Native-style outline is a filled expanded silhouette, not a hollow colored rim");
  Check(Enumerable.Range(0,49).All(i=>border[i*4]==255 && border[i*4+1]==255 && border[i*4+2]==255),"Outline pixels are white so native UI modulation supplies their color");
  Check(Enumerable.Range(0,49).Count(i=>source[i*4+3]>0)==1 && Enumerable.Range(0,49).All(i=>Mask(source,0)[i*4+3]==source[i*4+3]),"Outline generation leaves icon alpha intact and zero-radius masks preserve it");
  var soft=new byte[7*7*4];soft[3]=128;var edge=Mask(soft,1);
  Check(Enumerable.Range(0,49).Count(i=>edge[i*4+3]>0)==4 && edge[3]==128,"Outline generation clips at image edges and preserves antialiased alpha");
  Check(Enumerable.Range(0,49).All(i=>Mask(new byte[7*7*4],1)[i*4+3]==0),"Transparent icon regions do not produce opaque outline backgrounds");
  Check(architectRect.Position.X>=6 && architectRect.Position.Y>=6 && architectRect.End.X<=250 && architectRect.End.Y<=250,"Architect outline has sufficient transparent margin to avoid clipping");
  var outlineEdge=mod.GetType("Act4Placeholder.ClassicMinibossIcons")!.GetMethod("OutlineEdge",BindingFlags.Static|BindingFlags.NonPublic)!;
  var sides=new[]{Godot.Side.Left,Godot.Side.Top,Godot.Side.Right,Godot.Side.Bottom};
  var anchors=new[]{0f,0f,1f,1f};var offsets=new[]{-20f,-20f,20f,20f};
  var childEdges=sides.Select((side,i)=>((float Anchor,float Offset))outlineEdge.Invoke(null,new object[]{true,side,anchors[i],offsets[i]})!).ToArray();
  Check(childEdges.Select(e=>e.Anchor).SequenceEqual(anchors) && childEdges.All(e=>e.Offset==0),"Native child outlines fill the icon itself without applying its outer padding twice");
  var siblingEdges=sides.Select((side,i)=>((float Anchor,float Offset))outlineEdge.Invoke(null,new object[]{false,side,anchors[i],offsets[i]})!).ToArray();
  Check(siblingEdges.Select(e=>e.Anchor).SequenceEqual(anchors) && siblingEdges.Select(e=>e.Offset).SequenceEqual(offsets),"Sibling outlines retain icon offsets when both controls share a parent");
  var identities=new[]{("ACT4_CHAMP_ENCOUNTER","champ"),("ACT4_COLLECTOR_ENCOUNTER","collector"),("ACT4_BRONZE_AUTOMATON_ENCOUNTER","automaton")};
  foreach(var identity in identities)
  {
   int bossIndex=(int)recorded.Invoke(null,new object[]{identity.Item1})!;
   Check((string)icons.Invoke(null,new object[]{bossIndex})! == identity.Item2,"Saved encounter maps to the correct boss portrait: "+identity.Item2);
  }
  var mapState=(RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
  var coord=new MapPoint(3,6).coord;
  typeof(RunState).GetField("_currentActIndex",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(mapState,3);
  typeof(RunState).GetField("_visitedMapCoords",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(mapState,new List<MapCoord>{coord,new MapPoint(3,9).coord});
  var history=Enumerable.Range(0,4).Select(_=>new List<MegaCrit.Sts2.Core.Runs.History.MapPointHistoryEntry>()).ToList();
  for(int i=0;i<=6;i++)history[3].Add(new MegaCrit.Sts2.Core.Runs.History.MapPointHistoryEntry());
  var savedRoom=new MegaCrit.Sts2.Core.Runs.History.MapPointRoomHistoryEntry{RoomType=RoomType.Elite,ModelId=new ModelId("ENCOUNTER","ACT4_CHAMP_ENCOUNTER")};
  history[3][6].Rooms.Add(savedRoom);
  typeof(RunState).GetField("_mapPointHistory",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(mapState,history);
  var pointIcon=pool.GetMethod("IndexForPoint",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((int)pointIcon.Invoke(null,new object[]{mapState,coord})! == 0,"Visited legacy Champ fight uses its recorded portrait without rerolling");
  savedRoom.ModelId=new ModelId("ENCOUNTER","ACT4_COLLECTOR_ENCOUNTER");
  Check((int)pointIcon.Invoke(null,new object[]{mapState,coord})! == 1,"Visited Collector fight resolves its saved icon");
  savedRoom.ModelId=new ModelId("ENCOUNTER","OTHER_ELITE");
  Check((int)pointIcon.Invoke(null,new object[]{mapState,coord})! == -1,"Previously visited ordinary elites retain their native icons");
  var counts=new int[3];for(int i=0;i<1200;i++)counts[Pick("seed-"+i)]++;
  Check(counts.All(n=>n>300 && n<500),"Seeded pool reaches all three minibosses with approximately equal frequency");
  var isBoss=pool.GetMethod("IsMiniboss",BindingFlags.Static|BindingFlags.NonPublic)!;
  foreach(string type in new[]{"Act4ChampEncounter","Act4CollectorEncounter","Act4BronzeAutomatonEncounter"})
  {
   var encounter=(EncounterModel)RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder."+type)!);
   Check((bool)isBoss.Invoke(null,new object[]{encounter})! && encounter.RoomType==RoomType.Elite,"Classic miniboss retains elite rewards and continues the route: "+type);
  }
  Check(!(bool)isBoss.Invoke(null,new object?[]{null})!,"Unrelated rooms cannot receive classic miniboss rewards");
  var waitForQueue=mod.GetType("Act4Placeholder.Act4ArchitectBoss")!.GetMethod("WaitForRetaliationQueueAsync",BindingFlags.Static|BindingFlags.NonPublic)!;
  int pendingChoices=2;
  var queueDrained=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
  Func<bool> isEmpty=()=>Volatile.Read(ref pendingChoices)==0;
  Func<Task> becameEmpty=()=>queueDrained.Task;
  var wait=(Task)waitForQueue.Invoke(null,new object[]{isEmpty,becameEmpty})!;
  Check(!wait.IsCompleted,"Retaliation waits while co-op player choices are pending");
  Interlocked.Decrement(ref pendingChoices);
  Check(!wait.IsCompleted,"Retaliation does not interrupt after only one player resolves a choice");
  Interlocked.Decrement(ref pendingChoices);queueDrained.SetResult(true);
  Check(wait.Wait(TimeSpan.FromSeconds(3)),"Retaliation proceeds once all player choices finish");
  var playerType=typeof(MegaCrit.Sts2.Core.Entities.Players.Player);
  var firstPlayer=(MegaCrit.Sts2.Core.Entities.Players.Player)RuntimeHelpers.GetUninitializedObject(playerType);
  var secondPlayer=(MegaCrit.Sts2.Core.Entities.Players.Player)RuntimeHelpers.GetUninitializedObject(playerType);
  playerType.GetField("<NetId>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(firstPlayer,1ul);
  playerType.GetField("<NetId>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(secondPlayer,2ul);
  var queueSetType=typeof(MegaCrit.Sts2.Core.GameActions.Multiplayer.ActionQueueSet);
  var actualQueues=(MegaCrit.Sts2.Core.GameActions.Multiplayer.ActionQueueSet)RuntimeHelpers.GetUninitializedObject(queueSetType);
  var innerQueueType=queueSetType.GetNestedType("ActionQueue",BindingFlags.NonPublic)!;
  var allQueues=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(innerQueueType))!;
  object MakeQueue() {
   var queue=RuntimeHelpers.GetUninitializedObject(innerQueueType);
   innerQueueType.GetField("actions")!.SetValue(queue,new List<MegaCrit.Sts2.Core.GameActions.GameAction>());
   allQueues.Add(queue);return queue;
  }
  var firstQueue=MakeQueue();var secondQueue=MakeQueue();
  queueSetType.GetField("_actionQueues",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(actualQueues,allQueues);
  var firstActions=(List<MegaCrit.Sts2.Core.GameActions.GameAction>)innerQueueType.GetField("actions")!.GetValue(firstQueue)!;
  var secondActions=(List<MegaCrit.Sts2.Core.GameActions.GameAction>)innerQueueType.GetField("actions")!.GetValue(secondQueue)!;
  var actionType=mod.GetType("Act4Placeholder.Act4ArchitectQueuedRetaliationAction")!;
  var stepType=mod.GetType("Act4Placeholder.RetaliationStep")!;
  var payloadType=mod.GetType("Act4Placeholder.NetAct4ArchitectQueuedRetaliationAction")!;
  var wireFields=new[] {"Step","Round","Phase"}.Select(name=>payloadType.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!).ToArray();
  foreach(var step in Enum.GetValues(stepType))
  {
   var action=(MegaCrit.Sts2.Core.GameActions.GameAction)Activator.CreateInstance(actionType,
    BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{secondPlayer,step,273,3},null)!;
   var packetWriter=new MegaCrit.Sts2.Core.Multiplayer.Serialization.PacketWriter();
   action.ToNetAction().Serialize(packetWriter);
   var packetReader=new MegaCrit.Sts2.Core.Multiplayer.Serialization.PacketReader();
   packetReader.Reset(packetWriter.Buffer);
   var decoded=(MegaCrit.Sts2.Core.GameActions.Multiplayer.INetAction)Activator.CreateInstance(payloadType)!;
   decoded.Deserialize(packetReader);
   var reconstructed=decoded.ToGameAction(secondPlayer);
   Check(reconstructed.OwnerId==secondPlayer.NetId && wireFields.Select(field=>(int)field.GetValue(reconstructed.ToNetAction())!)
    .SequenceEqual(new[]{Convert.ToInt32(step),273,3}),$"Architect retaliation {step} preserves owner, round, and phase over the network");
  }
  var interventionActionType=mod.GetType("Act4Placeholder.Act4MidbossInterventionAction")!;
  var interventionStepType=mod.GetType("Act4Placeholder.InterventionStep")!;
  var interventionPayloadType=mod.GetType("Act4Placeholder.NetAct4MidbossInterventionAction")!;
  var interventionFields=new[]{"Step","Round"}.Select(name=>interventionPayloadType.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!).ToArray();
  foreach(var step in Enum.GetValues(interventionStepType))
  {
   var action=(MegaCrit.Sts2.Core.GameActions.GameAction)Activator.CreateInstance(interventionActionType,
    BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{secondPlayer,step,273},null)!;
   var packetWriter=new MegaCrit.Sts2.Core.Multiplayer.Serialization.PacketWriter();
   action.ToNetAction().Serialize(packetWriter);
   var packetReader=new MegaCrit.Sts2.Core.Multiplayer.Serialization.PacketReader();
   packetReader.Reset(packetWriter.Buffer);
   var decoded=(MegaCrit.Sts2.Core.GameActions.Multiplayer.INetAction)Activator.CreateInstance(interventionPayloadType)!;
   decoded.Deserialize(packetReader);
   var reconstructed=decoded.ToGameAction(secondPlayer);
   Check(reconstructed.OwnerId==secondPlayer.NetId && interventionFields.Select(field=>(int)field.GetValue(reconstructed.ToNetAction())!)
    .SequenceEqual(new[]{Convert.ToInt32(step),273}),$"Midboss intervention {step} preserves owner and round over the network");
  }
  var retaliation=(MegaCrit.Sts2.Core.GameActions.GameAction)Activator.CreateInstance(actionType,firstPlayer)!;
  var selecting=(MegaCrit.Sts2.Core.GameActions.GameAction)Activator.CreateInstance(actionType,secondPlayer)!;
  firstActions.Add(retaliation);
  var inspect=mod.GetType("Act4Placeholder.Act4ArchitectBoss")!.GetMethod("TryGetOtherQueuedActions",BindingFlags.Static|BindingFlags.NonPublic)!;
  object[] inspectArgs={actualQueues,retaliation,false};
  Check((bool)inspect.Invoke(null,inspectArgs)! && !(bool)inspectArgs[2],"Retaliation executes when it is the only queued action");
  secondActions.Add(selecting);
  typeof(MegaCrit.Sts2.Core.GameActions.GameAction).GetProperty("State")!.SetValue(selecting,MegaCrit.Sts2.Core.Entities.Actions.GameActionState.GatheringPlayerChoice);
  inspectArgs=new object[]{actualQueues,retaliation,false};
  Check((bool)inspect.Invoke(null,inspectArgs)! && (bool)inspectArgs[2],"Retaliation detects a co-op choice that began after its enqueue");
  typeof(MegaCrit.Sts2.Core.GameActions.GameAction).GetProperty("State")!.SetValue(selecting,MegaCrit.Sts2.Core.Entities.Actions.GameActionState.WaitingForExecution);
  secondActions.Remove(selecting);
  inspectArgs=new object[]{actualQueues,retaliation,true};
  Check((bool)inspect.Invoke(null,inspectArgs)! && !(bool)inspectArgs[2],"Retaliation becomes safe once the other player's queue clears");
  inspectArgs=new object[]{actualQueues,selecting,false};
  Check(!(bool)inspect.Invoke(null,inspectArgs)!,"Retaliation fails closed when its own action is absent");

  var isPhaseTwoBeam=mod.GetType("Act4Placeholder.Act4ArchitectBoss")!.GetMethod("IsPhaseTwoBeam",BindingFlags.Static|BindingFlags.NonPublic)!;
  bool IsPhaseTwoBeam(string move)=>(bool)isPhaseTwoBeam.Invoke(null,new object[]{move})!;
  Check(new[]{"PHASE_TWO_MULTI","PHASE_TWO_MULTI_STR","PHASE_TWO_RETALIATION_MULTI","PHASE_TWO_RETALIATION_MULTI_STR"}.All(IsPhaseTwoBeam)
   && new[]{"PHASE_TWO_HEAVY","PHASE_TWO_DEBUFF_STR","PHASE_TWO_STUNNED","PHASE_THREE_MULTI"}.All(move=>!IsPhaseTwoBeam(move)),
   "Brutal co-op Knight scheduling recognizes both phase 2 beams and their Strength variants");
  var architectConfig=mod.GetType("Act4Placeholder.Act4Config")!;
  Check((int)architectConfig.GetField("ArchitectP2MultiHits",BindingFlags.Static|BindingFlags.NonPublic)!.GetRawConstantValue()! == 4 &&
    (decimal)architectConfig.GetField("ArchitectBrutalCoOpKnightHpFactor",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)! == 0.65m,
    "Phase 2 keeps the four-hit beam and uses the intended Brutal co-op Knight HP factor");

  var thorns=mod.GetType("Act4Placeholder.Act4ArchitectBoss")!.GetMethod("ShadowThornsAmount",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check((int)thorns.Invoke(null,new object[]{false})! == 3 && (int)thorns.Invoke(null,new object[]{true})! == 4,
        "Architect Shadow Thorns uses the intended normal and Brutal damage");
  var encoreCap=mod.GetType("Act4Placeholder.Act4BrutalEncorePower")!
   .GetMethod("CappedHpLoss",BindingFlags.Static|BindingFlags.NonPublic)!;
  var timePowerType=mod.GetType("Act4Placeholder.Act4TimeEaterClockPower")!;
  var timeLimit=timePowerType
   .GetMethod("CardLimitForPlayers",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check(new[]{1,2,3,4}.Select(n=>(int)timeLimit.Invoke(null,new object[]{n})!).SequenceEqual(new[]{12,18,23,28}),
   "Time Warp uses the intended team card limits for one to four players");
  var timePower=(PowerModel)RuntimeHelpers.GetUninitializedObject(timePowerType);
  timePowerType.GetField("_cards",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(timePower,7);
  Check(timePower.StackType==PowerStackType.Counter && timePower.DisplayAmount==7,
   "Time Warp shows the current team card count beside its power icon");
  Check((decimal)encoreCap.Invoke(null,new object[]{550m,550m,1000m})! == 495m &&
        (decimal)encoreCap.Invoke(null,new object[]{60m,550m,20m})! == 5m &&
        (decimal)encoreCap.Invoke(null,new object[]{55m,550m,20m})! == 0m,
        "Brutal encore damage stops at ten percent even for burst and repeated hits");
  AuditClassicFightTuning(mod);
  AuditEncoreLayout(mod);
  AuditRestoredMinibossRewards(mod);
  var collectorType=mod.GetType("Act4Placeholder.Act4Collector")!;
  var collector=RuntimeHelpers.GetUninitializedObject(collectorType);
  var cm=(MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MonsterMoveStateMachine)collectorType.GetMethod("GenerateMoveStateMachine",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(collector,null)!;
  var mark=(MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)cm.States["MARK_TORCH"];
  Check(mark.FollowUpState?.Id=="TORCH_RALLY","Collector's mark telegraphs a full player round to stop Torch Rally");
  var mega = (MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)cm.States["MEGA_DEBUFF"];
  Check(mega.FollowUpState?.Id=="FIREBALL","Collector follows Mega Debuff with Fireball even with no Torch Heads");
  var awakened = mod.GetType("Act4Placeholder.Act4AwakenedOne")!;
  var firstForm = RuntimeHelpers.GetUninitializedObject(awakened);
  awakened.GetField("_turn",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(firstForm,1);
  var opening = (MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MonsterMoveStateMachine)awakened
   .GetMethod("GenerateMoveStateMachine", BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(firstForm,null)!;
  Check(opening.States["CHOOSE"].GetNextState(null!,null!)=="SOUL_STRIKE","Awakened One uses Soul Strike on its second action");
  collectorType.GetField("_turn",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(collector,4);
  Check(cm.States["CHOOSE"].GetNextState(null!,null!)=="MEGA_DEBUFF","Collector's Mega Debuff follows the Torch Rally on turn five");
  var orbType=mod.GetType("Act4Placeholder.Act4BronzeOrb")!;
  var priority=orbType.GetMethod("StasisPriority",BindingFlags.Static|BindingFlags.NonPublic)!;
  int Priority(MegaCrit.Sts2.Core.Entities.Cards.CardRarity rarity)=>(int)priority.Invoke(null,new object[]{rarity})!;
  Check(Priority(MegaCrit.Sts2.Core.Entities.Cards.CardRarity.Rare) > Priority(MegaCrit.Sts2.Core.Entities.Cards.CardRarity.Uncommon) &&
        Priority(MegaCrit.Sts2.Core.Entities.Cards.CardRarity.Uncommon) > Priority(MegaCrit.Sts2.Core.Entities.Cards.CardRarity.Common) &&
        Priority(MegaCrit.Sts2.Core.Entities.Cards.CardRarity.Common) > Priority(MegaCrit.Sts2.Core.Entities.Cards.CardRarity.Curse),
        "Stasis prioritizes rare playable cards over ordinary and status cards");
  var autoType=mod.GetType("Act4Placeholder.Act4BronzeAutomaton")!;
  var automaton=RuntimeHelpers.GetUninitializedObject(autoType);
  var am=(MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MonsterMoveStateMachine)autoType.GetMethod("GenerateMoveStateMachine",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(automaton,null)!;
  string next="SPAWN_ORBS";var actual=new List<string>();for(int i=0;i<8;i++){actual.Add(next);next=((MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)am.States[next]).FollowUpState!.Id;}
  Check(actual.SequenceEqual(new[]{"SPAWN_ORBS","FLAIL","BOOST","HYPER_BEAM","RECOVER","FLAIL","BOOST","HYPER_BEAM"}),"Automaton fires its first Hyper Beam on turn four and recovers afterward");
  var hyperHits=autoType.GetMethod("HyperBeamHits",BindingFlags.Static|BindingFlags.NonPublic)!;
  Check(Enumerable.Range(0,3).All(orbs=>(int)hyperHits.Invoke(null,new object[]{orbs})! == 1+orbs),"Each defeated Orb removes one Hyper Beam hit, to a minimum of one");
 }

 static void AuditEncoreLayout(Assembly mod)
 {
  var layout=mod.GetType("Act4Placeholder.ClassicEncoreLayout")!;
  const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
  var partyLayout=mod.GetType("Act4Placeholder.ClassicMidbossPartyLayoutPatch")!;
  var shift=partyLayout.GetMethod("PartyShift",flags)!.CreateDelegate<Func<Godot.Rect2,Godot.Rect2,bool,float>>();
  var vertical=partyLayout.GetMethod("PartyVerticalShift",flags)!.CreateDelegate<Func<Godot.Rect2,Godot.Rect2,int,float>>();
  var spacing=partyLayout.GetMethod("PlayerSpacingShift",flags)!.CreateDelegate<Func<Godot.Rect2,Godot.Rect2,float,float>>();
  var ostyOffset=partyLayout.GetMethod("OstyOffset",flags)!.CreateDelegate<Func<Godot.Vector2,Godot.Vector2>>();
  Check(ostyOffset(new Godot.Vector2(300,-75))==new Godot.Vector2(210,-10) &&
   ostyOffset(new Godot.Vector2(500,-75))==new Godot.Vector2(310,-10),
   "Osty stays near its owner even with a wide modded character hitbox");
  var front=new Godot.Rect2(100,250,170,240);
  var crowded=new Godot.Rect2(235,280,170,240);
  float space=spacing(front,crowded,18);
  Check(space==53 && spacing(front,new Godot.Rect2(crowded.Position+new Godot.Vector2(space,0),crowded.Size),18)==0 &&
   spacing(front,new Godot.Rect2(235,20,170,160),18)==0,
   "Overlapping co-op characters separate without moving a different height row");
  var fitBoss=layout.GetMethod("FitBoss",flags)!;
  foreach(var view in new[]{new Godot.Vector2(800,600),new Godot.Vector2(960,540),
   new Godot.Vector2(1280,720),new Godot.Vector2(1826,954),new Godot.Vector2(2560,1080)})
  {
   Godot.Rect2 Place(Godot.Rect2 box,(Godot.Vector2 Position,float Scale) p) =>
    new(p.Position+box.Position*p.Scale,box.Size*p.Scale);
   Godot.Rect2 Boss(string name,int width,int height)
   {
    var boss=RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder."+name)!);
    var box=new Godot.Rect2(-width/2,-height,width,height);
    return Place(box,((Godot.Vector2,float))fitBoss.Invoke(null,new object[]{box,view,boss})!);
   }

   var twins=new[]{Boss("Act4Donu",290,340),Boss("Act4Deca",290,340)};
   var bird=Boss("Act4AwakenedOne",430,185);
   float referenceWidth = Math.Min(view.X, view.Y * 16f / 9f);
   Check(bird.Size.X>=referenceWidth*.26f && twins.All(b=>b.Size.X>=referenceWidth*.16f),
    $"Follow-ups use the available boss lane at {view.X} by {view.Y}");
   foreach (int count in new[]{1,2,3,4})
   foreach (int pets in new[]{0,1,count}.Distinct())
   {
    // The game staggers the party in two rows and positions pets within
    // their owner's space. Keep that formation when checking viewport offsets.
    float native=referenceWidth/1920f*(count==1?1f:.82f);
    var floor=new Godot.Rect2(Godot.Vector2.Zero,view);
    var boxes=new List<Godot.Rect2>();
    var playerBoxes=new List<Godot.Rect2>();
    for(int i=0;i<count;i++)
    {
     var feet=new Godot.Vector2(view.X*.25f,view.Y*.70f)+new Godot.Vector2((i%2)*420-(i/2)*120,-(i/2)*120)*native;
     var playerBox=new Godot.Rect2(feet-new Godot.Vector2(180,335)*native,new Godot.Vector2(360,335)*native);
     boxes.Add(playerBox);
     playerBoxes.Add(playerBox);
     if(i<pets)boxes.Add(new Godot.Rect2(feet+new Godot.Vector2(30,-240)*native,new Godot.Vector2(230,250)*native));
    }
    var bounds=boxes.Aggregate((a,b)=>a.Merge(b));
    var playerBounds=playerBoxes.Aggregate((a,b)=>a.Merge(b));
    float dy=vertical(playerBounds,new Godot.Rect2(Godot.Vector2.Zero,view),count);
    var lowered=new Godot.Rect2(playerBounds.Position+new Godot.Vector2(0,dy),playerBounds.Size);
    Check((count==1 ? dy==0 : lowered.End.Y>=view.Y*.75f-.01f) &&
     Math.Abs(vertical(lowered,new Godot.Rect2(Godot.Vector2.Zero,view),count))<.01f,
     $"Co-op party height is stable after viewport layout: {count} players, {pets} pets, {view.X}x{view.Y}");
    foreach(bool encore in new[]{false,true})
    {
     float dx=shift(bounds,floor,encore);
     var moved=new Godot.Rect2(bounds.Position+new Godot.Vector2(dx,0),bounds.Size);
     Check(moved.Position.X>=-.01f && moved.End.X<view.X*(encore?.52f:.485f) &&
      Math.Abs(shift(moved,floor,encore))<.01f && (!encore || twins.Append(bird).All(b=>!moved.Intersects(b))),
      $"Native formation clears the enemy lane without resize drift: {count} players, {pets} pets, encore={encore}, {view.X}x{view.Y}");
    }
   }
  }
 }

 static void AuditClassicFightTuning(Assembly mod)
 {
  const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
  var tuning=mod.GetType("Act4Placeholder.ClassicMidbossTuning")!;
  var guard=mod.GetType("Act4Placeholder.ClassicEncoreBoss")!.GetMethod("OpeningBlock",flags)!;
  var roleType=tuning.GetNestedType("Role",BindingFlags.NonPublic)!;
  var balance=mod.GetType("Act4Placeholder.AscentBalance")!;
  var state=(RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
  var players=new List<MegaCrit.Sts2.Core.Entities.Players.Player>();
  var player=(MegaCrit.Sts2.Core.Entities.Players.Player)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Entities.Players.Player));
  typeof(RunState).GetField("_players",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(state,players);
  var setBrutal=balance.GetMethod("SetBrutal",flags)!;
  var hp=tuning.GetMethod("ScaleHp",flags)!;
  var attack=tuning.GetMethod("ScaleAttack",flags)!;
  var brutalAttack=tuning.GetMethod("BrutalAttackFactor",flags)!;
  var orbs=tuning.GetMethod("OrbStrength",flags)!;
  var hallway=balance.GetMethod("HallwayHpFactor",flags)!;
  int Hp(string role,int baseHp)=>(int)hp.Invoke(null,new object[]{baseHp,Enum.Parse(roleType,role),state})!;
  foreach(var mode in new[]{GameMode.Standard,GameMode.Blitz})
  {
   bool blitz=mode==GameMode.Blitz;
   typeof(RunState).GetProperty("GameMode")!.SetValue(state,mode);
   foreach(int playersCount in new[]{1,2,3,4})
   {
    players.Clear();
    players.AddRange(Enumerable.Repeat(player,playersCount));
    bool coOp=playersCount>1;
    int Block(bool twins)=>(int)guard.Invoke(null,new object[]{playersCount,blitz,twins})!;
    Check(Block(false)==2*Block(true) && Block(false)==(blitz?24:30)+(playersCount-1)*(blitz?12:14),
     $"Follow-up opening Block scales with team size and splits between the twins in {mode} {playersCount}P");
    foreach(bool brutal in new[]{false,true})
    {
     setBrutal.Invoke(null,new object[]{state,brutal});
     for(int level=0;level<=(blitz?5:10);level++)
     {
      typeof(RunState).GetProperty("AscensionLevel")!.SetValue(state,level);
      decimal taper=Math.Max(0,level-(blitz?2:3))/(blitz?3m:7m);
      bool lighter=blitz || coOp;
      decimal veteranHp=brutal?(coOp?1.08m:1.12m):1m;
      decimal bossFactor=(1m+(coOp?0.05m:0.10m)-0.05m*taper-(blitz?0.05m*taper:0m))*veteranHp;
      decimal summonFactor=(coOp?0.80m:0.90m)-(blitz?0.05m:0m);
      decimal followUpFactor=(new[]{.95m,1m,1.05m,1.10m}[playersCount-1]-(blitz?0.05m:0m)-0.05m*taper)*veteranHp;
      decimal attackFactor=(coOp?1.05m:1.10m)-taper*(coOp?0.10m:0.05m);
      bool matches=new[]{550,420,440,495,375,396}.All(baseHp=>Hp("Boss",baseHp)==(int)Math.Ceiling(baseHp*bossFactor))
       && new[]{38,45,28,30}.All(baseHp=>Hp("Summon",baseHp)==(int)Math.Ceiling(baseHp*summonFactor))
       && new[]{300,480,290,270,432,261}.All(baseHp=>Hp("FollowUp",baseHp)==(int)Math.Ceiling(baseHp*followUpFactor))
       && (int)attack.Invoke(null,new object[]{20,3,state})! == 20+(lighter?2:3)
       && (decimal)brutalAttack.Invoke(null,new object[]{state,false})! == attackFactor
       && (decimal)brutalAttack.Invoke(null,new object[]{state,true})! == attackFactor-0.05m
       && (int)orbs.Invoke(null,new object[]{state})! == (lighter?1:2)
       && (decimal)hallway.Invoke(null,new object[]{state})! == (blitz?0.95m:1m)*(1m-0.10m*taper);
      Check(matches,$"{mode} A{level} {(brutal?"Brutal":"Normal")} {playersCount}P scales classics and hallways");
     }
    }
   }
  }
 }
 static void AuditRestoredMinibossRewards(Assembly mod)
 {
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
  const BindingFlags instance=BindingFlags.NonPublic|BindingFlags.Instance;
  var patch=mod.GetType("Act4Placeholder.ClassicMinibossRewardsPatch")!;
  var scope=patch.GetMethod("IsRareCardReward",flags)!;
  foreach(var name in new[]{"Act4ChampEncounter","Act4CollectorEncounter","Act4BronzeAutomatonEncounter"})
  {
   var encounter=(EncounterModel)RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder."+name)!);
   Check((bool)scope.Invoke(null,new object[]{3,encounter,CardCreationSource.Encounter})!,"Rare-only card reward includes "+name);
   Check(!(bool)scope.Invoke(null,new object[]{2,encounter,CardCreationSource.Encounter})! && !(bool)scope.Invoke(null,new object[]{3,encounter,CardCreationSource.Shop})! && !(bool)scope.Invoke(null,new object[]{3,encounter,CardCreationSource.Other})!,"Rare miniboss reward cannot affect earlier acts, shops or event rewards: "+name);
  }
  var architect=(EncounterModel)RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder.Act4ArchitectBossEncounter")!);
  Check(!(bool)scope.Invoke(null,new object[]{3,architect,CardCreationSource.Encounter})!,"Architect finale remains outside the restored card reward");
  var options=new CardCreationOptions(Array.Empty<CardPoolModel>(),CardCreationSource.Encounter,CardRarityOddsType.EliteEncounter).WithFlags(CardCreationFlags.IsFromCombat);
  var rng=new MegaCrit.Sts2.Core.Random.Rng(123);options.WithRngOverride(rng);
  var rare=(CardCreationOptions)patch.GetMethod("RareOptions",flags)!.Invoke(null,new object[]{options})!;
  Check(rare.RarityOdds==CardRarityOddsType.BossEncounter && rare.Source==CardCreationSource.Encounter,"Restored reward uses native rare-only boss card odds");
  Check(ReferenceEquals(rare,options) && ReferenceEquals(rare.RngOverride,rng) && rare.Flags.HasFlag(CardCreationFlags.IsFromCombat),"Rare reward preserves combat flags and RNG for native upgrades and rerolls");
  var state=(RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
  typeof(RunState).GetField("_currentActIndex",instance)!.SetValue(state,3);
  var finalAct=(Glory)RuntimeHelpers.GetUninitializedObject(typeof(Glory));
  typeof(ActModel).GetField("_rooms",instance)!.SetValue(finalAct,new RoomSet {Boss=architect});
  typeof(RunState).GetField("<Acts>k__BackingField",instance)!.SetValue(state,new ActModel[]{finalAct,finalAct,finalAct,finalAct});
  typeof(RunState).GetProperty("GameMode")!.SetValue(state,GameMode.Blitz);
  var player=(MegaCrit.Sts2.Core.Entities.Players.Player)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Entities.Players.Player));
  player.GetType().GetField("_runState",instance)!.SetValue(player,state);
  var combat=(MegaCrit.Sts2.Core.Combat.CombatState)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Combat.CombatState));
  var champ=(EncounterModel)RuntimeHelpers.GetUninitializedObject(mod.GetType("Act4Placeholder.Act4ChampEncounter")!);
  combat.GetType().GetField("_encounter",instance)!.SetValue(combat,champ);
  var room=(CombatRoom)RuntimeHelpers.GetUninitializedObject(typeof(CombatRoom));
  typeof(CombatRoom).GetField("<CombatState>k__BackingField",instance)!.SetValue(room,combat);
  typeof(RunState).GetField("_currentRooms",instance)!.SetValue(state,new List<AbstractRoom>{room});
  var prefix=patch.GetMethod("Prefix",flags)!;
  var args=new object[]{player,room,true};
  Check(!(bool)prefix.Invoke(null,args)! && !(bool)args[2],"Classic Blitz miniboss bypasses the two-relic override and falls through to native elite rewards");
  combat.GetType().GetField("_encounter",instance)!.SetValue(combat,architect);
  Check((bool)prefix.Invoke(null,new object[]{player,room,true})!,"Blitz override remains active for unrelated encounters");
  combat.GetType().GetField("_encounter",instance)!.SetValue(combat,champ);
  var hook=mod.GetType("Act4Placeholder.HookModifyCardRewardCreationOptionsPatch")!.GetMethod("Postfix",flags)!;
  foreach(var mode in new[]{GameMode.Standard,GameMode.Blitz})
  {
   typeof(RunState).GetProperty("GameMode")!.SetValue(state,mode);
   var cardOptions=new CardCreationOptions(Array.Empty<CardPoolModel>(),CardCreationSource.Encounter,CardRarityOddsType.EliteEncounter);
   var hookArgs=new object[]{state,player,cardOptions};hook.Invoke(null,hookArgs);
   Check(((CardCreationOptions)hookArgs[2]).RarityOdds==CardRarityOddsType.BossEncounter,"Actual card-generation hook forces rare cards in "+mode);
  }
  var set=(MegaCrit.Sts2.Core.Rewards.RewardsSet)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Rewards.RewardsSet));
  typeof(MegaCrit.Sts2.Core.Rewards.RewardsSet).GetField("<Player>k__BackingField",instance)!.SetValue(set,player);
  typeof(MegaCrit.Sts2.Core.Rewards.RewardsSet).GetField("<Room>k__BackingField",instance)!.SetValue(set,room);
  var rewardList=new List<MegaCrit.Sts2.Core.Rewards.Reward>();
  typeof(MegaCrit.Sts2.Core.Rewards.RewardsSet).GetField("<Rewards>k__BackingField",instance)!.SetValue(set,rewardList);
  var gold=(MegaCrit.Sts2.Core.Rewards.GoldReward)RuntimeHelpers.GetUninitializedObject(typeof(MegaCrit.Sts2.Core.Rewards.GoldReward));
  foreach(var type in new[]{typeof(MegaCrit.Sts2.Core.Rewards.CardReward),typeof(MegaCrit.Sts2.Core.Rewards.RelicReward),typeof(MegaCrit.Sts2.Core.Rewards.PotionReward)})rewardList.Add((MegaCrit.Sts2.Core.Rewards.Reward)RuntimeHelpers.GetUninitializedObject(type));
  rewardList.Add(gold);
  typeof(RunState).GetProperty("GameMode")!.SetValue(state,GameMode.Blitz);
  var rewardPostfix=mod.GetType("Act4Placeholder.RewardsSetWithRewardsFromRoomPatch")!.GetMethod("Postfix",flags)!;
  rewardPostfix.Invoke(null,new object[]{set,room});
  Check(rewardList.Count(reward=>reward is MegaCrit.Sts2.Core.Rewards.RelicReward)==2 &&
      rewardList.Count(reward=>reward is MegaCrit.Sts2.Core.Rewards.CardReward)==1 &&
      rewardList.Count(reward=>reward is MegaCrit.Sts2.Core.Rewards.PotionReward)==1 && !rewardList.Contains(gold),
      "Blitz classic elite adds a second relic and preserves the native card and potion rewards without gold");
  rewardList.Remove(rewardList.Last(reward=>reward is MegaCrit.Sts2.Core.Rewards.RelicReward));
  rewardList.Add(gold);
  var after=mod.GetType("Act4Placeholder.ArchitectFinalRewardsPatch")!.GetMethod("AfterGeneration",flags)!;
  ((System.Threading.Tasks.Task)after.Invoke(null,new object[]{set,System.Threading.Tasks.Task.CompletedTask})!).GetAwaiter().GetResult();
  Check(rewardList.Count==3 && !rewardList.Contains(gold),"Late reward hooks cannot retain Blitz gold; relic, potion and card rewards survive");
  typeof(RunState).GetProperty("GameMode")!.SetValue(state,GameMode.Standard);rewardList.Add(gold);
  ((System.Threading.Tasks.Task)after.Invoke(null,new object[]{set,System.Threading.Tasks.Task.CompletedTask})!).GetAwaiter().GetResult();
  Check(rewardList.Count==4 && rewardList.Contains(gold),"Standard miniboss reward keeps gold and all other native reward types");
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
  var seek=type.GetMethod("SeekAct4Trailer",BindingFlags.Static|BindingFlags.NonPublic)!;
  var require=type.GetMethod("RequireBits",BindingFlags.Static|BindingFlags.NonPublic)!;
  var reader=new MegaCrit.Sts2.Core.Multiplayer.Serialization.PacketReader();
  foreach(var pair in new[]{(0,new byte[]{0xc4,0xa4,0}),(3,new byte[]{0x20,0x26,0x05}),(7,new byte[]{0,0x62,0x52})}) {
   reader.Reset(pair.Item2);typeof(MegaCrit.Sts2.Core.Multiplayer.Serialization.PacketReader).GetProperty("BitPosition")!.SetValue(reader,pair.Item1);
   Check((bool)probe.Invoke(null,new object[]{reader})! && reader.BitPosition==pair.Item1,"Reconnect marker detected without consuming data at bit offset "+pair.Item1);
  }
  reader.Reset(new byte[]{0x12,0x34,0x56});
  Check(!(bool)probe.Invoke(null,new object[]{reader})! && reader.BitPosition==0,"Other mods' reconnect trailers remain untouched");
  reader.Reset(new byte[]{0x12,0x34,0xc4,0xa4,0,0});
  Check((bool)seek.Invoke(null,new object[]{reader})! && reader.BitPosition==16,
   "Reconnect state is found after another mod's extension");
  reader.Reset(new byte[]{0x12,0x34,0x56});
  Check(!(bool)seek.Invoke(null,new object[]{reader})! && reader.BitPosition==0,
   "Reconnect search restores the reader when Final Ascent state is absent");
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
