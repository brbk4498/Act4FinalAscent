// Cancel in-hand selection when a card play is interrupted.
using System;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Act4Placeholder;

/// <summary>
/// EN: Extends CancelAllCardPlay to also cancel any active in-hand card selection
///     (e.g. Prepared's discard picker). CancelAllCardPlay only handles card drag and
///     queued holders; it leaves _currentMode == SimpleSelect and the pending
///     _selectionCompletionSource alive, which can soft-lock the hand if retaliation
///     fires mid-selection. Calling the private CancelHandSelectionIfNecessary fixes this.
/// ZH: 扩展 CancelAllCardPlay，同时取消进行中的手牌卡牌选择
///     （如准备牌的弃牌选择器）。CancelAllCardPlay 只处理拖拽和排队的持有者，
///     不会清除 _currentMode == SimpleSelect 和待处理的 _selectionCompletionSource，
///     报复触发时会导致手牌卡死。调用私有的 CancelHandSelectionIfNecessary 修复此问题。
/// </summary>
[HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.CancelAllCardPlay))]
internal static class NPlayerHandCancelSelectionOnCancelAllPatch
{
	private static readonly MethodInfo _cancelHandSelection =
		AccessTools.Method(typeof(NPlayerHand), "CancelHandSelectionIfNecessary");

	private static void Postfix(NPlayerHand __instance)
	{
		try
		{
			_cancelHandSelection?.Invoke(__instance, null);
		}
		catch (Exception ex)
		{
			Act4Logger.Info($"CancelHandSelectionIfNecessary failed: {ex.Message}");
		}
	}
}