using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>
    /// The reader against TestTown's geodatabase (built by <c>python -m grgeo build testtown</c>; the town is drawn in
    /// geo/tests/fixtures/testtown.md). The ground there is a plane: 100 m at the origin, rising 6% to the north.
    /// </summary>
    public class GeodatabaseTests
    {
        private static Geodatabase town;

        private static Geodatabase Town => town ??= Geodatabase.Load(Geodatabase.FolderOf("testtown"));

        [Test]
        public void ReadsTheManifest()
        {
            Assert.AreEqual("testtown", Town.Id);
            Assert.AreEqual(45.0, Town.OriginLat, 1e-9);
            Assert.AreEqual(65.0, Town.OriginLon, 1e-9);
            Assert.AreEqual(100.0, Town.OriginAlt, 0.05);
            Assert.AreEqual(4, Town.Core.Length);
            Assert.AreEqual(200f, Town.RingRadius);
            Assert.AreEqual(64, Town.ContentHash.Length);
            Assert.AreEqual("carriageway", Town.SurfaceClasses[1]);
        }

        [Test]
        public void ReadsEveryFeatureOnce()
        {
            Assert.AreEqual(9, Town.Buildings.Count);      // eight of the map and the body put back round the tower
            Assert.AreEqual(12, Town.Roads.Count);
            Assert.AreEqual(13, Town.Trees.Count);
            Assert.AreEqual(2, Town.Waters.Count);
            Assert.AreEqual(2, Town.Lines.Count);
            Assert.AreEqual(1, Town.Areas.Count);
            Assert.AreEqual(Town.Buildings.Count, Town.Buildings.Select(b => b.Id).Distinct().Count());
        }

        [Test]
        public void BuildingsCarryHeightKitAndHoles()
        {
            var nine = Town.Buildings.Single(b => b.Id == "osm:w117");
            Assert.AreEqual("panel9", nine.Kit);
            Assert.AreEqual("osm_levels", nine.HeightSource);
            Assert.AreEqual(9 * 2.8f + 1.2f, nine.Height, 0.01f);
            Assert.AreEqual("12", nine.HouseNumber);
            var yard = Town.Buildings.Single(b => b.Id == "osm:r1000");
            Assert.AreEqual(1, yard.Holes.Length);
            Assert.AreEqual(4, yard.Holes[0].Length);
            Assert.IsTrue(Town.Buildings.Single(b => b.Id == "osm:w123").Part);
            Assert.IsTrue(Town.Buildings.Single(b => b.Id == "osm:w122").HasParts);
            Assert.AreEqual("gabled", Town.Buildings.Single(b => b.Id == "osm:w120").RoofShape);
        }

        [Test]
        public void PartsTakeTheLookOfTheirBuilding()
        {
            var wholes = Town.Buildings.Where(b => b.HasParts).ToList();
            Assert.AreEqual("osm:w122", Ushqyr.EditorTools.Geo.BuildingLayer.LookIdOf(Town.Buildings.Single(b => b.Id == "osm:w123"), wholes));
            Assert.AreEqual("osm:w122", Ushqyr.EditorTools.Geo.BuildingLayer.LookIdOf(Town.Buildings.Single(b => b.Id == "osm:w122.body"), wholes));
            Assert.AreEqual("osm:w117", Ushqyr.EditorTools.Geo.BuildingLayer.LookIdOf(Town.Buildings.Single(b => b.Id == "osm:w117"), wholes));
        }

        [Test]
        public void ABuiltPairOfTowersTakesOneLook()
        {
            Geodatabase.Building Block(string id, float x, float width, float height, bool part) => new Geodatabase.Building
            {
                Id = id, Kit = "panel5", Height = height, Part = part, HasParts = !part,
                Outer = new[] { new Vector2(x, 0f), new Vector2(x + width, 0f), new Vector2(x + width, 30f), new Vector2(x, 30f) },
            };
            var wholes = new[] { Block("a", 0f, 30f, 15f, false), Block("b", 100f, 30.5f, 15f, false), Block("c", 200f, 30f, 15f, false), Block("d", 900f, 30f, 15f, false) };
            var parts = new[] { Block("a1", 5f, 20f, 57f, true), Block("b1", 105f, 20f, 57f, true), Block("c1", 205f, 20f, 40f, true), Block("d1", 905f, 20f, 57f, true) };
            var twins = Ushqyr.EditorTools.Geo.BuildingLayer.Twins(wholes, parts);
            Assert.AreEqual(1, twins.Count, "c is lower, d is far away");
            Assert.AreEqual("a", twins["b"]);
        }

        [Test]
        public void RoadsCarryHeightsAndNames()
        {
            var slope = Town.Roads.Single(r => r.Id == "osm:w105");          // 150 m up the 6% slope
            Assert.AreEqual(9f, slope.Centre[^1].y - slope.Centre[0].y, 0.06f);
            Assert.AreEqual(5f, slope.Width);
            Assert.AreEqual("улица Ленина", slope.Name.Old);
            var main = Town.Roads.Single(r => r.Id == "osm:w100");
            Assert.AreEqual("Абай көшесі", main.Name.Kk);
            Assert.AreEqual("улица Абая", main.Name.Ru);
            Assert.IsTrue(main.Lit);
            Assert.AreEqual(1, Town.Roads.Single(r => r.Bridge).Level);
            Assert.IsNull(Town.Roads.Single(r => r.Id == "osm:w106").Name);
        }

        [Test]
        public void GroundIsThePlane()
        {
            Assert.AreEqual(100f + 0.06f * 150.5f, Town.Ground(-150.5f, 150.5f), 0.1f);
            Assert.AreEqual(0.06f * 150.5f, Town.Y(Town.Ground(-150.5f, 150.5f)), 0.1f);
            Assert.AreEqual(1f, Town.HeightCore.Step);
            Assert.Greater(Town.HeightCore.Width, 200);
        }

        [Test]
        public void SurfacesAreWhereTheMapPutsThem()
        {
            Assert.AreEqual("carriageway", Town.SurfaceAt(50.5f, 0.5f));
            Assert.AreEqual("building", Town.SurfaceAt(50.5f, 27.5f));
            Assert.AreEqual("water", Town.SurfaceAt(150.5f, -52.5f));
            Assert.AreEqual("paved", Town.SurfaceAt(50.5f, -40.5f));
            Assert.AreEqual("median", Town.SurfaceAt(60.5f, -104.5f));
        }

        [Test]
        public void WaterHasLevels()
        {
            var river = Town.Waters.Single(w => w.Path != null);
            Assert.AreEqual(river.Path.Length, river.Levels.Length);
            for (int i = 1; i < river.Levels.Length; i++) Assert.LessOrEqual(river.Levels[i], river.Levels[i - 1]);
            Assert.AreEqual(1, Town.Waters.Single(w => w.Outer != null).Levels.Length);
        }

        [Test]
        public void AnotherSchemaIsRefused()
        {
            string folder = Path.Combine(Path.GetTempPath(), "ushqyr_geodb_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "manifest.json"), "{\"schema\": 2, \"id\": \"x\"}");
                var ex = Assert.Throws<FormatException>(() => Geodatabase.Load(folder));
                StringAssert.Contains("schema 2", ex.Message);
                Assert.Throws<FileNotFoundException>(() => Geodatabase.Load(Path.Combine(folder, "nothing")));
            }
            finally { Directory.Delete(folder, true); }
        }
    }
}
