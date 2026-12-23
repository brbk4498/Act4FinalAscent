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

public sealed class Act4TimeWarpEndTurnAction : GameAction
{
    private readonly Player _player;
    public Act4TimeWarpEndTurnAction(Player player) => _player = player;
    public override ulong OwnerId => _player.NetId;
    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;
    protected override async Task ExecuteAction()
    {
        var combat = CombatManager.Instance.DebugOnlyGetState();
        var power = combat?.Enemies.Select(enemy => enemy.GetPower<Act4TimeEaterClockPower>()).FirstOrDefault(value => value != null);
        if (power != null) await power.ExecuteTurnEnd(this);
    }
    public override INetAction ToNetAction() => default(NetAct4TimeWarpEndTurnAction);
}

[StructLayout(LayoutKind.Sequential, Size = 1)]
public struct NetAct4TimeWarpEndTurnAction : INetAction, IPacketSerializable
{
    public GameAction ToGameAction(Player player) => new Act4TimeWarpEndTurnAction(player);
    public void Serialize(PacketWriter writer) { }
    public void Deserialize(PacketReader reader) { }
}
