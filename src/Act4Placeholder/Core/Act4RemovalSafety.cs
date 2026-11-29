using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Act4Placeholder;

// Exact mod-owned model IDs. Never match Mega Crit's native Architect by substring.
internal static class Act4RemovalSafety
{
 internal static readonly HashSet<string> ModelIds = new(StringComparer.Ordinal) {
  "MONSTER.ACT4_CHAMP", "ENCOUNTER.ACT4_CHAMP_ENCOUNTER",
  "MONSTER.ACT4_COLLECTOR", "ENCOUNTER.ACT4_COLLECTOR_ENCOUNTER", "MONSTER.ACT4_TORCH_HEAD",
  "MONSTER.ACT4_BRONZE_AUTOMATON", "ENCOUNTER.ACT4_BRONZE_AUTOMATON_ENCOUNTER", "MONSTER.ACT4_BRONZE_ORB",
  "MONSTER.ACT4_ARCHITECT_BOSS", "ENCOUNTER.ACT4_ARCHITECT_BOSS_ENCOUNTER", "POWER.ACT4_ARCHITECT_REVIVAL_POWER",
  "EVENT.ACT4_EMPYREAL_CACHE", "EVENT.ACT4_GRAND_LIBRARY_EVENT", "EVENT.ACT4_ROYAL_TREASURY", "ACT.ACT4_PLACEHOLDER_MAP_TEMPLATE",
  "POWER.ARCHITECT_ADAPTIVE_ARMOR_POWER", "POWER.ARCHITECT_ADAPTIVE_RESISTANCE_POWER", "POWER.ARCHITECT_ALL_OR_NOTHING_POWER",
  "POWER.ARCHITECT_ATTACK_READINGS_POWER", "POWER.ARCHITECT_BLOCK_CAP_POWER", "POWER.ARCHITECT_BLOCK_PIERCER_POWER",
  "POWER.ARCHITECT_JUDGMENT_POWER", "POWER.ARCHITECT_OBLIVION_POWER", "POWER.ARCHITECT_RETALIATION_POWER",
  "POWER.ARCHITECT_SKILL_READINGS_POWER", "POWER.ARCHITECT_STUNNED_POWER", "POWER.ARCHITECT_SUMMON_THORNS_POWER",
  "MONSTER.ARCHITECT_SUMMONED_FOGMOG", "POWER.CHOICE_POWER_CURSED_BOOK", "POWER.CHOICE_POWER_HOLY_BOOK",
  "POWER.CHOICE_POWER_SHADOW_BOOK", "POWER.CHOICE_POWER_SILVER_BOOK", "POWER.CURSED_TOME_PLAYER_BONUS_POWER",
  "MONSTER.LINKED_SHADOW_DEFECT", "MONSTER.LINKED_SHADOW_FOOL", "MONSTER.LINKED_SHADOW_IRONCLAD", "MONSTER.LINKED_SHADOW_NECROBINDER",
  "POWER.LINKED_SHADOW_POWER", "MONSTER.LINKED_SHADOW_REGENT", "MONSTER.LINKED_SHADOW_SILENT",
  "POWER.MYSTERIOUS_SPORES_POWER", "MONSTER.SHADOW_DEFECT", "MONSTER.SHADOW_IRONCLAD",
  "MONSTER.SHADOW_NECROBINDER", "MONSTER.SHADOW_REGENT", "MONSTER.SHADOW_SILENT", "POWER.SPORE_NOURISHMENT_POWER"
 };
 internal static bool IsOwned(string? id) => id != null && ModelIds.Contains(id);
 internal static bool ContainsOwnedContent(JsonNode? node) => node switch {
  JsonValue value => value.TryGetValue<string>(out var text) && IsOwned(text),
  JsonArray array => array.Any(ContainsOwnedContent),
  JsonObject obj => obj.Any(pair => ContainsOwnedContent(pair.Value)),
  _ => false
 };
 internal static int ScrubProgress(JsonObject progress)
 {
  int removed=0;
  foreach(string field in new[]{"character_stats","card_stats","encounter_stats","enemy_stats","ancient_stats",
   "discovered_cards","discovered_relics","discovered_potions","discovered_events","discovered_acts"}) {
   if(progress[field] is not JsonArray array)continue;
   for(int i=array.Count-1;i>=0;i--) {
    var value=array[i] is JsonObject obj ? obj["id"] : array[i];
    if(value is JsonValue v && v.TryGetValue<string>(out var id) && IsOwned(id)){array.RemoveAt(i);removed++;}
   }
  }
  if(progress["pending_character_unlock"] is JsonValue pending && pending.TryGetValue<string>(out var text) && IsOwned(text)) {
   progress["pending_character_unlock"]="NONE.NONE";removed++;
  }
  return removed;
 }
}
