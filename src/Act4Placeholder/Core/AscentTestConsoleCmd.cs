using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

// Explicit singleplayer testing; admin bonuses require the separate admin subcommand.
public sealed class AscentTestConsoleCmd : AbstractConsoleCmd
{
 public override string CmdName => "ascent";
 public override string Args => "<route|boss|cache|treasury|library|shop|admin|intervene [awakened|time|donudeca]|midboss <champ|collector|automaton>|encore <awakened|time|donudeca>>";
 public override string Description => "Test Final Ascent with your current deck. Singleplayer only; marks this run custom.";
 public override bool IsNetworked => false;
 public override bool DebugOnly => false;
 private static bool _busy;
 internal static EncounterModel? ForcedMidboss { get; private set; }
 internal static bool ValidArguments(string[] args) =>
  (args.Length == 1 && args[0] is "route" or "boss" or "cache" or "treasury" or "library" or "shop" or "admin" or "intervene") ||
  (args.Length == 2 && args[0] == "midboss" && args[1] is "champ" or "collector" or "automaton") ||
  (args.Length == 2 && args[0] == "intervene" && args[1] is "awakened" or "time" or "donudeca") ||
  (args.Length == 2 && args[0] == "encore" && args[1] is "awakened" or "time" or "donudeca");

 public override CmdResult Process(Player? issuingPlayer, string[] args)
 {
  if (!ValidArguments(args))
   return new CmdResult(false, "Usage: ascent " + Args + ". Use a disposable run; this changes its progression.");
  var manager = RunManager.Instance;
  var state = manager?.DebugOnlyGetState();
  if (manager == null || state == null || !manager.IsInProgress)
   return new CmdResult(false, "Start a disposable singleplayer run first.");
  if (args[0] == "intervene") {
   if (state.Players.Count != 1 || !CombatManager.Instance.IsInProgress ||
       CombatManager.Instance.DebugOnlyGetState() is not { } combat)
    return new CmdResult(false, "Use this during a singleplayer Act 4 midboss fight.");
   var midboss = combat.Enemies.FirstOrDefault(enemy => enemy.IsAlive &&
       enemy.Monster is Act4Champ or Act4Collector or Act4BronzeAutomaton);
   if (midboss == null)
    return new CmdResult(false, "The Architect can interrupt only a Final Ascent Champ, Collector, or Bronze Automaton fight.");
   typeof(RunState).GetProperty(nameof(RunState.IsCustomGame))!.SetValue(state, true);
   int choice = args.Length == 1 ? -1 : args[1] switch { "awakened" => 0, "time" => 1, _ => 2 };
   return new CmdResult(InterveneAsync(midboss, choice), true,
    "Architect intervention triggered. This test run is custom.");
  }
  if (_busy || manager.IsChangingRooms || CombatManager.Instance.IsInProgress)
   return new CmdResult(false, "Wait until combat and room transitions have finished.");
  if (state.Players.Count != 1)
   return new CmdResult(false, "Ascent shortcuts are singleplayer-only.");
  if (args[0] is "midboss" or "encore" && state.Acts.Count > 3 && !AscentBalance.OwnsAct(state, 3))
   return new CmdResult(false, "This run's fourth act belongs to a different mod.");
  _busy = true;
  return new CmdResult(JumpAsync(manager, state, args), true, "Entering Ascent test: " + string.Join(" ", args) + ". This run is now custom.");
 }
 private static async Task InterveneAsync(Creature midboss, int choice)
 {
  var power = midboss.GetPower<Act4BrutalEncorePower>();
  if (power == null) {
   await PowerCmd.Apply<Act4BrutalEncorePower>(new BlockingPlayerChoiceContext(),midboss,1,midboss,null);
   power = midboss.GetPower<Act4BrutalEncorePower>();
  }
  if (power == null) throw new System.InvalidOperationException("The Architect transition power could not be attached to the midboss.");
  await power.TriggerForTest(choice);
 }
 private static async Task JumpAsync(RunManager manager, RunState state, string[] args)
 {
  try {
   string target = args[0];
   typeof(RunState).GetProperty(nameof(RunState.IsCustomGame))!.SetValue(state, true);
   if (target == "admin") {
    await ModSupport.EnableAdminModeAsync(state.Players[0]);
    return;
   }
   ModSupport.AppendAct4Placeholder(state);
   if (state.CurrentActIndex != 3) await manager.EnterAct(3);
   if (target == "route") {
    // A route test starts a fresh Act 4 map; it does not duplicate existing supply rewards silently.
    state.ClearVisitedMapCoordsDebug();
    await manager.GenerateMap();
    await manager.EnterMapCoord(state.Map.StartingMapPoint.coord);
    return;
   }
   if (target == "midboss") {
    EncounterModel encounter = args[1] switch {
     "champ" => ModelDb.Encounter<Act4ChampEncounter>(),
     "collector" => ModelDb.Encounter<Act4CollectorEncounter>(),
     _ => ModelDb.Encounter<Act4BronzeAutomatonEncounter>()
    };
    var points = state.Map is BlitzActMap blitz ? blitz.GetMapPoints() : state.Map.GetAllMapPoints();
    var elite = points.First(point => point.PointType == MapPointType.Elite);
    ClassicBossLocalization.Ensure();
    ForcedMidboss = encounter.ToMutable();
    try {
     await manager.EnterMapCoordDebug(elite.coord, RoomType.Elite, MapPointType.Elite, ForcedMidboss);
    } finally {
     ForcedMidboss = null;
    }
    return;
   }
   if (target == "encore") {
    ClassicEncoreLocalization.Ensure();
    Act4EncoreTestEncounter.Choice = args[1] switch {
     "awakened" => 0, "time" => 1, _ => 2
    };
    var points = state.Map is BlitzActMap encoreBlitz ? encoreBlitz.GetMapPoints() : state.Map.GetAllMapPoints();
    var elite = points.First(point => point.PointType == MapPointType.Elite);
    ForcedMidboss = ModelDb.Encounter<Act4EncoreTestEncounter>().ToMutable();
    try {
     await manager.EnterMapCoordDebug(elite.coord, RoomType.Elite, MapPointType.Elite, ForcedMidboss);
    } finally {
     ForcedMidboss = null;
    }
    return;
   }
   AbstractModel? model = target switch {
    "boss" => ModelDb.Encounter<Act4ArchitectBossEncounter>().ToMutable(),
    "treasury" => ModelDb.Event<Act4RoyalTreasury>(),
    "library" => ModelDb.Event<Act4GrandLibraryEvent>(),
    "shop" => null,
    _ => ModelDb.Event<Act4EmpyrealCache>()
   };
   // Use explicit models so repeated tests and saves with the previous route also work.
   if (target == "boss")
    await manager.EnterMapCoordDebug(state.Map.BossMapPoint.coord, RoomType.Boss, MapPointType.Boss, model);
   else await manager.EnterRoomDebug(target == "shop" ? RoomType.Shop : RoomType.Event, model: model);
  } finally { _busy = false; }
 }
}
