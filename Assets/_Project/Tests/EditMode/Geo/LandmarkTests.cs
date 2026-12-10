using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;
using Ushqyr.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>
    /// Landmarks (LOCATIONS_PLAN.md §9) on TestTown, whose school (osm:w118, 40 × 30 m at 20…60 east, 60…90 north)
    /// is a landmark with a model, and on DirtyTown, which has the same landmark and no model.
    /// </summary>
    public class LandmarkTests
    {
        private static BuildReport Town(string id, LocationLayers layers) =>
            LocationBuilder.Build(Geodatabase.Load(Geodatabase.FolderOf(id)), layers, new BuildOptions { FarZone = false });

        [Test]
        public void ThePilotsLandmarksStandTheRightWayRoundOnTheirMappedOutlines()
        {
            // The theatre's outline is lopsided: a model turned half round on its anchor (as every model was until the
            // export's forward axis was put right) leaves corners of the mapped outline bare.
            var db = Geodatabase.Load(Geodatabase.FolderOf("kz_kyzylorda_centre"));
            var city = LocationBuilder.Build(db, LocationLayers.Terrain | LocationLayers.Landmarks, new BuildOptions { FarZone = false });
            try
            {
                var anchors = city.Root.GetComponentsInChildren<GeoAnchor>();
                Assert.AreEqual(2, anchors.Length);
                foreach (var a in anchors)
                {
                    Assert.AreEqual("inspired", a.mode, a.landmarkId);
                    Assert.GreaterOrEqual(a.outlineOverlap, LandmarkLayer.MinOverlap, a.landmarkId);
                    var solid = a.GetComponentInChildren<MeshCollider>();
                    Assert.NotNull(solid, a.landmarkId);
                    var mapped = db.Buildings.First(b => b.Id == a.replaces[0]).Outer;
                    var middle = new Vector2(mapped.Average(v => v.x), mapped.Average(v => v.y));
                    int tried = 0;
                    foreach (var corner in mapped)
                    {
                        Vector2 inside = corner + (middle - corner).normalized * 2.5f;
                        if (!GeoPolygon.Contains(mapped, inside)) continue;
                        tried++;
                        var down = new Ray(new Vector3(inside.x, 300f, inside.y), Vector3.down);
                        Assert.IsTrue(solid.Raycast(down, out _, 600f), a.landmarkId + ": nothing stands on the mapped outline at " + inside);
                    }
                    Assert.GreaterOrEqual(tried, 3, a.landmarkId);
                }
            }
            finally { Object.DestroyImmediate(city.Root); }
        }

        [Test]
        public void TheModelStandsAtItsAnchorInPlaceOfTheGenericBuilding()
        {
            var town = Town("testtown", LocationLayers.Terrain | LocationLayers.Buildings | LocationLayers.Landmarks);
            try
            {
                var anchors = town.Root.GetComponentsInChildren<GeoAnchor>();
                Assert.AreEqual(1, anchors.Length);
                var a = anchors[0];
                Assert.AreEqual("school", a.landmarkId);
                Assert.AreEqual("Мектеп", a.nameKk);
                Assert.AreEqual("mass", a.mode);
                CollectionAssert.AreEqual(new[] { "osm:w118" }, a.replaces);

                // acceptance: the anchor is within 1 m of where the file says it is
                var db = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
                var (east, north) = new Ushqyr.Track.Geo.GeoProjection(db.OriginLat, db.OriginLon).ToLocal(a.latitude, a.longitude);
                Assert.Less(Vector2.Distance(new Vector2(a.transform.position.x, a.transform.position.z), new Vector2((float)east, (float)north)), 1f);

                // the generic building is gone, the others are not
                var root = town.Root.GetComponent<GeoLocationRoot>();
                CollectionAssert.DoesNotContain(root.buildingIds, "osm:w118");
                CollectionAssert.Contains(root.buildingIds, "osm:w117");

                // acceptance: the model's ground outline overlaps the mapped outline by at least 0.8
                var solid = a.GetComponentInChildren<MeshCollider>();
                Assert.NotNull(solid, "the landmark has a collider");
                var mapped = db.Buildings.First(b => b.Id == "osm:w118").Outer;
                var world = solid.sharedMesh.vertices.Select(v => solid.transform.TransformPoint(v)).ToArray();
                float x0 = world.Min(v => v.x), x1 = world.Max(v => v.x), z0 = world.Min(v => v.z), z1 = world.Max(v => v.z);
                int both = 0, either = 0;
                for (float x = 0f; x <= 80f; x += 0.5f)
                    for (float z = 40f; z <= 110f; z += 0.5f)
                    {
                        bool m = GeoPolygon.Contains(mapped, new Vector2(x, z)), l = x >= x0 && x <= x1 && z >= z0 && z <= z1;
                        if (m && l) both++;
                        if (m || l) either++;
                    }
                Assert.GreaterOrEqual(both / (float)either, 0.8f, $"model {x0}…{x1} east, {z0}…{z1} north");
                Assert.GreaterOrEqual(a.outlineOverlap, 0.95f, "the generator's own measurement");

                // it stands on the ground: its top is the building's height over the ground under it, its base below the ground
                float top = world.Max(v => v.y), foot = world.Min(v => v.y);
                Assert.Greater(top - a.transform.position.y, 12f);
                Assert.Less(foot, a.transform.position.y - 1f);

                // three detail levels, drawn with the shared palette (no material of its own)
                var group = a.GetComponent<LODGroup>();
                Assert.AreEqual(3, group.GetLODs().Length);
                foreach (var r in a.GetComponentsInChildren<MeshRenderer>())
                    Assert.AreEqual(GeoPalette.Material(), r.sharedMaterial, r.name);
            }
            finally { Object.DestroyImmediate(town.Root); }
        }

        [Test]
        public void AModelBesideItsOutlineIsMeasuredAsSuch()
        {
            var holder = GameObject.CreatePrimitive(PrimitiveType.Cube);      // a 1 m cube around its centre
            try
            {
                var mesh = holder.GetComponent<MeshFilter>().sharedMesh;
                Vector2[] under = { new(-0.5f, -0.5f), new(0.5f, -0.5f), new(0.5f, 0.5f), new(-0.5f, 0.5f) };
                Vector2[] half = { new(0f, -0.5f), new(1f, -0.5f), new(1f, 0.5f), new(0f, 0.5f) };
                Vector2[] away = { new(5f, 5f), new(6f, 5f), new(6f, 6f), new(5f, 6f) };
                Assert.AreEqual(1f, LandmarkLayer.Overlap(mesh, under), 0.02f);
                Assert.AreEqual(1f / 3f, LandmarkLayer.Overlap(mesh, half), 0.05f);      // half of each, of one and a half together
                Assert.AreEqual(0f, LandmarkLayer.Overlap(mesh, away), 1e-6f);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [Test]
        public void ALandmarkWithoutItsModelStaysAGenericBuilding()
        {
            var town = Town("dirtytown", LocationLayers.Buildings | LocationLayers.Landmarks);
            try
            {
                Assert.AreEqual(0, town.Root.GetComponentsInChildren<GeoAnchor>().Length);
                CollectionAssert.Contains(town.Root.GetComponent<GeoLocationRoot>().buildingIds, "osm:w118");
                Assert.IsTrue(town.Notes.Any(n => n.Contains("landmark school has no model yet")), string.Join("; ", town.Notes));
            }
            finally { Object.DestroyImmediate(town.Root); }
        }

        [Test]
        public void WithTheLandmarkLayerOffTheGenericBuildingIsBuilt()
        {
            var town = Town("testtown", LocationLayers.Buildings);
            try
            {
                Assert.AreEqual(0, town.Root.GetComponentsInChildren<GeoAnchor>().Length);
                CollectionAssert.Contains(town.Root.GetComponent<GeoLocationRoot>().buildingIds, "osm:w118");
            }
            finally { Object.DestroyImmediate(town.Root); }
        }

        [Test]
        public void TheLandmarkIsTheSameEveryTime()
        {
            var a = Town("testtown", LocationLayers.Landmarks);
            var b = Town("testtown", LocationLayers.Landmarks);
            try
            {
                string ha = a.Layers.First(l => l.Layer == "Landmarks").MeshHash, hb = b.Layers.First(l => l.Layer == "Landmarks").MeshHash;
                Assert.AreEqual(ha, hb);
                Assert.AreNotEqual("0", ha);
            }
            finally { Object.DestroyImmediate(a.Root); Object.DestroyImmediate(b.Root); }
        }
    }
}
