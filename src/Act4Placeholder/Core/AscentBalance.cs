using System;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Models;
namespace Act4Placeholder;
internal static class AscentBalance
{
 private static readonly ConditionalWeakTable<RunState, object> BrutalRuns = new();

 internal static bool IsBrutal(RunState? state) => state != null && BrutalRuns.TryGetValue(state, out _);

 // Both Act 4 difficulties use the former Brutal combat baseline. The selected
 // Brutal flag now identifies the veteran tier and its additional rules.
 internal static bool UsesLegacyBrutalCombat(RunState? state) =>
  state != null && UsesAscensionTuning(state);

 internal static decimal VeteranBossHpFactor(RunState? state) =>
  IsBrutal(state) ? (state!.Players.Count > 1 ? Act4Config.VeteranCoOpBossHpFactor : Act4Config.VeteranSoloBossHpFactor) : 1m;

 internal static void SetBrutal(RunState state, bool brutal)
 {
  if (brutal)
   BrutalRuns.GetValue(state, static _ => new object());
  else
   BrutalRuns.Remove(state);
 }

 internal const decimal BlitzArchitectHpFactor = 0.60m;
 internal const decimal BlitzBossAttackFactor = 0.80m;
 internal static decimal ArchitectCoOpHpFactor(int playerCount, int phase, bool brutalCoOp)
 {
  if (playerCount <= 1) return 1m;

  decimal factor = phase is 1 or 2 ? 0.90m : 1m;
  if (!brutalCoOp) return factor;

  return factor * (phase switch
  {
   1 => Act4Config.ArchitectBrutalCoOpP1HpFactor,
   2 => Act4Config.ArchitectBrutalCoOpP2HpFactor,
   3 => Act4Config.ArchitectBrutalCoOpP3HpFactor,
   4 => Act4Config.ArchitectBrutalCoOpP4HpFactor,
   _ => 1m
  });
 }
 internal static decimal PhaseHpMultiplier(IRunState? state, int phase, decimal standard) => !IsBlitzAscent(state) ? standard : phase switch { 2 => 1.4m, 3 => 1.6m, 4 => 2.5m, _ => 1m };
 internal static bool OwnsAct(ActModel? act) => act is Act4PlaceholderMapTemplate ||
  act?.BossEncounter is Act4ArchitectBossEncounter;
 internal static bool OwnsAct(IRunState? state, int index) =>
  index == 3 && state?.Acts is { Count: > 3 } acts && OwnsAct(acts[index]);
 internal static bool IsBlitzAscent(IRunState? state) => state?.GameMode == GameMode.Blitz &&
  state.CurrentActIndex == 3 && OwnsAct(state, 3);
 internal static bool HasToughEnemies(IRunState state) => state.AscensionLevel >= (state.GameMode == GameMode.Blitz ? 3 : 8);
 internal static bool HasDeadlyEnemies(IRunState state) => state.AscensionLevel >= (state.GameMode == GameMode.Blitz ? 4 : 9);

 internal static bool UsesAscensionTuning(IRunState state) => state.GameMode is GameMode.Standard or GameMode.Blitz;

 internal static decimal EnemyHpFactor(IRunState? state) =>
  state != null && UsesAscensionTuning(state) ? Act4Config.Act4EnemyHpFactor : 1m;
 internal static decimal PoweredAttackFactor(IRunState state) =>
  UsesAscensionTuning(state) ? Act4Config.Act4PoweredAttackFactor : 1m;

 // Standard A10 and Blitz A5 are separate endpoints. Keep the low ascension
 // baseline and taper the additional Brutal pressure as native penalties accrue.
 internal static decimal BrutalAscensionTaper(IRunState state) => state.GameMode switch
 {
  GameMode.Standard => Math.Clamp((state.AscensionLevel - 3) / 7m, 0m, 1m),
  GameMode.Blitz => Math.Clamp((state.AscensionLevel - 2) / 3m, 0m, 1m),
  _ => 0m
 };

 internal static decimal BrutalAscensionHpFactor(IRunState state)
 {
  int level = UsesAscensionTuning(state)
   ? Math.Min(state.AscensionLevel, state.GameMode == GameMode.Blitz ? 2 : 3)
   : state.AscensionLevel;
  return 1m + level * Act4Config.BrutalAscensionHpPerLevel;
 }

 internal static decimal BrutalArchitectAscensionHpFactor(IRunState state)
 {
  decimal factor = BrutalAscensionHpFactor(state);
  if (!UsesAscensionTuning(state))
   return factor * (HasToughEnemies(state) ? 1m + Act4Config.Ascension8HpBonus : 1m);

  // Replace the Tough Enemies jump on this four-phase fight with gradual HP growth.
  return factor + BrutalAscensionTaper(state) * Act4Config.BrutalArchitectLateAscensionHpBonus;
 }

 internal static decimal BrutalAttackFactor(IRunState state, int architectPhase)
 {
  decimal taper = BrutalAscensionTaper(state);
  if (!UsesAscensionTuning(state) || state.Players.Count <= 1 || architectPhase == 0)
   return Act4Config.BrutalAttackMultiplier - taper * Act4Config.BrutalMaxAscensionAttackRelief;

  decimal relief = architectPhase == 2
    ? Act4Config.BrutalArchitectPhaseTwoCoOpMaxAscensionAttackRelief
    : Act4Config.BrutalArchitectCoOpMaxAscensionAttackRelief;
  return Act4Config.BrutalArchitectCoOpAttackMultiplier - taper * relief;
 }

 internal static int OblivionBaseDamage(bool opening, int previousCasts, bool brutalCoOp)
 {
  int fullDamage = brutalCoOp ? 6 : 7;
  return opening
   ? (int)Math.Ceiling(fullDamage * Act4Config.ArchitectP4OblivionOpeningScale)
   : fullDamage + previousCasts * (brutalCoOp ? 1 : 2);
 }

 internal static decimal DeadlyAttackFactor(IRunState state, bool usesNativeDamage) =>
  HasDeadlyEnemies(state) && (!usesNativeDamage || !UsesAscensionTuning(state)) ? 1m + Act4Config.DeadlyDamageBonus : 1m;

 internal static decimal BrutalNativeEliteHpFactor(IRunState state) =>
  1m - BrutalAscensionTaper(state) * Act4Config.BrutalNativeMaxAscensionHpRelief;

 internal static decimal HallwayHpFactor(RunState state) =>
  (state.GameMode == GameMode.Blitz ? Act4Config.BlitzHallwayHpFactor : 1m) *
  (UsesLegacyBrutalCombat(state) ? BrutalNativeEliteHpFactor(state) : 1m);
}
