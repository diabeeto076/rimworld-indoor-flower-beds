using Verse;

namespace FlowerBeds
{
    // canGenerateDefaultDesignator is false in XML so the beds get no build buttons of their own.
    // The game also reads that flag as "only certain beliefs may build this", which makes most
    // colonists refuse the job. The build menu is already made when this runs, so switch it back.
    [StaticConstructorOnStartup]
    public static class BuildableFix
    {
        static BuildableFix()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.thingClass == typeof(Building_FlowerBed))
                {
                    def.canGenerateDefaultDesignator = true;
                }
            }
        }
    }
}
