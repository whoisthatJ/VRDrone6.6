using System;
using System.Collections.Generic;
using Ushqyr.Flight;

namespace Ushqyr.Edu
{
    /// <summary>One point of a route, in the program's axes (D74): x metres ahead of the start, y to the right, z above it.</summary>
    public sealed class RoutePoint
    {
        public double X, Y, Z = 5;
        /// <summary>Speed towards the point, m/s; 0 is the drone's usual speed.</summary>
        public double Speed;
        /// <summary>Seconds to stay at the point.</summary>
        public double Hold;
        /// <summary>"" (fly on), "photo", "drop" or "land".</summary>
        public string Action = "";
    }

    /// <summary>
    /// A route planned on the map (EDU_PLAN §8): the points the drone flies through after take-off, with a height, a
    /// speed, a wait and an action at each. It is written and read as JSON, becomes the autopilot's waypoints in a
    /// place, and can be read back from them. Numbers are kept to a tenth of a metre, so a route that went to the
    /// drone comes back as it was sent.
    /// </summary>
    public sealed class RoutePlan
    {
        public const int MostPoints = 60;
        public const double LowestZ = 1, HighestZ = 60, FastestSpeed = 10, LongestHold = 60, Reach = 150;
        public static readonly string[] Actions = { "", "photo", "drop", "land" };

        public readonly List<RoutePoint> Points = new List<RoutePoint>();

        private static double R1(double v) => Math.Round(v * 10) / 10;

        /// <summary>Reads <c>{"points": [{"x", "y", "z", "speed", "hold", "action"}, …]}</c>; a fault is said in words.</summary>
        public static RoutePlan Parse(Dictionary<string, object> o)
        {
            var plan = new RoutePlan();
            List<object> points = o != null ? Json.Arr(o, "points") : null;
            if (points == null || points.Count == 0) throw new FormatException("a route needs at least one point");
            if (points.Count > MostPoints) throw new FormatException("a route has at most " + MostPoints + " points");
            for (int i = 0; i < points.Count; i++)
            {
                if (!(points[i] is Dictionary<string, object> p)) throw new FormatException("point " + (i + 1) + " is not an object");
                var point = new RoutePoint
                {
                    X = R1(Json.Num(p, "x", 0)), Y = R1(Json.Num(p, "y", 0)), Z = R1(Json.Num(p, "z", 5)),
                    Speed = R1(Json.Num(p, "speed", 0)), Hold = R1(Json.Num(p, "hold", 0)), Action = Json.Str(p, "action", ""),
                };
                string where = "point " + (i + 1);
                if (double.IsNaN(point.X + point.Y + point.Z + point.Speed + point.Hold)) throw new FormatException(where + ": a number is missing");
                if (Math.Abs(point.X) > Reach || Math.Abs(point.Y) > Reach) throw new FormatException(where + " is more than " + Reach + " m from the start");
                if (point.Z < LowestZ || point.Z > HighestZ) throw new FormatException(where + ": the height must be between " + LowestZ + " and " + HighestZ + " m");
                if (point.Speed < 0 || point.Speed > FastestSpeed) throw new FormatException(where + ": the speed must be between 0 and " + FastestSpeed + " m/s");
                if (point.Hold < 0 || point.Hold > LongestHold) throw new FormatException(where + ": the wait must be between 0 and " + LongestHold + " s");
                if (Array.IndexOf(Actions, point.Action) < 0) throw new FormatException(where + ": the action must be photo, drop, land or nothing");
                if (point.Action == "land" && i != points.Count - 1) throw new FormatException(where + ": only the last point can be a landing");
                plan.Points.Add(point);
            }
            return plan;
        }

        public Dictionary<string, object> ToJson()
        {
            var points = new List<object>();
            foreach (RoutePoint p in Points)
                points.Add(new Dictionary<string, object> { ["x"] = p.X, ["y"] = p.Y, ["z"] = p.Z, ["speed"] = p.Speed, ["hold"] = p.Hold, ["action"] = p.Action });
            return new Dictionary<string, object> { ["points"] = points };
        }

        /// <summary>The route as the autopilot flies it, in the world, for an activity that sits at <paramref name="frame"/>.</summary>
        public List<Waypoint> ToWaypoints(FlightFrame frame)
        {
            var list = new List<Waypoint>();
            foreach (RoutePoint p in Points)
            {
                frame.ToWorld((float)p.Y, (float)p.Z, (float)p.X, out float x, out float y, out float z);
                list.Add(new Waypoint
                {
                    Position = new Vec3(x, y, z), Speed = (float)p.Speed, HoldSeconds = (float)p.Hold, HeadingDeg = float.NaN,
                    Action = p.Action == "photo" ? WaypointAction.Photo : p.Action == "drop" ? WaypointAction.Drop : p.Action == "land" ? WaypointAction.Land : WaypointAction.None,
                });
            }
            return list;
        }

        /// <summary>The route the drone holds, read back from its waypoints.</summary>
        public static RoutePlan FromWaypoints(IReadOnlyList<Waypoint> waypoints, FlightFrame frame)
        {
            var plan = new RoutePlan();
            if (waypoints == null) return plan;
            foreach (Waypoint w in waypoints)
            {
                frame.ToLocal(w.Position.x, w.Position.y, w.Position.z, out float right, out float up, out float ahead);
                plan.Points.Add(new RoutePoint
                {
                    X = R1(ahead), Y = R1(right), Z = R1(up), Speed = R1(w.Speed), Hold = R1(w.HoldSeconds),
                    Action = w.Action == WaypointAction.Photo ? "photo" : w.Action == WaypointAction.Drop ? "drop" : w.Action == WaypointAction.Land ? "land" : "",
                });
            }
            return plan;
        }

        public bool SameAs(RoutePlan other)
        {
            if (other == null || other.Points.Count != Points.Count) return false;
            for (int i = 0; i < Points.Count; i++)
            {
                RoutePoint a = Points[i], b = other.Points[i];
                if (a.X != b.X || a.Y != b.Y || a.Z != b.Z || a.Speed != b.Speed || a.Hold != b.Hold || a.Action != b.Action) return false;
            }
            return true;
        }

        /// <summary>
        /// The points of a survey: strips across an area that begins at (x, y), is <paramref name="ahead"/> metres long
        /// and <paramref name="across"/> metres wide to the right, flown there and back <paramref name="spacing"/> apart.
        /// </summary>
        public static List<RoutePoint> Survey(double x, double y, double ahead, double across, double spacing, double z)
        {
            var points = new List<RoutePoint>();
            if (ahead <= 0 || across < 0 || spacing <= 0) return points;
            int strips = (int)Math.Floor(across / spacing + 1e-6) + 1;
            for (int i = 0; i < strips && points.Count + 2 <= MostPoints; i++)
            {
                double side = y + i * spacing;
                bool out_ = i % 2 == 0;
                points.Add(new RoutePoint { X = R1(out_ ? x : x + ahead), Y = R1(side), Z = R1(z) });
                points.Add(new RoutePoint { X = R1(out_ ? x + ahead : x), Y = R1(side), Z = R1(z) });
            }
            return points;
        }

        /// <summary>The way over the ground: from the start through every point.</summary>
        public double Length()
        {
            double length = 0, x = 0, y = 0;
            foreach (RoutePoint p in Points)
            {
                length += Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y));
                x = p.X;
                y = p.Y;
            }
            return length;
        }

        /// <summary>
        /// The legs that pass through a closed circle (each zone is x ahead, y right, radius). Leg 0 is from the start
        /// to the first point; the leg after the last point is the way home, unless the route ends with a landing.
        /// </summary>
        public List<int> LegsThrough(IList<double[]> zones)
        {
            var legs = new List<int>();
            if (zones == null || zones.Count == 0) return legs;
            double x = 0, y = 0;
            bool landsThere = Points.Count > 0 && Points[Points.Count - 1].Action == "land";
            int count = Points.Count + (landsThere ? 0 : 1);
            for (int i = 0; i < count; i++)
            {
                double tx = i < Points.Count ? Points[i].X : 0, ty = i < Points.Count ? Points[i].Y : 0;
                foreach (double[] zone in zones)
                    if (FromSegment(zone[0], zone[1], x, y, tx, ty) < zone[2])
                    {
                        legs.Add(i);
                        break;
                    }
                x = tx;
                y = ty;
            }
            return legs;
        }

        private static double FromSegment(double px, double py, double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            double k = len2 > 0 ? Math.Max(0, Math.Min(1, ((px - ax) * dx + (py - ay) * dy) / len2)) : 0;
            double cx = ax + dx * k - px, cy = ay + dy * k - py;
            return Math.Sqrt(cx * cx + cy * cy);
        }
    }
}
