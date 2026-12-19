using System;
using System.Collections.Generic;
using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;

namespace Act4Placeholder;

[HarmonyPatch(typeof(LocManager), "SetLanguageInternal")]
internal static class ChineseLocalizationPatch
{
    private static readonly string[] Tables = { "ancients", "encounters", "events", "monsters", "powers" };

    private static void Prefix(string language, Dictionary<string, LocTable> tables)
    {
        if (language is not ("zhs" or "zht"))
            return;

        foreach (string table in Tables)
        {
            try
            {
                using var stream = typeof(ChineseLocalizationPatch).Assembly
                    .GetManifestResourceStream($"Act4Localization.{language}.{table}.json");
                if (stream == null)
                    throw new InvalidOperationException($"Missing {language}/{table}.json");
                var translations = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
                if (translations != null && tables.TryGetValue(table, out LocTable? target))
                    target.MergeWith(translations);
            }
            catch (Exception ex)
            {
                Log.Warn($"Final Ascent Chinese localization failed for {language}/{table}: {ex.Message}");
            }
        }
    }
}
