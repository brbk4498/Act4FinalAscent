using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Buffers.Binary;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;

namespace Act4Placeholder;

internal static class Act4AncientPool
{
    internal static IEnumerable<AncientEventModel> Unlocked(UnlockState unlocks)=>
        ModelDb.Acts.Where(a=>a.Index>=0 && a.Index<3)
            .SelectMany(a=>a.GetUnlockedAncients(unlocks))
            .Concat(unlocks.SharedAncients).DistinctBy(a=>a.Id);

    internal static ModelId[] Eligible(IEnumerable<ModelId> unlocked,IEnumerable<ModelId> seen)
    {
        var excluded=seen.ToHashSet();
        return unlocked.Distinct().Where(id=>!excluded.Contains(id))
            .OrderBy(id=>id.Category,StringComparer.Ordinal).ThenBy(id=>id.Entry,StringComparer.Ordinal).ToArray();
    }

    internal static ModelId? Select(string seed,IEnumerable<ModelId> unlocked,IEnumerable<ModelId> seen)
    {
        var eligible=Eligible(unlocked,seen);
        if(eligible.Length==0)return null; // Never fall back to an already-seen Ancient.
        var hash=SHA256.HashData(Encoding.UTF8.GetBytes("final-ascent-ancient-v2|"+seed));
        return eligible[new Rng(BinaryPrimitives.ReadUInt64LittleEndian(hash)).NextInt(eligible.Length)];
    }

    internal static HashSet<ModelId> Seen(RunState run)
    {
        var seen=new HashSet<ModelId>();
        // Include actual room history: another mod may have replaced the scheduled Ancient.
        foreach(var point in run.MapPointHistory.Take(3).SelectMany(act=>act))
            if(point.MapPointType==MegaCrit.Sts2.Core.Map.MapPointType.Ancient)
                foreach(var room in point.Rooms)
                    if(room.ModelId!=null)seen.Add(room.ModelId);
        foreach(var act in run.Acts.Take(3))
            if(act.PullAncient() is AncientEventModel ancient)seen.Add(ancient.Id);
        return seen;
    }
}
