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
				"At [blue]80%[/blue] and [blue]30%[/blue] HP: Summon. At [blue]50%[/blue] HP: End the players' turn and retaliate after pending choices and actions finish. Stack count = The Architect's HP %.",
				"生命值降至 [blue]80%[/blue] 和 [blue]30%[/blue] 时召唤。降至 [blue]50%[/blue] 时，等待当前选择和行动完成后结束玩家回合并反击。层数为建筑师当前生命值百分比。",
				fra: "À [blue]80%[/blue] et [blue]30%[/blue] de PV : Invocation. À [blue]50%[/blue], attend la fin des choix et actions en cours, puis interrompt le tour des joueurs et riposte.",
				deu: "Bei [blue]80%[/blue] und [blue]30%[/blue] LP: Beschwörung. Bei [blue]50%[/blue] werden ausstehende Entscheidungen und Aktionen abgewartet, bevor der Spielerzug endet und Vergeltung folgt.",
				jpn: "HPが[blue]80%[/blue]と[blue]30%[/blue]で召喚。[blue]50%[/blue]になると、進行中の選択と行動が終わった後にプレイヤーのターンを終了して反撃する。",
				kor: "HP가 [blue]80%[/blue]와 [blue]30%[/blue]일 때 소환합니다. [blue]50%[/blue]일 때 진행 중인 선택과 행동이 끝나면 플레이어 턴을 종료하고 보복합니다.",
				por: "Com [blue]80%[/blue] e [blue]30%[/blue] de HP: Invocação. Com [blue]50%[/blue], aguarda as escolhas e ações em andamento e encerra o turno dos jogadores para retaliar.",
				rus: "При [blue]80%[/blue] и [blue]30%[/blue] ОЗ: призыв. При [blue]50%[/blue] ждёт завершения текущих выборов и действий, затем завершает ход игроков и наносит ответный удар.",
				spa: "Con [blue]80%[/blue] y [blue]30%[/blue] de PV: invoca. Con [blue]50%[/blue], espera a que terminen las elecciones y acciones pendientes, termina el turno de los jugadores y toma represalia.");
			ModSupport.EnsureAct4DynamicTextLocalizationReady();
			var description = new LocString("events", "ACT4_DYNAMIC_TEXT");
			description.Add("text", text);
			return description;
		}
	}
}
