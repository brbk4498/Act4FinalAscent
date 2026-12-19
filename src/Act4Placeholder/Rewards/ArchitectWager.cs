using System;
using System.Linq;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

internal static class ArchitectWager
{
    internal const int CurrentHpBonusPercent = 50;
    internal const int LegacyRelicOnlyHpBonusPercent = 40;
    internal const int LegacyRareRelicHpBonusPercent = 30;
    private const int OriginalHpBonusPercent = 15;

    internal static int HpBonusForPlayers(int playerCount) => playerCount > 1 ? 25 : CurrentHpBonusPercent;

    internal static MapPoint? UpcomingElite(RunState state)
    {
        if (!ModSupport.IsAct4Placeholder(state) || state.CurrentMapCoord is not { } current)
            return null;

        var points = state.Map is BlitzActMap blitz ? blitz.GetMapPoints() : state.Map.GetAllMapPoints();
        var elites = points.Where(point => point.PointType == MapPointType.Elite && point.coord.row > current.row)
            .Take(2).ToArray();
        return elites.Length == 1 ? elites[0] : null;
    }

    // Event history persists choice variables and includes them in multiplayer run saves.
    private static string OriginalChoiceMarker(MapCoord coord) => $"act4_architect_wager_{coord.col}_{coord.row}";

    private static string LegacyRareRelicMarker(MapCoord coord) => $"{OriginalChoiceMarker(coord)}_rare_relic";

    private static string LegacyRelicOnlyMarker(MapCoord coord) => $"{OriginalChoiceMarker(coord)}_rare_relic_only";

    internal static string ChoiceMarker(MapCoord coord) => $"{OriginalChoiceMarker(coord)}_rare_relic_only_v2";

    internal static int AcceptedHpBonus(RunState state, CombatRoom room)
    {
        if (state.CurrentActIndex != 3 || !ClassicMinibossPool.IsMiniboss(room.Encounter) ||
            state.CurrentMapCoord is not { } coord || state.MapPointHistory.Count <= 3)
            return 0;

        var choices = state.MapPointHistory[3].SelectMany(point => point.PlayerStats)
            .SelectMany(player => player.EventChoices);
        string marker = ChoiceMarker(coord);
        if (choices.Any(choice => choice.Variables?.ContainsKey(marker) == true))
            return CurrentHpBonusPercent;

        string previousMarker = LegacyRelicOnlyMarker(coord);
        if (choices.Any(choice => choice.Variables?.ContainsKey(previousMarker) == true))
            return LegacyRelicOnlyHpBonusPercent;

        string legacyRareRelicMarker = LegacyRareRelicMarker(coord);
        if (choices.Any(choice => choice.Variables?.ContainsKey(legacyRareRelicMarker) == true))
            return LegacyRareRelicHpBonusPercent;

        string originalMarker = OriginalChoiceMarker(coord);
        return choices.Any(choice => choice.Variables?.ContainsKey(originalMarker) == true) ? OriginalHpBonusPercent : 0;
    }

    internal static int BoostHp(int maxHp, int bonusPercent) => (int)Math.Ceiling(maxHp * (1m + bonusPercent / 100m));

    internal static void ApplyHp(Creature creature)
    {
        if (creature.Monster is not (Act4Champ or Act4Collector or Act4BronzeAutomaton) ||
            creature.CombatState?.RunState is not RunState state || state.CurrentRoom is not CombatRoom room)
            return;

        int bonusPercent = AcceptedHpBonus(state, room);
        if (bonusPercent == 0)
            return;
        bonusPercent = ScaleSavedBonus(bonusPercent, state.Players.Count);

        int hp = BoostHp(creature.MaxHp, bonusPercent);
        creature.SetMaxHpInternal(hp);
        creature.SetCurrentHpInternal(hp);
    }

    internal static int ScaleSavedBonus(int bonus, int players) => bonus switch
    {
        CurrentHpBonusPercent => HpBonusForPlayers(players),
        LegacyRelicOnlyHpBonusPercent when players > 1 => 20,
        _ => bonus
    };
}
