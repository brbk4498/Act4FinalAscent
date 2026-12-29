using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace Act4Placeholder;

internal enum InterventionStep { Begin, Acknowledge, Commit }

public sealed class Act4MidbossInterventionAction : GameAction
{
    private readonly Player _player;
    private readonly InterventionStep _step;
    private readonly int _round;

    public override ulong OwnerId => _player.NetId;
    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    internal Act4MidbossInterventionAction(Player player, InterventionStep step, int round)
    {
        _player = player;
        _step = step;
        _round = round;
    }

    protected override async Task ExecuteAction()
    {
        var combat = CombatManager.Instance.DebugOnlyGetState();
        if (combat == null || combat.CurrentSide != CombatSide.Player || !CombatManager.Instance.IsInProgress)
            return;
        var power = combat.Enemies.Select(enemy => enemy.GetPower<Act4BrutalEncorePower>())
            .FirstOrDefault(value => value != null);
        if (power != null)
            await power.ExecuteInterventionStepAsync(this, _step, _round);
    }

    public override INetAction ToNetAction() => new NetAct4MidbossInterventionAction
    {
        Step = (int)_step,
        Round = _round
    };
}

[StructLayout(LayoutKind.Sequential)]
public struct NetAct4MidbossInterventionAction : INetAction, IPacketSerializable
{
    internal int Step;
    internal int Round;

    public GameAction ToGameAction(Player player) =>
        new Act4MidbossInterventionAction(player, (InterventionStep)Step, Round);

    public void Serialize(PacketWriter writer)
    {
        writer.WriteInt(Step, 8);
        writer.WriteInt(Round);
    }

    public void Deserialize(PacketReader reader)
    {
        Step = reader.ReadInt(8);
        Round = reader.ReadInt();
    }
}
