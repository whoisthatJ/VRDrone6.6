using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ushqyr.Edu
{
    /// <summary>
    /// What a drone's camera has in its picture, from where the drone is, where its nose points and how the camera is
    /// tilted and zoomed. The game shows the pilot "found" with this and the grade is computed with this, so the two
    /// never disagree.
    /// </summary>
    public static class CameraSight
    {
        /// <summary>
        /// Something counts as "in the picture" within this many degrees of the camera's axis at zoom 1: about half
        /// the height of the picture. Zooming in narrows it.
        /// </summary>
        public const double HalfAngle = 20;

        /// <summary>
        /// The angle in degrees between the camera's axis and the direction to the target, and the distance to it.
        /// Heading 0 is +Z and grows clockwise from above; tilt is negative looking down.
        /// </summary>
        public static double OffAxis(double x, double y, double z, double headingDeg, double tiltDeg, double tx, double ty, double tz, out double distance)
        {
            double dx = tx - x, dy = ty - y, dz = tz - z;
            distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (distance < 1e-6) return 0;
            double h = headingDeg * Math.PI / 180.0, t = tiltDeg * Math.PI / 180.0;
            double ax = Math.Sin(h) * Math.Cos(t), ay = Math.Sin(t), az = Math.Cos(h) * Math.Cos(t);
            double cos = (dx * ax + dy * ay + dz * az) / distance;
            return Math.Acos(cos < -1 ? -1 : cos > 1 ? 1 : cos) * 180.0 / Math.PI;
        }

        /// <summary>True when the target is in the picture: near enough to the axis for the zoom, and between the two distances.</summary>
        public static bool Sees(double x, double y, double z, double headingDeg, double tiltDeg, double zoom, double tx, double ty, double tz,
            double halfAngle, double minRange, double maxRange, out double offAxis)
        {
            offAxis = OffAxis(x, y, z, headingDeg, tiltDeg, tx, ty, tz, out double distance);
            return distance >= minRange && distance <= maxRange && offAxis <= halfAngle / (zoom < 1 ? 1 : zoom);
        }
    }

    /// <summary>Something that moves along a line of points at a steady speed: a walker, a vehicle, the subject of a film shot.</summary>
    public static class MovingPath
    {
        /// <summary>
        /// Where the mover is <paramref name="t"/> seconds after it set off. At the end it turns back and walks the
        /// line the other way (<paramref name="loop"/>), or stays there.
        /// </summary>
        public static void At(IReadOnlyList<double[]> points, double speed, double t, bool loop, out double x, out double y, out double z, out double headingDeg)
        {
            x = y = z = headingDeg = 0;
            if (points == null || points.Count == 0) return;
            x = points[0][0];
            y = points[0][1];
            z = points[0][2];
            if (points.Count == 1 || speed <= 0) return;
            double total = 0;
            var legs = new double[points.Count - 1];
            for (int i = 1; i < points.Count; i++)
            {
                double ax = points[i][0] - points[i - 1][0], ay = points[i][1] - points[i - 1][1], az = points[i][2] - points[i - 1][2];
                total += legs[i - 1] = Math.Sqrt(ax * ax + ay * ay + az * az);
            }
            if (total <= 0) return;
            double along = Math.Max(0, t) * speed;
            bool back = false;
            if (loop)
            {
                along %= 2 * total;
                if (along > total)
                {
                    along = 2 * total - along;
                    back = true;
                }
            }
            else if (along > total) along = total;
            for (int i = 0; i < legs.Length; i++)
            {
                if (along > legs[i] && i < legs.Length - 1)
                {
                    along -= legs[i];
                    continue;
                }
                double k = legs[i] > 0 ? Math.Min(1, along / legs[i]) : 0;
                double[] a = points[i], b = points[i + 1];
                x = a[0] + (b[0] - a[0]) * k;
                y = a[1] + (b[1] - a[1]) * k;
                z = a[2] + (b[2] - a[2]) * k;
                headingDeg = Math.Atan2(b[0] - a[0], b[2] - a[2]) * 180.0 / Math.PI + (back ? 180 : 0);
                return;
            }
        }
    }

    /// <summary>
    /// The measurements of scenarios (EDU_PLAN §7): people found, photographs that show what they should, loads set
    /// down where they are needed, a subject kept in the picture, ground covered, time spent where it is not safe, a
    /// line followed at a distance, a route flown on schedule. Like every other measurement they read the recording
    /// and nothing else.
    /// </summary>
    public static partial class Metrics
    {
        /// <summary>The event the pilot leaves by marking a find; its data is a photo's: "x;y;z;heading;tilt;zoom".</summary>
        public const string MarkEvent = "mark";

        private static List<double[]> Points(Dictionary<string, object> p, string name, int least)
        {
            var list = new List<double[]>();
            List<object> raw = Json.Arr(p, name);
            if (raw == null) return list;
            foreach (object o in raw)
            {
                if (!(o is List<object> row) || row.Count < least) continue;
                var point = new double[row.Count];
                bool numbers = true;
                for (int i = 0; i < row.Count; i++)
                {
                    if (row[i] is double v) point[i] = v;
                    else numbers = false;
                }
                if (numbers) list.Add(point);
            }
            return list;
        }

        private static bool Numbers(string data, int least, out double[] values)
        {
            string[] parts = (data ?? "").Split(';');
            values = new double[parts.Length];
            if (parts.Length < least) return false;
            for (int i = 0; i < parts.Length; i++)
                if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i])) return false;
            return true;
        }

        /// <summary>Was the thermal view on at this moment of the flight?</summary>
        private static bool ThermalAt(FlightRecording f, double t)
        {
            bool on = false;
            foreach (FlightEvent e in f.Events)
                if (e.Type == "thermal" && e.T <= t + 1e-3) on = e.Data == "on";
            return on;
        }

        /// <summary>
        /// Goes through the pilot's reports ("mark" events, or "photo" with <c>event</c>) in the order they were made.
        /// A report finds the target nearest the middle of its picture among those it shows and that nobody has
        /// reported yet; a report that shows no target at all is a false one. Parameters: <c>targets</c>
        /// [[x, y, z], …], <c>range</c> and <c>min_range</c> (metres), <c>half_angle</c> (degrees at zoom 1),
        /// <c>thermal</c> (true: only a report made with the thermal view on can show anything).
        /// </summary>
        private static void Reports(Dictionary<string, object> p, FlightRecording f, out int found, out int falseReports)
        {
            found = falseReports = 0;
            List<double[]> targets = Points(p, "targets", 3);
            string type = Json.Str(p, "event", MarkEvent);
            double range = Json.Num(p, "range", 80), minRange = Json.Num(p, "min_range", 0), half = Json.Num(p, "half_angle", CameraSight.HalfAngle);
            bool thermal = Json.Flag(p, "thermal");
            var done = new bool[targets.Count];
            foreach (FlightEvent e in f.Events)
            {
                if (e.Type != type || !Numbers(e.Data, 6, out double[] v)) continue;
                int best = -1;
                double bestOff = double.MaxValue;
                bool any = false;
                if (!thermal || ThermalAt(f, e.T))
                    for (int i = 0; i < targets.Count; i++)
                    {
                        double[] t = targets[i];
                        if (!CameraSight.Sees(v[0], v[1], v[2], v[3], v[4], v[5], t[0], t[1], t[2], half, minRange, range, out double off)) continue;
                        any = true;
                        if (done[i] || off >= bestOff) continue;
                        best = i;
                        bestOff = off;
                    }
                if (!any) falseReports++;
                if (best < 0) continue;
                done[best] = true;
                found++;
            }
        }

        /// <summary>How many of the targets the pilot reported (see <see cref="Reports"/>).</summary>
        private static double Finds(Dictionary<string, object> p, FlightRecording f)
        {
            Reports(p, f, out int found, out _);
            return found;
        }

        /// <summary>How many of the pilot's reports showed none of the targets.</summary>
        private static double FalseReports(Dictionary<string, object> p, FlightRecording f)
        {
            Reports(p, f, out _, out int falseReports);
            return falseReports;
        }

        /// <summary>
        /// How many of the <c>points</c> [[x, z], …] had a load come to rest within <c>radius</c> metres of them
        /// ("payload_landed" events). One load serves one point, the nearest it is in reach of.
        /// </summary>
        private static double DropsNear(Dictionary<string, object> p, FlightRecording f)
        {
            List<double[]> points = Points(p, "points", 2);
            double radius = Json.Num(p, "radius", 3);
            var served = new bool[points.Count];
            int n = 0;
            foreach (FlightEvent e in f.Events)
            {
                if (e.Type != "payload_landed" || !Numbers(e.Data, 3, out double[] v)) continue;
                int best = -1;
                double bestD = radius;
                for (int i = 0; i < points.Count; i++)
                {
                    double d = Math.Sqrt(Sq(v[0] - points[i][0]) + Sq(v[2] - points[i][1]));
                    if (served[i] || d > bestD) continue;
                    best = i;
                    bestD = d;
                }
                if (best < 0) continue;
                served[best] = true;
                n++;
            }
            return n;
        }

        /// <summary>The camera's tilt and zoom through the flight, from the "gimbal" events: (time, tilt, zoom), in order.</summary>
        private static List<double[]> GimbalTrack(FlightRecording f)
        {
            var track = new List<double[]>();
            foreach (FlightEvent e in f.Events)
                if (e.Type == ReplayPlayback.GimbalEvent && Numbers(e.Data, 2, out double[] v)) track.Add(new[] { e.T, v[0], v[1] < 1 ? 1 : v[1] });
            track.Sort((a, b) => a[0].CompareTo(b[0]));
            return track;
        }

        /// <summary>
        /// The share (percent) of the time in the air with a moving subject in the picture. The subject walks
        /// <c>path</c> [[x, y, z], …] at <c>speed</c> from <c>start</c> seconds into the flight, there and back with
        /// <c>loop</c>. In the picture means within <c>half_angle</c> of the camera's axis (narrower when zoomed) and
        /// between <c>min_range</c> and <c>range</c> metres away.
        /// </summary>
        private static double TimeInFrame(Dictionary<string, object> p, FlightRecording f)
        {
            List<double[]> path = Points(p, "path", 3);
            if (path.Count == 0 || f.Samples.Count == 0) return double.NaN;
            double ground = Ground(p), speed = Json.Num(p, "speed", 1), start = Json.Num(p, "start", 0);
            double range = Json.Num(p, "range", 60), minRange = Json.Num(p, "min_range", 0), half = Json.Num(p, "half_angle", CameraSight.HalfAngle);
            bool loop = Json.Flag(p, "loop");
            List<double[]> gimbal = GimbalTrack(f);
            int g = -1, n = 0, inside = 0;
            double t0 = f.Samples[0].T;
            foreach (FlightSample s in f.Samples)
            {
                while (g + 1 < gimbal.Count && gimbal[g + 1][0] <= s.T + 1e-3) g++;
                if (!InWindow(s, p, f) || !InAir(s, ground)) continue;
                n++;
                MovingPath.At(path, speed, s.T - t0 - start, loop, out double x, out double y, out double z, out _);
                double tilt = g >= 0 ? gimbal[g][1] : 0, zoom = g >= 0 ? gimbal[g][2] : 1;
                if (CameraSight.Sees(s.X, s.Y, s.Z, s.Heading, tilt, zoom, x, y, z, half, minRange, range, out _)) inside++;
            }
            return n > 0 ? 100.0 * inside / n : double.NaN;
        }

        /// <summary>
        /// The share (percent) of an area flown over as a survey asks: the rectangle of <c>width</c> by <c>depth</c>
        /// metres centred on (<c>x</c>, <c>z</c>) and turned by <c>heading</c> is cut into cells of <c>cell</c>
        /// metres; a cell is covered once the drone has been over it, between <c>low</c> and <c>high</c> metres up,
        /// with the cell inside the strip its camera sees straight down (half as wide as the height times the tangent
        /// of <c>half_angle</c>).
        /// </summary>
        private static double AreaCovered(Dictionary<string, object> p, FlightRecording f)
        {
            double ground = Ground(p), cx = Json.Num(p, "x", 0), cz = Json.Num(p, "z", 0), width = Json.Num(p, "width", 20), depth = Json.Num(p, "depth", 20);
            double cell = Math.Max(0.5, Json.Num(p, "cell", 5)), low = Json.Num(p, "low", 0), high = Json.Num(p, "high", double.PositiveInfinity);
            double tan = Math.Tan(Json.Num(p, "half_angle", 30) * Math.PI / 180.0), h = Json.Num(p, "heading", 0) * Math.PI / 180.0;
            int nx = Math.Max(1, (int)Math.Round(width / cell)), nz = Math.Max(1, (int)Math.Round(depth / cell));
            if (nx * nz > 40000) return double.NaN;
            var seen = new bool[nx, nz];
            double sx = width / nx, sz = depth / nz, cos = Math.Cos(h), sin = Math.Sin(h);
            int count = 0;
            for (int k = 0; k < f.Samples.Count; k += 5) // twenty looks a second are plenty
            {
                FlightSample s = f.Samples[k];
                double up = s.Y - ground;
                if (!InWindow(s, p, f) || !InAir(s, ground) || up < low || up > high) continue;
                // The drone in the rectangle's own axes.
                double dx = s.X - cx, dz = s.Z - cz, lx = dx * cos - dz * sin, lz = dx * sin + dz * cos, reach = up * tan;
                int i0 = Math.Max(0, (int)Math.Floor((lx - reach + width / 2) / sx)), i1 = Math.Min(nx - 1, (int)Math.Floor((lx + reach + width / 2) / sx));
                int j0 = Math.Max(0, (int)Math.Floor((lz - reach + depth / 2) / sz)), j1 = Math.Min(nz - 1, (int)Math.Floor((lz + reach + depth / 2) / sz));
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        if (seen[i, j]) continue;
                        double ex = (i + 0.5) * sx - width / 2 - lx, ez = (j + 0.5) * sz - depth / 2 - lz;
                        if (ex * ex + ez * ez > reach * reach) continue;
                        seen[i, j] = true;
                        count++;
                    }
            }
            return 100.0 * count / (nx * nz);
        }

        /// <summary>
        /// Seconds in the air inside any of the <c>zones</c> [[x, z, radius], …], below <c>top</c> metres when one is
        /// given: a fire's heat, a closed area, a no-fly zone.
        /// </summary>
        private static double InsideZones(Dictionary<string, object> p, FlightRecording f)
        {
            List<double[]> zones = Points(p, "zones", 3);
            double ground = Ground(p), dt = Dt(f), top = Json.Num(p, "top", double.PositiveInfinity), t = 0;
            foreach (FlightSample s in f.Samples)
            {
                if (!InWindow(s, p, f) || !InAir(s, ground) || s.Y - ground > top) continue;
                foreach (double[] zone in zones)
                    if (Sq(s.X - zone[0]) + Sq(s.Z - zone[1]) <= zone[2] * zone[2])
                    {
                        t += dt;
                        break;
                    }
            }
            return t;
        }

        /// <summary>The distance over the ground from (x, z) to the line through <paramref name="points"/>, and how far along the line that is.</summary>
        private static double ToLine(List<double[]> points, double x, double z, out double along)
        {
            double best = double.MaxValue, walked = 0;
            along = 0;
            for (int i = 1; i < points.Count; i++)
            {
                double[] a = points[i - 1], b = points[i];
                double ax = b[0] - a[0], az = b[1] - a[1], len2 = ax * ax + az * az, len = Math.Sqrt(len2);
                double k = len2 > 0 ? ((x - a[0]) * ax + (z - a[1]) * az) / len2 : 0;
                k = k < 0 ? 0 : k > 1 ? 1 : k;
                double d = Math.Sqrt(Sq(x - a[0] - ax * k) + Sq(z - a[1] - az * k));
                if (d < best)
                {
                    best = d;
                    along = walked + len * k;
                }
                walked += len;
            }
            return best;
        }

        /// <summary>
        /// Following a line (<c>points</c> [[x, z], …]: a power line, a fence, a fire's edge) at <c>standoff</c>
        /// metres to its side: the mean distance from that standoff, over the time in the air within <c>far</c>
        /// metres of the line.
        /// </summary>
        private static double StandoffError(Dictionary<string, object> p, FlightRecording f)
        {
            List<double[]> points = Points(p, "points", 2);
            if (points.Count < 2) return double.NaN;
            double ground = Ground(p), standoff = Json.Num(p, "standoff", 10), far = Json.Num(p, "far", standoff * 3), sum = 0;
            int n = 0;
            foreach (FlightSample s in f.Samples)
            {
                if (!InWindow(s, p, f) || !InAir(s, ground)) continue;
                double d = ToLine(points, s.X, s.Z, out _);
                if (d > far) continue;
                sum += Math.Abs(d - standoff);
                n++;
            }
            return n > 0 ? sum / n : double.NaN;
        }

        /// <summary>
        /// The share (percent) of a line's length (<c>points</c> [[x, z], …]) that the drone flew along: every
        /// <c>step</c> metres of the line counts once the drone has been between <c>near</c> and <c>far</c> metres
        /// from the line abreast of it.
        /// </summary>
        private static double LineCovered(Dictionary<string, object> p, FlightRecording f)
        {
            List<double[]> points = Points(p, "points", 2);
            if (points.Count < 2) return double.NaN;
            double ground = Ground(p), near = Json.Num(p, "near", 0), far = Json.Num(p, "far", 30), step = Math.Max(0.5, Json.Num(p, "step", 2)), length = 0;
            for (int i = 1; i < points.Count; i++) length += Math.Sqrt(Sq(points[i][0] - points[i - 1][0]) + Sq(points[i][1] - points[i - 1][1]));
            int cells = Math.Max(1, (int)Math.Ceiling(length / step)), count = 0;
            var seen = new bool[cells];
            for (int k = 0; k < f.Samples.Count; k += 5)
            {
                FlightSample s = f.Samples[k];
                if (!InWindow(s, p, f) || !InAir(s, ground)) continue;
                double d = ToLine(points, s.X, s.Z, out double along);
                if (d < near || d > far) continue;
                int cell = Math.Min(cells - 1, (int)(along / step));
                if (seen[cell]) continue;
                seen[cell] = true;
                count++;
            }
            return 100.0 * count / cells;
        }

        /// <summary>
        /// A route flown on schedule: how many of the <c>points</c> [[x, z, seconds], …] the drone reached in their
        /// order (within <c>radius</c> metres over the ground) no more than <c>tolerance</c> seconds before or after
        /// the time each is due, counted from the moment it took off. A checkpoint not reached in its time is missed.
        /// </summary>
        private static double CheckpointsOnTime(Dictionary<string, object> p, FlightRecording f)
        {
            List<double[]> points = Points(p, "points", 3);
            double ground = Ground(p), radius = Json.Num(p, "radius", 5), tolerance = Json.Num(p, "tolerance", 10), t0 = double.NaN;
            int next = 0, onTime = 0;
            foreach (FlightSample s in f.Samples)
            {
                if (!InAir(s, ground)) continue;
                if (double.IsNaN(t0)) t0 = s.T;
                double t = s.T - t0;
                // Too late for a checkpoint: it is missed, and the next one is due.
                while (next < points.Count && t > points[next][2] + tolerance) next++;
                if (next >= points.Count) break;
                double[] c = points[next];
                // There too early does not count yet: the pilot may wait there for the time.
                if (t < c[2] - tolerance || Sq(s.X - c[0]) + Sq(s.Z - c[1]) > radius * radius) continue;
                onTime++;
                next++;
            }
            return onTime;
        }
    }
}
