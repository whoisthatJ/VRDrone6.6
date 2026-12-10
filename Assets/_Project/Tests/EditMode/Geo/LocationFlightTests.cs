using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;
using Ushqyr.Geo;
using Ushqyr.Track;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>Free flight over a generated location (LOCATIONS_PLAN.md §11), on TestTown.</summary>
    public class LocationFlightTests
    {
        private Geodatabase db;
        private BuildReport town;
        private TrackData track;

        [OneTimeSetUp]
        public void Build()
        {
            db = Geodatabase.Load(Geodatabase.FolderOf("testtown"));
            town = LocationBuilder.Build(db, LocationLayers.All, new BuildOptions());
            track = LocationFlight.Track(db, town.Root);
        }

        [OneTimeTearDown]
        public void Clear()
        {
            if (town?.Root != null) Object.DestroyImmediate(town.Root);
        }

        private System.Collections.Generic.List<SpawnData> All => new[] { track.Spawn }.Concat(track.ExtraSpawns).ToList();

        [Test]
        public void TheTrackIsFreeFlightWithAtLeastSixNamedStarts()
        {
            Assert.IsTrue(track.FreeFlight);
            Assert.AreEqual("free-testtown", track.Id);
            Assert.AreEqual("testtown", track.Environment);
            Assert.IsEmpty(track.Validate());
            Assert.GreaterOrEqual(All.Count, 6);
            CollectionAssert.AllItemsAreUnique(All.Select(s => s.Name).ToList());
            // the kinds the plan asks for: open ground for beginners, a rooftop, a view of a landmark, a street
            foreach (string kind in new[] { "City centre", "Town square", "Rooftop", "Landmark view", "Street", "Overview" })
                CollectionAssert.Contains(All.Select(s => s.Name).ToList(), kind);
        }

        [Test]
        public void NoStartIsInsideAnythingAndEveryOneIsInsideTheBoundary()
        {
            Physics.SyncTransforms();
            foreach (var s in All)
            {
                Assert.IsFalse(Physics.CheckSphere(s.Position + Vector3.up * 0.5f, 0.3f), $"{s.Name} at {s.Position} touches something");
                Assert.Less(new Vector2(s.Position.x, s.Position.z).magnitude, db.RingRadius - LocationFlight.EdgeMargin, s.Name);
                Assert.IsTrue(Physics.Raycast(s.Position, Vector3.down, out _, 1000f), $"{s.Name}: nothing under it");
            }
        }

        [Test]
        public void GroundStartsStandOnTheGroundAndTheRooftopOnARoof()
        {
            Physics.SyncTransforms();
            foreach (string name in new[] { "City centre", "Town square", "Street" })
            {
                var s = All.First(x => x.Name == name);
                Assert.IsTrue(Physics.Raycast(s.Position, Vector3.down, out var hit, 5f), name);
                Assert.AreEqual(0.15f, hit.distance, 0.02f, name);
                Assert.IsFalse(db.Buildings.Any(b => GeoPolygon.Contains(b.Outer, new Vector2(s.Position.x, s.Position.z))), name + " is inside an outline");
            }
            var roof = All.First(x => x.Name == "Rooftop");
            var under = db.Buildings.First(b => !b.Part && GeoPolygon.Contains(b.Outer, new Vector2(roof.Position.x, roof.Position.z)));
            Assert.Greater(roof.Position.y - db.Y(db.Ground(roof.Position.x, roof.Position.z)), under.Height - 1f, "on the roof of " + under.Id);
            // the square start is on the square
            var square = All.First(x => x.Name == "Town square");
            Assert.IsTrue(db.Areas.Any(a => a.Kind == "square" && GeoPolygon.Contains(a.Outer, new Vector2(square.Position.x, square.Position.z))));
        }

        [Test]
        public void TheLandmarkViewLooksAtTheLandmark()
        {
            var view = All.First(x => x.Name == "Landmark view");
            var school = town.Root.GetComponentsInChildren<GeoAnchor>().Single();
            Vector3 to = school.transform.position - view.Position;
            to.y = 0f;
            Vector3 facing = Quaternion.Euler(0f, view.Yaw, 0f) * Vector3.forward;
            Assert.Less(Vector3.Angle(facing, to), 25f, $"yaw {view.Yaw} from {view.Position}");
            Assert.Greater(to.magnitude, 30f);
            Assert.Greater(view.Position.y - db.Y(db.Ground(view.Position.x, view.Position.z)), 10f, "in the air");
        }

        [Test]
        public void TheSameTownGivesTheSameStarts()
        {
            Assert.AreEqual(track.ToJson(), LocationFlight.Track(db, town.Root).ToJson());
        }

        [Test]
        public void TheCardSaysWhatThePlaceIs()
        {
            var card = LocationFlight.Card("testtown");
            Assert.IsTrue(card.Has);
            Assert.AreEqual(100f, card.HeightM);
            Assert.AreEqual(0.04f, card.CoreKm2, 0.005f);
            Assert.Greater(card.SizeMb, 0f);
            CollectionAssert.AreEqual(new[] { "Школа" }, card.LandmarksRu);
            Assert.AreEqual("Школа", card.Landmarks("ru")[0]);
            Assert.AreEqual(card.NameKk, card.Name("kk"));
        }

        [Test]
        public void OnlyAPlaceWithAGeodatabaseIsALocation()
        {
            Assert.IsTrue(LocationFlight.IsLocation("testtown"));
            foreach (string venue in new[] { "field", "hangar", "industrial", "stadium", "expo", "steppe", "expo_v1", "", null })
                Assert.IsFalse(LocationFlight.IsLocation(venue), venue);
            Assert.AreEqual("Assets/_Project/Locations/testtown/Generated/Flight_testtown.unity", LocationFlight.ScenePath("testtown"));
        }
    }
}
