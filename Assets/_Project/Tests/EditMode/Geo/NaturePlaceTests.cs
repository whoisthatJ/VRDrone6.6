using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>Natural places (L6): their rock shapes, their own colours, and starts that stand on land.</summary>
    public class NaturePlaceTests
    {
        private static readonly string[] Places = { "kz_nature_ile_alatau", "kz_nature_burabay", "kz_nature_charyn" };

        [Test]
        public void ABlockIsClosedFacesOutAndIsAsLargeAsItSays([Values(true, false)] bool round, [Values(0, 1, 2)] int level)
        {
            var b = new GeoMeshBuilder();
            RockLayer.Boulder(b, Vector3.zero, 4f, 1234, round, level, Vector2.zero);
            Assert.AreEqual(20 * (int)Mathf.Pow(4, level), b.Triangles.Count / 3);
            Assert.Greater(Volume(b), 1f, "turned inside out or flat");
            var xs = b.Vertices.Select(v => v.x).ToList();
            Assert.That(xs.Max() - xs.Min(), Is.InRange(1.2f, 5.2f));
            Assert.Less(b.Vertices.Min(v => v.y), 0f, "it stands in the ground, not on it");
            var again = new GeoMeshBuilder();
            RockLayer.Boulder(again, Vector3.zero, 4f, 1234, round, level, Vector2.zero);
            CollectionAssert.AreEqual(b.Vertices, again.Vertices);
        }

        [Test]
        public void ATowerFacesOutAndIsAsHighAsItSaysAtEveryDetail()
        {
            foreach (var (sides, rings) in new[] { (11, 18), (8, 10), (6, 6) })
            {
                var b = new GeoMeshBuilder();
                RockLayer.Tower(b, Vector3.zero, 20f, 77, sides, rings, Vector2.zero);
                Assert.Greater(Volume(b), 100f);
                Assert.AreEqual(20f, b.Vertices.Max(v => v.y), 1f);
            }
        }

        [Test]
        public void NaturalPlacesHaveRocksAndColoursOfTheirOwnAndCitiesHaveNone()
        {
            foreach (string id in Places)
            {
                var db = Geodatabase.Load(Geodatabase.FolderOf(id));
                Assert.AreEqual("nature", db.Kind, id);
                Assert.Greater(db.Rocks.Count, 1000, id);
                Assert.IsNotNull(db.SurfaceFar, id);
                foreach (string entry in db.Look.Values) Assert.IsTrue(GeoPalette.Has(entry), $"{id}: {entry}");
            }
            var city = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
            Assert.AreEqual(0, city.Rocks.Count);
            Assert.AreEqual(0, city.Look.Count);
            Assert.AreEqual("water", city.LookOf("water"));
        }

        [Test]
        public void NoStartOfANaturalPlaceIsInALake()
        {
            foreach (string id in Places)
            {
                string path = $"Assets/_Project/Data/Tracks/free-{id}.json";
                if (!File.Exists(path)) Assert.Ignore("not generated here: " + id);
                var db = Geodatabase.Load(Geodatabase.FolderOf(id));
                var track = Ushqyr.Track.TrackData.FromJson(File.ReadAllText(path));
                var starts = new[] { track.Spawn }.Concat(track.ExtraSpawns).Where(s => !s.Name.StartsWith("Overview")).ToList();
                Assert.GreaterOrEqual(starts.Count + track.ExtraSpawns.Count(s => s.Name.StartsWith("Overview")), LocationFlight.MinSpawns, id);
                foreach (var s in starts)
                {
                    var at = new Vector2(s.Position.x, s.Position.z);
                    Assert.IsFalse(db.Waters.Any(w => w.Outer != null && w.Outer.Length >= 3 && GeoPolygon.Contains(w.Outer, at) && !w.Holes.Any(h => GeoPolygon.Contains(h, at))), $"{id}: {s.Name}");
                }
            }
        }

        private static float Volume(GeoMeshBuilder b)
        {
            float v = 0f;
            for (int i = 0; i < b.Triangles.Count; i += 3)
                v += Vector3.Dot(b.Vertices[b.Triangles[i]], Vector3.Cross(b.Vertices[b.Triangles[i + 1]], b.Vertices[b.Triangles[i + 2]])) / 6f;
            return v;
        }
    }
}
