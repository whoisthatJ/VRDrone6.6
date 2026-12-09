using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;
using Ushqyr.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>
    /// The generators on TestTown (geo/tests/fixtures/testtown.md): one of everything, on ground that rises 6% to the
    /// north. Covers the acceptance tests that can be checked without a real city (LOCATIONS_PLAN.md §13, tests 3, 4
    /// and 6) and the review-focus items on slopes and on things on several levels.
    /// </summary>
    public class LocationBuilderTests
    {
        private Geodatabase db;
        private BuildReport report;
        private BuildContext probe;

        [OneTimeSetUp]
        public void Build()
        {
            db = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
            report = LocationBuilder.Build(db, LocationLayers.All, new BuildOptions());
            probe = new BuildContext { Db = db, Options = new BuildOptions() };
            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void Clear()
        {
            if (report?.Root != null) UnityEngine.Object.DestroyImmediate(report.Root);
        }

        private IEnumerable<MeshCollider> Colliders(string layer)
        {
            string[] parts = layer.Split('/');                 // "Terrain/Core" = the Core zone's ground only
            foreach (var c in report.Root.transform.Find(parts[0]).GetComponentsInChildren<MeshCollider>())
                if (parts.Length == 1 || c.name.StartsWith(parts[0] + "_" + parts[1])) yield return c;
        }

        /// <summary>Heights at which a vertical line through (x, z) meets a layer, highest first.</summary>
        private List<float> Hits(string layer, float x, float z)
        {
            var ys = new List<float>();
            foreach (var c in Colliders(layer))
            {
                var mesh = c.sharedMesh;
                var v = mesh.vertices;
                var t = mesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], d = v[t[i + 2]];
                    float den = (b.z - d.z) * (a.x - d.x) + (d.x - b.x) * (a.z - d.z);
                    if (Mathf.Abs(den) < 1e-9f) continue;
                    float wa = ((b.z - d.z) * (x - d.x) + (d.x - b.x) * (z - d.z)) / den, wb = ((d.z - a.z) * (x - d.x) + (a.x - d.x) * (z - d.z)) / den, wc = 1 - wa - wb;
                    if (wa < -1e-4f || wb < -1e-4f || wc < -1e-4f) continue;
                    ys.Add(wa * a.y + wb * b.y + wc * d.y);
                }
            }
            ys.Sort((p, q) => q.CompareTo(p));
            return ys;
        }

        private Dictionary<(int, int), (float lo, float hi)> BuildingVertices()
        {
            var at = new Dictionary<(int, int), (float, float)>();
            foreach (var mf in report.Root.transform.Find("Buildings").GetComponentsInChildren<MeshFilter>())
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var key = (Mathf.RoundToInt(v.x * 20f), Mathf.RoundToInt(v.z * 20f));
                    at[key] = at.TryGetValue(key, out var y) ? (Mathf.Min(y.Item1, v.y), Mathf.Max(y.Item2, v.y)) : (v.y, v.y);
                }
            return at;
        }

        [Test]
        public void BuildsEveryLayerAndSaysWhatItBuilt()
        {
            CollectionAssert.AreEqual(new[] { "Terrain", "Water", "Streets", "Buildings", "Vegetation" }, report.Layers.Select(l => l.Layer).ToArray());
            foreach (var l in report.Layers) Assert.Greater(l.Triangles, 0, l.Layer);
            var marker = report.Root.GetComponent<GeoLocationRoot>();
            Assert.AreEqual("testtown", marker.locationId);
            Assert.AreEqual(db.ContentHash, marker.contentHash);
            Assert.AreEqual(LocationBuilder.GeneratorVersion, marker.generatorVersion);
            Assert.AreEqual(8, marker.buildingIds.Length);
            Assert.AreEqual(13, report.Layers.Single(l => l.Layer == "Vegetation").Features);
            Assert.AreEqual(2, report.Layers.Single(l => l.Layer == "Water").Features);
        }

        [Test]
        public void TheSameGeodatabaseGivesTheSameMeshes()
        {
            var again = LocationBuilder.Build(db, LocationLayers.All, new BuildOptions());
            try { Assert.AreEqual(report.MeshHash, again.MeshHash); }
            finally { UnityEngine.Object.DestroyImmediate(again.Root); }
        }

        [Test]
        public void OneLayerCanBeBuiltAlone()
        {
            var only = LocationBuilder.Build(db, LocationLayers.Streets, new BuildOptions());
            try
            {
                Assert.AreEqual(1, only.Layers.Count);
                Assert.AreEqual(report.Layers.Single(l => l.Layer == "Streets").MeshHash, only.Layers[0].MeshHash);
                Assert.IsNull(only.Root.transform.Find("Buildings"));
            }
            finally { UnityEngine.Object.DestroyImmediate(only.Root); }
        }

        [Test]
        public void CoreAreaIsTheAreaOfItsOutline()
        {
            float area = Mathf.Abs(GeoPolygon.SignedArea(db.Core));
            Assert.AreEqual(area, report.Root.GetComponent<GeoLocationRoot>().coreAreaM2, area * 0.001f);
        }

        [Test]
        public void EveryMappedStreetExists()
        {
            // acceptance test 3: all classes down to residential, pedestrian and living streets, and service roads over 30 m
            var built = new HashSet<string>(report.Root.GetComponent<GeoLocationRoot>().streetIds);
            foreach (var r in db.Roads)
            {
                float length = 0;
                for (int i = 1; i < r.Centre.Length; i++) length += Vector2.Distance(new Vector2(r.Centre[i].x, r.Centre[i].z), new Vector2(r.Centre[i - 1].x, r.Centre[i - 1].z));
                if (r.Tunnel || (r.Class == "service" && length <= 30f)) continue;
                Assert.IsTrue(built.Contains(r.Id), r.Id);
            }
            Assert.AreEqual(12, built.Count);
        }

        [Test]
        public void StreetsLieOnTheirCentreLinesAtTheirWidth()
        {
            // acceptance test 4: the surface is under every centre-line point, at the height the data give, and as wide as the rule says
            int points = 0, good = 0;
            foreach (var r in db.Roads)
            {
                for (int i = 0; i < r.Centre.Length; i++)
                {
                    var c = r.Centre[i];
                    float want = db.Y(c.y) + (r.Level > 0 ? 0f : StreetLayer.LiftAt(db, c.x, c.z));
                    points++;
                    if (Hits("Streets", c.x, c.z).Any(y => Mathf.Abs(y - want) < 0.05f)) good++;
                }
            }
            Assert.GreaterOrEqual(good / (float)points, 0.95f, $"{good} of {points}");
            // the 5 m street at x = 100: surface 2.4 m from the centre-line, none 2.6 m from it (measured where nothing else is near)
            Assert.IsNotEmpty(Hits("Streets", 102.4f, 75f));
            Assert.IsEmpty(Hits("Streets", 102.6f, 75f));
            Assert.IsNotEmpty(Hits("Streets", 97.6f, 75f));
            Assert.IsEmpty(Hits("Streets", 97.4f, 75f));
        }

        [Test]
        public void AQuadCanFlyUnderTheBridge()
        {
            // review focus 3: the bank road passes under the bridge at (0, -148)
            var ys = Hits("Streets", 0.5f, -148f);
            Assert.GreaterOrEqual(ys.Count, 3, "the deck's top, its underside and the road below");
            float deckTop = ys[0], road = ys[ys.Count - 1];
            float underside = ys.Where(y => y < deckTop - 0.1f).Max();
            Assert.AreEqual(deckTop - StreetLayer.Slab, underside, 0.02f);
            Assert.GreaterOrEqual(underside - road, 4.3f);
            // and the two surfaces never share a plane anywhere along the bridge
            var bridge = db.Roads.Single(r => r.Bridge);
            Vector3 first = bridge.Centre[0], last = bridge.Centre[^1];
            int checkedPoints = 0;
            foreach (var p in bridge.Centre)
            {
                if (Vector3.Distance(p, first) < 7f || Vector3.Distance(p, last) < 7f) continue;      // the abutments stand on the ground
                Assert.Greater(db.Y(p.y) - probe.GroundY(p.x, p.z), 1.0f, $"the deck at z = {p.z}");
                checkedPoints++;
            }
            Assert.Greater(checkedPoints, 3);
        }

        [Test]
        public void NoBuildingFloatsOrSinksOnTheSlope()
        {
            // review focus 2: at every corner the wall reaches the ground (gap at most 5 cm) and the top is level
            var at = BuildingVertices();
            foreach (var b in db.Buildings.Where(b => !b.HasParts))
            {
                BuildingLayer.Levels(probe, b, out float bottom, out float floor, out float top);
                float fall = 0;
                foreach (var p in b.Outer)
                {
                    var key = (Mathf.RoundToInt(p.x * 20f), Mathf.RoundToInt(p.y * 20f));
                    Assert.IsTrue(at.ContainsKey(key), $"{b.Id}: no wall at {p}");
                    float ground = probe.GroundY(p.x, p.y);
                    Assert.LessOrEqual(at[key].lo, ground + 0.05f, $"{b.Id} floats at {p}");
                    Assert.GreaterOrEqual(at[key].hi, top - 0.01f, $"{b.Id} is cut short at {p}");
                    fall = Mathf.Max(fall, floor - ground);
                }
                Assert.Less(fall, 3.5f, b.Id);
                Assert.AreEqual(Mathf.Max(b.Height, 2.5f), top - floor, 0.001f, b.Id);
            }
            // the school stands across 30 m of the slope: its floor is at its uphill side, its plinth covers 1.8 m downhill
            var school = db.Buildings.Single(b => b.Id == "osm:w118");
            BuildingLayer.Levels(probe, school, out float sb, out float sf, out _);
            Assert.AreEqual(0.06f * 30f, sf - (sb + BuildingLayer.Sink), 0.1f);
        }

        [Test]
        public void BuildingsStandOnTheirOutlines()
        {
            // acceptance test 6: at least 98% of outlines are present within 1 m (here: every corner, to 5 cm)
            var at = BuildingVertices();
            int present = db.Buildings.Count(b => b.HasParts || b.Outer.All(p => at.ContainsKey((Mathf.RoundToInt(p.x * 20f), Mathf.RoundToInt(p.y * 20f)))));
            Assert.GreaterOrEqual(present / (float)db.Buildings.Count, 0.98f);
        }

        [Test]
        public void ACourtyardStaysOpen()
        {
            // the block at (-180..-140, 20..50) has a yard at (-170..-150, 30..40): roof over the ring, none over the yard
            float RoofAt(float x, float z) => HitsOf("Buildings", x, z);
            Assert.Greater(RoofAt(-175f, 35f), probe.GroundY(-175f, 35f) + 10f);
            Assert.AreEqual(float.MinValue, RoofAt(-160f, 35f));
        }

        private float HitsOf(string layer, float x, float z)
        {
            float best = float.MinValue;
            foreach (var mf in report.Root.transform.Find(layer).GetComponentsInChildren<MeshFilter>())
            {
                var v = mf.sharedMesh.vertices;
                var t = mf.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], d = v[t[i + 2]];
                    float den = (b.z - d.z) * (a.x - d.x) + (d.x - b.x) * (a.z - d.z);
                    if (Mathf.Abs(den) < 1e-9f) continue;
                    float wa = ((b.z - d.z) * (x - d.x) + (d.x - b.x) * (z - d.z)) / den, wb = ((d.z - a.z) * (x - d.x) + (a.x - d.x) * (z - d.z)) / den, wc = 1 - wa - wb;
                    if (wa < 0 || wb < 0 || wc < 0) continue;
                    best = Mathf.Max(best, wa * a.y + wb * b.y + wc * d.y);
                }
            }
            return best;
        }

        [Test]
        public void AHouseHasAGabledRoof()
        {
            var house = db.Buildings.Single(b => b.Id == "osm:w120");
            BuildingLayer.Levels(probe, house, out _, out _, out float top);
            Assert.AreEqual(top + house.RoofHeight, HitsOf("Buildings", 155f, 24.5f), 0.05f);        // the ridge, over the middle
            Assert.AreEqual(top, HitsOf("Buildings", 155f, 20.01f), 0.2f);                            // the eaves
        }

        [Test]
        public void TheGroundFollowsTheData()
        {
            foreach (var (x, z) in new[] { (-150.3f, 150.7f), (33.1f, -77.4f), (171.2f, 95.6f), (-20.5f, 111.5f) })
            {
                var ys = Hits("Terrain", x, z);
                Assert.IsNotEmpty(ys, $"no ground at {x}, {z}");
                Assert.AreEqual(probe.GroundY(x, z), ys[0], 0.08f, $"at {x}, {z}");
            }
            // where the Core covers the Ring, the Ring's coarser ground stays under it everywhere
            for (float x = -148f; x <= 148f; x += 7.3f)
                for (float z = -148f; z <= 148f; z += 7.3f)
                {
                    var coreHit = Hits("Terrain/Core", x, z);
                    Assert.IsNotEmpty(coreHit, $"no Core ground at {x}, {z}");
                    foreach (float y in Hits("Terrain/Ring", x, z)) Assert.Less(y, coreHit[0], $"the Ring shows through at {x}, {z}");
                }
            Assert.IsNotEmpty(Hits("Terrain/Ring", 180f, 180f));
            // a street never cuts into the ground, and never hangs more than a hand over it
            foreach (var r in db.Roads.Where(r => r.Level == 0))
                foreach (var c in r.Centre)
                {
                    var ys = Hits("Terrain", c.x, c.z);
                    if (ys.Count == 0) continue;
                    float street = db.Y(c.y) + StreetLayer.LiftAt(db, c.x, c.z);
                    Assert.Greater(street, ys[0] - 0.02f, r.Id);
                    if (Mathf.Abs(c.x) < 145f && Mathf.Abs(c.z) < 145f) Assert.Less(street - ys[0], 0.35f, r.Id);      // on the Core's 2 m ground
                }
            // outside the Core the ground mesh is coarse: a street on an embankment has side slopes down into it
            var south = db.Roads.Single(r => r.Id == "osm:w104");
            Vector3 end = south.Centre[^1];
            float beside = end.x + south.Width * 0.5f + StreetLayer.BatterReach - 0.2f;
            var slope = Hits("Streets", beside, end.z + 2f);
            Assert.IsNotEmpty(slope, "no side slope");
            Assert.Less(slope[^1], Hits("Terrain", beside, end.z + 2f)[0] + 0.3f);
        }

        [Test]
        public void TreesStandWhereTheDataPutThem()
        {
            // the three mapped trees at (-150, -50), (-140, -50), (-130, -55)
            foreach (var (x, z) in new[] { (-150f, -50f), (-140f, -50f), (-130f, -55f) })
            {
                float tip = HitsOf("Vegetation", x, z);
                float ground = probe.GroundY(x, z);
                Assert.Greater(tip - ground, 2.5f);
                Assert.Less(tip - ground, 14.5f);
            }
            Assert.AreEqual(float.MinValue, HitsOf("Vegetation", -100f, -50f));
        }

        [Test]
        public void WaterLiesAtItsLevel()
        {
            var pond = db.Waters.Single(w => w.Outer != null);
            Assert.AreEqual(db.Y(pond.Levels[0]), HitsOf("Water", 150f, -52f), 0.01f);
            Assert.Greater(HitsOf("Water", 150f, -52f), Hits("Terrain", 150f, -52f)[0]);             // over its bed
            Assert.Greater(HitsOf("Water", -100f, -160.5f), float.MinValue);                         // the river
        }

        [Test]
        public void DirtyTownBuildsToo()
        {
            var dirty = LocationBuilder.Build("dirtytown", LocationLayers.All, new BuildOptions { Colliders = false });
            try
            {
                Assert.Greater(dirty.Triangles, report.Triangles / 2);
                Assert.GreaterOrEqual(dirty.Root.GetComponent<GeoLocationRoot>().buildingIds.Length, 8);
            }
            finally { UnityEngine.Object.DestroyImmediate(dirty.Root); }
        }

        [Test]
        public void TriangulationKeepsTheAreaAndTheHoles()
        {
            var square = new[] { new Vector2(0, 0), new Vector2(10, 0), new Vector2(10, 10), new Vector2(0, 10) };
            var hole = new[] { new Vector2(3, 3), new Vector2(7, 3), new Vector2(7, 7), new Vector2(3, 7) };
            var ell = new[] { new Vector2(0, 0), new Vector2(10, 0), new Vector2(10, 4), new Vector2(4, 4), new Vector2(4, 10), new Vector2(0, 10) };
            float Area(Vector2[] outer, Vector2[][] holes)
            {
                var tris = GeoPolygon.Triangulate(outer, holes, out var pts);
                float sum = 0;
                for (int i = 0; i < tris.Count; i += 3)
                {
                    float a = GeoPolygon.SignedArea(new[] { pts[tris[i]], pts[tris[i + 1]], pts[tris[i + 2]] });
                    Assert.Greater(a, 0f, "anticlockwise seen from above");
                    sum += a;
                }
                return sum;
            }
            Assert.AreEqual(100f, Area(square, null), 0.001f);
            Assert.AreEqual(84f, Area(square, new[] { hole }), 0.001f);
            Assert.AreEqual(64f, Area(ell, null), 0.001f);
            Array.Reverse(square);
            Assert.AreEqual(84f, Area(square, new[] { hole }), 0.001f);                                // clockwise input is accepted
            var two = new[] { new[] { new Vector2(1, 1), new Vector2(3, 1), new Vector2(3, 3), new Vector2(1, 3) }, new[] { new Vector2(6, 6), new Vector2(8, 6), new Vector2(8, 8), new Vector2(6, 8) } };
            Assert.AreEqual(92f, Area(square, two), 0.001f);
        }
    }
}
