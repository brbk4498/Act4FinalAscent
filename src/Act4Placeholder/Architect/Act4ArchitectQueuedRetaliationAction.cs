using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Nodes.Combat;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace Act4Placeholder;

internal enum RetaliationStep { Begin, Acknowledge, Commit }

public sealed class Act4ArchitectQueuedRetaliationAction : GameAction
{
	private readonly Player _player;
	private readonly RetaliationStep _step;
	private readonly int _round;
	private readonly int _phase;

	public override ulong OwnerId => _player.NetId;

	public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

	public Act4ArchitectQueuedRetaliationAction(Player player) : this(player, RetaliationStep.Begin, 0, 0) { }

	internal Act4ArchitectQueuedRetaliationAction(Player player, RetaliationStep step, int round, int phase)
	{
		_player = player;
		_step = step;
		_round = round;
		_phase = phase;
	}

	protected override async Task ExecuteAction()
	{
		ICombatState? combatState = CombatManager.Instance.DebugOnlyGetState();
		if (combatState == null || combatState.CurrentSide != CombatSide.Player || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		Act4ArchitectBoss? architect = combatState.Enemies.Select(enemy => enemy?.Monster).OfType<Act4ArchitectBoss>().FirstOrDefault();
		if (architect == null || architect.IsAwaitingPhaseTransition)
		{
			return;
		}
		await architect.ExecuteRetaliationStepAsync(this, _step, _round, _phase);
	}

	public override INetAction ToNetAction() => new NetAct4ArchitectQueuedRetaliationAction { Step = (int)_step, Round = _round, Phase = _phase };
}

[StructLayout(LayoutKind.Sequential)]
public struct NetAct4ArchitectQueuedRetaliationAction : INetAction, IPacketSerializable
{
	internal int Step, Round, Phase;
	public GameAction ToGameAction(Player player) => new Act4ArchitectQueuedRetaliationAction(player, (RetaliationStep)Step, Round, Phase);

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(Step, 8);
		writer.WriteInt(Round);
		writer.WriteInt(Phase, 8);
	}

	public void Deserialize(PacketReader reader)
	{
		Step = reader.ReadInt(8);
		Round = reader.ReadInt();
		Phase = reader.ReadInt(8);
	}
}

// Block only new local requests. The host must still admit and relay requests
// sent before a client acknowledged, including requests still in transit.
[HarmonyPatch]
internal static class ArchitectRetaliationInputPatch
{
	private static System.Reflection.MethodBase TargetMethod() =>
		AccessTools.Method(AccessTools.Property(typeof(RunManager), nameof(RunManager.ActionQueueSynchronizer)).PropertyType,
			"RequestEnqueue", new[] { typeof(GameAction) });

	internal static bool IsBlocked() => CombatManager.Instance?.DebugOnlyGetState()?.Enemies
		.Any(enemy => enemy.Monster is Act4ArchitectBoss { IsRetaliationInputBlocked: true } ||
			enemy.GetPower<Act4BrutalEncorePower>()?.IsInterventionInputBlocked == true) == true;

	private static bool Prefix(GameAction __0)
	{
		if (__0 is not (PlayCardAction or UsePotionAction) || !IsBlocked()) return true;
		__0.Cancel();
		return false;
	}
}

[HarmonyPatch(typeof(NPlayerHand), "CanPlayCards")]
internal static class ArchitectRetaliationHandPatch
{
	private static void Postfix(ref bool __result)
	{
		if (__result && ArchitectRetaliationInputPatch.IsBlocked()) __result = false;
	}
}
