using System;
using System.Collections.Generic;
using NUnit.Framework;
using Ushqyr.Edu;
using Ushqyr.Flight;

namespace Ushqyr.Tests
{
    /// <summary>A route planned on the map (EDU_PLAN §8): what is sent to the drone comes back as it was sent.</summary>
    public class RouteTests
    {
        private static RoutePlan Plan(string json) => RoutePlan.Parse(Json.ParseObject(json));

        [Test]
        public void ARoute_ComesBackFromTheDrone_AsItWasSent()
        {
            RoutePlan plan = Plan("{\"points\":[{\"x\":12.34,\"y\":-3,\"z\":5},{\"x\":20,\"y\":7.5,\"z\":8,\"speed\":2.5,\"hold\":3,\"action\":\"photo\"},"
                                  + "{\"x\":25,\"y\":0,\"z\":4,\"action\":\"drop\"},{\"x\":-40.1,\"y\":-60.7,\"z\":12},{\"x\":1,\"y\":1,\"z\":3,\"action\":\"land\"}]}");
            Assert.AreEqual(5, plan.Points.Count);
            Assert.AreEqual(12.3, plan.Points[0].X, 1e-9, "kept to a tenth of a metre");
            foreach (FlightFrame frame in new[] { FlightFrame.Identity, new FlightFrame { X = 31.7f, Y = 2.4f, Z = -58.2f, HeadingDeg = 137f }, new FlightFrame { X = -120f, Y = 0f, Z = 96f, HeadingDeg = 271.5f } })
            {
                List<Waypoint> sent = plan.ToWaypoints(frame);
                Assert.AreEqual(WaypointAction.Photo, sent[1].Action);
                Assert.AreEqual(WaypointAction.Land, sent[4].Action);
                Assert.AreEqual(frame.Y + 5f, sent[0].Position.y, 1e-4, "heights are above the start");
                RoutePlan back = RoutePlan.FromWaypoints(sent, frame);
                Assert.IsTrue(plan.SameAs(back), "the route read back differs at " + frame);
                Assert.AreEqual(Json.Write(plan.ToJson()), Json.Write(back.ToJson()));
            }
            // Ahead is the frame's +Z, right its +X.
            List<Waypoint> plain = plan.ToWaypoints(FlightFrame.Identity);
            Assert.AreEqual(12.3f, plain[0].Position.z, 1e-4);
            Assert.AreEqual(-3f, plain[0].Position.x, 1e-4);
        }

        [Test]
        public void ARoute_ThatCannotBeFlown_IsRefusedInWords()
        {
            Assert.Throws<FormatException>(() => Plan("{\"points\":[]}"));
            Assert.Throws<FormatException>(() => Plan("{\"points\":[{\"x\":1,\"y\":1,\"z\":0.2}]}"), "too low");
            Assert.Throws<FormatException>(() => Plan("{\"points\":[{\"x\":1,\"y\":1,\"z\":5,\"action\":\"land\"},{\"x\":2,\"y\":1,\"z\":5}]}"), "a landing in the middle");
            Assert.Throws<FormatException>(() => Plan("{\"points\":[{\"x\":400,\"y\":1,\"z\":5}]}"), "out of reach");
            Assert.Throws<FormatException>(() => Plan("{\"points\":[{\"x\":1,\"y\":1,\"z\":5,\"action\":\"loop\"}]}"));
            var many = new List<object>();
            for (int i = 0; i <= RoutePlan.MostPoints; i++) many.Add(new Dictionary<string, object> { ["x"] = (double)i, ["y"] = 0.0, ["z"] = 5.0 });
            Assert.Throws<FormatException>(() => RoutePlan.Parse(new Dictionary<string, object> { ["points"] = many }));
        }

        [Test]
        public void ASurvey_IsStripsThereAndBack()
        {
            List<RoutePoint> grid = RoutePlan.Survey(10, -5, 20, 10, 5, 8);
            Assert.AreEqual(6, grid.Count, "three strips");
            double[][] expected = { new[] { 10.0, -5 }, new[] { 30.0, -5 }, new[] { 30.0, 0 }, new[] { 10.0, 0 }, new[] { 10.0, 5 }, new[] { 30.0, 5 } };
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(expected[i][0], grid[i].X, 1e-9);
                Assert.AreEqual(expected[i][1], grid[i].Y, 1e-9);
                Assert.AreEqual(8, grid[i].Z, 1e-9);
            }
            Assert.AreEqual(0, RoutePlan.Survey(0, 0, 20, 10, 0, 5).Count);
            Assert.LessOrEqual(RoutePlan.Survey(0, 0, 100, 100, 0.5, 5).Count, RoutePlan.MostPoints);
            var plan = new RoutePlan();
            plan.Points.AddRange(grid);
            Assert.AreEqual(Math.Sqrt(125) + 20 + 5 + 20 + 5 + 20, plan.Length(), 1e-6);
        }

        [Test]
        public void TheRouteTask_CanBeFlownRoundTheClosedZone_AndNotStraightThroughTheNumbers()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                ActivityDefinition task = ActivityDefinition.Parse(Json.Write(ProgramTasks.Build(5, seed)));
                RoutePlan round = ProgramTasks.RouteFor(task, false, out List<double[]> closed);
                RoutePlan numbered = ProgramTasks.RouteFor(task, true, out _);
                Assert.AreEqual(1, closed.Count);
                Assert.AreEqual(5, round.Points.Count);
                Assert.AreEqual(0, round.LegsThrough(closed).Count, "seed " + seed + ": the way round passes through the zone");
                Assert.Greater(numbered.LegsThrough(closed).Count, 0, "seed " + seed + ": flying the numbers in order is clear of the zone");
                // Every checkpoint is well outside the zone, so reaching it is not a breach.
                foreach (RoutePoint p in round.Points)
                    Assert.Greater(Math.Sqrt((p.X - closed[0][0]) * (p.X - closed[0][0]) + (p.Y - closed[0][1]) * (p.Y - closed[0][1])), closed[0][2] + 4);
                // The way round keeps a metre and a half of air between the drone and the zone.
                var wider = new List<double[]> { new[] { closed[0][0], closed[0][1], closed[0][2] + 1.5 } };
                Assert.AreEqual(0, round.LegsThrough(wider).Count, "seed " + seed + ": the way round shaves the zone");
            }
        }
    }
}
