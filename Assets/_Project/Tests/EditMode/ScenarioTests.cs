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
