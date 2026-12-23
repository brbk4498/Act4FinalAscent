using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Models;
namespace Act4Placeholder;
internal static class AscentBalance
{
 private static readonly ConditionalWeakTable<RunState, object> BrutalRuns = new();

 internal static bool IsBrutal(RunState? state) => state != null && BrutalRuns.TryGetValue(state, out _);

 internal static void SetBrutal(RunState state, bool brutal)
 {
  if (brutal)
   BrutalRuns.GetValue(state, static _ => new object());
  else
   BrutalRuns.Remove(state);
 }

 // Starting tuning targets, not a claim of empirical balance. Standard remains unchanged.
 internal const decimal BlitzArchitectHpFactor = 0.60m;
 internal const decimal BlitzBossAttackFactor = 0.80m;
 internal static decimal ArchitectCoOpHpFactor(int playerCount, int phase) =>
  playerCount > 1 && phase is 1 or 2 ? 0.90m : 1m;
 internal static decimal PhaseHpMultiplier(IRunState? state, int phase, decimal standard) => !IsBlitzAscent(state) ? standard : phase switch { 2 => 1.4m, 3 => 1.6m, 4 => 2.5m, _ => 1m };
 internal static bool OwnsAct(ActModel? act) => act is Act4PlaceholderMapTemplate ||
  act?.BossEncounter is Act4ArchitectBossEncounter;
 internal static bool OwnsAct(IRunState? state, int index) =>
  index == 3 && state?.Acts is { Count: > 3 } acts && OwnsAct(acts[index]);
 internal static bool IsBlitzAscent(IRunState? state) => state?.GameMode == GameMode.Blitz &&
  state.CurrentActIndex == 3 && OwnsAct(state, 3);
 internal static bool HasToughEnemies(IRunState state) => state.AscensionLevel >= (state.GameMode == GameMode.Blitz ? 3 : 8);
 internal static bool HasDeadlyEnemies(IRunState state) => state.AscensionLevel >= (state.GameMode == GameMode.Blitz ? 4 : 9);
}
