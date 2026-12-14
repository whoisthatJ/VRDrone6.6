using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;
using Ushqyr.Track;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>Gate courses along a location's streets (D-L55), on a made-up town: a flat square with a street every 150 m.</summary>
    public class LocationCoursesTests
    {
        private const float Block = 150f, Half = 300f;
        private readonly List<GameObject> made = new();

        [TearDown]
        public void Clear()
        {
            foreach (var go in made) Object.DestroyImmediate(go);
            made.Clear();
            Physics.SyncTransforms();
        }

        /// <summary>Five streets each way, their points shared where they cross.</summary>
        private static Geodatabase Town(bool oneStreetOnly = false)
        {
            var db = new Geodatabase
            {
                Id = "gridtown", OriginAlt = 100, CoreArea = 660f * 660f,
                Core = new[] { new Vector2(-330f, -330f), new Vector2(330f, -330f), new Vector2(330f, 330f), new Vector2(-330f, 330f) },
                HeightCore = new Geodatabase.HeightRaster { West = -400f, South = -400f, Step = 400f, Width = 2, Height = 2, MinHeight = 100f, Unit = 0.01f, Data = new ushort[4] },
            };
            for (int line = 0; line < 5; line++)
            {
                float across = -Half + line * Block;
                var east = new List<Vector3>();
                var north = new List<Vector3>();
                for (float along = -Half; along <= Half + 0.1f; along += 25f)
                {
                    east.Add(new Vector3(along, 100f, across));
                    north.Add(new Vector3(across, 100f, along));
                }
                db.Roads.Add(new Geodatabase.Road { Id = "e" + line, Class = "tertiary", Width = 9f, Centre = east.ToArray() });
                if (!oneStreetOnly) db.Roads.Add(new Geodatabase.Road { Id = "n" + line, Class = "tertiary", Width = 9f, Centre = north.ToArray() });
                if (oneStreetOnly) break;
            }
            return db;
        }

        private static bool OnAStreet(Vector2 p)
        {
            float x = Mathf.Abs(Mathf.Repeat(p.x + Half + Block / 2f, Block) - Block / 2f), z = Mathf.Abs(Mathf.Repeat(p.y + Half + Block / 2f, Block) - Block / 2f);
            return Mathf.Min(x, z) < 0.3f;
        }

        [Test]
        public void ALoopKeepsToTheStreetsAndComesBackToItsStart()
        {
            var streets = new LocationCourses.Streets(Town());
            Assert.AreEqual(streets.Count, streets.Connected, "the whole grid is one network");
            var loop = streets.Loop(Vector2.zero, 150f, 0f, 4);
            Assert.IsNotNull(loop, streets.Why);
            for (int i = 0; i < loop.Count; i++)
            {
                Assert.IsTrue(OnAStreet(loop[i]), $"point {i} at {loop[i]} is off the streets");
                Assert.LessOrEqual(Vector2.Distance(loop[i], loop[(i + 1) % loop.Count]), 25.1f, $"a jump after point {i}");
            }
            Assert.AreEqual(loop.Count, loop.Distinct().Count(), "no street point is passed twice");
        }

        [Test]
        public void BothCoursesAreLaidWithAFinishGatesAndAStart()
        {
            var db = Town();
            foreach (var kind in LocationCourses.Kinds)
            {
                var track = LocationCourses.Build(db, null, kind);
                Assert.IsNotNull(track, kind.Key + ": " + string.Join("; ", LocationCourses.Refused));
                Assert.IsEmpty(track.Validate(), kind.Key);
                Assert.AreEqual(kind.Key + "-gridtown", track.Id);
                Assert.AreEqual("gridtown", track.Environment);
                Assert.AreEqual(kind.Laps, track.Laps);
                var r = track.Route;
                Assert.IsTrue(r.AirCourse, "gates may hang in the air");
                float length = new TrackRoute(r).Length;
                Assert.That(length, Is.InRange(kind.Length * 0.55f, kind.Length * 1.5f), kind.Key + " length");
                Assert.AreEqual(1, r.Obstacles.Count(o => o.Type == "Finish"));
                Assert.AreEqual("Finish", r.Obstacles[r.FinishObstacle].Type);
                Assert.GreaterOrEqual(r.Obstacles.Count, 5);
                Assert.IsTrue(r.Obstacles.All(o => o.IsCheckpoint), "every gate counts");
                for (int i = 1; i < r.Obstacles.Count; i++)
                    Assert.Greater(r.Obstacles[i].Distance - r.Obstacles[i - 1].Distance, 40f, "gates are spread along the course");
                Assert.AreEqual(2, track.Props.Count(p => p.Type == "Flag"), "the start pad has its two flags");
                Assert.That(track.Spawn.Position.y, Is.InRange(0f, 0.5f), "the drone starts on the ground");
                Assert.IsTrue(db.InCore(new Vector2(track.Spawn.Position.x, track.Spawn.Position.z)));
            }
        }

        [Test]
        public void ASprintStaysLowAndAProClimbsOverTwoStretches()
        {
            var db = Town();
            var sprint = LocationCourses.Build(db, null, LocationCourses.Sprint).Route.Knots;
            Assert.IsTrue(sprint.All(k => Mathf.Approximately(k.Position.y, LocationCourses.Low)), "nothing stands in these streets, so the Sprint never leaves them");
            var pro = LocationCourses.Build(db, null, LocationCourses.Pro).Route.Knots;
            Assert.IsTrue(pro.Any(k => k.Position.y > LocationCourses.Low + 3f), "the Pro has stretches flown high");
            Assert.IsTrue(pro.Any(k => Mathf.Approximately(k.Position.y, LocationCourses.Low)), "and stretches along the street");
        }

        [Test]
        public void TheLineGoesOverWhatStandsInTheStreet()
        {
            var db = Town();
            var free = new TrackRoute(LocationCourses.Build(db, null, LocationCourses.Sprint).Route);
            // a beam across the street, at the height the free course flies, a third of the way round
            Vector3 at = free.Sample(free.Length * 0.33f).Position;
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            made.Add(beam);
            beam.transform.position = at;
            beam.transform.localScale = new Vector3(14f, 1f, 14f);
            Physics.SyncTransforms();
            var air = new LocationCourses.Air(db);
            Assert.IsTrue(air.Blocked(at), "the beam is in the way of the free course");

            var track = LocationCourses.Build(db, null, LocationCourses.Sprint);
            Assert.IsNotNull(track, string.Join("; ", LocationCourses.Refused));
            var route = new TrackRoute(track.Route);
            for (float d = 0f; d < route.Length; d += 1f)
                Assert.IsFalse(air.Blocked(route.Sample(d).Position), $"the line meets something {d:0} m along");
        }

        [Test]
        public void TheLineNeverClimbsLikeAWall()
        {
            var db = Town();
            // a tower beside a street: the Pro's high stretches go over whatever is near
            var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
            made.Add(tower);
            tower.transform.position = new Vector3(-150f + 18f, 60f, 60f);
            tower.transform.localScale = new Vector3(20f, 120f, 20f);
            var other = GameObject.CreatePrimitive(PrimitiveType.Cube);
            made.Add(other);
            other.transform.position = new Vector3(150f - 18f, 60f, -60f);
            other.transform.localScale = new Vector3(20f, 120f, 20f);
            Physics.SyncTransforms();
            var track = LocationCourses.Build(db, null, LocationCourses.Pro);
            Assert.IsNotNull(track, string.Join("; ", LocationCourses.Refused));
            var knots = track.Route.Knots;
            for (int i = 0; i < knots.Count; i++)
            {
                Vector3 a = knots[i].Position, b = knots[(i + 1) % knots.Count].Position;
                float run = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                Assert.LessOrEqual(Mathf.Abs(a.y - b.y), LocationCourses.Steepest * run + 0.2f, $"between knots {i} and {i + 1}");
            }
        }

        [Test]
        public void TheSameTownGivesTheSameCourse()
        {
            string first = LocationCourses.Build(Town(), null, LocationCourses.Pro).ToJson();
            string second = LocationCourses.Build(Town(), null, LocationCourses.Pro).ToJson();
            Assert.AreEqual(first, second);
        }

        [Test]
        public void ATownWhoseStreetsMakeNoLoopGetsNoCourse()
        {
            var db = Town(oneStreetOnly: true);
            foreach (var kind in LocationCourses.Kinds) Assert.IsNull(LocationCourses.Build(db, null, kind), kind.Key);
        }

        [Test]
        public void NarrowWaysBridgesAndTunnelsAreNotFlownAlong()
        {
            var db = Town();
            int before = new LocationCourses.Streets(db).Count;
            var path = Enumerable.Range(0, 5).Select(i => new Vector3(37f + i * 20f, 100f, 62f)).ToArray();
            db.Roads.Add(new Geodatabase.Road { Id = "footway", Class = "footway", Width = 2f, Centre = path });
            db.Roads.Add(new Geodatabase.Road { Id = "bridge", Class = "primary", Width = 12f, Bridge = true, Centre = path.Select(p => p + Vector3.forward * 20f).ToArray() });
            db.Roads.Add(new Geodatabase.Road { Id = "tunnel", Class = "primary", Width = 12f, Tunnel = true, Centre = path.Select(p => p + Vector3.forward * 40f).ToArray() });
            Assert.AreEqual(before, new LocationCourses.Streets(db).Count);
        }
    }
}
