using MegaCrit.Sts2.Core.Runs;
namespace Act4Placeholder;
internal static class AscentBalance
{
 // Starting tuning targets, not a claim of empirical balance. Standard remains unchanged.
 internal const decimal BlitzArchitectHpFactor = 0.60m;
 internal const decimal BlitzBossAttackFactor = 0.80m;
 internal static decimal PhaseHpMultiplier(IRunState? state, int phase, decimal standard) => !IsBlitzAscent(state) ? standard : phase switch { 2 => 1.4m, 3 => 1.6m, 4 => 2.5m, _ => 1m };
 internal static bool IsBlitzAscent(IRunState? state) => state?.GameMode == GameMode.Blitz && state.CurrentActIndex == 3;
 internal static bool HasToughEnemies(IRunState state) => state.AscensionLevel >= (state.GameMode == GameMode.Blitz ? 3 : 8);
 internal static bool HasDeadlyEnemies(IRunState state) => state.AscensionLevel >= (state.GameMode == GameMode.Blitz ? 4 : 9);
}
