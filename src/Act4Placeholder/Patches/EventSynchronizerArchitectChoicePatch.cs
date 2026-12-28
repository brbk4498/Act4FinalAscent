//=============================================================================
// EventSynchronizerArchitectChoicePatch.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Patches EventSynchronizer.ChooseSharedEventOption to correctly detect and handle the Act 4 difficulty-selection options on the Architect event in multiplayer co-op.
// ZH: 补丁修改EventSynchronizer.ChooseSharedEventOption，在多人联机中正确检测并处理建筑师事件上的第四幕难度选择选项。
//=============================================================================
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game.Sync;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

[HarmonyPatch(typeof(EventSynchronizer), "ChooseSharedEventOption")]
internal static class EventSynchronizerArchitectChoicePatch
{
	private const string NormalAct4OptionKey = "ACT4_PLACEHOLDER.ACT4_OPTION.NORMAL";

	private const string BrutalAct4OptionKey = "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL";
	private static readonly System.Reflection.MethodInfo? ResolveSharedChoice =
		AccessTools.Method(typeof(EventSynchronizer), "ChooseOptionForSharedEvent");
	internal static bool CanResolveHostChoice => ResolveSharedChoice != null &&
		ResolveSharedChoice.ReturnType == typeof(void) &&
		ResolveSharedChoice.GetParameters() is { Length: 1 } parameters &&
		parameters[0].ParameterType == typeof(uint) &&
		AccessTools.Field(typeof(EventSynchronizer), "_playerVotes") != null &&
		AccessTools.Field(typeof(EventSynchronizer), "_netService") != null &&
		AccessTools.Field(typeof(EventSynchronizer), "_playerCollection") != null &&
		AccessTools.Field(typeof(EventSynchronizer), "_messageBuffer") != null;

	private static bool Prefix(EventSynchronizer __instance)
	{
		EventModel canonicalEvent = Traverse.Create((object)__instance).Field<EventModel>("_canonicalEvent").Value;
		if (canonicalEvent is not TheArchitect || !CanResolveHostChoice)
		{
			return true;
		}

		// Use RunManager state directly - the canonical EventModel never has BeginEvent()
		// called, so Owner is always null and CurrentOptions lacks our injected Act 4 options.
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		if (runState == null || runState.CurrentActIndex != 2
			|| ((IReadOnlyCollection<ActModel>)runState.Acts).Count > 3)
		{
			return true;
		}

		// Apply host-decides logic to ALL pages of the Architect event in the Act 3 → 4
		// transition, not just the page containing Normal/Brutal Act 4 options. Non-host
		// has no clickable options (UI blocked), so host's vote must resolve every page.

		INetGameService netService = Traverse.Create((object)__instance).Field<INetGameService>("_netService").Value;
		if (netService == null || netService.Type == NetGameType.Client)
		{
			return true;
		}
		IPlayerCollection playerCollection = Traverse.Create((object)__instance).Field<IPlayerCollection>("_playerCollection").Value;
		ulong localPlayerId = Traverse.Create((object)__instance).Field<ulong>("_localPlayerId").Value;
		List<uint?> playerVotes = Traverse.Create((object)__instance).Field<List<uint?>>("_playerVotes").Value;
		RunLocationTargetedMessageBuffer messageBuffer = Traverse.Create((object)__instance).Field<RunLocationTargetedMessageBuffer>("_messageBuffer").Value;
		if (playerCollection == null || playerVotes == null || messageBuffer == null)
		{
			return true;
		}
		Player? hostPlayer = playerCollection.GetPlayer(localPlayerId);
		if (hostPlayer == null)
		{
			return true;
		}
		int hostSlotIndex = playerCollection.GetPlayerSlotIndex(hostPlayer);
		if (hostSlotIndex < 0 || hostSlotIndex >= playerVotes.Count)
		{
			Act4Logger.Warn($"Architect host vote slot is invalid: slot={hostSlotIndex} votes={playerVotes.Count}");
			return true;
		}
		uint? hostVote = playerVotes.ElementAtOrDefault(hostSlotIndex);
		if (!hostVote.HasValue)
		{
			return false;
		}
		uint chosenOption = hostVote.Value;
		uint pageIndex = Traverse.Create((object)__instance).Field<uint>("_pageIndex").Value;
		netService.SendMessage(new SharedEventOptionChosenMessage
		{
			optionIndex = chosenOption,
			pageIndex = pageIndex,
			location = messageBuffer.CurrentLocation
		});
		ResolveSharedChoice!.Invoke(__instance, new object[1] { chosenOption });
		return false;
	}
}

[HarmonyPatch(typeof(EventSynchronizer), "ChooseOptionForSharedEvent")]
internal static class EventSynchronizerArchitectChoiceResolutionPatch
{
	[System.ThreadStatic]
	private static bool? _resolvingFinalChoiceBrutal;

	internal static bool? ResolvingFinalChoiceBrutal => _resolvingFinalChoiceBrutal;

	private static void Prefix(EventSynchronizer __instance, uint optionIndex, out bool __state)
	{
		__state = false;
		_resolvingFinalChoiceBrutal = null;
		EventModel canonicalEvent = Traverse.Create((object)__instance).Field<EventModel>("_canonicalEvent").Value;
		if (canonicalEvent is not TheArchitect)
		{
			return;
		}

		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		if (runState == null)
		{
			return;
		}

		__state = ModSupport.TryApplyArchitectDifficultyChoice(runState, optionIndex, "shared-choice");
		if (__state)
		{
			_resolvingFinalChoiceBrutal = ModSupport.IsBrutalAct4(runState);
			return;
		}
		if (optionIndex > int.MaxValue) return;
		// A rejoining client may have missed the static option-index recording.
		// Recognize the actual option key on any current Architect copy instead.
		string? key = __instance.Events.OfType<TheArchitect>()
			.Select(e => e.CurrentOptions.ElementAtOrDefault((int)optionIndex)?.TextKey)
			.FirstOrDefault(text => text is "ACT4_PLACEHOLDER.ACT4_OPTION.NORMAL" or "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL");
		if (key == null) return;
		ModSupport.SetAct4Brutal(runState, key == "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL");
		__state = true;
		_resolvingFinalChoiceBrutal = ModSupport.IsBrutalAct4(runState);
	}

	private static void Postfix(bool __state)
	{
		_resolvingFinalChoiceBrutal = null;
		if (!__state) return;
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		if (runState == null || runState.CurrentActIndex != 2) return;
		_ = TaskHelper.RunSafely(EventModelSetEventStatePatch.CompleteSharedArchitectChoiceAsync(
			runState, ModSupport.IsBrutalAct4(runState)));
	}

	private static System.Exception? Finalizer(System.Exception? __exception)
	{
		_resolvingFinalChoiceBrutal = null;
		return __exception;
	}
}

// A player may already have completed their Architect event when a shared
// host choice arrives. Skip only that player's duplicate resolution; the
// remaining players must still receive the shared choice.
[HarmonyPatch(typeof(EventSynchronizer), "ChooseOptionForEvent")]
internal static class EventSynchronizerFinishedArchitectChoicePatch
{
	private static readonly System.Reflection.MethodInfo? GetEventForPlayer =
		AccessTools.Method(typeof(EventSynchronizer), "GetEventForPlayer", new[] { typeof(Player) });

	internal static bool ShouldResolvePlayerOption(bool? brutalChoice, bool finished, string? optionKey)
	{
		if (finished) return false;
		if (brutalChoice == null) return true;
		return optionKey == (brutalChoice.Value ? "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL" : "ACT4_PLACEHOLDER.ACT4_OPTION.NORMAL");
	}

	private static bool Prefix(EventSynchronizer __instance, Player player, int optionIndex)
	{
		EventModel? canonical = Traverse.Create(__instance).Field<EventModel>("_canonicalEvent").Value;
		var run = RunManager.Instance?.DebugOnlyGetState();
		if (canonical is not TheArchitect || GetEventForPlayer == null || run == null || run.CurrentActIndex != 2) return true;
		try
		{
			if (GetEventForPlayer.Invoke(__instance, new object[] { player }) is not EventModel copy) return true;
			string? optionKey = optionIndex >= 0 ? copy.CurrentOptions.ElementAtOrDefault(optionIndex)?.TextKey : null;
			return ShouldResolvePlayerOption(EventSynchronizerArchitectChoiceResolutionPatch.ResolvingFinalChoiceBrutal,
				copy.IsFinished, optionKey);
		}
		catch (System.Exception ex)
		{
			Act4Logger.Warn($"Unable to check Architect event completion: {ex.Message}");
			return true;
		}
	}
}
