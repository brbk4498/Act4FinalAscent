using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NMainMenu), "_Ready")]
internal static class ModConflictWarningPatch
{
    private static readonly string PreferencePath = Path.Combine(
        System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
        "SlayTheSpire2", "Act4FinalAscent", "ignored-mod-conflicts.txt");

    private static bool _scheduled;
    private static bool _shown;
    private sealed record Conflict(string Name, string Key, string[] Targets);

    private static void Postfix(NMainMenu __instance)
    {
        if (_scheduled || _shown)
            return;

        _scheduled = true;
        _ = TaskHelper.RunSafely(CheckOnMainMenuAsync(__instance));
    }

    private static async Task CheckOnMainMenuAsync(NMainMenu menu)
    {
        NGenericPopup? popup = null;
        NModalContainer? modal = null;
        try
        {
            // Let the base game's startup dialogs take precedence.
            for (int attempt = 0; attempt < 90; attempt++)
            {
                await menu.ToSignal(menu.GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
                if (!GodotObject.IsInstanceValid(menu) || !menu.IsInsideTree())
                    return;

                modal = NModalContainer.Instance;
                if (modal != null && modal.OpenModal == null && menu.IsVisibleInTree())
                    break;
            }

            if (modal == null || modal.OpenModal != null || !menu.IsVisibleInTree())
                return;

            HashSet<string> ignored;
            try
            {
                ignored = ReadIgnoredWarnings(PreferencePath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Act4Logger.Info($"Could not read ignored compatibility warnings: {ex.Message}");
                ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
            Conflict[] conflicts = FindConflicts().Where(conflict => !ignored.Contains(conflict.Key)).ToArray();
            if (conflicts.Length == 0)
                return;

            foreach (Conflict conflict in conflicts)
                Act4Logger.Info($"Potential compatibility overlap with {conflict.Name}: {string.Join(", ", conflict.Targets)}");

            string mods = string.Join(", ", conflicts.Take(4).Select(conflict => conflict.Name));
            if (conflicts.Length > 4)
                mods += $" (+{conflicts.Length - 4})";

            popup = NGenericPopup.Create();
            if (popup == null)
                return;

            var body = new LocString("events", "ACT4_MOD_CONFLICT.body");
            body.Add("mods", mods);
            modal.Add(popup);
            _shown = true;
            bool suppress = await popup.WaitForConfirmation(
                body, new LocString("events", "ACT4_MOD_CONFLICT.title"),
                new LocString("events", "ACT4_MOD_CONFLICT.dismiss"),
                new LocString("events", "ACT4_MOD_CONFLICT.suppress"));
            if (suppress)
            {
                ignored.UnionWith(conflicts.Select(conflict => conflict.Key));
                WriteIgnoredWarnings(PreferencePath, ignored);
            }
        }
        catch (Exception ex)
        {
            if (GodotObject.IsInstanceValid(popup) && GodotObject.IsInstanceValid(modal))
                modal!.ClearIfOpen(popup!);
            Act4Logger.Info($"Could not check Final Ascent mod compatibility: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            _scheduled = false;
        }
    }

    private static IEnumerable<Conflict> FindConflicts()
    {
        Mod[] otherMods = ModManager.GetLoadedMods()
            .Where(mod => mod.manifest?.id is { Length: > 0 } id &&
                !string.Equals(id, "Act4FinalAscent", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var owners = otherMods.SelectMany(mod => mod.assemblies.Select(assembly => (assembly, mod)))
            .ToLookup(pair => pair.assembly, pair => pair.mod);
        var overlaps = new Dictionary<Mod, HashSet<string>>();

        foreach (MethodBase method in Harmony.GetAllPatchedMethods())
        {
            string? type = method.DeclaringType?.Name;
            if (!IsCriticalHook(type, method.Name))
                continue;

            Patches? patches = Harmony.GetPatchInfo(method);
            if (patches == null || !patches.Owners.Contains(ModEntry.HarmonyId))
                continue;

            var replacements = patches.Transpilers.Concat(
                patches.Prefixes.Where(patch =>
                {
                    MethodInfo prefix = patch.PatchMethod;
                    return CanReplaceOriginal(prefix);
                }));
            foreach (Patch patch in replacements.Where(patch => patch.owner != ModEntry.HarmonyId))
            {
                foreach (Mod mod in owners[patch.PatchMethod.Module.Assembly])
                {
                    if (IsAuditedRitsuMapOptimization(mod.manifest?.id, mod.manifest?.version,
                        type, method.Name, patch.PatchMethod.DeclaringType?.FullName, patch.PatchMethod.Name))
                        continue;
                    if (!overlaps.TryGetValue(mod, out var targets))
                        overlaps[mod] = targets = new HashSet<string>(StringComparer.Ordinal);

                    targets.Add($"{type}.{method.Name}");
                }
            }
        }

        foreach (var (mod, targets) in overlaps.OrderBy(pair => pair.Key.manifest!.id, StringComparer.Ordinal))
        {
            ModManifest manifest = mod.manifest!;
            string name = string.IsNullOrWhiteSpace(manifest.name) ? manifest.id! : manifest.name;
            // The popup interprets rich-text tags. Manifest titles are display data.
            name = name.Replace('[', '(').Replace(']', ')').Replace('\r', ' ').Replace('\n', ' ');
            string[] sortedTargets = targets.OrderBy(target => target, StringComparer.Ordinal).ToArray();
            yield return new Conflict(name, WarningKey(manifest.id!, manifest.version, sortedTargets), sortedTargets);
        }
    }

    internal static bool IsAuditedRitsuMapOptimization(string? modId, string? version, string? targetType,
        string targetMethod, string? patchType, string patchMethod) =>
        string.Equals(modId, "STS2-RitsuLib", StringComparison.OrdinalIgnoreCase) && version == "0.6.17" &&
        targetType == "Hook" && targetMethod == "ModifyGeneratedMap" && patchMethod == "Transpiler" &&
        patchType == "STS2RitsuLib.Performance.Patches.HookListenerIndexPatches+HookMethodQueryScopePatch";

    internal static bool IsSavePathReplacement(string modId) =>
        string.Equals(modId, "UnifiedSavePathForked", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(modId, "UnifiedSavePath", StringComparison.OrdinalIgnoreCase);

    internal static bool IsCriticalHook(string? type, string method) => (type, method) switch
    {
        ("Hook", "ModifyGeneratedMap") => true,
        ("RunManager", "CreateRoom" or "ToSave") => true,
        ("RunState", "FromSerializable") => true,
        ("ProgressSaveManager", "LoadProgress") => true,
        ("ClientLoadJoinResponseMessage", "Serialize" or "Deserialize") => true,
        _ => false,
    };

    internal static bool CanReplaceOriginal(MethodInfo prefix) =>
        prefix.ReturnType == typeof(bool) ||
        prefix.GetParameters().Any(parameter => parameter.ParameterType.IsByRef &&
            parameter.Name is not ("__state" or "__runOriginal" or "__exception"));

    internal static string WarningKey(string modId, string? version, IEnumerable<string> targets)
    {
        string identity = string.Join("\n", new[] { modId.ToUpperInvariant(), version ?? "" }
            .Concat(targets.Distinct(StringComparer.Ordinal).OrderBy(target => target, StringComparer.Ordinal)));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
    }

    internal static HashSet<string> ReadIgnoredWarnings(string path) => File.Exists(path)
        ? new HashSet<string>(File.ReadLines(path).Where(line => line.Length == 64 && line.All(Uri.IsHexDigit)), StringComparer.OrdinalIgnoreCase)
        : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    internal static void WriteIgnoredWarnings(string path, HashSet<string> ignored)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllLines(temporary, ignored.OrderBy(key => key, StringComparer.Ordinal));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
