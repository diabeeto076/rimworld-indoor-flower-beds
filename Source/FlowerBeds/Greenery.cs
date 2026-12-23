using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace FlowerBeds
{
    // Marks the leafy plants (not the flowers) that people enjoy having around.
    public class GreenPlant : DefModExtension
    {
    }

    // A mood buff for people who spend time in an indoor room with green plants. It is a memory, so it
    // stays with them for a while after they leave (durationDays on FB_Greenery).
    public class GreeneryComponent : MapComponent
    {
        private const int Interval = 250;

        public GreeneryComponent(Map map) : base(map)
        {
        }

        public override void MapComponentTick()
        {
            if (Find.TickManager.TicksGame % Interval != 0
                || !map.listerBuildings.AllBuildingsColonistOfClass<Building_FlowerBed>().Any())
            {
                return;
            }
            ThoughtDef def = DefDatabase<ThoughtDef>.GetNamed("FB_Greenery");
            var stages = new Dictionary<Room, int>();
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                MemoryThoughtHandler memories = pawn.needs?.mood?.thoughts.memories;
                Room room = memories == null ? null : pawn.GetRoom();
                if (room == null)
                {
                    continue;
                }
                if (!stages.TryGetValue(room, out int stage))
                {
                    stages[room] = stage = Stage(room, map);
                }
                // A better room's buff is left to run out before a lesser one replaces it.
                Thought_Memory current = memories.GetFirstMemoryOfDef(def);
                if (stage >= 0 && (current == null || current.CurStageIndex <= stage))
                {
                    memories.TryGainMemoryFast(def, stage);
                }
            }
        }

        // -1 for no buff. Counted in full-grown beds; a half-grown plant counts as half.
        public static int Stage(Room room, Map map)
        {
            if (room == null || room.PsychologicallyOutdoors)
            {
                return -1;
            }
            float grown = 0f;
            foreach (Building_FlowerBed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_FlowerBed>())
            {
                if (bed.GetRoom() == room)
                {
                    grown += GreenGrowth(bed);
                }
            }
            return grown >= 4.5f ? 2 : grown >= 2.5f ? 1 : grown >= 0.5f ? 0 : -1;
        }

        // 0 to 1: how grown the green plant in this bed is.
        public static float GreenGrowth(Building_FlowerBed bed)
        {
            Plant plant = bed.PlantsOnMe.FirstOrDefault(plant_ => plant_.def.HasModExtension<GreenPlant>());
            return plant?.Growth ?? 0f;
        }
    }
}
