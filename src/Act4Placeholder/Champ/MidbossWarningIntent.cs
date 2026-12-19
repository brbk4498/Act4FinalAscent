using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace Act4Placeholder;

internal sealed class MidbossWarningIntent(string key, Func<int>? remaining = null) : BuffIntent
{
    protected override string IntentPrefix => key;

    public override string GetAnimation(IEnumerable<Creature> targets, Creature owner) => "buff";

    protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
    {
        var description = base.GetIntentDescription(targets, owner);
        if (remaining != null)
            description.Add("Remaining", remaining());
        return description;
    }

    internal static void EnsureLocalization()
    {
        LocManager.Instance.GetTable("intents").MergeWith(new Dictionary<string, string>
        {
            ["ACT4_EXECUTE_WARNING.title"] = ModLoc.T("Interrupt Execute", "打断处决"),
            ["ACT4_EXECUTE_WARNING.description"] = ModLoc.T(
                "Deal [blue]{Remaining}[/blue] more HP damage before the Champ acts to make him use Heavy Slash instead.",
                "在勇士行动前再造成 [blue]{Remaining}[/blue] 点生命值伤害，使其改用重斩。"),
            ["ACT4_TORCH_MARK.title"] = ModLoc.T("Marked Torch Head", "标记的火炬头"),
            ["ACT4_TORCH_MARK.description"] = ModLoc.T(
                "Defeat this Torch Head before the Collector acts to prevent her from gaining Strength and ordering an extra attack from each surviving Torch Head.",
                "在收藏家行动前击败这个火炬头，可阻止她获得力量并命令其他存活的火炬头额外攻击。"),
            ["ACT4_TORCH_MARK_SETUP.title"] = ModLoc.T("Mark Torch Head", "标记火炬头"),
            ["ACT4_TORCH_MARK_SETUP.description"] = ModLoc.T(
                "The Collector will mark a surviving Torch Head. Defeat that Torch Head before her following turn to stop Torch Rally.",
                "收藏家将标记一个存活的火炬头。在她下次行动前击败它，即可阻止火炬集结。"),
            ["ACT4_TORCH_RALLY.title"] = ModLoc.T("Torch Rally", "火炬集结"),
            ["ACT4_TORCH_RALLY.description"] = ModLoc.T(
                "If the marked Torch Head survives, the Collector gains Strength and each surviving Torch Head attacks an extra time.",
                "如果被标记的火炬头存活，收藏家获得力量，每个存活的火炬头额外攻击一次。"),
            ["ACT4_HYPER_BEAM_CHARGE.title"] = ModLoc.T("Charging Hyper Beam", "超级光束充能"),
            ["ACT4_HYPER_BEAM_CHARGE.description"] = ModLoc.T(
                "The first Hyper Beam fires on turn 4. Hyper Beam starts at 3 hits and loses 1 hit for each Bronze Orb you defeat.",
                "超级光束首次在第4回合发射。光束攻击3次，每击败一个铜球就减少1次。"),
        });
    }
}
