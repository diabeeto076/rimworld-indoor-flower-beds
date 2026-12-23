using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FlowerBeds
{
    // One build menu item for the flower beds: left-click builds the last picked type,
    // right-click lists the types. Built on the game's dropdown so copying a bed still works.
    public abstract class Designator_ShapeGroup : Designator_Dropdown
    {
        private Designator current;

        protected Designator_ShapeGroup(float order, params string[] defNames)
        {
            Order = order;
            foreach (string defName in defNames)
            {
                Designator_Build build = new Designator_Build(DefDatabase<ThingDef>.GetNamed(defName));
                Add(build);
                if (current == null)
                {
                    current = build;
                }
            }
        }

        protected abstract string GroupKey { get; }

        public override string Label => GroupKey.Translate();

        public override string Desc => (GroupKey + "Desc").Translate() + "\n\n" + current.LabelCap + "\n" + current.Desc;

        public override void ProcessInput(Event ev)
        {
            current.ProcessInput(ev);
        }

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                foreach (Designator_Build build in Elements.OfType<Designator_Build>().Where(b => b.Visible))
                {
                    ThingDef def = (ThingDef)build.PlacingDef;
                    yield return new FloatMenuOption(def.LabelCap, () =>
                    {
                        current = build;
                        SetActiveDesignator(build);
                        build.ProcessInput(new Event());
                    }, def);
                }
            }
        }
    }

    public class Designator_FlowerBeds : Designator_ShapeGroup
    {
        public Designator_FlowerBeds() : base(2599f, "FB_BedFull", "FB_BedHalf", "FB_BedHalfLong", "FB_BedHalfCorner", "FB_BedCorner")
        {
        }

        protected override string GroupKey => "FB_Beds";
    }
}
