//=============================================================================
// Act4RoyalTreasury.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Act 4 Royal Treasury reward event offering a sequence of relic, gold, card, and potion choices with a final themed bonus bundle selection.
// ZH: 第四幕「皇家金库」奖励事件，按顺序提供圣物、金币、卡牌和药水选项，并以一个主题奖励包作为最终选择。
//=============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;

namespace Act4Placeholder;

public sealed class Act4RoyalTreasury : Act4RewardEventBase
{
	private const decimal FinalMaxHpBonusRatio = 0.5m; // EN: ratio tuning value, ZH: 比例参数
	private const decimal SoloFortifyRatio = 0.15m;
	private const decimal BlitzCoOpMaxHpRatio = 0.25m;

	private bool _hasShownFinalBonusChoice;
	private bool _hasShownDuplicateChoice;

	protected override string EventPrefix => "ACT4_ROYAL_TREASURY";

	private bool UsesSoloBlessingChoice => Owner?.RunState is { GameMode: GameMode.Standard, Players.Count: 1 };

	private decimal CombinedBlessingRatio => IsBlitz && Owner?.RunState.Players.Count > 1
		? BlitzCoOpMaxHpRatio : FinalMaxHpBonusRatio;

	protected override int TotalStages => (ModSupport.IsBrutalAct4(((EventModel)this).Owner?.RunState as RunState) ? 1 : 3) + (Act4Settings.ExtraRewardsActiveForCurrentRun ? 1 : 0);

	protected override IReadOnlyList<RewardOfferDefinition> OfferPool { get; } = new RewardOfferDefinition[16]
	{
		Act4RewardEventBase.CreateGoldOffer("ACT4_DYNAMIC_GOLD_333", 333),
		Act4RewardEventBase.CreateBloodPotionOffer("ACT4_DYNAMIC_BLOOD_POTION"),
		Act4RewardEventBase.CreateRelicOffer<Mango>("ACT4_DYNAMIC_MANGO"),
		Act4RewardEventBase.CreateRelicOffer<BingBong>("ACT4_DYNAMIC_BING_BONG"),
		Act4RewardEventBase.CreateRelicOffer<WarPaint>("ACT4_DYNAMIC_WAR_PAINT"),
		Act4RewardEventBase.CreateRelicOffer<Whetstone>("ACT4_DYNAMIC_WHETSTONE"),
		Act4RewardEventBase.CreateRelicOffer<MeatCleaver>("ACT4_DYNAMIC_MEAT_CLEAVER"),
		Act4RewardEventBase.CreateRelicOffer<NutritiousOyster>("ACT4_DYNAMIC_NUTRITIOUS_OYSTER"),
		Act4RewardEventBase.CreateRelicOffer<Gorget>("ACT4_DYNAMIC_GORGET"),
		Act4RewardEventBase.CreateRelicOffer<GoldenPearl>("ACT4_DYNAMIC_GOLDEN_PEARL"),
		Act4RewardEventBase.CreateRelicOffer<LizardTail>("ACT4_DYNAMIC_LIZARD_TAIL"),
		Act4RewardEventBase.CreateRelicOffer<DistinguishedCape>("ACT4_DYNAMIC_DISTINGUISHED_CAPE"),
		Act4RewardEventBase.CreateRelicOffer<PrismaticGem>("ACT4_DYNAMIC_PRISMATIC_GEM"),
		Act4RewardEventBase.CreateRelicOffer<TheCourier>("ACT4_DYNAMIC_THE_COURIER"),
		Act4RewardEventBase.CreateRelicOffer<Candelabra>("ACT4_DYNAMIC_CANDELABRA"),
		Act4RewardEventBase.CreateRelicOffer<MusicBox>("ACT4_DYNAMIC_MUSIC_BOX")
	};

	protected override async Task FinishBonusAsync()
	{
		await GainFinalMaxHpBonusAsync(CombinedBlessingRatio);
		await GainFinalFullHealAsync();
	}

	protected override Task FinishStageAsync()
	{
		StageIndex++;
		if (StageIndex >= TotalStages)
		{
			if (UsesSoloBlessingChoice)
			{
				ShowSoloBlessingChoice();
			}
			else if (!_hasShownDuplicateChoice)
			{
				ShowDuplicateCardScreen();
			}
			else if (!_hasShownFinalBonusChoice)
			{
				ShowFinalBlessingScreen();
			}
		}
		else
		{
			SetEventState(L10NLookup($"{EventPrefix}.pages.STAGE_{StageIndex + 1}.description"), BuildStageOptions());
		}
		return Task.CompletedTask;
	}

	private void ShowSoloBlessingChoice()
	{
		var options = new List<EventOption>
		{
			CreateSimpleOption(this, async () =>
			{
				await GainFinalFullHealAsync();
				await TryHandleWeakestBonusOrFinishAsync();
			}, "ACT4_ROYAL_TREASURY_RECOVER", ModLoc.T("Recover", "恢复"), ModLoc.T("Fully heal.", "完全恢复生命。")),
			CreateSimpleOption(this, async () =>
			{
				await GainFinalMaxHpBonusAsync(SoloFortifyRatio);
				await TryHandleWeakestBonusOrFinishAsync();
			}, "ACT4_ROYAL_TREASURY_FORTIFY", ModLoc.T("Fortify", "强健"),
				ModLoc.T("Gain 15% Max HP and heal by the same amount.", "提高15%最大生命值，并恢复等量生命。"))
		};
		if (Owner?.Deck.Cards.Any(card => (int)card.Type != 6) == true)
		{
			options.Add(CreateSimpleOption(this, async () =>
			{
				await DuplicateChosenCardAsync();
				await TryHandleWeakestBonusOrFinishAsync();
			}, "ACT4_ROYAL_TREASURY_DUPLICATE_CARD", ModLoc.T("Duplicate a Card", "复制一张牌"),
				ModLoc.T("Choose a card from your deck to duplicate.", "从牌组中选择一张牌进行复制。")));
		}
		SetEventState(PlainText(ModLoc.T("The trader offers one last gift. Choose carefully.", "商人送上最后一份礼物。请慎重选择。")), options);
	}

	private void ShowDuplicateCardScreen()
	{
		_hasShownDuplicateChoice = true;
		SetEventState(Act4RewardEventBase.PlainText(ModLoc.T(
			"The trader presents one last gift: a chance to duplicate a card from your deck.",
			"商人递上最后一份礼物——从牌组中复制一张卡牌的机会。",
			fra: "Le marchand offre un dernier cadeau : la possibilite de dupliquer une carte de votre deck.",
			deu: "Der Handler prasentiert ein letztes Geschenk: die Moglichkeit, eine Karte aus Ihrem Deck zu duplizieren.",
			jpn: "商人が最後の贈り物を差し出す——デッキからカードを1枚複製する機会。",
			kor: "상인이 마지막 선물을 건넵니다: 덱에서 카드 하나를 복제할 기회입니다.",
			por: "O comerciante apresenta um ultimo presente: a chance de duplicar uma carta do seu deck.",
			rus: "Торговец преподносит последний дар: возможность дублировать карту из вашей колоды.",
			spa: "El comerciante presenta un ultimo regalo: la oportunidad de duplicar una carta de tu mazo."
		)), new EventOption[1]
		{
			Act4RewardEventBase.CreateSimpleOption(this, HandleDuplicateCardAsync, "ACT4_ROYAL_TREASURY_DUPLICATE_CARD",
				ModLoc.T("Duplicate a Card", "复制一张卡牌",
					fra: "Dupliquer une carte", deu: "Eine Karte duplizieren",
					jpn: "カードを複製する", kor: "카드 복제하기",
					por: "Duplicar uma carta", rus: "Дублировать карту",
					spa: "Duplicar una carta"),
				ModLoc.T("Choose a card from your deck to duplicate.", "从牌组中选择一张卡牌进行复制。",
					fra: "Choisissez une carte de votre deck a dupliquer.",
					deu: "Wahlen Sie eine Karte aus Ihrem Deck zum Duplizieren.",
					jpn: "デッキからカードを選んで複製する。",
					kor: "덱에서 카드를 선택하여 복제합니다.",
					por: "Escolha uma carta do seu deck para duplicar.",
					rus: "Выберите карту из вашей колоды для дублирования.",
					spa: "Elige una carta de tu mazo para duplicar."))
		});
	}

	private void ShowFinalBlessingScreen()
	{
		_hasShownFinalBonusChoice = true;
		SetEventState(Act4RewardEventBase.PlainText(ModLoc.T("The trader offers one final blessing before you depart.", "离开之前，商人又给出了最后一份祝福。", fra: "Le marchand offre une derniere benediction avant votre depart.", deu: "Der Handler bietet einen letzten Segen an, bevor Sie aufbrechen.", jpn: "商人は出発前に最後の祝福を提供します。", kor: "상인이 출발하기 전에 마지막 축복을 제공합니다.", por: "O comerciante oferece uma ultima bencao antes de voce partir.", rus: "Торговец предлагает последнее благословение перед вашим уходом.", spa: "El comerciante ofrece una ultima bendicion antes de que partas.")), new EventOption[1]
		{
			Act4RewardEventBase.CreateSimpleOption(this, FinishFinalDuplicateChoiceAsync, "ACT4_ROYAL_TREASURY_FINAL_BLESSING",
				ModLoc.T("Claim the final blessing", "领取最终祝福", fra: "Reclamer la derniere benediction", deu: "Die letzte Segnung annehmen", jpn: "最後の祝福を受け取る", kor: "마지막 축복을 받기", por: "Reivindicar a bencao final", rus: "Получить последнее благословение", spa: "Reclamar la bendicion final"),
				ModLoc.T("Gain +50% Max HP and fully heal.", "最大生命值 +50%，并完全恢复生命。", fra: "Gagnez +50% de PV max et recuperez tous vos PV.", deu: "Erhalte +50% Max. LP und heile vollstandig.", jpn: "最大HP +50%、完全回復。", kor: "최대 HP +50%, 완전 회복.", por: "Obtenha +50% de HP max. e cure completamente.", rus: "+50% к макс. ОЗ и полное лечение.", spa: "Gana +50% de HP max. y cura completamente.")
					.Replace("50%", CombinedBlessingRatio == BlitzCoOpMaxHpRatio ? "25%" : "50%", StringComparison.Ordinal))
		});
	}

	private async Task HandleDuplicateCardAsync()
	{
		await GainDuplicateCardOrGoldAsync();
		ShowFinalBlessingScreen();
	}

	private async Task FinishFinalDuplicateChoiceAsync()
	{
		await FinishBonusAsync();
		await TryHandleWeakestBonusOrFinishAsync();
	}

	private async Task TryHandleWeakestBonusOrFinishAsync()
	{
		// EN: No extra screen for the weakest player, the buff is recorded silently in Act4EmpyrealCache
		//     and applied deterministically at Architect boss fight start on both machines.
		// ZH: 最弱玩家无额外界面——增益已在Act4EmpyrealCache中静默记录，
		//     并将在双方机器上于建筑师Boss战开始时同步生效。
		SetEventFinished(PlainText(ModLoc.T(
			"The trader closes the chest. \"That should see you to the summit.\"",
			"商人合上宝箱。“这些应该够你登顶了。”",
			fra: "Le marchand referme le coffre. « Ça devrait suffire pour atteindre le sommet. »",
			deu: "Der Händler schließt die Truhe. „Damit solltest du den Gipfel erreichen.“",
			jpn: "商人は宝箱を閉じた。「これで頂上まで行けるだろう」",
			kor: "상인이 상자를 닫는다. “이 정도면 정상까지 갈 수 있겠지.”",
			por: "O mercador fecha o baú. “Isso deve bastar para chegar ao cume.”",
			rus: "Торговец закрывает сундук. «Этого должно хватить, чтобы добраться до вершины».",
			spa: "El mercader cierra el cofre. «Con esto deberías llegar a la cima».")));
		await Task.CompletedTask;
	}

	private async Task GainFinalMaxHpBonusAsync(decimal ratio)
	{
		Player? owner = ((EventModel)this).Owner;
		if (owner?.Creature != null)
		{
			await CreatureCmd.GainMaxHp(owner.Creature, Math.Max(1m, Math.Ceiling(owner.Creature.MaxHp * ratio)));
		}
	}

	private async Task GainFinalFullHealAsync()
	{
		Player? owner = ((EventModel)this).Owner;
		Creature? creature = owner?.Creature;
		if (creature == null)
		{
			return;
		}
		decimal missingHp = creature.MaxHp - creature.CurrentHp;
		if (missingHp > 0m)
		{
			await CreatureCmd.Heal(creature, missingHp, false);
		}
	}
}
