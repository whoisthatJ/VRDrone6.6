using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.Edu;
using Ushqyr.EditorTools.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>
    /// The profile of a generated location (LOCATIONS_PLAN.md §11), on TestTown: its school stands at 20…60 m east,
    /// 60…90 m north; mapped trees at (-140, -50) and, outside the obstacle map, at (-150, -50).
    /// </summary>
    public class LocationProfileExportTests
    {
        private static Geodatabase Town() => Geodatabase.Load(Geodatabase.FolderOf("testtown"));

        [Test]
        public void ABuildingIsClosedGroundWithItsHeightAndATreeIsAnObstacle()
        {
            var db = Town();
            LocationProfile p = LocationProfileExport.Make(db, "testtown", Vector2.zero, 0f);
            int school = p.Cell(40, 75);
            Assert.AreEqual(0, p.Ceiling[school]);
            Assert.Greater(p.Top[school], 3.0);
            Assert.IsFalse(p.Open(40, 75));
            Assert.AreEqual(p.Top[school], p.ObstacleAt(40, 75), 0.5);
            Assert.AreEqual(7.6, p.ObstacleAt(-140, -50), 0.5);         // a mapped tree 7.6 m high
            Assert.AreEqual(0.0, p.ObstacleAt(-150, -50));              // another stands past the map's edge: the map is the Core
            Assert.IsTrue(p.Structures.Any(s => System.Math.Abs(s.X - 40) < 8 && System.Math.Abs(s.Z - 75) < 8));
            // the start itself is open ground under the open sky, and ground can be reached from it
            Assert.AreEqual(0.0, p.Ground[p.Cell(0, 0)], 0.01);
            Assert.Greater(p.Reach.Count(r => r), 100);
        }

        [Test]
        public void TheFrameTurnsWithTheStart()
        {
            // facing east, the school (east 40, north 75) is 40 m ahead and 75 m to the left
            LocationProfile p = LocationProfileExport.Make(Town(), "testtown", Vector2.zero, 90f);
            Assert.Greater(p.ObstacleAt(-75, 40), 3.0);
            Assert.AreEqual(0, p.Ceiling[p.Cell(-75, 40)]);
            Assert.AreEqual(90.0, p.NorthHeadingDeg);
        }

        [Test]
        public void ThePlaceOnEarthAndItsAirAreInTheProfile()
        {
            var db = Town();
            LocationProfile p = LocationProfileExport.Make(db, "testtown", new Vector2(100f, 200f), 0f);
            Assert.IsTrue(p.HasGeo);
            Assert.AreEqual(db.OriginLat + 200.0 / 111320.0, p.Latitude, 1e-9);
            Assert.Greater(p.Longitude, db.OriginLon);
            Assert.AreEqual(db.Ground(100f, 200f), p.AltitudeMsl, 0.06);
            Assert.AreEqual(LocationProfile.StandardDensity(p.AltitudeMsl), p.AirDensity, 1e-3);
            CollectionAssert.Contains(p.Flags, "generated");
            Assert.AreEqual(1.225, LocationProfile.StandardDensity(0), 1e-3);
            Assert.Less(LocationProfile.StandardDensity(1700), 1.05);
        }

        [Test]
        public void TheFileComesBackAsItWasWritten()
        {
            LocationProfile p = LocationProfileExport.Make(Town(), "testtown", Vector2.zero, 30f);
            p.NoFly.Add(new LocationProfile.NoFlyZone { Name = "school yard", Outline = new double[] { 10, 50, 70, 50, 70, 100, 10, 100 } });
            string json = p.ToJson();
            LocationProfile q = LocationProfile.Parse(json);
            Assert.AreEqual(json, q.ToJson());
            Assert.AreEqual(json, LocationProfileExport.Make(Town(), "testtown", Vector2.zero, 30f).ToJson().Replace("\"no_fly\": []", "\"no_fly\": [{\"name\": \"school yard\", \"outline\": [10, 50, 70, 50, 70, 100, 10, 100]}]"));
            CollectionAssert.AreEqual(p.Obstacles, q.Obstacles);
            Assert.AreEqual(p.ObstacleHalf, q.ObstacleHalf);
            Assert.AreEqual(1, q.NoFly.Count);
            Assert.AreEqual("school yard", q.NoFly[0].Name);
            CollectionAssert.AreEqual(p.Flags, q.Flags);
            Assert.AreEqual(p.Latitude, q.Latitude, 1e-7);
            Assert.AreEqual(p.Structures.Count, q.Structures.Count);
        }

        [Test]
        public void AVenuesOlderFileStillReadsAndSaysNothingOfTheEarth()
        {
            LocationProfile expo = LocationProfile.Parse(File.ReadAllText("Assets/StreamingAssets/Edu/Locations/expo.json"));
            Assert.IsFalse(expo.HasGeo);
            Assert.AreEqual(0, expo.ObstacleAt(0, 0));
            Assert.AreEqual(LocationProfile.SeaLevelDensity, expo.AirDensity);
            Assert.IsEmpty(expo.NoFly);
        }

        [Test]
        public void ABrokenObstacleMapOrPlaceIsRefused()
        {
            string json = LocationProfileExport.Make(Town(), "testtown", Vector2.zero, 0f).ToJson();
            Assert.Throws<System.FormatException>(() => LocationProfile.Parse(json.Replace("\"half\": " + LocationProfile.Parse(json).ObstacleHalf + ", \"half_metres\"", "\"half\": 3, \"half_metres\"")));
            Assert.Throws<System.FormatException>(() => LocationProfile.Parse(json.Replace("\"geo\": {\"lat\": ", "\"geo\": {\"lat\": 9")));
        }

        [Test]
        public void ThePilotCitysSavedProfileIsWhatItsGeodatabaseGivesNow()
        {
            const string id = "kz_kyzylorda_centre";
            var (start, yaw) = LocationProfileExport.Start(id);
            string now = LocationProfileExport.Make(Geodatabase.Load(Geodatabase.FolderOf(id)), id, start, yaw).ToJson();
            Assert.AreEqual(now, File.ReadAllText(LocationProfileExport.PathOf(id)).Replace("\r\n", "\n"));
            LocationProfile p = EduSessionProfile(id);
            Assert.IsTrue(p.HasGeo);
            Assert.IsTrue(p.Open(0, 0) || p.OpenCells(0, 0, 15).Count > 0, "open ground by the start");
        }

        private static LocationProfile EduSessionProfile(string id) => LocationProfile.Parse(File.ReadAllText(LocationProfileExport.PathOf(id)));
    }
}
