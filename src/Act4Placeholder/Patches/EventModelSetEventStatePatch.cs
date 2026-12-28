//=============================================================================
// EventModelSetEventStatePatch.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Patches EventModel.SetEventState on TheArchitect event to inject Normal and Brutal Act 4 difficulty-selection options when the event fires during Act 3.
// ZH: 补丁修改EventModel.SetEventState，在第三幕触发建筑师事件时注入「普通第四幕」和「残酷第四幕」两个难度选择选项。
//=============================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

[HarmonyPatch(typeof(EventModel), "SetEventState")]
internal static class EventModelSetEventStatePatch
{
	private static readonly LocString NormalAct4OptionTitle = new LocString("ancients", "ACT4_PLACEHOLDER.ACT4_OPTION.NORMAL.title");

	private static readonly LocString BrutalAct4OptionTitle = new LocString("ancients", "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL.title");

	private const string NormalAct4OptionKey = "ACT4_PLACEHOLDER.ACT4_OPTION.NORMAL";

	private const string BrutalAct4OptionKey = "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL";

	private const string FirstArchitectDialogueOptionKeySuffix = ".dialogue.0";

	private static void Prefix(EventModel __instance, ref IEnumerable<EventOption> eventOptions)
	{
		try
		{
			TheArchitect? architect = __instance as TheArchitect;
			if (architect == null)
			{
				return;
			}

			// Diagnostic: always log when TheArchitect's SetEventState fires
			int actIndex = ((EventModel)architect).Owner?.RunState?.CurrentActIndex ?? -1;
			int actCount = ((EventModel)architect).Owner?.RunState?.Acts != null
				? ((IReadOnlyCollection<ActModel>)((EventModel)architect).Owner.RunState.Acts).Count
				: -1;
			Log.Info($"[Act4Placeholder] Architect.SetEventState - ActIndex={actIndex}, ActCount={actCount}", 2);

			if (((EventModel)architect).Owner == null || actIndex != 2 || actCount > 3)
			{
				Log.Info($"[Act4Placeholder]   Skipped: Owner={((EventModel)architect).Owner != null}, ActIndex={actIndex} (need 2), ActCount={actCount} (need <=3)", 2);
				return;
			}

			IEnumerable<EventOption> obj = eventOptions;
			List<EventOption> val = ((obj != null) ? obj.ToList() : null) ?? new List<EventOption>();

			Log.Info($"[Act4Placeholder]   Options count: {val.Count}", 2);
			// EN: The Architect event goes through a few dialogue states before the real Act 4 fork.
			//     This guard is intentionally picky so we only inject on the one-option
			//     "ready to proceed" page, not every page that happens to reuse SetEventState.
			// ZH: 建筑师事件会先经过几页对白，真正的第四幕分支不是一开始就出现。
			//     所以这里故意写得很挑，只在那个单选项的“准备继续”页面才注入。

			if (val.Count != 1 || val.Any(option => option.TextKey == "ACT4_PLACEHOLDER.ACT4_OPTION.NORMAL" || option.TextKey == "ACT4_PLACEHOLDER.ACT4_OPTION.BRUTAL"))
			{
				if (val.Count > 0)
				{
					Log.Info($"[Act4Placeholder]   Skipped: Count={val.Count}, TextKeys=[{string.Join(", ", val.Select(o => o.TextKey ?? "(null)"))}]", 2);
				}
				return;
			}

			EventOption val2 = val[0];
			bool flag = val2.TextKey?.StartsWith(((AbstractModel)architect).Id.Entry + ".dialogue.", (StringComparison)4) ?? false;
			bool flag2 = val2.TextKey?.EndsWith(".dialogue.0", (StringComparison)4) ?? false;
			bool isProceed = val2.IsProceed;
			bool isTextKeyProceed = !(val2.TextKey != "PROCEED");
			bool isLocked = val2.IsLocked;

			Log.Info($"[Act4Placeholder]   Option[0]: TextKey='{val2.TextKey}', IsProceed={isProceed}, IsLocked={isLocked}, isDialogueKey={flag}, isFirstDialogue={flag2}", 2);

			if (!isLocked && !flag2 && (isProceed || isTextKeyProceed || flag))
			{
				int normalOptionIndex = val.Count;
				int brutalOptionIndex = val.Count + 1;
				var normalDescription = Act4RewardEventBase.PlainText(ModLoc.T(
					"Former Brutal fights. Three Royal Treasury choices and a 50% heal before the follow-up boss.", "沿用原残酷模式战斗。皇家宝库有三次选择，后续首领战前恢复 50% 最大生命值。",
					fra: "Choisissez plus de récompenses au Trésor royal.", deu: "Wähle mehr Belohnungen in der königlichen Schatzkammer.",
					jpn: "王室の宝物庫で多くの報酬を選べる。", kor: "왕실 보물고에서 보상을 더 많이 선택합니다.",
					por: "Escolha mais recompensas no Tesouro Real.", rus: "Выберите больше наград в Королевской сокровищнице.",
					spa: "Elige más recompensas en el Tesoro Real."));
				string brutalText = ModLoc.T(
					"Veteran bosses gain HP and attack sooner. Stronger Dominion. One Treasury choice and a 30% heal before the follow-up.", "老练首领生命值更高，进攻更快。统御规则更强。宝库只有一次选择，后续首领战前恢复 30% 最大生命值。",
					fra: "Ennemis plus forts. Moins de récompenses au Trésor royal.",
					deu: "Stärkere Gegner. Weniger Belohnungen in der Schatzkammer.",
					jpn: "敵が強くなり、王室の宝物庫の報酬が減る。", kor: "적이 강해지고 왕실 보물고 보상이 줄어듭니다.",
					por: "Inimigos mais fortes. Menos recompensas no Tesouro Real.",
					rus: "Враги сильнее. Меньше наград в Королевской сокровищнице.",
					spa: "Enemigos más fuertes. Menos recompensas en el Tesoro Real.");
				if (architect.Owner?.RunState?.GameMode == GameMode.Blitz)
					brutalText = ModLoc.T(
						"Veteran bosses gain HP and attack sooner. Stronger Dominion. One Treasury choice, a 30% follow-up heal, and one shop before the midboss.", "老练首领生命值更高，进攻更快。统御规则更强。宝库只有一次选择，后续首领战前恢复 30% 最大生命值。中途首领前有一家商店。",
						fra: "Ennemis renforcés, moins de récompenses. Une boutique avant le mini-boss.",
						deu: "Stärkere Feinde, weniger Beute. Ein Laden vor dem Zwischenboss.",
						jpn: "敵が強化され、報酬が減る。中ボス前の店は1軒。", kor: "강한 적, 적은 보상. 중간 보스 전 상점 1곳.",
						por: "Inimigos mais fortes, menos recompensas. Uma loja antes do minichefe.",
						rus: "Враги сильнее, наград меньше. До мини-босса один магазин.",
						spa: "Enemigos más fuertes, menos recompensas. Una tienda antes del minijefe.");
				var brutalDescription = Act4RewardEventBase.PlainText(brutalText);
				val.Add(new EventOption(architect, () => ProceedToAct4PlaceholderAsync(architect, brutal: false), NormalAct4OptionTitle, normalDescription, NormalAct4OptionKey, Array.Empty<IHoverTip>()));
				val.Add(new EventOption(architect, () => ProceedToAct4PlaceholderAsync(architect, brutal: true), BrutalAct4OptionTitle, brutalDescription, BrutalAct4OptionKey, Array.Empty<IHoverTip>()));
				eventOptions = val;
				ModSupport.RecordArchitectDifficultyChoiceOptions(normalOptionIndex, brutalOptionIndex);
				Log.Info($"[Act4Placeholder]   SUCCESS: Injected Act 4 Normal + Brutal options.", 2);
			}
			else
			{
				Log.Info($"[Act4Placeholder]   Skipped injection: IsLocked={isLocked}, isFirstDialogue={flag2}, IsProceed={isProceed}, TextKey=='PROCEED': {isTextKeyProceed}, isDialogueKey={flag}", 2);
			}
		}
		catch (Exception ex)
		{
			Log.Error($"[Act4Placeholder] EXCEPTION in Architect SetEventState Prefix: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
		}
	}

	// Use the game's option clearing, state notification and one-time cleanup.
	private static readonly Action<EventModel, LocString> FinishEvent =
		AccessTools.MethodDelegate<Action<EventModel, LocString>>(
			AccessTools.Method(typeof(EventModel), "SetEventFinished", new[] { typeof(LocString) }));
	private sealed class TransitionGate { internal int State; }
	private static readonly ConditionalWeakTable<RunState, TransitionGate> TransitionGates = new();

	internal static bool FinishArchitectChoice(TheArchitect architect, IEnumerable<EventModel> events)
	{
		if (architect.IsFinished) return false;
		return FinishArchitectCopies(events, architect);
	}

	private static bool FinishArchitectCopies(IEnumerable<EventModel>? events, TheArchitect? selected)
	{
		// Snapshot once: SetEventFinished raises events and can change the synchronizer.
		TheArchitect[] copies = (events ?? Array.Empty<EventModel>()).OfType<TheArchitect>()
			.Concat(selected == null ? Array.Empty<TheArchitect>() : new[] { selected }).Distinct().ToArray();
		if (copies.Length == 0) return false;
		foreach (TheArchitect copy in copies)
			if (!copy.IsFinished) FinishEvent(copy, copy.Description!);
		return copies.All(copy => copy.IsFinished);
	}

	private static Task ProceedToAct4PlaceholderAsync(TheArchitect architect, bool brutal)
	{
		RunState? runState = architect.Owner?.RunState as RunState;
		// A shared choice invokes each event option while the synchronizer is still
		// iterating player copies. Its postfix starts Act 4 after that iteration ends.
		if (runState != null && runState.Players.Count > 1) return Task.CompletedTask;
		return BeginArchitectTransitionAsync(runState, brutal, architect);
	}

	// The shared vote reaches every peer even if a player's event copy has no
	// matching option callback. The gate makes this fallback and normal callbacks
	// converge on one transition and one ready signal per run.
	internal static Task CompleteSharedArchitectChoiceAsync(RunState runState, bool brutal)
	{
		return BeginArchitectTransitionAsync(runState, brutal, null);
	}

	private static async Task BeginArchitectTransitionAsync(RunState? runState, bool brutal, TheArchitect? selected)
	{
		RunManager? manager = RunManager.Instance;
		if (runState == null || manager == null || runState.CurrentActIndex != 2) return;
		TransitionGate gate = TransitionGates.GetValue(runState, _ => new TransitionGate());
		if (Interlocked.CompareExchange(ref gate.State, 1, 0) != 0) return;
		try
		{
			if (!FinishArchitectCopies(manager.EventSynchronizer.Events, selected))
				throw new InvalidOperationException("The shared Architect choice has no event copies.");
			if (selected?.Owner != null && LocalContext.IsMe(selected.Owner))
				NEventRoom.Instance?.Layout?.ClearOptions();
			if (runState.Acts.Count <= 3)
			{
				try { await ShowProceedSpeechAsync(); }
				catch (Exception ex) { Act4Logger.Warn($"Architect speech skipped: {ex.Message}"); }
				await ModSupport.ProceedToAct4Async(runState, brutal);
			}
			if (!ReferenceEquals(manager, RunManager.Instance) ||
				!ReferenceEquals(runState, manager.DebugOnlyGetState()) || runState.CurrentActIndex != 2)
				return;
			ModSupport.EnsureAct4ArchitectBossConfigured(runState, 3);
			if (((IReadOnlyCollection<Player>)runState.Players).Count > 1)
				NCombatRoom.Instance?.SetWaitingForOtherPlayersOverlayVisible(true);
			manager.ActChangeSynchronizer.SetLocalPlayerReady();
			Volatile.Write(ref gate.State, 2);
		}
		catch (Exception ex)
		{
			Volatile.Write(ref gate.State, 0);
			Log.Error($"[Act4Placeholder] Architect Act 4 transition failed: {ex}");
		}
	}

	private static async Task ShowProceedSpeechAsync()
	{
		Creature? speaker = NCombatRoom.Instance?.CreatureNodes?.FirstOrDefault((NCreature node) => node?.Entity?.Side == CombatSide.Enemy)?.Entity;
		if (speaker == null)
		{
			return;
		}
		NSpeechBubbleVfx? bubble = NSpeechBubbleVfx.Create(ModLoc.T("I'll spare you for now...", "这次暂且饶你一命……"), speaker, 5.0, VfxColor.Blue);
		if (bubble != null)
		{
			NCombatRoom.Instance?.CombatVfxContainer?.AddChild(bubble);
		}
		await Task.CompletedTask;
	}
}
