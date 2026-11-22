using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using Ushqyr.Edu;

namespace Ushqyr.Tests
{
    /// <summary>Scenarios (EDU_PLAN §7): what the camera sees, and the measurements a scenario is graded with.</summary>
    public class ScenarioTests
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>A flight through the given points ([x, y, z, heading], one second apart at 100 samples a second), armed all the way.</summary>
        private static FlightRecording Through(params double[][] points)
        {
            var f = new FlightRecording { Rate = 100f };
            for (int i = 0; i + 1 < points.Length || (points.Length == 1 && i == 0); i++)
            {
                double[] a = points[i], b = points[Math.Min(i + 1, points.Length - 1)];
                for (int k = 0; k < 100; k++)
                {
                    double u = k / 100.0, heading = (a[3] + (b[3] - a[3]) * u) * Math.PI / 360.0;
                    f.Samples.Add(new FlightSample
                    {
                        T = (float)(i + u), X = (float)(a[0] + (b[0] - a[0]) * u), Y = (float)(a[1] + (b[1] - a[1]) * u), Z = (float)(a[2] + (b[2] - a[2]) * u),
                        Vx = (float)(b[0] - a[0]), Vy = (float)(b[1] - a[1]), Vz = (float)(b[2] - a[2]),
                        Qy = (float)Math.Sin(heading), Qw = (float)Math.Cos(heading), Armed = true, Battery = 1f,
                    });
                }
            }
            return f;
        }

        private static string Shot(double x, double y, double z, double heading, double tilt, double zoom) =>
            string.Format(Inv, "{0:0.00};{1:0.00};{2:0.00};{3:0.0};{4:0.0};{5:0.0}", x, y, z, heading, tilt, zoom);

        private static Dictionary<string, object> P(string json) => Json.ParseObject(json);

        [Test]
        public void TheCamera_SeesWhatIsNearItsAxis_AndZoomNarrowsThePicture()
        {
            // Twenty metres up, looking north and 45 degrees down: the middle of the picture is 20 m ahead on the ground.
            Assert.AreEqual(0, CameraSight.OffAxis(0, 20, 0, 0, -45, 0, 0, 20, out double d), 1e-6);
            Assert.AreEqual(Math.Sqrt(800), d, 1e-6);
            Assert.IsTrue(CameraSight.Sees(0, 20, 0, 0, -45, 1, 4, 0, 20, CameraSight.HalfAngle, 0, 80, out double off));
            Assert.That(off, Is.InRange(7.5, 8.5));
            Assert.IsFalse(CameraSight.Sees(0, 20, 0, 0, -45, 4, 4, 0, 20, CameraSight.HalfAngle, 0, 80, out _), "zoomed in four times, the same person is out of the picture");
            Assert.IsFalse(CameraSight.Sees(0, 20, 0, 180, -45, 1, 0, 0, 20, CameraSight.HalfAngle, 0, 80, out _), "the camera looks the other way");
            Assert.IsFalse(CameraSight.Sees(0, 20, 0, 0, -45, 1, 0, 0, 20, CameraSight.HalfAngle, 0, 20, out _), "too far for the range given");
            // East is heading 90.
            Assert.AreEqual(0, CameraSight.OffAxis(0, 10, 0, 90, -45, 10, 0, 0, out _), 1e-6);
        }

        [Test]
        public void Finds_AreCountedOncePerPerson_AndAReportOfNothingIsFalse()
        {
            FlightRecording f = Through(new double[] { 0, 20, 0, 0 }, new double[] { 0, 20, 0, 0 });
            var p = P("{\"targets\": [[0, 0, 20], [3, 0, 21], [60, 0, 0]]}");
            Assert.AreEqual(0, Metrics.Measure("finds", p, f));
            f.Event(0.2f, Metrics.MarkEvent, Shot(0, 20, 0, 0, -45, 1));     // sees the first two; the first is nearer the middle
            f.Event(0.3f, Metrics.MarkEvent, Shot(0, 20, 0, 0, -45, 1));     // the same picture again: now the second
            f.Event(0.4f, Metrics.MarkEvent, Shot(0, 20, 0, 0, -45, 1));     // a third time: nobody new, but not false
            f.Event(0.5f, Metrics.MarkEvent, Shot(0, 20, 0, 180, -45, 1));   // looking away: false
            f.Event(0.6f, "photo", Shot(0, 20, 0, 90, -18, 1));              // a photo is not a report
            Assert.AreEqual(2, Metrics.Measure("finds", p, f));
            Assert.AreEqual(1, Metrics.Measure("false_reports", p, f));
            // With photographs asked for instead, and a distance to keep: the third target from the east side.
            var photos = P("{\"event\": \"photo\", \"min_range\": 30, \"range\": 70, \"targets\": [[0, 0, 20], [3, 0, 21], [60, 0, 0]]}");
            Assert.AreEqual(1, Metrics.Measure("finds", photos, f));
            Assert.AreEqual(0, Metrics.Measure("false_reports", photos, f));
            // At night only the thermal view shows anybody.
            var night = P("{\"thermal\": true, \"targets\": [[0, 0, 20], [3, 0, 21]]}");
            Assert.AreEqual(0, Metrics.Measure("finds", night, f));
            Assert.AreEqual(4, Metrics.Measure("false_reports", night, f));
            f.Events.Insert(0, new FlightEvent { T = 0.25f, Type = "thermal", Data = "on" });
            Assert.AreEqual(2, Metrics.Measure("finds", night, f), "the reports made after the thermal view came on");
            // The report's place and heading move with the flight's frame: flown somewhere else in a scene, it is graded the same.
            FlightRecording placed = f.PlacedAt(new FlightFrame { X = 100, Y = 0, Z = 50, HeadingDeg = 90 });
            Assert.AreEqual(100, placed.Samples[0].X, 0.01);
            Assert.AreEqual(2, Metrics.Measure("finds", p, placed.InOwnFrame()));
        }

        [Test]
        public void Drops_ServeOnePointEach_WithinTheRadius()
        {
            FlightRecording f = Through(new double[] { 0, 10, 0, 0 }, new double[] { 0, 10, 0, 0 });
            var p = P("{\"radius\": 3, \"points\": [[10, 10], [14, 10], [50, 50]]}");
            f.Event(0.1f, "payload_landed", "11.00;0.10;10.00");
            f.Event(0.2f, "payload_landed", "11.50;0.10;10.50");   // the first point is served: this one goes to the second
            f.Event(0.3f, "payload_landed", "30.00;0.10;30.00");   // nowhere near
            Assert.AreEqual(2, Metrics.Measure("drops_near", p, f));
        }

        [Test]
        public void AMovingSubject_IsInThePictureWhileTheCameraFollowsIt()
        {
            // The subject walks north from (0, 0, 10) at 2 m/s; the drone flies beside... behind it at the same speed, looking down at it.
            var path = new List<double[]> { new double[] { 0, 0, 10 }, new double[] { 0, 0, 30 } };
            MovingPath.At(path, 2, 5, false, out double x, out double y, out double z, out double heading);
            Assert.AreEqual(20, z, 1e-6);
            Assert.AreEqual(0, heading, 1e-6);
            MovingPath.At(path, 2, 15, true, out _, out _, out z, out heading);
            Assert.AreEqual(20, z, 1e-6, "there and half-way back");
            Assert.AreEqual(180, heading, 1e-6);
            MovingPath.At(path, 2, 15, false, out _, out _, out z, out _);
            Assert.AreEqual(30, z, 1e-6, "at the end it stays");

            var legs = new List<double[]>();
            for (int i = 0; i <= 10; i++) legs.Add(new double[] { 0, 10, 2.0 * i, 0 });
            FlightRecording f = Through(legs.ToArray());
            var p = P("{\"speed\": 2, \"path\": [[0, 0, 10], [0, 0, 30]]}");
            Assert.AreEqual(0, Metrics.Measure("time_in_frame", p, f), "the camera looks at the horizon");
            f.Event(0f, ReplayPlayback.GimbalEvent, "-45.0;1.0");
            Assert.AreEqual(100, Metrics.Measure("time_in_frame", p, f), 0.5, "ten metres up, ten behind, 45 degrees down");
            f.Event(5f, ReplayPlayback.GimbalEvent, "-45.0;8.0");
            Assert.AreEqual(100, Metrics.Measure("time_in_frame", p, f), 0.5, "dead centre stays in the picture however far the zoom");
            f.Event(5f, ReplayPlayback.GimbalEvent, "0.0;1.0");
            Assert.AreEqual(50, Metrics.Measure("time_in_frame", p, f), 1.0, "the camera was lifted half-way through");
        }

        [Test]
        public void ASurvey_CoversTheStripsItFlies_AtTheHeightAsked()
        {
            // A 40 by 40 m area; at 20 m with a 30 degree half angle the strip is about 23 m wide. Two passes cover it.
            double[][] one = { new double[] { -10, 20, -30, 0 }, new double[] { -10, 20, 30, 0 } };
            var p = P("{\"x\": 0, \"z\": 0, \"width\": 40, \"depth\": 40, \"cell\": 4, \"low\": 15, \"high\": 25}");
            // Through() takes a second a leg, so one 60 m leg is a pass at 60 m/s: fine for geometry.
            double first = Metrics.Measure("area_covered", p, Through(one));
            Assert.That(first, Is.InRange(40, 60));
            FlightRecording both = Through(new double[] { -10, 20, -30, 0 }, new double[] { -10, 20, 30, 0 }, new double[] { 10, 20, 30, 180 }, new double[] { 10, 20, -30, 180 });
            Assert.That(Metrics.Measure("area_covered", p, both), Is.GreaterThan(95));
            // Too high does not count; neither does the same area turned so that the passes miss it.
            Assert.AreEqual(0, Metrics.Measure("area_covered", P("{\"width\": 40, \"depth\": 40, \"cell\": 4, \"low\": 5, \"high\": 10}"), both));
            Assert.That(Metrics.Measure("area_covered", P("{\"x\": 200, \"z\": 0, \"width\": 40, \"depth\": 40, \"cell\": 4}"), both), Is.EqualTo(0));
        }

        [Test]
        public void DangerZones_ALineFollowed_AndARouteOnSchedule()
        {
            // Ten seconds north at 10 m/s, ten metres east of a line that runs north along x = 0.
            var legs = new List<double[]>();
            for (int i = 0; i <= 10; i++) legs.Add(new double[] { 10, 15, 10.0 * i, 0 });
            FlightRecording f = Through(legs.ToArray());

            // A fire at (10, 50) with 15 m of heat: three seconds inside. Above 12 m it does not count when a top is given.
            Assert.AreEqual(3, Metrics.Measure("inside_zones", P("{\"zones\": [[10, 50, 15], [500, 500, 5]]}"), f), 0.05);
            Assert.AreEqual(0, Metrics.Measure("inside_zones", P("{\"top\": 12, \"zones\": [[10, 50, 15]]}"), f));

            var line = P("{\"standoff\": 10, \"points\": [[0, 0], [0, 100]]}");
            Assert.AreEqual(0, Metrics.Measure("standoff_error", line, f), 0.01);
            Assert.AreEqual(4, Metrics.Measure("standoff_error", P("{\"standoff\": 6, \"points\": [[0, 0], [0, 100]]}"), f), 0.01);
            Assert.AreEqual(100, Metrics.Measure("line_covered", P("{\"near\": 5, \"far\": 15, \"points\": [[0, 0], [0, 100]]}"), f), 2.5);
            Assert.AreEqual(50, Metrics.Measure("line_covered", P("{\"near\": 5, \"far\": 15, \"points\": [[0, 0], [0, 200]]}"), f), 2.5, "half of a line twice as long");
            Assert.AreEqual(0, Metrics.Measure("line_covered", P("{\"near\": 20, \"far\": 30, \"points\": [[0, 0], [0, 100]]}"), f), "too close to count");

            // Checkpoints at 20 m (due at 2 s), 50 m (due at 5 s), 80 m (due at 20 s: far too early) and 95 m (due at 9.5 s).
            var route = P("{\"radius\": 3, \"tolerance\": 1, \"points\": [[10, 20, 2], [10, 50, 5], [10, 80, 20], [10, 95, 9.5]]}");
            Assert.AreEqual(2, Metrics.Measure("checkpoints_on_time", route, f), "the third is not due yet when the flight ends, and the fourth comes after it");
            var relaxed = P("{\"radius\": 3, \"tolerance\": 1, \"points\": [[10, 20, 2], [10, 50, 5], [10, 95, 9.5]]}");
            Assert.AreEqual(3, Metrics.Measure("checkpoints_on_time", relaxed, f));
            var late = P("{\"radius\": 3, \"tolerance\": 1, \"points\": [[10, 20, 0.2], [10, 50, 5]]}");
            Assert.AreEqual(1, Metrics.Measure("checkpoints_on_time", late, f), "the first was missed, the second still counts");
        }

        /// <summary>A flat square place of 21 by 21 cells of 3 m under the open sky.</summary>
        private static LocationProfile Flat()
        {
            var p = new LocationProfile { Place = "test", Step = 3, Half = 10 };
            int cells = p.Side * p.Side;
            p.Ground = new double[cells];
            p.Ceiling = new double[cells];
            p.Top = new double[cells];
            p.WallE = new double[cells];
            p.WallN = new double[cells];
            for (int c = 0; c < cells; c++) p.Ceiling[c] = LocationProfile.OpenSky;
            return p;
        }

        [Test]
        public void APlace_KnowsWhatCanBeReached_WhatIsTall_AndWhereADroneCanFly()
        {
            LocationProfile p = Flat();
            // A wall 6 m tall right across the place, three cells north of the start, with no gap.
            for (int i = 0; i < p.Side; i++) p.WallN[p.Cell(0, 9) - 10 + i] = 6.5;
            // A building 12 m tall, 2 by 2 cells, to the east; a tree's crown 6 m up to the west; no ground in one corner.
            foreach (double x in new[] { 15.0, 18.0 })
                foreach (double z in new[] { 0.0, 3.0 })
                {
                    p.Top[p.Cell(x, z)] = 12;
                    p.Ceiling[p.Cell(x, z)] = 0;
                }
            p.Top[p.Cell(-15, 0)] = 7;
            p.Ceiling[p.Cell(-15, 0)] = 5.4;
            p.Ground[p.Cell(-30, -30)] = double.NaN;
            p.FindReach();
            p.FindStructures();

            Assert.IsTrue(p.Open(0, 0));
            Assert.IsTrue(p.Open(-15, 0), "under the tree a person can stand");
            Assert.IsFalse(p.Open(-15, 0, 8), "but there is no 8 m of air there");
            Assert.IsFalse(p.Open(15, 0), "the building");
            Assert.IsFalse(p.Open(0, 15), "behind the wall");
            Assert.IsFalse(p.Open(-30, -30), "no ground");
            Assert.IsFalse(p.Open(500, 0), "outside the scan");
            Assert.AreEqual(1, p.Structures.Count, "the tree's crown is no structure");
            Assert.AreEqual(12, p.Structures[0].Height);
            Assert.AreEqual(16.5, p.Structures[0].X, 1e-6);
            Assert.AreEqual(6, p.Structures[0].Size, 1e-6);

            // Flying: over the wall only with room to spare, over the building only above it, under the tree or over it.
            Assert.IsTrue(p.ClearFlight(0, 0, 0, 6, 4));
            Assert.IsFalse(p.ClearFlight(0, 0, 0, 15, 4), "the wall");
            Assert.IsFalse(p.ClearFlight(0, 0, 0, 15, 8), "too close over the wall");
            Assert.IsTrue(p.ClearFlight(0, 0, 0, 15, 10));
            Assert.IsFalse(p.ClearFlight(0, 0, 24, 0, 10), "the building is 12 m tall");
            Assert.IsTrue(p.ClearFlight(0, 0, 24, 0, 15));
            Assert.IsTrue(p.ClearFlight(0, 0, -24, 0, 2.6), "under the crown");
            Assert.IsFalse(p.ClearFlight(0, 0, -24, 0, 5), "through the crown");
            Assert.IsTrue(p.ClearFlight(0, 0, -24, 0, 10), "over the crown");
            Assert.IsFalse(p.ClearFlight(0, 0, 60, 0, 30), "out of the scan");

            // The file keeps all of it.
            LocationProfile again = LocationProfile.Parse(p.ToJson());
            Assert.AreEqual(p.Side, again.Side);
            Assert.IsFalse(again.Open(0, 15));
            Assert.IsTrue(again.Open(-15, 0));
            Assert.IsTrue(double.IsNaN(again.Ground[again.Cell(-30, -30)]));
            Assert.AreEqual(1, again.Structures.Count);
            Assert.AreEqual(LocationProfile.OpenSky, again.RoofNear(20), "one tree does not make a hall");
            for (int c = 0; c < again.Ceiling.Length; c++) again.Ceiling[c] = again.Ceiling[c] > 0 ? Math.Min(again.Ceiling[c], 11) : 0;
            Assert.AreEqual(5.4, again.RoofNear(20), 1e-6, "under a roof everywhere: the lowest of it");
            Assert.Throws<FormatException>(() => LocationProfile.Parse("{\"format\": 1, \"place\": \"x\", \"step\": 3, \"half\": 2, \"ground\": [1, 2]}"));
        }

        [Test]
        public void EveryPlaceOfTheCatalogue_HasAProfile_WithRoomForAScenario()
        {
            string folder = System.IO.Path.Combine(UnityEngine.Application.streamingAssetsPath, "Edu/Locations");
            string[] places = { "field", "hangar", "industrial", "stadium", "expo", "expo_v1", "steppe" };
            foreach (string place in places)
            {
                string file = System.IO.Path.Combine(folder, place + ".json");
                Assert.IsTrue(System.IO.File.Exists(file), place + " has no profile: scan it (Ushqyr > Edu > Scan This Place)");
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(folder, place + ".png")), place + " has no map");
                LocationProfile p = LocationProfile.Parse(System.IO.File.ReadAllText(file));
                Assert.AreEqual(place, p.Place);
                Assert.That(p.OpenCells(0, 0, 60).Count * p.Step * p.Step, Is.GreaterThan(3000), place + ": less than 0.3 ha of open ground within 60 m of the start");
            }
            // The hangar is a hall: its roof is known, and the ground outside its walls is not offered.
            LocationProfile hangar = LocationProfile.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "hangar.json")));
            Assert.That(hangar.RoofNear(20), Is.InRange(8, 30));
            Assert.That(hangar.OpenCells(0, 0, 400).Count * 9, Is.LessThan(8000));
        }

        private static readonly string[] Catalogue = { "field", "hangar", "industrial", "stadium", "expo", "expo_v1", "steppe" };

        private static List<ScenarioTemplate> Templates()
        {
            var list = new List<ScenarioTemplate>();
            foreach (string file in System.IO.Directory.GetFiles(System.IO.Path.Combine(UnityEngine.Application.streamingAssetsPath, "Edu/Scenarios"), "*.json"))
                list.Add(ScenarioTemplate.Parse(System.IO.File.ReadAllText(file)));
            list.Sort((a, b) => a.Number.CompareTo(b.Number));
            return list;
        }

        private static LocationProfile Profile(string place) =>
            LocationProfile.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.streamingAssetsPath, "Edu/Locations", place + ".json")));

        [Test]
        public void TheTenScenarios_AreOfTheSevenKinds()
        {
            List<ScenarioTemplate> templates = Templates();
            Assert.AreEqual(10, templates.Count);
            var kinds = new HashSet<string>();
            for (int i = 0; i < templates.Count; i++)
            {
                Assert.AreEqual(i + 1, templates[i].Number);
                kinds.Add(templates[i].Kind);
            }
            // The plan's seven kinds: search, inspection (a structure, a line), fire, flood, patrol, filming (a follow shot, a survey), delivery.
            Assert.AreEqual(9, kinds.Count);
            Assert.Throws<FormatException>(() => ScenarioTemplate.Parse("{\"format\": 1, \"id\": \"x\", \"kind\": \"picnic\", \"title\": \"X\"}"));
            Assert.Throws<FormatException>(() => ScenarioTemplate.Parse("{\"format\": 1, \"id\": \"x\", \"kind\": \"search\", \"title\": \"X\", \"count\": 40}"));
        }

        [Test]
        public void EveryScenario_OnEveryPlace_ForThreeSeeds_BuildsAndPassesItsChecks()
        {
            List<ScenarioTemplate> templates = Templates();
            var problems = new List<string>();
            int built = 0;
            foreach (string place in Catalogue)
            {
                LocationProfile profile = Profile(place);
                foreach (ScenarioTemplate t in templates)
                    for (int seed = 1; seed <= 3; seed++)
                    {
                        try
                        {
                            Dictionary<string, object> scenario = ScenarioBuilder.Build(t, profile, seed);
                            string problem = ScenarioBuilder.Validate(scenario, profile);
                            if (problem.Length > 0) problems.Add(t.Id + " on " + place + " seed " + seed + ": " + problem);
                            else built++;
                        }
                        catch (InvalidOperationException e) { problems.Add(t.Id + " on " + place + " seed " + seed + ": " + e.Message); }
                    }
            }
            Assert.AreEqual(0, problems.Count, string.Join("\n", problems));
            Assert.AreEqual(10 * Catalogue.Length * 3, built);
        }

        [Test]
        public void AScenario_IsTheSameForTheSameSeed_AndDifferentForAnother()
        {
            ScenarioTemplate hikers = Templates()[0];
            LocationProfile field = Profile("field");
            string one = Json.Write(ScenarioBuilder.Build(hikers, field, 7)), again = Json.Write(ScenarioBuilder.Build(hikers, field, 7)), other = Json.Write(ScenarioBuilder.Build(hikers, field, 8));
            Assert.AreEqual(one, again);
            Assert.AreNotEqual(one, other);
            ActivityDefinition a = ActivityDefinition.Parse(one);
            Assert.AreEqual("scenario", a.Type);
            Assert.AreEqual("s01-missing-hikers.field.7", a.Id);
            Assert.AreEqual("field", a.Setup.Place);
            Assert.AreEqual(5, a.Setup.Objects.FindAll(o => o.Type == "person").Count);
            // The people keep their distance from each other and from the start, on open ground.
            List<ActivityObject> people = a.Setup.Objects.FindAll(o => o.Type == "person");
            for (int i = 0; i < people.Count; i++)
            {
                Assert.IsTrue(field.Open(people[i].X, people[i].Z));
                Assert.That(Math.Sqrt(people[i].X * people[i].X + people[i].Z * people[i].Z), Is.GreaterThan(9.9));
                for (int k = i + 1; k < people.Count; k++)
                    Assert.That(Math.Sqrt(Math.Pow(people[i].X - people[k].X, 2) + Math.Pow(people[i].Z - people[k].Z, 2)), Is.GreaterThan(14.9));
            }
            // In the hall the same scenario is smaller and flown under the roof.
            ActivityDefinition hall = ActivityDefinition.Parse(Json.Write(ScenarioBuilder.Build(hikers, Profile("hangar"), 7)));
            Dictionary<string, object> where = Json.Obj(hall.Raw, "scenario");
            Assert.That(Json.Num(where, "height", 0), Is.LessThan(13));
            Assert.That(Json.Num(where, "radius", 0), Is.LessThan(30));
            // Night is asked of the simulator, and the finds need the thermal view.
            ActivityDefinition night = ActivityDefinition.Parse(Json.Write(ScenarioBuilder.Build(Templates()[1], field, 1)));
            Assert.IsTrue(night.Setup.Night);
            Assert.IsTrue(Json.Flag(night.Criteria[0].Params, "thermal"));
        }

        [Test]
        public void EveryTextOfAScenario_IsInTheLanguageSheets()
        {
            var have = new HashSet<string>();
            foreach (string file in System.IO.Directory.GetFiles("Assets/_Project/Localization/Text", "*.tsv"))
                foreach (string line in System.IO.File.ReadAllLines(file))
                    if (!line.StartsWith("#") && line.Contains("\t")) have.Add(line.Split('\t')[0]);
            var missing = new HashSet<string>();
            foreach (ScenarioTemplate t in Templates())
                foreach (string place in new[] { "field", "hangar" })
                {
                    ActivityDefinition a = ActivityDefinition.Parse(Json.Write(ScenarioBuilder.Build(t, Profile(place), 1)));
                    if (!have.Contains(a.Title)) missing.Add(a.Title);
                    if (!have.Contains(a.Briefing)) missing.Add(a.Briefing);
                    foreach (Criterion c in a.Criteria)
                    {
                        if (!have.Contains(c.Label)) missing.Add(c.Label);
                        if (!string.IsNullOrEmpty(c.Tip) && !have.Contains(c.Tip)) missing.Add(c.Tip);
                    }
                }
            Assert.AreEqual(0, missing.Count, string.Join("\n", missing));
        }

        [Test]
        public void ATeachersScenario_IsScoredOnWhatIsOnItsMap_AndComesBackIntoTheEditorUnchanged()
        {
            var d = new ScenarioDraft { Title = "Өрт пен адамдар", Briefing = "Find them.", Place = "field", Height = 20, TimeLimit = 240 };
            Assert.Throws<InvalidOperationException>(() => d.ToActivity(), "nothing on the map");
            d.Objects.Add(ScenarioDraft.New("person", 10, 30));
            d.Objects.Add(ScenarioDraft.New("person", -12, 44));
            d.Objects[1].Pose = "lie";
            d.Objects.Add(ScenarioDraft.New("fire", 30, 40));
            d.Objects.Add(ScenarioDraft.New("zone:danger", 30, 40));
            d.Objects.Add(ScenarioDraft.New("zone:nofly", -30, 20));
            d.Objects.Add(ScenarioDraft.New("defect", 5, 60));
            d.Objects.Add(ScenarioDraft.New("checkpoint", 0, 15));
            d.Objects.Add(ScenarioDraft.New("checkpoint", 20, 15));
            DraftObject walker = ScenarioDraft.New("person", -20, 60);
            walker.Moves = true;
            walker.ToX = 20;
            walker.ToZ = 60;
            d.Objects.Add(walker);
            d.Objects.Add(ScenarioDraft.New("zone:survey", 0, 80));
            d.Wind = 4;

            ActivityDefinition a = ActivityDefinition.Parse(Json.Write(d.ToActivity()));
            Assert.AreEqual("scenario", a.Type);
            StringAssert.StartsWith("t-", a.Id);
            Assert.AreEqual(a.Id, ScenarioDraft.MakeId(d.Title), "the id comes from the name, whatever its alphabet");
            Assert.AreEqual(4.0, a.Setup.Weather["wind"]);
            var lines = new Dictionary<string, Criterion>();
            foreach (Criterion c in a.Criteria) lines[c.Id] = c;
            Assert.AreEqual(2, Json.Arr(lines["found"].Params, "targets").Count, "the two who stand still; the walker is filmed, not found");
            Assert.IsTrue(lines["found"].Required);
            Assert.AreEqual("time_in_frame", lines["framed1"].Metric);
            Assert.AreEqual(1, Json.Arr(lines["seats"].Params, "targets").Count);
            Assert.AreEqual("photo", Json.Str(lines["photos"].Params, "event"));
            Assert.AreEqual(2, Json.Arr(lines["route"].Params, "points").Count);
            Assert.AreEqual(2, Json.Arr(lines["zones"].Params, "zones").Count, "the danger ring and the no-fly volume");
            Assert.IsTrue(lines.ContainsKey("covered10"));
            Assert.IsFalse(lines.ContainsKey("delivered"), "a pad scores only with the delivery drone");
            Assert.AreEqual("duration", a.Criteria[a.Criteria.Count - 1].Metric);

            // Into the editor again and out: the same scenario.
            ScenarioDraft again = ScenarioDraft.FromActivity(a);
            Assert.AreEqual(d.Objects.Count, again.Objects.Count);
            Assert.AreEqual("lie", again.Objects[1].Pose);
            Assert.IsTrue(again.Objects[8].Moves);
            Assert.AreEqual(20, again.Objects[8].ToX);
            Assert.AreEqual(Json.Write(d.ToActivity()), Json.Write(again.ToActivity()));

            // A ready scenario laid out on a place can be taken into the editor and changed.
            ScenarioDraft ready = ScenarioDraft.FromActivity(ActivityDefinition.Parse(Json.Write(ScenarioBuilder.Build(Templates()[0], Profile("field"), 2))));
            Assert.AreEqual(6, ready.Objects.Count, "five people and the search area");
            ready.Id = "";
            ready.Title = "My search";
            ActivityDefinition mine = ActivityDefinition.Parse(Json.Write(ready.ToActivity(Profile("field"))));
            Assert.AreEqual(5, Json.Arr(mine.Criteria[0].Params, "targets").Count);
            Assert.AreEqual(0, ready.Problems(Profile("field")).Count);
            ready.Objects.Add(ScenarioDraft.New("person", 1000, 1000));
            Assert.AreEqual(1, ready.Problems(Profile("field")).Count, "outside the place");

            // Delivery: pads count with the delivery drone, and there is a load for each.
            var parcel = new ScenarioDraft { Title = "Kits", Drone = "edu-delivery" };
            parcel.Objects.Add(ScenarioDraft.New("pad", 10, 30));
            parcel.Objects.Add(ScenarioDraft.New("pad", 30, 30));
            ActivityDefinition p = ActivityDefinition.Parse(Json.Write(parcel.ToActivity()));
            Assert.AreEqual("drops_near", p.Criteria[0].Metric);
            Assert.AreEqual(2, p.Setup.Payloads);
        }

        [Test]
        public void AProgrammingTask_IsLaidOutFromItsSeed_AndItsTextsAreInTheSheets()
        {
            var have = new HashSet<string>();
            foreach (string file in System.IO.Directory.GetFiles("Assets/_Project/Localization/Text", "*.tsv"))
                foreach (string line in System.IO.File.ReadAllLines(file))
                    if (!line.StartsWith("#") && line.Contains("\t")) have.Add(line.Split('\t')[0]);
            var missing = new HashSet<string>();
            foreach (int number in ProgramTasks.Numbers)
            {
                var different = new HashSet<string>();
                for (int seed = 1; seed <= 6; seed++)
                {
                    string json = Json.Write(ProgramTasks.Build(number, seed));
                    Assert.AreEqual(json, Json.Write(ProgramTasks.Build(number, seed)), "the same seed, the same task");
                    ActivityDefinition a = ActivityDefinition.Parse(json);
                    Assert.AreEqual("program", a.Type);
                    Assert.AreEqual(ProgramTasks.IdOf(number, seed), a.Id);
                    Assert.IsTrue(ProgramTasks.TryParseId(a.Id, out int n, out int s) && n == number && s == seed);
                    different.Add(Json.Write(a.Raw["rubric"]));
                    if (!have.Contains(a.Title)) missing.Add(a.Title);
                    if (!have.Contains(a.Briefing)) missing.Add(a.Briefing);
                    foreach (Criterion c in a.Criteria)
                    {
                        if (!have.Contains(c.Label)) missing.Add(c.Label);
                        if (!string.IsNullOrEmpty(c.Tip) && !have.Contains(c.Tip)) missing.Add(c.Tip);
                    }
                }
                // The first two are the same every time (a hover, a square); the others change with the seed.
                if (number > 2) Assert.That(different.Count, Is.GreaterThan(2), "task " + number + " hardly changes with the seed");
            }
            Assert.AreEqual(0, missing.Count, string.Join("\n", missing));
            Assert.IsFalse(ProgramTasks.TryParseId("p99.1", out _, out _));
            Assert.IsFalse(ProgramTasks.TryParseId("s01-missing-hikers.field.1", out _, out _));

            // What Studio notes about a program, and what counts as saying the battery.
            CollectionAssert.Contains(ProgramTasks.Notes("drone.takeoff(2)\nfor i in range(4):\n    drone.forward(5)\n"), ProgramTasks.UsesLoop);
            CollectionAssert.Contains(ProgramTasks.Notes("while drone.height < 3:\n    drone.up(0.5)\n"), ProgramTasks.UsesLoop);
            CollectionAssert.DoesNotContain(ProgramTasks.Notes("# for i in range(4):\ndrone.forward(5)\nprint('for ever')\n"), ProgramTasks.UsesLoop);
            Assert.IsTrue(ProgramTasks.SaysBattery("battery 97.4", 98.9));
            Assert.IsTrue(ProgramTasks.SaysBattery("Батарея: 99%", 98.9));
            Assert.IsFalse(ProgramTasks.SaysBattery("height 2.0 m", 98.9));
            Assert.IsFalse(ProgramTasks.SaysBattery("nothing to say", 98.9));
        }

        [Test]
        public void EveryScenarioMeasurement_IsKnown_AndAnEmptyFlightGivesNoCredit()
        {
            var empty = new FlightRecording();
            foreach (string metric in new[] { "finds", "false_reports", "drops_near", "time_in_frame", "area_covered", "inside_zones", "standoff_error", "line_covered", "checkpoints_on_time" })
            {
                Assert.IsTrue(Metrics.Known(metric), metric);
                double v = Metrics.Measure(metric, new Dictionary<string, object>(), empty);
                Assert.IsTrue(double.IsNaN(v) || v == 0, metric + " gave " + v);
            }
        }
    }
}
