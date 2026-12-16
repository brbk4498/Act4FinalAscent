using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;

namespace Act4Placeholder;

[HarmonyPatch(typeof(NPower), nameof(NPower._Ready))]
internal static class ArchitectJudgmentBadgePatch
{
    private static void Postfix(NPower __instance, PowerModel? ____model)
    {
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
