//=============================================================================
// ArchitectJudgmentPower.cs | Act4Placeholder - Slay the Spire 2 Mod
// The counter shows the HP damage still needed to exceed 20% of the Architect's max HP.
//=============================================================================
using System;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Act4Placeholder;

internal sealed class ArchitectJudgmentPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	// Use the live description instead of the percentage-based tooltip in older asset packs.
	protected override string SmartDescriptionLocKey => Id.Entry + ".hpDamageDescription";

	public override LocString Description
	{
		get
		{
			if (!IsMutable)
				return base.Description;

			string text = Amount == 0
				? ModLoc.T("Judgment will strip all players’ buffs at the start of the enemy turn.",
					"审判将在敌方回合开始时清除所有玩家的增益。",
					fra: "Le Jugement dissipera tous les bonus des joueurs au début du tour ennemi.",
					deu: "Zu Beginn des gegnerischen Zuges entfernt das Urteil alle Buffs der Spieler.",
					jpn: "敵ターン開始時、裁きが全プレイヤーのバフを解除する。",
					kor: "적 턴이 시작되면 심판이 모든 플레이어의 버프를 제거합니다.",
					por: "O Julgamento removerá todos os bônus dos jogadores no início do turno inimigo.",
					rus: "В начале хода врага Суд снимет все усиления с игроков.",
					spa: "El Juicio eliminará todas las mejoras de los jugadores al inicio del turno enemigo.")
				: ModLoc.T($"[blue]{Amount}[/blue] more HP damage from attacks this turn will trigger Judgment and strip all players’ buffs.",
					$"本回合再造成 [blue]{Amount}[/blue] 点攻击生命值伤害，就会触发审判并清除所有玩家的增益。",
					fra: $"Encore [blue]{Amount}[/blue] PV perdus à cause d’attaques ce tour-ci, et le Jugement dissipera tous les bonus des joueurs.",
					deu: $"Weitere [blue]{Amount}[/blue] LP Schaden durch Angriffe in diesem Zug lösen das Urteil aus und entfernen alle Buffs der Spieler.",
					jpn: $"このターン、攻撃でさらに[blue]{Amount}[/blue] HPを失うと、裁きが全プレイヤーのバフを解除する。",
					kor: $"이번 턴에 공격으로 HP를 [blue]{Amount}[/blue] 더 잃으면 심판이 발동해 모든 플레이어의 버프를 제거합니다.",
					por: $"Mais [blue]{Amount}[/blue] de dano de ataques aos PV neste turno ativará o Julgamento e removerá todos os bônus dos jogadores.",
					rus: $"Ещё [blue]{Amount}[/blue] урона по ОЗ от атак в этом ходу вызовет Суд и снимет все усиления с игроков.",
					spa: $"Con [blue]{Amount}[/blue] puntos más de daño de ataques a los PV este turno, el Juicio eliminará todas las mejoras de los jugadores.");
			ModSupport.EnsureAct4DynamicTextLocalizationReady();
			var description = new LocString("events", "ACT4_DYNAMIC_TEXT");
			description.Add("text", text);
			return description;
		}
	}

	// Damage must exceed 20%, so a 600 HP Architect triggers at 121 damage, even after exactly 120.
	internal static int RemainingDamage(int maxHp, int damageTaken) => Math.Max(0, maxHp / 5 + 1 - damageTaken);
}
