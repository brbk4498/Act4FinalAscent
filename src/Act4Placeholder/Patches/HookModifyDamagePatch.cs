//=============================================================================
// HookModifyDamagePatch.cs | Act4Placeholder - Slay the Spire 2 Mod
// Applies Act 4 damage scaling and encounter-specific reductions.
//=============================================================================
using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace Act4Placeholder;

[HarmonyPatch(typeof(Hook), "ModifyDamage")]
internal static class HookModifyDamagePatch
{
	private static void Postfix(IRunState runState, Creature? dealer, ValueProp props, ref decimal __result)
	{
		RunState? val = runState as RunState;
		bool isPoweredAttack = props.HasFlag((ValueProp)8) && !props.HasFlag((ValueProp)4);
		if (val == null || !ModSupport.IsAct4Placeholder(val) || dealer == null || (int)dealer.Side != 2 || !isPoweredAttack)
		{
			return;
		}
		__result *= ModSupport.GetAct4DamageMultiplier(val, dealer.Monster);
		// Reduce powered attacks in this encounter only, including its summons, in Blitz Act 4.
		if (AscentBalance.IsBlitzAscent(val) && val.CurrentRoom is CombatRoom bossRoom
			&& bossRoom.Encounter is Act4ArchitectBossEncounter)
			__result *= AscentBalance.BlitzBossAttackFactor;
		if (dealer.Monster is Guardbot || dealer.Monster is Noisebot || dealer.Monster is SpectralKnight || dealer.Monster is MagiKnight || dealer.Monster is ArchitectSummonedFogmog || dealer.Monster is ArchitectShadowChampion)
		{
			__result = Math.Max(0m, __result - 1m);
		}
		AbstractRoom? currentRoom = val.CurrentRoom;
		CombatRoom? val2 = currentRoom as CombatRoom;
		if (dealer.Monster is not Act4Champ && dealer.Monster is not ClassicAnimatedMonster && val2 != null && (int)((AbstractRoom)val2).RoomType == 2)
		{
			MapCoord? currentMapCoord = val.CurrentMapCoord;
			if (val.GameMode == GameMode.Blitz || (currentMapCoord.HasValue && currentMapCoord.GetValueOrDefault().row == 4))
			{
				__result = Math.Max(0m, __result - 6m);
			}
		}
		// Keep linked-shadow multi-hit intents meaningful after all flat reductions.
		// Phase 4 linked shadows should never display/resolve as 0-damage pings.
		if (dealer.Monster is Phase4LinkedShadow)
		{
			__result = Math.Max(2m, __result);
		}
		else if (dealer.Monster is ArchitectShadowChampion)
		{
			__result = Math.Max(1m, __result);
		}
	}
}

[HarmonyPatch(typeof(Hook), "AfterDamageGiven")]
internal static class HookAfterDamageGivenPatch
{
	private static void Postfix(CombatState combatState, Creature? dealer, DamageResult results, Creature target)
	{
		ModSupport.RecordRunDamageContribution(combatState, dealer, results, target);
	}
}
