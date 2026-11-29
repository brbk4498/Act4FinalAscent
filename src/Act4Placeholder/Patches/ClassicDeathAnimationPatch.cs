using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Act4Placeholder;

// Original STS1 skeletons do not contain a death clip. Animate the actual sprite
// rather than the invisible Ironclad body used for native targeting scaffolding.
[HarmonyPatch(typeof(NCreature),nameof(NCreature.StartDeathAnim))]
internal static class ClassicDeathAnimationPatch
{
    private static readonly ConditionalWeakTable<NCreature,object> Started=new();
    internal static bool Applies(MonsterModel? monster)=>monster is Act4Champ or ClassicAnimatedMonster;
    private static void Prefix(NCreature __instance,bool shouldRemove)
    {
        if(!shouldRemove || !Applies(__instance.Entity.Monster) || Started.TryGetValue(__instance,out _))return;
        Started.Add(__instance,new object());
        var visuals=__instance.Visuals;
        if(visuals==null)return;
        foreach(var child in visuals.GetChildren())
        {
            if(child is AnimatedSprite2D sprite)sprite.Stop();
            if(child is CpuParticles2D fire)fire.Emitting=false;
        }
        var tween=visuals.CreateTween().SetParallel();
        tween.TweenProperty(visuals,"modulate:a",0f,0.4).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(visuals,"position:y",visuals.Position.Y+24f,0.4);
    }
}
