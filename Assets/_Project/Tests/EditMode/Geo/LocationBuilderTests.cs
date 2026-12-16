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
            // the generic layers; the landmark that stands in place of the school has its own tests (LandmarkTests)
            report = LocationBuilder.Build(db, LocationLayers.All & ~LocationLayers.Landmarks, new BuildOptions());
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
            CollectionAssert.AreEqual(new[] { "Terrain", "Water", "Streets", "Buildings", "Vegetation", "Names", "Furniture" }, report.Layers.Select(l => l.Layer).ToArray());
            foreach (var l in report.Layers) Assert.Greater(l.Triangles, 0, l.Layer);
            var marker = report.Root.GetComponent<GeoLocationRoot>();
            Assert.AreEqual("testtown", marker.locationId);
            Assert.AreEqual(db.ContentHash, marker.contentHash);
            Assert.AreEqual(LocationBuilder.GeneratorVersion, marker.generatorVersion);
            Assert.AreEqual(9, marker.buildingIds.Length);      // eight of the map and the body put back round the tower
            Assert.AreEqual(13, report.Layers.Single(l => l.Layer == "Vegetation").Features);
            Assert.AreEqual(2, report.Layers.Single(l => l.Layer == "Water").Features);
        }

        [Test]
        public void TheSameGeodatabaseGivesTheSameMeshes()
        {
            var again = LocationBuilder.Build(db, LocationLayers.All & ~LocationLayers.Landmarks, new BuildOptions());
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
        public void TheGroundKnowsWhereASheetOfWaterLies()
        {
            foreach (var s in new[] { db.SurfaceCore, db.SurfaceRing })
            {
                var sheeted = GeoGround.Sheeted(db, s);
                bool At(float x, float z) => sheeted[Mathf.FloorToInt((float)((z - s.South) / s.Step)) * s.Width + Mathf.FloorToInt((float)((x - s.West) / s.Step))];
                Assert.IsTrue(At(150f, -52f) || s == db.SurfaceCore && 150f > s.West + s.Width * s.Step, "the pond");
                Assert.IsFalse(At(0f, 0f), "dry land");
            }
        }

        [Test]
        public void ASideSlopeIsDrawnLikeTheGroundItRunsInto()
        {
            var banks = report.Root.transform.Find("Streets").Cast<Transform>().Where(c => c.name.StartsWith("Banks")).SelectMany(c => c.GetComponentsInChildren<MeshRenderer>()).ToList();
            Assert.IsNotEmpty(banks);
            var ground = report.Root.transform.Find("Terrain").GetComponentsInChildren<MeshRenderer>().ToList();
            foreach (var bank in banks)
            {
                var like = ground.Where(g => g.sharedMaterial == bank.sharedMaterial).ToList();
                Assert.IsNotEmpty(like, bank.name + " is not drawn with a material of the ground");
                // the same place of the ground's maps at the same place of the world
                var g0 = like[0].GetComponent<MeshFilter>().sharedMesh;
                var b0 = bank.GetComponent<MeshFilter>().sharedMesh;
                Vector3 ga = g0.vertices[0], gb = g0.vertices.OrderByDescending(v => Mathf.Abs(v.x - ga.x)).First();
                float ua = g0.uv[0].x, perMetre = (g0.uv[Array.IndexOf(g0.vertices, gb)].x - ua) / (gb.x - ga.x);
                Assert.AreEqual(Mathf.Clamp01(ua + (b0.vertices[0].x - ga.x) * perMetre), b0.uv[0].x, 2e-3f, bank.name);
            }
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
            Assert.Greater(HitsOf("Water", 150f, -52f), Hits("Terrain", 150f, -52f)[0] + Ushqyr.EditorTools.Geo.TerrainLayer.PondDepth - 0.05f);             // over its bed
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
        public void PlatesCarryTheSnapshotsNames()
        {
            // acceptance test 5: every named street has a plate that says its Kazakh and its Russian name
            var names = report.Root.transform.Find("Names").GetComponent<GeoLabels>();
            var plates = names.plates;
            Assert.Greater(plates.Length, 0);
            int named = 0;
            foreach (var r in db.Roads.Where(r => r.Name != null && r.Level == 0 && !r.Tunnel))
            {
                named++;
                string want = string.Join("\n", GeoNames.PlateLines(r.Name));
                Assert.IsTrue(plates.Any(p => p.text == want), $"{r.Id}: no plate says {want}");
            }
            Assert.GreaterOrEqual(named, 4);
            Assert.IsTrue(plates.Any(p => p.text == "Абай көшесі\nулица Абая"));
            Assert.IsTrue(plates.Any(p => p.text == "Сырдария көшесі"), "a street with a Kazakh name only has one line");
            var font = NamesLayer.Font();
            var holder = new GameObject("PlateFit");
            try
            {
                foreach (string text in plates.Select(p => p.text).Distinct())
                {
                    Assert.IsTrue(font.HasCharacters(text.Replace("\n", ""), out var missing, true, false), text + ": the font lacks " + (missing == null ? "" : string.Join(",", missing)));
                    var t = NamesLayer.Text(holder.transform, font, "fit", Vector3.zero, Vector3.right, text);
                    Assert.LessOrEqual(t.textBounds.size.x, NamesLayer.TextWidth + 0.01f, text);
                    Assert.LessOrEqual(t.textBounds.size.y, NamesLayer.BoardHeight, text);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(holder); }
            // the lettering is in the scene as plain meshes, on the boards: no text components are left
            var letters = report.Root.transform.Find("Names/Plates").GetComponentsInChildren<MeshFilter>();
            Assert.Greater(letters.Length, 0);
            Assert.IsEmpty(report.Root.GetComponentsInChildren<TMPro.TMP_Text>());
            var all = letters[0].sharedMesh.bounds;
            foreach (var m in letters) all.Encapsulate(m.sharedMesh.bounds);
            foreach (var p in plates) Assert.IsTrue(all.Contains(p.position), p.id);
            Assert.Greater(letters.Sum(m => m.sharedMesh.vertexCount), plates.Length * 2 * 4 * 8, "two sides, at least eight letters each");
            // the map's names are the snapshot's
            var labels = names.entries;
            Assert.AreEqual(db.Labels.Count, labels.Length);
            var river = labels.Single(l => l.kind == "river");
            Assert.AreEqual("Сырдария", river.kk);
            Assert.AreEqual("Сырдарья", river.ru);
        }

        [Test]
        public void NamesFallBackAndShorten()
        {
            // review focus 5: kk → ru → en; every Kazakh letter; long names shorten or shrink
            var onlyRu = new Geodatabase.Name { Ru = "улица Мира" };
            var onlyEn = new Geodatabase.Name { En = "Mira Street" };
            Assert.AreEqual("улица Мира", GeoNames.Kazakh(onlyRu));
            Assert.AreEqual("Mira Street", GeoNames.Kazakh(onlyEn));
            Assert.AreEqual("Mira Street", GeoNames.Russian(onlyEn));
            CollectionAssert.AreEqual(new[] { "улица Мира" }, GeoNames.PlateLines(onlyRu));
            CollectionAssert.IsEmpty(GeoNames.PlateLines(null));
            CollectionAssert.IsEmpty(GeoNames.PlateLines(new Geodatabase.Name()));
            var both = new Geodatabase.Name { Kk = "Тәуелсіздік даңғылы", Ru = "проспект Независимости" };
            CollectionAssert.AreEqual(new[] { "Тәуелсіздік даңғылы", "проспект Независимости" }, GeoNames.PlateLines(both));
            Assert.AreEqual("Нұрсұлтан Назарбаев даңғ.", GeoNames.Abbreviate("Нұрсұлтан Назарбаев даңғылы"));
            Assert.AreEqual("ул. Ыбырая Алтынсарина", GeoNames.Abbreviate("улица Ыбырая Алтынсарина", 22));
            Assert.AreEqual("Әбілқайыр хан к-сі", GeoNames.Abbreviate("Әбілқайыр хан көшесі", 18));
            Assert.AreEqual("Абай көшесі", GeoNames.Abbreviate("Абай көшесі"), "short names stay whole");
            Assert.AreEqual("улицам", GeoNames.Abbreviate("улицам", 3), "only whole words are shortened");

            var font = NamesLayer.Font();
            Assert.IsNotNull(font);
            Assert.IsTrue(font.HasCharacters(GeoNames.KazakhLetters + "№«»-/.0123456789", out var missing, true, false), "the font lacks " + (missing == null ? "" : string.Join(",", missing)));

            var holder = new GameObject("PlateTest");
            try
            {
                var plate = NamesLayer.Text(holder.transform, font, "long", Vector3.zero, Vector3.right, "Қазақстан Республикасының Тұңғыш Президенті атындағы даңғыл\nпроспект имени Первого Президента Республики Казахстан");
                Assert.LessOrEqual(plate.textBounds.size.x, NamesLayer.TextWidth + 0.01f);
                Assert.Greater(plate.textInfo.characterCount, 20);
            }
            finally { UnityEngine.Object.DestroyImmediate(holder); }
        }

        [Test]
        public void TheFacadeTextureHoldsEveryKit()
        {
            Assert.LessOrEqual(GeoPalette.Entries.Length, GeoPalette.SwatchSlots);
            Assert.AreEqual(GeoPalette.Entries.Length, GeoPalette.Entries.Select(e => e.name).Distinct().Count(), "a colour name is used twice");
            int row = GeoPalette.SwatchSlots * GeoPalette.SwatchPx;
            foreach (var k in GeoPalette.Kits)
            {
                Assert.AreEqual(row, k.Row0, k.Name + ": bands follow each other without a gap");
                row += k.Rows;
                for (int v = 0; v < k.Variants; v++) Assert.IsTrue(GeoPalette.Has(k.Wall(v)), k.Name + " has no wall colour " + v);
            }
            Assert.LessOrEqual(row, GeoPalette.Height);
            foreach (string kit in new[] { "panel5", "panel9", "private_house", "public_soviet" }) Assert.AreEqual(kit, GeoPalette.KitOf(kit).Name);
            Assert.AreEqual("generic", GeoPalette.KitOf("something new").Name);
            var tex = GeoPalette.Texture();
            try
            {
                var px = tex.GetPixels32();
                for (int y = 0; y < row; y++)
                {
                    if (y >= GeoPalette.Entries.Length * GeoPalette.SwatchPx && y < GeoPalette.SwatchSlots * GeoPalette.SwatchPx) continue;       // spare swatch rows
                    var c = px[y * GeoPalette.Width + 17];
                    Assert.IsFalse(c.r == 255 && c.g == 0 && c.b == 255, "row " + y + " is not painted");
                }
                // a window is darker than the wall around it: the middle of a bay on an upper floor against the pier beside it
                var house = GeoPalette.KitOf("generic");
                int fy = house.Row0 + GeoPalette.FloorPx + GeoPalette.FloorPx / 2, bay = GeoPalette.Width / GeoPalette.Bays;
                Color32 glass = px[fy * GeoPalette.Width + bay + bay / 3], pier = px[fy * GeoPalette.Width + bay + 4];
                Assert.Less(glass.r + glass.g + glass.b, pier.r + pier.g + pier.b - 100);
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        [Test]
        public void WallsShowWholeBaysOfTheirOwnKit()
        {
            // every wall vertex of a building lies in a colour swatch or in the bands of that building's kit
            foreach (var b in db.Buildings.Where(b => !b.HasParts))
            {
                var kit = GeoPalette.KitOf(b.Kit);
                float v0 = kit.Row0 / (float)GeoPalette.Height, v1 = (kit.Row0 + kit.Rows) / (float)GeoPalette.Height;
                float swatches = GeoPalette.SwatchSlots * GeoPalette.SwatchPx / (float)GeoPalette.Height;
                int walls = 0;
                foreach (var mf in report.Root.transform.Find("Buildings").GetComponentsInChildren<MeshFilter>())
                {
                    var vs = mf.sharedMesh.vertices;
                    var uv = mf.sharedMesh.uv;
                    for (int i = 0; i + 3 < vs.Length; i++)
                    {
                        if (uv[i].y < swatches) continue;
                        var p = new Vector2(vs[i].x, vs[i].z);
                        if (!b.Outer.Any(o => (o - p).sqrMagnitude < 0.0004f)) continue;
                        if (db.Buildings.Count(o => o.Outer.Any(q => (q - p).sqrMagnitude < 0.0004f)) > 1) continue;      // a corner shared with a neighbour
                        Assert.GreaterOrEqual(uv[i].y, v0, b.Id + " shows another kit's façade");
                        Assert.LessOrEqual(uv[i].y, v1, b.Id + " shows another kit's façade");
                        walls++;
                    }
                }
                Assert.Greater(walls, 0, b.Id + " has no façade");
            }
            // the school's 40 m wall: a whole number of bays, close to the kit's bay width
            var kitOfSchool = GeoPalette.KitOf(db.Buildings.Single(b => b.Id == "osm:w118").Kit);
            float bays = Mathf.Round(40f / kitOfSchool.BayM);
            Assert.AreEqual(40f / bays, kitOfSchool.BayM, kitOfSchool.BayM * 0.1f);
            Vector2 foot = GeoPalette.WallUv(kitOfSchool, 1, 0f, 0f, 9f), head = GeoPalette.WallUv(kitOfSchool, 1, bays * kitOfSchool.BayM, 9f, 9f);
            Assert.AreEqual(bays / GeoPalette.Bays, head.x - foot.x, 1e-4f);
            Assert.AreEqual(9f / kitOfSchool.FloorM * GeoPalette.FloorPx / GeoPalette.Height, head.y - foot.y, 1.5f / GeoPalette.Height);
            // a tower taller than its band is stretched, not cut
            var tall = GeoPalette.KitOf("panel5");
            Assert.LessOrEqual(GeoPalette.WallUv(tall, 2, 0f, 60f, 60f).y, (tall.Row0 + tall.Rows) / (float)GeoPalette.Height);
            Assert.Greater(GeoPalette.WallUv(tall, 2, 0f, 60f, 60f).y, GeoPalette.WallUv(tall, 2, 0f, 30f, 60f).y);
        }

        [Test]
        public void LampsWiresAndFencesStandOnTheGround()
        {
            var furniture = report.Layers.Single(l => l.Layer == "Furniture");
            int expected = db.Points.Count(p => p.Kind == "street_lamp" || p.Kind == "traffic_signals" || p.Kind == "bus_stop" || p.Kind == "power_pole")
                           + db.Lines.Count(l => l.Kind != "rail" && l.Kind != "tram" || l.Height <= 0.5f);
            Assert.AreEqual(expected, furniture.Features);
            Assert.Greater(furniture.Features, 5);
            // every lamp: its post starts in the ground and its head is about 8 m over it
            foreach (var p in db.Points.Where(p => p.Kind == "street_lamp"))
            {
                float ground = probe.GroundY(p.Position.x, p.Position.y);
                var ys = Hits("Furniture", p.Position.x + 0.01f, p.Position.y + 0.01f);
                Assert.IsNotEmpty(ys, p.Id);
                Assert.AreEqual(ground + 8.5f, ys[0], 0.3f, p.Id);
                Assert.AreEqual(ground, ys[^1], 0.05f, p.Id);
            }
            // a power line's wire hangs between its poles, lower in the middle than at the ends
            var line = db.Lines.First(l => l.Kind.StartsWith("power"));
            Vector2 a = line.Path[0], b = line.Path[1], mid = (a + b) * 0.5f, across = new Vector2(b.y - a.y, a.x - b.x).normalized;
            float off = line.Kind == "power_line" ? 3f : 0.5f;
            var wire = Hits("Furniture", mid.x + across.x * off, mid.y + across.y * off);
            Assert.IsNotEmpty(wire, "no wire at mid-span");
            float height = line.Height > 3f ? line.Height : 9f;
            float chord = 0.5f * (probe.GroundY(a.x, a.y) + probe.GroundY(b.x, b.y)) + height - 0.3f;
            Assert.Less(wire[0], chord);
            Assert.Greater(wire[0], chord - Vector2.Distance(a, b) * 0.04f - 0.1f);
        }

        [Test]
        public void ThePilotCityStaysInsideItsBudgets()
        {
            // LOCATIONS_PLAN.md §12 as a regression test: what the whole city may cost before anything is culled.
            // The frame rate itself is measured by the benchmark flight (Docs/locations/<id>/performance.md).
            const string pilot = "kz_kyzylorda_centre";
            if (!System.IO.File.Exists(Geodatabase.FolderOf(pilot) + "/manifest.json")) Assert.Ignore("the pilot city's geodatabase is not built here");
            var city = LocationBuilder.Build(pilot, LocationLayers.All, new BuildOptions { Colliders = false });
            try
            {
                Assert.LessOrEqual(city.Triangles, 2_000_000, city.ToString());
                Assert.LessOrEqual(city.Root.GetComponentsInChildren<Renderer>().Length, 1200, "objects drawn when everything is in view");
                Assert.LessOrEqual(city.Layers.Sum(l => l.Seconds), 60.0, "the build is a matter of seconds");
                var marker = city.Root.GetComponent<GeoLocationRoot>();
                Assert.GreaterOrEqual(marker.coreAreaM2, 1_000_000f, "acceptance test 2: the Core is at least 1.00 km²");
                Assert.Greater(marker.buildingIds.Length, 10000);
                Assert.IsEmpty(city.Root.GetComponentsInChildren<TMPro.TMP_Text>());
            }
            finally { UnityEngine.Object.DestroyImmediate(city.Root); }
        }

        [Test]
        public void TestTownPassesItsAcceptanceMeasurements()
        {
            var result = LocationAcceptance.Run("testtown", 0f, write: false);
            foreach (var row in result.Rows.Where(r => r.Number != 7)) Assert.IsTrue(row.Pass, row.Number + " " + row.Test + ": " + row.Measured);
        }

        [Test]
        public void AStreetThatOnlyPassesThroughIsStillBuilt()
        {
            // built out to 60 m only: the long streets begin outside that square and must be there all the same
            var part = LocationBuilder.Build("testtown", LocationLayers.Streets, new BuildOptions { RingLimit = 60f, FarZone = false, Colliders = false });
            try
            {
                var db = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
                var ids = new HashSet<string>(part.Root.GetComponent<GeoLocationRoot>().streetIds);
                var through = db.Roads.Where(r => !r.Tunnel && (Mathf.Abs(r.Centre[0].x) > 60f || Mathf.Abs(r.Centre[0].z) > 60f)
                                                  && r.Centre.Any(c => Mathf.Abs(c.x) <= 60f && Mathf.Abs(c.z) <= 60f)).ToList();
                Assert.IsNotEmpty(through, "TestTown has streets that begin outside 60 m and cross it");
                foreach (var r in through) Assert.IsTrue(ids.Contains(r.Id), r.Id);
            }
            finally { UnityEngine.Object.DestroyImmediate(part.Root); }
        }

        [Test]
        public void AFastQuadCannotPassThroughAWireOrALamp()
        {
            var town = LocationBuilder.Build("testtown", LocationLayers.Terrain | LocationLayers.Furniture, new BuildOptions { FarZone = false });
            try
            {
                Physics.SyncTransforms();
                var db = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
                var capsules = town.Root.GetComponentsInChildren<CapsuleCollider>();
                Assert.IsNotEmpty(capsules);
                // every span of every power line: a ray across the wire at mid-span, where it sags most, meets a capsule
                int spans = 0;
                foreach (var l in db.Lines.Where(l => l.Kind == "power_line" || l.Kind == "power_minor_line"))
                {
                    float height = l.Height > 3f ? l.Height : 9f;
                    for (int i = 0; i < l.Path.Length - 1; i++)
                    {
                        Vector3 a = new Vector3(l.Path[i].x, db.Y(db.Ground(l.Path[i].x, l.Path[i].y)) + height - 0.3f, l.Path[i].y);
                        Vector3 b = new Vector3(l.Path[i + 1].x, db.Y(db.Ground(l.Path[i + 1].x, l.Path[i + 1].y)) + height - 0.3f, l.Path[i + 1].y);
                        Vector3 run = b - a, across = new Vector3(run.z, 0, -run.x).normalized;
                        float off = l.Kind == "power_line" ? 3f : 0.5f;
                        Vector3 mid = FurnitureLayer.WirePoint(a + across * off, b + across * off, 0.5f);
                        Assert.IsTrue(Physics.Raycast(mid + Vector3.up * 5f, Vector3.down, out var hit, 6f) && hit.collider is CapsuleCollider && Mathf.Abs(hit.point.y - mid.y) < 0.5f,
                            l.Id + " span " + i);
                        spans++;
                    }
                }
                Assert.Greater(spans, 0, "TestTown has a power line");
                // every lamp: a level ray through its post at 4 m meets a capsule
                foreach (var p in db.Points.Where(p => p.Kind == "street_lamp"))
                {
                    Vector3 at = new Vector3(p.Position.x, db.Y(db.Ground(p.Position.x, p.Position.y)) + 4f, p.Position.y);
                    Assert.IsTrue(Physics.Raycast(at + Vector3.left * 3f, Vector3.right, out var hit, 6f) && hit.collider is CapsuleCollider, p.Id);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(town.Root); }
        }

        [Test]
        public void SidewalksStandAKerbOverTheStreetAndNeverAcrossAnother()
        {
            var detail = report.Root.transform.Find("StreetDetail");
            Assert.IsNotNull(detail, "TestTown has streets with sidewalks");
            var index = new StreetLayer.CarriagewayIndex(25f);
            foreach (var r in db.Roads) if (r.Level == 0 && !r.Tunnel && !StreetLayer.IsWalk(r.Class)) index.Add(r);
            Vector2 walkUv = GeoPalette.Uv("sidewalk"), markUv = GeoPalette.Uv("marking");
            int tops = 0, marks = 0;
            foreach (var mf in detail.GetComponentsInChildren<MeshFilter>())
            {
                var v = mf.sharedMesh.vertices;
                var uv = mf.sharedMesh.uv;
                var t = mf.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 mid = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                    if ((uv[t[i]] - markUv).sqrMagnitude < 1e-8f) { marks++; continue; }
                    if ((uv[t[i]] - walkUv).sqrMagnitude > 1e-8f) continue;
                    tops++;
                    Assert.IsFalse(index.Covered(mid, null, -0.2f), "a sidewalk lies on a carriageway at " + mid);
                    // 0.15 m over the nearest street's surface
                    var near = db.Roads.Where(r => r.Level == 0 && !StreetLayer.IsWalk(r.Class))
                                 .SelectMany(r => r.Centre).OrderBy(c => (c.x - mid.x) * (c.x - mid.x) + (c.z - mid.z) * (c.z - mid.z)).First();
                    Assert.AreEqual(db.Y(near.y) + StreetLayer.LiftAt(db, near.x, near.z) + StreetLayer.KerbHeight, mid.y, 0.3f, "kerb height at " + mid);        // the nearest centre-line point may be 2.5 m along a slope
                }
                Assert.IsNotNull(mf.GetComponent<LODGroup>(), "kerbs are not drawn from afar");
            }
            Assert.Greater(tops, 20);
            Assert.Greater(marks, 4, "the main street has a centre-line");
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
