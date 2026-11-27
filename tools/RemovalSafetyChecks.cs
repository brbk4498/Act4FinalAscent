using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Act4Placeholder;

internal static class RemovalSafetyChecks
{
 private static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
 internal static void Run(string fixtureRoot)
 {
  string fixture=Path.Combine(Path.GetFullPath(fixtureRoot),Guid.NewGuid().ToString("N"));
  string root=Path.Combine(fixture,"saves-root");
  string saves=Path.Combine(root,"steam","test-account","modded","profile1","saves");
  string history=Path.Combine(saves,"history");Directory.CreateDirectory(history);
  const string original="{\"unique_id\":9007199254740993,\"current_score\":2468,\"discovered_events\":[\"EVENT.THE_ARCHITECT\",\"EVENT.ACT4_EMPYREAL_CACHE\",\"EVENT.OTHER_MOD_EVENT\"],\"enemy_stats\":[{\"id\":\"MONSTER.ARCHITECT\",\"wins\":4},{\"id\":\"MONSTER.ACT4_ARCHITECT_BOSS\",\"wins\":2}],\"extra_future_field\":{\"keep\":true}}";
  File.WriteAllText(Path.Combine(saves,"progress.save"),original);
  const string normalRun="{\"current_act_index\":2,\"encounter\":\"MONSTER.ARCHITECT\",\"keep\":123}";
  File.WriteAllText(Path.Combine(saves,"current_run.save"),normalRun);
  const string act4Run="{\"current_act_index\":3,\"encounter\":\"ENCOUNTER.ACT4_ARCHITECT_BOSS_ENCOUNTER\"}";
  File.WriteAllText(Path.Combine(saves,"current_run_slot1.save"),act4Run);
  File.WriteAllText(Path.Combine(saves,"current_run.save.backup"),act4Run);
  File.WriteAllText(Path.Combine(history,"custom.run"),act4Run);
  File.WriteAllText(Path.Combine(history,"native.run"),normalRun);
  string ignored=Path.Combine(root,"old-backups","profile1","saves");Directory.CreateDirectory(ignored);
  File.WriteAllText(Path.Combine(ignored,"progress.save"),original);
  var plan=Act4Uninstall.Plan(root);
  Check(plan.Count==4,"Removal plan selects only affected progress, run slots, recovery run and history");
  Check(File.ReadAllText(Path.Combine(saves,"progress.save"))==original && File.Exists(Path.Combine(saves,"current_run_slot1.save")),"Preview performs no writes or moves");
  Check(!Act4RemovalSafety.IsOwned("MONSTER.ARCHITECT") && !Act4RemovalSafety.IsOwned("EVENT.THE_ARCHITECT"),"Mega Crit's native Architect IDs are preserved");
  var progress=JsonNode.Parse(plan.Single(c=>c.Replacement!=null).Replacement!)!;
  Check(progress["unique_id"]!.ToJsonString()=="9007199254740993" && progress["current_score"]!.GetValue<int>()==2468,"Progress cleanup preserves numeric precision and base-game score");
  Check(progress["discovered_events"]!.AsArray().Count==2 && progress["extra_future_field"]?["keep"]?.GetValue<bool>()==true,"Other mods and unknown future progress fields are preserved");
  string mod=Path.Combine(fixture,"game","mods","Act4FinalAscent");Directory.CreateDirectory(mod);
  File.WriteAllText(Path.Combine(mod,"Act4FinalAscent.json"),"{\"id\":\"Act4FinalAscent\"}");
  string backup=Path.Combine(fixture,"recovery");
  Act4Uninstall.Apply(root,backup,plan,mod);
  Check(!Directory.Exists(mod) && Directory.Exists(Path.Combine(backup,"mod","Act4FinalAscent")),"Requested local mod removal is a reversible archive move");
  Check(File.ReadAllText(Path.Combine(saves,"current_run.save"))==normalRun && File.ReadAllText(Path.Combine(history,"native.run"))==normalRun,"Ordinary active runs and native history remain byte-for-byte unchanged");
  Check(!File.Exists(Path.Combine(saves,"current_run_slot1.save")) && !File.Exists(Path.Combine(saves,"current_run.save.backup")),"Affected run and fallback save are removed from loader paths without conversion");
  var savedOriginal=Directory.GetFiles(Path.Combine(backup,"original"),"progress.save",SearchOption.AllDirectories).Single();
  Check(File.ReadAllText(savedOriginal)==original,"Removal keeps an exact original progress backup");
  Check(Act4Uninstall.Plan(root).Count==0,"Removal preparation is idempotent");
  bool outsideRejected=false;try{Act4Uninstall.RelativeInside(root,Path.Combine(fixture,"outside"));}catch(IOException){outsideRejected=true;}
  Check(outsideRejected,"Removal rejects paths outside the selected save root");
  File.WriteAllText(Path.Combine(saves,"current_run_slot2.save"),"broken-json");
  bool malformedRejected=false;try{Act4Uninstall.Plan(root);}catch(System.Text.Json.JsonException){malformedRejected=true;}
  Check(malformedRejected && File.ReadAllText(Path.Combine(saves,"current_run.save"))==normalRun,"Malformed saves stop preparation without changing valid saves");
 }
}
