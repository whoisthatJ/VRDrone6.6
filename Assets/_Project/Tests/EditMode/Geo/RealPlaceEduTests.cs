using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.Edu;
using Ushqyr.Flight;
using Ushqyr.EditorTools.Geo;
using Ushqyr.Track.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>The Education Suite on the thirteen generated places (L7, LOCATIONS_PLAN.md §11 and §13 test 12).</summary>
    public class RealPlaceEduTests
    {
        private static string[] Places => Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "Edu/Locations"), "kz_*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(f => f, StringComparer.Ordinal).ToArray();

        [Test]
        public void ThereAreTenCitiesAndThreeNaturalPlaces()
        {
            Assert.AreEqual(13, Places.Length);
            Assert.AreEqual(3, Places.Count(LocationFlight.IsNature));
            CollectionAssert.AreEquivalent(LocationFlight.Offered, Places);
        }

        [Test]
        public void EveryScenarioOnEveryRealPlaceForThreeSeedsBuildsAndPassesItsChecks()
        {
            var templates = Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "Edu/Scenarios"), "*.json").Select(f => ScenarioTemplate.Parse(File.ReadAllText(f))).OrderBy(t => t.Number).ToList();
            Assert.AreEqual(10, templates.Count);
            var problems = new List<string>();
            foreach (string place in Places)
            {
                LocationProfile profile = LocationProfile.Parse(File.ReadAllText(LocationProfileExport.PathOf(place)));
                foreach (ScenarioTemplate t in templates)
                    for (int seed = 1; seed <= 3; seed++)
                        try
                        {
                            string problem = ScenarioBuilder.Validate(ScenarioBuilder.Build(t, profile, seed), profile);
                            if (problem.Length > 0) problems.Add($"{t.Id} on {place} seed {seed}: {problem}");
                        }
                        catch (InvalidOperationException e) { problems.Add($"{t.Id} on {place} seed {seed}: {e.Message}"); }
            }
            Assert.IsEmpty(problems, problems.Count + " of 390:\n" + string.Join("\n", problems));
        }

        [Test]
        public void ADroneOverARealPlaceReportsTheMapsOwnLatitudeAndLongitude()
        {
            foreach (string place in Places)
            {
                var db = Geodatabase.Load(Geodatabase.FolderOf(place));
                var map = new GeoProjection(db.OriginLat, db.OriginLon);
                var drone = new MavDrone(new Autopilot(), db.OriginLat, db.OriginLon, (float)db.OriginAlt, true);
                foreach (var (east, north, limit) in new[] { (0f, 0f, 0.01), (0f, 500f, 0.05), (500f, 0f, 0.05), (-2400f, 2400f, 0.5) })
                {
                    var s = new QuadState { Position = new Vec3(east, 20f, north), Orientation = Quat.Identity };
                    drone.Sync(s, default, 16f);
                    Vector2 back = Local(map, drone.Lat, drone.Lon);
                    Assert.AreEqual(0.0, (back - new Vector2(east, north)).magnitude, limit, $"{place} at {east}, {north}");
                    Vec3 asked = drone.ToLocal(drone.Lat, drone.Lon, 0f);
                    Assert.AreEqual(east, asked.x, 0.01, place);
                    Assert.AreEqual(north, asked.z, 0.01, place);
                    Assert.AreEqual(db.OriginAlt + 20.0, drone.AltMsl, 0.01, place);
                }
            }
        }

        [Test]
        public void ACitysMapHasItsStreetsNamesInTheLanguageAskedFor()
        {
            foreach (string place in Places)
            {
                LocationProfile profile = LocationProfile.Parse(File.ReadAllText(LocationProfileExport.PathOf(place)));
                double half = profile.Half * profile.Step;
                // Turkistan starts in a walkers' precinct: the nearest street with a name is 207 m away, off the map's 150 m
                if (!LocationFlight.IsNature(place) && place != "kz_turkistan_azret_sultan") Assert.GreaterOrEqual(profile.Labels.Count, 1, place);
                foreach (var l in profile.Labels)
                {
                    Assert.IsTrue(Math.Abs(l.X) <= half && Math.Abs(l.Z) <= half && Math.Abs(l.Deg) <= 90 && l.Room >= 30, $"{place}: {l.Kk}");
                    foreach (string language in new[] { "kk", "ru", "en" }) Assert.IsNotEmpty(l.In(language), place);
                }
                CollectionAssert.AllItemsAreUnique(profile.Labels.Select(l => l.Kk + "|" + l.Ru + "|" + l.En).ToList());
            }
            var one = new LocationProfile.MapLabel { Ru = "улица Абая" };
            Assert.AreEqual("улица Абая", one.In("kk"));
            // a street 100 m long from west to east: a window that shows its eastern 30 m gets the name there
            var street = new LocationProfile.MapLabel { X = 0, Z = 5, Deg = 0, Room = 100 };
            Assert.IsTrue(street.Within(20, 0, 80, 40, out double x, out double z, out double length));
            Assert.AreEqual(35, x, 1e-6);
            Assert.AreEqual(5, z, 1e-6);
            Assert.AreEqual(30, length, 1e-6);
            Assert.IsFalse(street.Within(20, 10, 80, 40, out _, out _, out _));
        }

        private static Vector2 Local(GeoProjection map, double lat, double lon)
        {
            var (east, north) = map.ToLocal(lat, lon);
            return new Vector2((float)east, (float)north);
        }

        [Test]
        public void A_Drone_At_Rest_On_A_Slope_Has_Landed()
        {
            Assert.IsTrue(Ushqyr.Edu.EduActivityRunner.IsDown(0.1f, float.NaN), "on a flat venue");
            Assert.IsFalse(Ushqyr.Edu.EduActivityRunner.IsDown(3f, float.NaN), "on a roof of a venue, as before");
            Assert.IsTrue(Ushqyr.Edu.EduActivityRunner.IsDown(0.55f, 0.56f), "Ile-Alatau, parcel run, seed 1: it waited for the time limit here");
            Assert.IsTrue(Ushqyr.Edu.EduActivityRunner.IsDown(12f, 0.3f), "uphill from the start");
            Assert.IsFalse(Ushqyr.Edu.EduActivityRunner.IsDown(12f, 4f), "in the air");
        }
    }
}
