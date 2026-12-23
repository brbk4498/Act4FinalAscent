//=============================================================================
// ArchitectRetaliationPower.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Retaliation marker on the Architect. Stores HP% at time of retaliation; boss reactivates the Retaliation move when below half HP. Logic in Act4ArchitectBoss.cs (SyncRetaliationPowerAsync / IsRetaliating).
// ZH: 建筑师「报复」标记，记录报复触发时的HP%；Boss血量低于50%时重新激活报复行动。逻辑见Act4ArchitectBoss.cs中的SyncRetaliationPowerAsync和IsRetaliating。
//=============================================================================
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Act4Placeholder;

internal sealed class ArchitectRetaliationPower : PowerModel
{
	//=============================================================================
	// EN: Another marker-only power.
	//     Think of it as a sticky note for the boss AI: "retaliation mode armed".
	// ZH: 同样是标记型能力。
	//     可以把它理解成给Boss AI贴的便签：“报复模式已就绪”。
	//=============================================================================
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override LocString Description
	{
		get
		{
			if (!IsMutable || Owner?.CombatState?.Players.Count <= 1 || Owner?.CombatState == null)
				return base.Description;
			string text = ModLoc.T(
				"At [blue]80%[/blue] and [blue]30%[/blue] HP: Summon. At [blue]50%[/blue] HP: Prepare Retaliation for the next enemy turn. Players finish their turn normally. Stack count = The Architect's HP %.",
				"生命值降至 [blue]80%[/blue] 和 [blue]30%[/blue] 时召唤。降至 [blue]50%[/blue] 时准备反击，在下个敌方回合发动。玩家正常结束回合。层数为建筑师当前生命值百分比。",
				fra: "À [blue]80%[/blue] et [blue]30%[/blue] de PV : Invocation. À [blue]50%[/blue], prépare des représailles pour le prochain tour ennemi. Les joueurs terminent leur tour normalement.",
				deu: "Bei [blue]80%[/blue] und [blue]30%[/blue] LP: Beschwörung. Bei [blue]50%[/blue] wird Vergeltung für den nächsten gegnerischen Zug vorbereitet. Spieler beenden ihren Zug normal.",
				jpn: "HPが[blue]80%[/blue]と[blue]30%[/blue]で召喚。HPが[blue]50%[/blue]で報復を準備し、次の敵ターンに実行する。プレイヤーは通常通りターンを終える。",
				kor: "HP가 [blue]80%[/blue]와 [blue]30%[/blue]일 때 소환합니다. [blue]50%[/blue]일 때 보복을 준비해 다음 적 턴에 사용합니다. 플레이어는 평소대로 턴을 마칩니다.",
				por: "Com [blue]80%[/blue] e [blue]30%[/blue] de HP: Invocação. Com [blue]50%[/blue], prepara Retaliação para o próximo turno inimigo. Os jogadores encerram o turno normalmente.",
				rus: "При [blue]80%[/blue] и [blue]30%[/blue] ОЗ: призыв. При [blue]50%[/blue] готовит возмездие на следующий ход врага. Игроки завершают ход как обычно.",
				spa: "Con [blue]80%[/blue] y [blue]30%[/blue] de PV: invoca. Con [blue]50%[/blue], prepara Represalia para el siguiente turno enemigo. Los jugadores terminan su turno normalmente.");
			ModSupport.EnsureAct4DynamicTextLocalizationReady();
			var description = new LocString("events", "ACT4_DYNAMIC_TEXT");
			description.Add("text", text);
			return description;
		}
	}
}
