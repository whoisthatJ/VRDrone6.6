using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>
    /// The roofs the kits of LOCATIONS_PLAN.md §8 add to the plain masses: four slopes on a Stalin-era block, a dome
    /// with a tower or a bulb on a drum on a place of worship that is no landmark. On TestTown's house and school.
    /// </summary>
    public class BuildingRoofTests
    {
        private const string House = "osm:w120", School = "osm:w118";

        /// <summary>Every vertex of the Buildings layer over one building's outline (a metre around it).</summary>
        private static List<Vector3> Built(string id, string shape, float rise, out float top, out Geodatabase.Building building)
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
            building = db.Buildings.Single(b => b.Id == id);
            building.RoofShape = shape;
            building.RoofHeight = rise;
            var report = LocationBuilder.Build(db, LocationLayers.Buildings, new BuildOptions());
            try
            {
                BuildingLayer.Levels(new BuildContext { Db = db, Options = new BuildOptions() }, building, out _, out _, out top);
                float x0 = building.Outer.Min(p => p.x) - 1f, x1 = building.Outer.Max(p => p.x) + 1f, z0 = building.Outer.Min(p => p.y) - 1f, z1 = building.Outer.Max(p => p.y) + 1f;
                var found = new List<Vector3>();
                foreach (var mf in report.Root.transform.Find("Buildings").GetComponentsInChildren<MeshFilter>())
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        var w = mf.transform.TransformPoint(v);
                        if (w.x >= x0 && w.x <= x1 && w.z >= z0 && w.z <= z1) found.Add(w);
                    }
                return found;
            }
            finally { Object.DestroyImmediate(report.Root); }
        }

        [Test]
        public void AHippedRoofHasARidgeThatStopsShortOfBothEnds()
        {
            var vs = Built(House, "hipped", 2.6f, out float top, out var house);
            Assert.AreEqual(top + 2.6f, vs.Max(v => v.y), 0.01f);
            var ridge = vs.Where(v => v.y > top + 2.5f).ToList();
            // a gable's ridge reaches the outline; a hip's ends lie inside it by half the house's width
            float width = Mathf.Min((house.Outer[1] - house.Outer[0]).magnitude, (house.Outer[2] - house.Outer[1]).magnitude);
            foreach (var r in ridge)
            {
                float edge = float.MaxValue;
                for (int i = 0; i < house.Outer.Length; i++)
                    edge = Mathf.Min(edge, GeoPolygon.DistanceToSegment(new Vector2(r.x, r.z), house.Outer[i], house.Outer[(i + 1) % house.Outer.Length]));
                Assert.AreEqual(width * 0.5f, edge, 0.05f);
            }
        }

        [Test]
        public void APlaceOfWorshipGetsADomeAndATowerAndStaysInsideItsOutline()
        {
            var flat = Built(School, "flat", 0f, out float top, out _);
            // the roof itself is at the top of the walls; only a parapet, stair heads and vents stand on it
            Assert.IsTrue(flat.Any(v => Mathf.Abs(v.y - top) < 0.01f));
            Assert.LessOrEqual(flat.Max(v => v.y), top + 3.01f);
            var tomb = Built(School, "dome", 0f, out top, out _);
            var dome = Built(School, "dome_tower", 0f, out top, out var school);
            Assert.Greater(tomb.Max(v => v.y), top + 2f, "no dome");
            Assert.Greater(dome.Max(v => v.y), tomb.Max(v => v.y) + 3f, "no tower");
            foreach (var v in dome.Where(v => v.y > top + 0.01f))
                Assert.IsTrue(GeoPolygon.Contains(school.Outer, new Vector2(v.x, v.z)), "a part of the dome hangs over the wall");
            // a mapped dome fills its outline and rises by its own height, no more
            var mapped = Built(School, "dome", 5f, out top, out _);
            Assert.AreEqual(top + 5f, mapped.Max(v => v.y), 0.01f);
            var onion = Built(School, "onion", 0f, out top, out _);
            Assert.Greater(onion.Max(v => v.y), top + 3f);
            Assert.AreNotEqual(dome.Count, onion.Count);
        }

        [Test]
        public void EveryNewKitHasItsOwnBand()
        {
            foreach (string kit in new[] { "stalin", "industrial", "historic_south", "religious_generic" }) Assert.AreEqual(kit, GeoPalette.KitOf(kit).Name);
        }
    }
}
