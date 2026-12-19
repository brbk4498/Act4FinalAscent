using System;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Buffers.Binary;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Map;

namespace Act4Placeholder;

internal static class ClassicMinibossPool
{
    internal static bool IsMiniboss(EncounterModel? encounter) => encounter is Act4ChampEncounter or Act4CollectorEncounter or Act4BronzeAutomatonEncounter;
    internal static int RecordedIndex(string? entry) => entry switch {
        "ACT4_CHAMP_ENCOUNTER"=>0,"ACT4_COLLECTOR_ENCOUNTER"=>1,"ACT4_BRONZE_AUTOMATON_ENCOUNTER"=>2,_=>-1};
    internal static int IndexForPoint(RunState state,MapCoord coord)
    {
        if(state.CurrentMapCoord==coord && state.CurrentRoom is CombatRoom combat)
        {
            int current=RecordedIndex(combat.Encounter.Id.Entry);
            if(current>=0)return current;
        }
        if(state.VisitedMapCoords.Contains(coord))
        {
            var history=state.GetHistoryEntryFor(new MapLocation(coord,state.CurrentActIndex));
            var room=history?.Rooms.FirstOrDefault(r=>r.RoomType==RoomType.Elite);
            if(room?.ModelId!=null)return RecordedIndex(room.ModelId.Entry);
        }
        return SeededIndexForPoint(state, coord);
    }
    internal static int SeededIndexForPoint(RunState state, MapCoord coord) =>
        SeededIndex(state.Rng.StringSeed, coord.row, coord.col, 3);

    internal static int SeededIndex(string seed, int row, int column, int count)
    {
        if(count<=0)throw new ArgumentOutOfRangeException(nameof(count));
        byte[] hash=SHA256.HashData(Encoding.UTF8.GetBytes($"final-ascent-classics-v1|{seed}|{row}|{column}"));
        return new Rng(BinaryPrimitives.ReadUInt64LittleEndian(hash)).NextInt(count);
    }
    internal static EncounterModel Select(RunState state) => SelectAt(state, state.CurrentMapCoord ?? new MapCoord(0, 0));

    internal static EncounterModel SelectAt(RunState state, MapCoord coord)
    {
        int index=SeededIndexForPoint(state, coord);
        return index switch {0=>ModelDb.Encounter<Act4ChampEncounter>().ToMutable(),1=>ModelDb.Encounter<Act4CollectorEncounter>().ToMutable(),_=>ModelDb.Encounter<Act4BronzeAutomatonEncounter>().ToMutable()};
    }
}
