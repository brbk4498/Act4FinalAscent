using Godot;
using System.IO;
using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NPower), nameof(NPower._Ready))]
internal static class ArchitectJudgmentBadgePatch
{
    private static readonly Dictionary<string, Texture2D> ClassicPowerIcons = new();

    internal static Texture2D? GetClassicIcon(PowerModel model, bool large)
    {
        string? name = model switch {
            Act4AwakenedCuriosityPower => "curiosity", Act4AwakenedRegeneratePower => "regen",
            Act4TimeEaterClockPower => "time", Act4TimeEaterDrawReductionPower => "lessdraw", _ => null
        };
        if (name == null) return null;
        string file = $"{name}-power-{(large ? 128 : 48)}.png";
        if (ClassicPowerIcons.TryGetValue(file, out var cached)) return cached;
        string path = Path.Combine(Path.GetDirectoryName(typeof(ModEntry).Assembly.Location)!, "assets", "icons", "classic", file);
        if (!PackedArt.Exists(path)) return null;
        using var image = PackedArt.LoadImage(path);
        if (image == null || image.IsEmpty()) return null;
        var texture = ImageTexture.CreateFromImage(image);
        ClassicPowerIcons[file] = texture;
        return texture;
    }

    private static void Postfix(NPower __instance, PowerModel? ____model)
    {
        string? classicIcon = ____model switch
        {
            Act4AwakenedCuriosityPower => "curiosity-power-48.png",
            Act4AwakenedRegeneratePower => "regen-power-48.png",
            Act4TimeEaterClockPower => "time-power-48.png",
            Act4TimeEaterDrawReductionPower => "lessdraw-power-48.png",
            _ => null
        };
        if (classicIcon != null && __instance.GetNodeOrNull<TextureRect>("%Icon") is { } classicTile)
        {
            if (!ClassicPowerIcons.TryGetValue(classicIcon, out var texture))
            {
                var path = Path.Combine(Path.GetDirectoryName(typeof(ModEntry).Assembly.Location)!,
                    "assets", "icons", "classic", classicIcon);
                using var image = PackedArt.LoadImage(path);
                if (image != null && !image.IsEmpty())
                {
                    texture = ImageTexture.CreateFromImage(image);
                    ClassicPowerIcons.Add(classicIcon, texture);
                }
            }
            if (texture != null) classicTile.Texture = texture;
        }
        // Some power tiles enter the scene before they have a model.
        if (____model is not ArchitectJudgmentPower ||
            __instance.GetNodeOrNull<TextureRect>("%Icon") is not { } icon ||
            __instance.GetNodeOrNull<MegaLabel>("%AmountLabel") is not { } amount)
            return;

        // Keep both controls inside the game's existing power tile. Clip the icon's hover
        // animation to the upper slot and let longer HP counts shrink in the lower slot.
        Control iconSlot = AddSlot(__instance, 0f, 0.52f);
        Control amountSlot = AddSlot(__instance, 0.52f, 1f);
        icon.Reparent(iconSlot, keepGlobalTransform: false);
        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        icon.CustomMinimumSize = Vector2.Zero;
        icon.MouseFilter = Control.MouseFilterEnum.Ignore;
        icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        icon.SetAnchor(Side.Bottom, 0.84f, keepOffset: true);

        amount.Reparent(amountSlot, keepGlobalTransform: false);
        amount.MouseFilter = Control.MouseFilterEnum.Ignore;
        amount.CustomMinimumSize = Vector2.Zero;
        amount.HorizontalAlignment = HorizontalAlignment.Center;
        amount.VerticalAlignment = VerticalAlignment.Center;
        amount.AutowrapMode = TextServer.AutowrapMode.Off;
        amount.ClipText = true;
        amount.MinFontSize = 7;
        amount.MaxFontSize = 16;
        amount.AutoSizeEnabled = true;
        amount.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        amount.OffsetLeft = 2f;
        amount.OffsetRight = -2f;
    }

    private static Control AddSlot(Control badge, float top, float bottom)
    {
        var slot = new Control { ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        badge.AddChild(slot);
        slot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        slot.SetAnchor(Side.Top, top, keepOffset: true);
        slot.SetAnchor(Side.Bottom, bottom, keepOffset: true);
        return slot;
    }
}

[HarmonyPatch(typeof(PowerModel), "get_Icon")]
internal static class ClassicPowerModelIconPatch
{
    private static bool Prefix(PowerModel __instance, ref Texture2D __result)
    {
        var texture = ArchitectJudgmentBadgePatch.GetClassicIcon(__instance, false);
        if (texture == null) return true;
        __result = texture;
        return false;
    }
}

[HarmonyPatch(typeof(PowerModel), "get_BigIcon")]
internal static class ClassicPowerModelBigIconPatch
{
    private static bool Prefix(PowerModel __instance, ref Texture2D __result)
    {
        var texture = ArchitectJudgmentBadgePatch.GetClassicIcon(__instance, true);
        if (texture == null) return true;
        __result = texture;
        return false;
    }
}
