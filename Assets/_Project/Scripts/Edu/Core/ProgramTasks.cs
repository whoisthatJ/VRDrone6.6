using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The programming tasks (EDU_PLAN §8): each is laid out from a seed, so the distances and places differ from one
    /// opening to the next and an answer typed in from last time fails. What a program needs to know and cannot
    /// measure (how many sides, which reading to climb to) it reads from <c>drone.task</c>. A task is an ordinary
    /// activity of the type "program"; its checks are measurements of the recorded flight, plus a few notes Studio
    /// leaves in the recording about the program itself (it has a loop, it printed the battery).
    /// </summary>
    public static class ProgramTasks
    {
        /// <summary>The numbers of the tasks that exist (the plan has ten).</summary>
        public static readonly int[] Numbers = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

        public const string UsesLoop = "uses_loop", ReportedBattery = "reported_battery";

        public static string IdOf(int number, int seed) => "p" + number.ToString("00", CultureInfo.InvariantCulture) + "." + seed.ToString(CultureInfo.InvariantCulture);

        /// <summary>The task's number and seed from an id like "p03.17"; false for anything else.</summary>
        public static bool TryParseId(string id, out int number, out int seed)
        {
            number = seed = 0;
            string[] parts = (id ?? "").Split('.');
            return parts.Length == 2 && parts[0].Length == 3 && parts[0][0] == 'p' && int.TryParse(parts[0].Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out number)
                   && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out seed) && Array.IndexOf(Numbers, number) >= 0;
        }

        private static double R1(double v) => Math.Round(v, 1);

        private static Dictionary<string, object> Check(string id, string metric, string label, double weight, double best, double worst, Dictionary<string, object> parameters, string tip, bool required = false)
        {
            var line = new Dictionary<string, object> { ["id"] = id, ["metric"] = metric, ["label"] = label, ["weight"] = weight, ["best"] = best, ["worst"] = worst, ["tip"] = tip };
            if (parameters != null) line["params"] = parameters;
            if (required) line["required"] = true;
            return line;
        }

        private static readonly string[] CheckpointLabels = { "Checkpoint 1", "Checkpoint 2", "Checkpoint 3", "Checkpoint 4", "Checkpoint 5" };

        /// <summary>
        /// A route through the checkpoints of the route task: in the order of their numbers (which cuts through the
        /// closed zone), or the way round the zone that begins at the checkpoint nearest to the start.
        /// </summary>
        public static RoutePlan RouteFor(ActivityDefinition task, bool byNumber, out List<double[]> closed)
        {
            var points = new List<double[]>();
            closed = new List<double[]>();
            foreach (ActivityObject o in task.Setup.Objects)
            {
                if (o.Type == "checkpoint") points.Add(new[] { o.Z, o.X });
                else if (o.Type == "zone" && o.Kind == "nofly") closed.Add(new[] { o.Z, o.X, o.Size / 2 });
            }
            RoutePlan best = null;
            if (!byNumber && closed.Count > 0 && points.Count > 0)
            {
                double cx = closed[0][0], cy = closed[0][1];
                points.Sort((a, b) => Math.Atan2(a[1] - cy, a[0] - cx).CompareTo(Math.Atan2(b[1] - cy, b[0] - cx)));
                int nearest = 0;
                for (int i = 1; i < points.Count; i++)
                    if (points[i][0] * points[i][0] + points[i][1] * points[i][1] < points[nearest][0] * points[nearest][0] + points[nearest][1] * points[nearest][1]) nearest = i;
                // Round one way or the other: the way that also comes home clear of the zone.
                foreach (int step in new[] { 1, -1 })
                {
                    var plan = new RoutePlan();
                    for (int i = 0; i < points.Count; i++)
                    {
                        double[] p = points[((nearest + step * i) % points.Count + points.Count) % points.Count];
                        plan.Points.Add(new RoutePoint { X = p[0], Y = p[1], Z = 5 });
                    }
                    if (best == null || (best.LegsThrough(closed).Count > 0 && plan.LegsThrough(closed).Count == 0)) best = plan;
                }
                return best;
            }
            best = new RoutePlan();
            foreach (double[] p in points) best.Points.Add(new RoutePoint { X = p[0], Y = p[1], Z = 5 });
            return best;
        }

        private static Dictionary<string, object> Zone(double x, double z, double radius) => new Dictionary<string, object> { ["x"] = R1(x), ["z"] = R1(z), ["radius"] = radius };

        private static Dictionary<string, object> Landing(double x, double z) =>
            Check("landing", "landing_distance", "Landing within half a metre", 25, 0.25, 0.6, new Dictionary<string, object> { ["x"] = R1(x), ["z"] = R1(z) },
                "Come back over the point before landing: land() comes straight down from where the drone is.", true);

        /// <summary>The task as an activity's JSON object. The same number and seed always give the same task.</summary>
        public static Dictionary<string, object> Build(int number, int seed)
        {
            if (Array.IndexOf(Numbers, number) < 0) throw new ArgumentException("there is no programming task " + number);
            var random = new ScenarioRandom(seed, "program" + number);
            var rubric = new List<object>();
            var objects = new List<object> { new Dictionary<string, object> { ["type"] = "pad", ["id"] = "start", ["x"] = 0.0, ["y"] = 0.0, ["z"] = 0.0, ["size"] = 1.5 } };
            var values = new Dictionary<string, object>();
            var allowed = new List<object> { "move", "telemetry" };
            string title, briefing;
            double limit = 180;
            string drone = "edu-camera900";
            switch (number)
            {
                case 7:
                {
                    // Three pads of three colours at three places the task gives; only the camera can tell which is red.
                    title = "Find the red pad";
                    briefing = "Three pads lie ahead, at the places drone.task gives (pad1_x, pad1_y and so on). One is red. Look at each with the down camera, find the red one, and land on it.";
                    allowed.Add("camera");
                    string[] colours = { "red", "green", "blue" };
                    int red = random.Below(3);
                    double rx = 0, rz = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        double ahead = 6 + i * 4 + random.Below(3), right = (random.Below(9) - 4) * 1.5;
                        string colour = colours[(i - red + 3) % 3];
                        objects.Add(new Dictionary<string, object> { ["type"] = "pad", ["id"] = "pad" + (i + 1), ["kind"] = colour, ["x"] = R1(right), ["y"] = 0.0, ["z"] = R1(ahead), ["size"] = 1.6 });
                        values["pad" + (i + 1) + "_x"] = R1(ahead);
                        values["pad" + (i + 1) + "_y"] = R1(right);
                        if (colour == "red") { rx = right; rz = ahead; }
                    }
                    rubric.Add(Check("red", "landing_distance", "Landing on the red pad", 100, 0.4, 1.2, new Dictionary<string, object> { ["x"] = R1(rx), ["z"] = R1(rz) },
                        "Fly over a pad at 3 to 4 m, take a picture with drone.down_camera.photo() and ask find_color(picture, 'red') whether it sees red.", true));
                    limit = 240;
                    break;
                }
                case 8:
                {
                    // A chain of markers: each says which way the next one is and how far.
                    title = "Treasure hunt";
                    briefing = "A marker lies under the start. Read it with drone.down_camera.read_marker(): it gives the heading and the distance to the next marker. Follow the chain to the marker called 'treasure' and land on it.";
                    allowed.Add("camera");
                    int hops = 3 + random.Below(2);
                    double x = 0, z = 0, heading = (random.Below(5) - 2) * 20;
                    var route = new List<object>();
                    for (int i = 0; i <= hops; i++)
                    {
                        double next = heading + (random.Below(7) - 3) * 25, far = 5 + random.Below(5);
                        if (i == 0) next = heading;
                        // The chain stays ahead of the start, where the field is open.
                        double nx = x + Math.Sin(next * Math.PI / 180) * far, nz = z + Math.Cos(next * Math.PI / 180) * far;
                        if (nz < 3 || nz > 60 || Math.Abs(nx) > 30) { next = nx > 0 ? -30 : 30; nx = x + Math.Sin(next * Math.PI / 180) * far; nz = z + Math.Cos(next * Math.PI / 180) * far; }
                        bool last = i == hops;
                        string written = last ? "treasure;0;0" : "m" + (i + 1) + ";" + R1((next % 360 + 360) % 360).ToString(CultureInfo.InvariantCulture) + ";" + R1(far).ToString(CultureInfo.InvariantCulture);
                        objects.Add(new Dictionary<string, object> { ["type"] = "marker", ["id"] = "marker" + (i + 1), ["kind"] = written, ["x"] = R1(x), ["y"] = 0.0, ["z"] = R1(z), ["size"] = 1.2 });
                        if (i > 0) route.Add(new List<object> { R1(x), R1(z), 0.0 });
                        if (last) break;
                        x = R1(nx);
                        z = R1(nz);
                        heading = next;
                    }
                    rubric.Add(Check("chain", "checkpoints_on_time", "Markers visited in order", 60, route.Count, 0,
                        new Dictionary<string, object> { ["points"] = route, ["radius"] = 1.5, ["tolerance"] = 100000.0 },
                        "Over each marker: read it, turn to the heading it gives with drone.face(), fly the distance, read again.", true));
                    rubric.Add(Check("treasure", "landing_distance", "Landing on the treasure", 40, 0.5, 1.5, new Dictionary<string, object> { ["x"] = R1(x), ["z"] = R1(z) },
                        "The last marker is called 'treasure': when the reader says so, land.", true));
                    limit = 300;
                    break;
                }
                case 5:
                {
                    // A closed circle ahead and five checkpoints round it, numbered so that flying them from 1 to 5 cuts
                    // through it. The route is planned on the map; no program is written.
                    double zone = 6 + random.Below(4), ahead = zone + 14 + random.Below(5), ring = zone + 6, turn = random.Between(0, 72);
                    title = "Route round the closed zone";
                    briefing = "Five checkpoints stand round a closed zone (red). Open the Route tab in Studio, put points on the map so that the drone passes within 2.5 m of every checkpoint in any order without entering the red circle, and fly the route. The way home after the last point counts too.";
                    allowed.Clear();
                    allowed.Add("route");
                    objects.Add(new Dictionary<string, object> { ["type"] = "zone", ["id"] = "closed", ["x"] = 0.0, ["y"] = 0.0, ["z"] = R1(ahead), ["kind"] = "nofly", ["size"] = zone * 2, ["height"] = 30.0 });
                    int[] star = { 0, 2, 4, 1, 3 };
                    for (int n = 0; n < 5; n++)
                    {
                        double angle = (turn + 72 * star[n]) * Math.PI / 180;
                        double x = R1(ring * Math.Sin(angle)), z = R1(ahead + ring * Math.Cos(angle));
                        string id = "cp" + (n + 1).ToString(CultureInfo.InvariantCulture);
                        objects.Add(new Dictionary<string, object> { ["type"] = "checkpoint", ["id"] = id, ["x"] = x, ["y"] = 0.0, ["z"] = z, ["size"] = 3.0, ["height"] = 12.0 });
                        rubric.Add(Check(id, "zone_reached", CheckpointLabels[n], 10, 1, 0, Zone(x, z, 2.5), "Put a point of the route on the checkpoint itself: the drone flies through the points, not near them."));
                    }
                    rubric.Add(Check("closed", "inside_zones", "Time inside the closed zone", 25, 0, 3,
                        new Dictionary<string, object> { ["zones"] = new List<object> { new List<object> { 0.0, R1(ahead), zone } } },
                        "A leg that is drawn red passes through the closed zone. Put a point beside the zone to go round it, or visit the checkpoints in another order.", true));
                    rubric.Add(Landing(0, 0));
                    limit = 300;
                    break;
                }
                case 9:
                {
                    // The same drone as a real autopilot shows itself: flown with pymavlink, not with the gaterush package.
                    double side = 6 + random.Below(7), height = 3 + random.Below(4);
                    title = "MAVLink triangle";
                    briefing = "Fly the drone as a real autopilot is flown: with pymavlink over udpin:127.0.0.1:14551. Set GUIDED mode, arm, take off to task()['height'] metres, fly to the point task()['side'] metres north of home, then to the point that far north and that far east, come back over home and land. gaterush.task() gives the two numbers.";
                    values["side"] = side;
                    values["height"] = height;
                    allowed.Clear();
                    allowed.Add("mavlink");
                    rubric.Add(Check("north", "zone_reached", "Corner to the north", 25, 1, 0, Zone(0, side, 1.0), "North is the way the drone faces at the start. A degree of latitude is 111 319.5 m."));
                    rubric.Add(Check("east", "zone_reached", "Corner to the north-east", 25, 1, 0, Zone(side, side, 1.0), "A degree of longitude is shorter than one of latitude: multiply by the cosine of the latitude."));
                    rubric.Add(Check("takeoff", "event_count", "Take-off commanded over MAVLink", 10, 1, 0, new Dictionary<string, object> { ["type"] = "mav_takeoff" },
                        "MAV_CMD_NAV_TAKEOFF (22) is accepted only in GUIDED mode with the motors armed.", true));
                    rubric.Add(Check("goto", "event_count", "Positions commanded over MAVLink", 15, 3, 0, new Dictionary<string, object> { ["type"] = "mav_goto" },
                        "SET_POSITION_TARGET_GLOBAL_INT with latitude and longitude in degrees times ten million, and the height above home."));
                    rubric.Add(Landing(0, 0));
                    limit = 240;
                    break;
                }
                case 10:
                {
                    // An orange pad somewhere in an area: search it in strips, drop the kit, come home with battery to spare.
                    title = "Search and deliver";
                    briefing = "An orange pad lies somewhere in the green area ahead (20 m wide, from 6 m to 26 m ahead of the start). Search the area in strips with the down camera, drop the kit within 2 m of the pad, come back and land at the start with at least 20% of the battery.";
                    drone = "edu-delivery";
                    allowed.Add("camera");
                    allowed.Add("drop");
                    allowed.Add("range");
                    double px = (random.Below(15) - 7) * 1.2, pz = 8 + random.Below(17);
                    objects.Add(new Dictionary<string, object> { ["type"] = "zone", ["id"] = "area", ["kind"] = "survey", ["x"] = 0.0, ["y"] = 0.0, ["z"] = 16.0, ["size"] = 20.0, ["depth"] = 20.0 });
                    objects.Add(new Dictionary<string, object> { ["type"] = "pad", ["id"] = "orange", ["kind"] = "orange", ["x"] = R1(px), ["y"] = 0.0, ["z"] = R1(pz), ["size"] = 1.6 });
                    rubric.Add(Check("kit", "drops_near", "Kit within 2 m of the orange pad", 50, 1, 0,
                        new Dictionary<string, object> { ["points"] = new List<object> { new List<object> { R1(px), R1(pz) } }, ["radius"] = 2.0 },
                        "When find_color(picture, 'orange') sees the pad, fly over it using where in the picture it is, come down low, and drop.", true));
                    // The delivery drone stands taller on its legs: "on the ground" is measured from a little higher.
                    Dictionary<string, object> home = Landing(0, 0);
                    ((Dictionary<string, object>)home["params"])["ground"] = 0.2;
                    rubric.Add(home);
                    rubric.Add(Check("battery", "battery_left", "At least 20% of the battery left", 25, 20, 5, null, "Search in strips as wide as the camera sees, not narrower: every extra strip costs battery."));
                    limit = 420;
                    break;
                }
                case 1:
                    title = "First flight";
                    briefing = "Take off to 2 m, hover for 5 seconds, and land where you started.";
                    rubric.Add(Check("hover", "hold_time", "Hovering at 2 m for 5 seconds", 75, 5, 0,
                        new Dictionary<string, object> { ["x"] = 0.0, ["z"] = 0.0, ["radius"] = 1.0, ["y"] = 2.0, ["height_tolerance"] = 0.4 },
                        "Take off to 2 m, then hover for at least 5 seconds before landing.", true));
                    rubric.Add(Landing(0, 0));
                    limit = 90;
                    break;
                case 2:
                {
                    title = "Square";
                    briefing = "Fly a square with a 5 m side, turning right at each corner, come back to the start and land.";
                    double[][] corners = { new[] { 0.0, 5.0 }, new[] { 5.0, 5.0 }, new[] { 5.0, 0.0 } };
                    for (int i = 0; i < corners.Length; i++)
                        rubric.Add(Check("corner" + (i + 1), "zone_reached", "Corner " + (i + 1), 25, 1, 0, Zone(corners[i][0], corners[i][1], 0.5),
                            "A side is 5 m and a corner is a quarter turn to the right: forward, turn, four times."));
                    rubric.Add(Landing(0, 0));
                    break;
                }
                case 3:
                {
                    // A polygon of N sides of L metres, turning right; N and L come with the task.
                    int sides = 5 + random.Below(4);
                    double side = 3 + random.Below(3);
                    title = "Polygon";
                    briefing = "Fly a polygon with drone.task['sides'] equal sides of drone.task['side'] metres, turning right at each corner, and land at the start. Use a loop: the numbers change every time.";
                    values["sides"] = (double)sides;
                    values["side"] = side;
                    double x = 0, z = 0;
                    for (int k = 1; k < sides; k++)
                    {
                        double heading = (k - 1) * 2 * Math.PI / sides;
                        x += Math.Sin(heading) * side;
                        z += Math.Cos(heading) * side;
                        rubric.Add(Check("corner" + k, "zone_reached", "Corner " + k, 60.0 / (sides - 1), 1, 0, Zone(x, z, 0.6),
                            "The turn at each corner is 360 divided by the number of sides."));
                    }
                    rubric.Add(Check("loop", "event_count", "The program uses a loop", 15, 1, 0, new Dictionary<string, object> { ["type"] = UsesLoop },
                        "Write the side and the turn once, inside a loop that repeats as many times as there are sides.", true));
                    rubric.Add(Landing(0, 0));
                    limit = 240;
                    break;
                }
                case 4:
                {
                    // Climb until the down range finder reads the target, then say how much battery is left.
                    double target = 3 + random.Below(11) * 0.5;
                    title = "Climb to a reading";
                    briefing = "Climb until the down range finder reads drone.task['target'] metres, stay there for 2 seconds, print the battery, and land. The target changes every time: measure, do not guess.";
                    values["target"] = target;
                    allowed.Add("range");
                    rubric.Add(Check("height", "hold_time", "Two seconds at the target height", 60, 2, 0,
                        new Dictionary<string, object> { ["x"] = 0.0, ["z"] = 0.0, ["radius"] = 1.5, ["y"] = target, ["height_tolerance"] = 0.35 },
                        "Climb a little at a time and read drone.down_range.read() after each step, until it reaches the target.", true));
                    rubric.Add(Check("battery", "event_count", "The battery was printed", 15, 1, 0, new Dictionary<string, object> { ["type"] = ReportedBattery },
                        "print(drone.battery) shows how many percent are left."));
                    rubric.Add(Landing(0, 0));
                    limit = 150;
                    break;
                }
                default:
                {
                    // A wall somewhere ahead: stop 1.5 m short of it by the front range finder.
                    double distance = 9 + random.Below(19) * 0.5, stop = distance - 0.15 - 1.5;
                    title = "Stop before the wall";
                    briefing = "There is a wall somewhere ahead. Fly forward at 2 m and stop when the front range finder reads 1.5 m, wait 2 seconds, and land there. The wall is at another distance every time.";
                    allowed.Add("range");
                    allowed.Add("velocity");
                    objects.Add(new Dictionary<string, object> { ["type"] = "wall", ["id"] = "wall", ["x"] = 0.0, ["y"] = 0.0, ["z"] = R1(distance), ["size"] = 8.0, ["height"] = 4.0 });
                    rubric.Add(Check("stop", "hold_time", "Stopped 1.5 m from the wall for 2 seconds", 60, 2, 0, Zone(0, stop, 0.3),
                        "Go forward in small steps (or at a slow velocity) and read drone.front_range.read() each time; stop when it is 1.5.", true));
                    rubric.Add(Check("wall", "event_count", "Hitting the wall", 15, 0, 1, new Dictionary<string, object> { ["type"] = "crash" },
                        "Slow down near the wall: the closer, the smaller the step."));
                    rubric.Add(Check("landing", "landing_distance", "Landing where it stopped", 25, 0.4, 1.0, new Dictionary<string, object> { ["x"] = 0.0, ["z"] = R1(stop) },
                        "Land without moving after the stop."));
                    limit = 150;
                    break;
                }
            }
            return new Dictionary<string, object>
            {
                ["format"] = (double)ActivityDefinition.Format,
                ["id"] = IdOf(number, seed),
                ["type"] = "program",
                ["number"] = (double)number,
                ["title"] = title,
                ["briefing"] = briefing,
                ["pass"] = 70.0,
                ["time_limit"] = limit,
                ["program"] = new Dictionary<string, object> { ["task"] = (double)number, ["seed"] = (double)seed, ["values"] = values, ["allowed"] = allowed },
                ["rubric"] = rubric,
                ["setup"] = new Dictionary<string, object>
                {
                    ["place"] = "field", ["drone"] = drone, ["assist"] = "position", ["view"] = "chase",
                    ["end"] = new Dictionary<string, object> { ["landing"] = true, ["crash"] = true, ["steps"] = false },
                    ["objects"] = objects,
                },
            };
        }

        /// <summary>What a program's text shows of how it is written: the notes Studio leaves in the recording.</summary>
        public static List<string> Notes(string python)
        {
            var notes = new List<string>();
            foreach (string raw in (python ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("#", StringComparison.Ordinal)) continue;
                if ((line.StartsWith("for ", StringComparison.Ordinal) || line.StartsWith("while ", StringComparison.Ordinal)) && line.EndsWith(":", StringComparison.Ordinal) && !notes.Contains(UsesLoop))
                    notes.Add(UsesLoop);
            }
            return notes;
        }

        /// <summary>True when a line the program printed holds a number within 3 of the battery's percent.</summary>
        public static bool SaysBattery(string printed, double batteryPercent)
        {
            int i = 0;
            string s = printed ?? "";
            while (i < s.Length)
            {
                if (!char.IsDigit(s[i])) { i++; continue; }
                int from = i;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                if (double.TryParse(s.Substring(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && Math.Abs(v - batteryPercent) <= 3) return true;
            }
            return false;
        }
    }
}
