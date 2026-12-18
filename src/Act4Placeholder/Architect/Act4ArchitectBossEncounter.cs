//=============================================================================
// Act4ArchitectBossEncounter.cs | Act4Placeholder - Slay the Spire 2 Mod
// EN: Defines the Architect boss encounter entry: sets it as a boss-room type with a custom map icon and BGM, and registers Act4ArchitectBoss as the sole monster.
// ZH: 定义建筑师Boss遭遇配置：设为Boss房类型，指定自定义地图图标和背景音乐，并注册Act4ArchitectBoss为唯一敌人。
//=============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;

namespace Act4Placeholder;

public sealed class Act4ArchitectBossEncounter : EncounterModel
{
	public override RoomType RoomType => (RoomType)3;

	public override string BossNodePath => "res://images/map/placeholder/act4_architect_icon";

	public override string CustomBgm => "event:/music/act3_boss_test_subject";

	// Combat preloading normally sees only the starting monsters and the act's default background.
	private static readonly string[] FightAssetPaths =
	[
		"res://scenes/backgrounds/the_architect_event_encounter/the_architect_event_encounter_background.tscn",
		"res://scenes/backgrounds/the_architect_event_encounter/layers/the_architect_event_encounter_bg_00_a.tscn",
		"res://scenes/creature_visuals/fogmog.tscn",
		"res://scenes/creature_visuals/guardbot.tscn",
		"res://scenes/creature_visuals/noisebot.tscn",
		"res://scenes/creature_visuals/magi_knight.tscn",
		"res://scenes/creature_visuals/spectral_knight.tscn",
		"res://scenes/creature_visuals/ironclad.tscn",
		"res://scenes/creature_visuals/silent.tscn",
		"res://scenes/creature_visuals/defect.tscn",
		"res://scenes/creature_visuals/regent.tscn",
		"res://scenes/creature_visuals/necrobinder.tscn",
		"res://scenes/creature_visuals/fool.tscn",
		"res://scenes/vfx/additive_overlay_vfx.tscn",
		"res://scenes/vfx/bounce_spark_vfx.tscn",
		.. FightPowerIcons(),
	];

	public override IEnumerable<string> ExtraAssetPaths => FightAssetPaths
		.Where(path => ResourceLoader.Exists(path))
		.Concat(NActBanner.AssetPaths);

	private static IEnumerable<string> FightPowerIcons()
	{
		string[] powers =
		[
			"architect_adaptive_armor", "architect_adaptive_resistance", "architect_all_or_nothing",
			"architect_attack_readings", "architect_block_piercer", "architect_judgment",
			"architect_oblivion", "architect_retaliation", "architect_skill_readings",
			"architect_stunned", "architect_summon_thorns", "back_attack_left", "back_attack_right",
			"linked_shadow", "surrounded", "minion", "mysterious_spores", "spore_nourishment",
		];
		return powers.Select(power => $"res://images/powers/{power}_power.png");
	}

	public override IEnumerable<MonsterModel> AllPossibleMonsters => new MonsterModel[]
	{
		ModelDb.Monster<Act4ArchitectBoss>(),
		// Phase 3 shadows (registered so ModelDb initialises their visuals + name)
		ModelDb.Monster<ShadowIronclad>(),
		ModelDb.Monster<ShadowSilent>(),
		ModelDb.Monster<ShadowDefect>(),
		ModelDb.Monster<ShadowRegent>(),
		ModelDb.Monster<ShadowNecrobinder>(),
		// Phase 4 linked shadows (must be listed so name/animations/targeting work)
		ModelDb.Monster<LinkedShadowIronclad>(),
		ModelDb.Monster<LinkedShadowSilent>(),
		ModelDb.Monster<LinkedShadowDefect>(),
		ModelDb.Monster<LinkedShadowRegent>(),
		ModelDb.Monster<LinkedShadowNecrobinder>(),
		ModelDb.Monster<LinkedShadowFool>(),
	};

	protected override IReadOnlyList<ValueTuple<MonsterModel, string?>> GenerateMonsters()
	{
		return new ValueTuple<MonsterModel, string?>[1]
		{
			new ValueTuple<MonsterModel, string?>(((MonsterModel)ModelDb.Monster<Act4ArchitectBoss>()).ToMutable(), (string?)null)
		};
	}
}
