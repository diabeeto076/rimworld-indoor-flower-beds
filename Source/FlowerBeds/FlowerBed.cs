using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FlowerBeds
{
    // Shared by the three shapes: only the full bed joins its neighbours.
    public class Building_FlowerBed : Building_PlantGrower
    {
        private const string TexRoot = "Things/Building/FlowerBeds/";

        private bool Merges => def.defName == "FB_BedFull";

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            // Beds built with the first version were set to the game's daylily, which no longer belongs here.
            if (GetPlantDefToGrow()?.plant.sowTags.Contains("FB_Bed") != true)
            {
                SetPlantDefToGrow(def.building.defaultPlantToGrow);
            }
            DirtyNeighbours(map);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            Map map = Map;
            base.DeSpawn(mode);
            DirtyNeighbours(map);
        }

        // A flower left over from whatever stood here before would be drawn in the middle of the tile.
        public override void TickRare()
        {
            base.TickRare();
            foreach (Plant plant in PlantsOnMe.Where(p => !(p is Plant_Bedded)).ToList())
            {
                plant.Destroy();
            }
        }

        public override void Notify_ColorChanged()
        {
            base.Notify_ColorChanged();
            if (Spawned)
            {
                DirtyNeighbours(Map);
            }
        }

        // Full beds join their neighbours, and one bed can change the south face of a whole row.
        private void DirtyNeighbours(Map map)
        {
            foreach (Building_FlowerBed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_FlowerBed>())
            {
                foreach (IntVec3 cell in bed.OccupiedRect())
                {
                    map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Things, true, false);
                }
            }
        }

        // Beds of the same material and colour count as one bed.
        private bool Joins(int x, int z)
        {
            IntVec3 cell = Position + new IntVec3(x, 0, z);
            if (!cell.InBounds(Map))
            {
                return false;
            }
            Building other = cell.GetEdifice(Map);
            return other != null && other.def == def && other.Stuff == Stuff && other.DrawColor == DrawColor;
        }

        // Which halves of a tile's width this bed reaches at the tile's lower or upper edge
        // (1 = left, 2 = right, 3 = both). Rotation: north, east, south, west.
        private int HalvesAtEdge(bool lower)
        {
            int rot = Rotation.AsInt;
            switch (def.defName)
            {
                case "FB_BedHalf":
                case "FB_BedHalfLong":
                    return (lower ? new[] { 0, 2, 3, 1 } : new[] { 3, 2, 0, 1 })[rot];
                case "FB_BedCorner":
                    return (lower ? new[] { 0, 0, 3, 3 } : new[] { 3, 3, 0, 0 })[rot];
                case "FB_BedHalfCorner":
                    return (lower ? new[] { 0, 0, 2, 1 } : new[] { 1, 2, 0, 0 })[rot];
                default:
                    return 3;
            }
        }

        // Another bed directly below touches this one, so its south face cannot be shown there.
        private bool CoveredBelow()
        {
            CellRect rect = this.OccupiedRect();
            for (int x = rect.minX; x <= rect.maxX; x++)
            {
                IntVec3 cell = new IntVec3(x, 0, rect.minZ);
                IntVec3 below = cell + IntVec3.South;
                // Full beds that merge downwards are one bed, not one bed hiding another.
                if (below.InBounds(Map) && below.GetEdifice(Map) is Building_FlowerBed other
                    && !(Merges && Joins(x - Position.x, -1))
                    && (HalvesAtEdge(true) & other.HalvesAtEdge(false)) != 0)
                {
                    return true;
                }
            }
            return false;
        }

        // The bed touching this one's left or right end, if their lower edges lie on the same line.
        private Building_FlowerBed NextInRow(bool right)
        {
            CellRect rect = this.OccupiedRect();
            int mine = right ? 2 : 1, theirs = right ? 1 : 2;
            int end = right ? rect.maxX : rect.minX;
            if ((HalvesAtEdge(true) & mine) == 0)
            {
                return null;
            }
            IntVec3 cell = new IntVec3(end + (right ? 1 : -1), 0, rect.minZ);
            return cell.InBounds(Map) && cell.GetEdifice(Map) is Building_FlowerBed other
                && other.OccupiedRect().minZ == rect.minZ && (other.HalvesAtEdge(true) & theirs) != 0 ? other : null;
        }

        // The south face is shown only if every bed joined into this row can show it, so a row never
        // has a face along part of its length.
        private bool RowHidesFace()
        {
            if (CoveredBelow())
            {
                return true;
            }
            foreach (bool right in new[] { false, true })
            {
                for (Building_FlowerBed bed = NextInRow(right); bed != null; bed = bed.NextInRow(right))
                {
                    if (bed.CoveredBelow())
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static readonly string[] Sides = { "north", "east", "south", "west" };

        public override void Print(SectionLayer layer)
        {
            bool flat = RowHidesFace();
            string path;
            if (Merges)
            {
                bool n = Joins(0, 1), e = Joins(1, 0), s = Joins(0, -1), w = Joins(-1, 0);
                int links = (n ? 1 : 0) | (e ? 2 : 0) | (s ? 4 : 0) | (w ? 8 : 0);
                // A missing diagonal between two joined sides leaves a small inner corner of rim.
                int notch = (n && e && !Joins(1, 1) ? 1 : 0) | (s && e && !Joins(1, -1) ? 2 : 0)
                    | (s && w && !Joins(-1, -1) ? 4 : 0) | (n && w && !Joins(-1, 1) ? 8 : 0);
                path = TexRoot + "Full_" + links + "_" + notch;
            }
            else if (!flat)
            {
                base.Print(layer);
                return;
            }
            else
            {
                path = TexRoot + (def.defName == "FB_BedHalf" ? "Half" : def.defName == "FB_BedHalfLong" ? "HalfLong"
                    : def.defName == "FB_BedCorner" ? "Corner" : "HalfCorner") + "_" + Sides[Rotation.AsInt];
            }
            Graphic graphic = GraphicDatabase.Get<Graphic_Single>(flat ? path + "_f" : path,
                ShaderDatabase.CutoutComplex, Vector2.one, DrawColor);
            CellRect rect = this.OccupiedRect();
            Printer_Plane.PrintPlane(layer, this.TrueCenter(), new Vector2(rect.Width, rect.Height), graphic.MatSingle);
        }
    }

    // Marks plants that stand on a stem: fewer per bed, each growing to its own size.
    public class TallPlant : DefModExtension
    {
    }

    // Drawn as a cluster spread over the bed's soil, instead of one plant in the middle of the tile.
    public class Plant_Bedded : Plant
    {
        // Spots for a bed facing north, in tiles from the middle of the tile (x east, z north).
        private static readonly Vector2[] FullSpots =
        {
            new Vector2(-0.22f, 0.26f), new Vector2(0.22f, 0.27f), new Vector2(0f, 0.08f),
            new Vector2(-0.24f, -0.11f), new Vector2(0.23f, -0.09f)
        };

        private static readonly Vector2[] HalfSpots =
        {
            new Vector2(-0.28f, 0.27f), new Vector2(-0.09f, 0.25f), new Vector2(0.1f, 0.28f), new Vector2(0.28f, 0.25f)
        };

        private static readonly Vector2[] CornerSpots =
        {
            new Vector2(-0.27f, 0.28f), new Vector2(-0.05f, 0.28f), new Vector2(0.16f, 0.3f),
            new Vector2(-0.28f, 0.07f), new Vector2(-0.28f, -0.14f), new Vector2(-0.08f, 0.1f)
        };

        private static readonly Vector2[] QuarterSpots = { new Vector2(-0.35f, 0.34f), new Vector2(-0.26f, 0.29f) };

        private static readonly Vector3[] QuarterTall = { new Vector3(-0.3f, 0.27f, 0.65f) };

        // For tall plants: x and y as above, z is how large this one grows compared with the biggest.
        private static readonly Vector3[] FullTall =
        {
            new Vector3(-0.19f, 0.18f, 0.9f), new Vector3(0.23f, 0.03f, 0.7f), new Vector3(-0.12f, -0.25f, 0.5f)
        };

        private static readonly Vector3[] HalfTall =
        {
            new Vector3(-0.24f, 0.24f, 0.85f), new Vector3(0.23f, 0.23f, 0.7f), new Vector3(0.01f, 0.18f, 0.5f)
        };

        private static readonly Vector3[] CornerTall =
        {
            new Vector3(-0.23f, 0.21f, 0.85f), new Vector3(0.07f, 0.29f, 0.55f), new Vector3(-0.29f, -0.02f, 0.48f)
        };

        // The plant shader reads wind sway from the colour's alpha, and these flowers are indoors.
        private static readonly Color32 StillColor = new Color32(255, 255, 255, 0);
        private static readonly Color32[] Still = { StillColor, StillColor, StillColor, StillColor };

        public override void Print(SectionLayer layer)
        {
            Building bed = Position.GetEdifice(Map);
            if (!(bed is Building_FlowerBed))
            {
                base.Print(layer);
                return;
            }
            bool tall = def.HasModExtension<TallPlant>();
            Vector3[] spots = tall ? Pick(bed, FullTall, HalfTall, CornerTall, QuarterTall)
                : Pick(bed, FullSpots, HalfSpots, CornerSpots, QuarterSpots).Select(v => new Vector3(v.x, v.y, 1f)).ToArray();
            float size = tall ? Mathf.Lerp(0.35f, 1f, Growth) : Mathf.Lerp(0.28f, 0.44f, Growth);
            Vector3 centre = this.TrueCenter();
            // Tall plants reach into the tile behind, so the ones further south are drawn over those.
            if (tall)
            {
                centre.y += (Map.Size.z - Position.z) * 0.00001f;
            }
            Rand.PushState(Position.GetHashCode());
            // Back to front, so nearer flowers overlap the ones behind.
            foreach (Vector3 spot in spots.OrderByDescending(v => Turned(v, bed.Rotation).z))
            {
                Material material = Graphic is Graphic_Random random
                    ? random.SubGraphicAtIndex(Rand.Range(0, random.SubGraphicsCount)).MatSingle
                    : Graphic.MatSingleFor(this);
                float width = size * spot.z;
                Vector3 position = centre + Turned(spot, bed.Rotation);
                if (tall)
                {
                    // The foot of the stem, near the bottom of the picture, stands on the spot.
                    position.z += width * 0.46f;
                }
                // Each flower a hair above the last, so the order above holds.
                centre.y += 0.0004f;
                Printer_Plane.PrintPlane(layer, position, new Vector2(width, width), material, 0f, Rand.Bool, null, Still);
            }
            Rand.PopState();
        }

        // A long half bed has two tiles, each with its own plant drawn like a half bed's.
        private static T Pick<T>(Building bed, T full, T half, T corner, T quarter)
        {
            switch (bed.def.defName)
            {
                case "FB_BedHalf":
                case "FB_BedHalfLong":
                    return half;
                case "FB_BedCorner":
                    return corner;
                case "FB_BedHalfCorner":
                    return quarter;
                default:
                    return full;
            }
        }

        private static Vector3 Turned(Vector2 spot, Rot4 rot)
        {
            Vector3 v = new Vector3(spot.x, 0f, spot.y);
            for (int i = 0; i < rot.AsInt; i++)
            {
                v = new Vector3(v.z, 0f, -v.x);
            }
            return v;
        }
    }
}
