using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Ushqyr.EditorTools.Geo;
using Ushqyr.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>
    /// What keeps a city on a slope inside the budgets of LOCATIONS_PLAN.md §12 (decision D-L52): ground and trees
    /// that are drawn simpler from afar, street runs without the points that say nothing, and no shadow from what
    /// lies on the ground. Almaty is the city that needed them: its ground is nowhere even enough to be coarse.
    /// </summary>
    public class GeoDetailByDistanceTests
    {
        private Geodatabase db;
        private BuildReport report;

        [OneTimeSetUp]
        public void Build()
        {
            db = Geodatabase.Load(Geodatabase.FolderOf("kz_almaty_centre"));
            report = LocationBuilder.Build(db, LocationLayers.Terrain | LocationLayers.Streets | LocationLayers.Vegetation,
                                           new BuildOptions { RingLimit = 1400f, FarZone = false, Colliders = false });
        }

        [OneTimeTearDown]
        public void Clear()
        {
            if (report?.Root != null) Object.DestroyImmediate(report.Root);
        }

        private Transform Layer(string name) => report.Root.transform.Find(name);

        private static int Triangles(Renderer r) => r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;

        [Test]
        public void GroundOnASlopeHasAStandInFromAfarThatIsFarLighter()
        {
            var groups = Layer("Terrain").GetComponentsInChildren<LODGroup>();
            Assert.Greater(groups.Count(g => g.name.StartsWith("Terrain_Core")), 20, "Core chunks");
            Assert.Greater(groups.Count(g => g.name.StartsWith("Terrain_Ring")), 10, "Ring chunks");
            foreach (var g in groups)
            {
                var lods = g.GetLODs();
                Assert.AreEqual(2, lods.Length, g.name);
                Assert.AreEqual(0f, lods[1].screenRelativeTransitionHeight, g.name + ": the stand-in is never left out");
                Assert.Less(Triangles(lods[1].renderers[0]) * 8, Triangles(lods[0].renderers[0]), g.name);
            }
        }

        [Test]
        public void AStandInNeverRisesOverTheGroundItStandsFor()
        {
            // streets, trees and houses stand at the data's heights: ground drawn above them would bury them
            int inner = 0;
            foreach (var g in Layer("Terrain").GetComponentsInChildren<LODGroup>())
            {
                var mesh = g.GetLODs()[1].renderers[0].GetComponent<MeshFilter>().sharedMesh;
                var b = mesh.bounds;
                foreach (var v in mesh.vertices)
                {
                    bool edge = v.x < b.min.x + 0.01f || v.x > b.max.x - 0.01f || v.z < b.min.z + 0.01f || v.z > b.max.z - 0.01f;
                    float ground = db.Y(db.Ground(v.x, v.z));
                    if (edge) { Assert.LessOrEqual(v.y, ground + Ushqyr.EditorTools.Geo.TerrainLayer.CoreLift + 0.02f, g.name); continue; }   // an edge point is on the data, a wall's foot under it
                    Assert.Less(v.y, ground - 0.05f, $"{g.name} at {v}");
                    inner++;
                }
            }
            Assert.Greater(inner, 1000);
        }

        [Test]
        public void WhatLiesOnTheGroundThrowsNoShadow()
        {
            foreach (var r in Layer("Terrain").GetComponentsInChildren<Renderer>()) Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, r.name);
            var bridges = Layer("Streets").Find("Bridges");
            Assert.NotNull(bridges, "bridges are objects of their own");
            Assert.Greater(bridges.childCount, 0);
            foreach (var r in Layer("Streets").GetComponentsInChildren<Renderer>())
                Assert.AreEqual(r.transform.IsChildOf(bridges) ? ShadowCastingMode.On : ShadowCastingMode.Off, r.shadowCastingMode, r.name);
            foreach (var r in Layer("Vegetation").GetComponentsInChildren<Renderer>()) Assert.AreEqual(ShadowCastingMode.On, r.shadowCastingMode, r.name);
        }

        [Test]
        public void TreesOverTheCoreAreSimpleShapesFromAfarAndAsTall()
        {
            var groups = Layer("Vegetation").GetComponentsInChildren<LODGroup>().Where(g => g.GetLODs().Length == 2).ToArray();
            Assert.Greater(groups.Length, 10);
            foreach (var g in groups)
            {
                var lods = g.GetLODs();
                Renderer near = lods[0].renderers[0], far = lods[1].renderers[0];
                Assert.Less(Triangles(far) * 4, Triangles(near) * 3, g.name);
                Assert.AreEqual(near.bounds.max.y, far.bounds.max.y, 0.02f, g.name + ": the tallest tree keeps its height");
                Assert.AreEqual(near.bounds.min.y, far.bounds.min.y, 0.02f, g.name);
            }
            // On High (a detail setting of 1.5) trees are drawn to 3.6 km: the whole Ring from anywhere over the Core but
            // its far corners from the Core's other side. Low (0.7) leaves them out from 1.7 km.
            float seenTo = new BuildOptions().TreesSeenTo;
            Assert.GreaterOrEqual(seenTo * 1.5f, db.RingRadius + 1000f);
            Assert.Less(seenTo * 0.7f, 1800f);
            // a chunk of the far Ring is simple to begin with and has no stand-in
            Assert.IsTrue(Layer("Vegetation").GetComponentsInChildren<LODGroup>().Any(g => g.name.Contains("_r_") && g.GetLODs().Length == 1));
        }

        [Test]
        public void AStraightRunOfAStreetKeepsOnlyWhatBendsIt()
        {
            // 100 m in a line with a point every 4 m, then a bend, then 20 m
            var line = Enumerable.Range(0, 26).Select(i => new Vector3(i * 4f, i * 0.2f, 0f)).Concat(new[] { new Vector3(100f, 5f, 10f), new Vector3(100f, 5f, 20f) }).ToArray();
            var kept = StreetLayer.Straighten(line, 0.03f);
            Assert.AreEqual(line[0], kept[0]);
            Assert.AreEqual(line[^1], kept[^1]);
            CollectionAssert.Contains(kept, new Vector3(100f, 5f, 0f), "the corner");
            Assert.Less(kept.Length, 12, "28 points, of which the line needs its ends, its corner and a point every 24 m at most");
            for (int i = 1; i < kept.Length; i++) Assert.LessOrEqual(Vector3.Distance(kept[i - 1], kept[i]), 24.1f, "no stretch is longer than 24 m");
            // a hump of 10 cm in the middle of a line is kept; one of 1 cm is not
            var hump = new[] { new Vector3(0, 0, 0), new Vector3(8, 0.1f, 0), new Vector3(16, 0, 0) };
            Assert.AreEqual(3, StreetLayer.Straighten(hump, 0.03f).Length);
            hump[1].y = 0.01f;
            Assert.AreEqual(2, StreetLayer.Straighten(hump, 0.03f).Length);
        }

        [Test]
        public void TheStreetsOfTheCityStillLieOnItsCentreLines()
        {
            // every mapped point of a ground-level street, kept or not, is within the street's lift of the drawn line
            var core = db.HeightCore;
            int looked = 0;
            foreach (var r in db.Roads.Where(r => !r.Tunnel && r.Level <= 0 && r.Centre.Length > 2).Take(400))
            {
                var mapped = r.Centre.Select(c => new Vector3(c.x, db.Y(c.y), c.z)).ToArray();
                float tolerance = 0.5f * StreetLayer.LiftAt(db, mapped[0].x, mapped[0].z);
                var kept = StreetLayer.Straighten(mapped, tolerance);
                foreach (var p in mapped)
                {
                    float best = float.MaxValue;
                    for (int i = 1; i < kept.Length; i++)
                    {
                        Vector3 a = kept[i - 1], along = kept[i] - a;
                        float t = along.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, along) / along.sqrMagnitude);
                        best = Mathf.Min(best, Vector3.Distance(p, a + along * t));
                    }
                    Assert.LessOrEqual(best, tolerance + 0.005f, r.Id);
                    looked++;
                }
            }
            Assert.Greater(looked, 2000);
        }
    }
}
