using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ushqyr.Edu
{
    /// <summary>
    /// A scenario as its author describes it (EDU_PLAN §7): what kind of work it is and the rules for laying it out,
    /// never fixed positions. "Five people in the search area, at least 15 m apart" fits a field and a hall alike.
    /// </summary>
    public sealed class ScenarioTemplate
    {
        public const int Format = 1;
        public static readonly string[] Kinds = { "search", "structure", "line", "fire", "flood", "patrol", "follow", "survey", "parcel" };

        public string Id = "", Kind = "", Title = "", Briefing = "";
        /// <summary>Its number in the list of ready scenarios (1 to 10); 0 for a teacher's own.</summary>
        public int Number;
        /// <summary>How many: people to find, defects, fires, checkpoints, kits. Fewer are placed where the place is small.</summary>
        public int Count = 3;
        /// <summary>The work area's radius and the height the work is flown at, as wanted; a small or roofed place gets less.</summary>
        public double Radius = 45, Height = 18;
        /// <summary>The least distance between two of the things placed.</summary>
        public double Spacing = 14;
        /// <summary>At night: dark, and people are found with the thermal view.</summary>
        public bool Night;
        public Dictionary<string, object> Raw;

        public static ScenarioTemplate Parse(string json)
        {
            Dictionary<string, object> o = Json.ParseObject(json);
            if (Json.Num(o, "format", -1) != Format) throw new FormatException("scenario: \"format\" must be " + Format);
            var t = new ScenarioTemplate
            {
                Raw = o, Id = Json.Str(o, "id", ""), Kind = Json.Str(o, "kind", ""), Title = Json.Str(o, "title", ""), Briefing = Json.Str(o, "briefing", ""),
                Number = (int)Json.Num(o, "number", 0), Count = (int)Json.Num(o, "count", 3), Radius = Json.Num(o, "radius", 45), Height = Json.Num(o, "height", 18),
                Spacing = Json.Num(o, "spacing", 14), Night = Json.Flag(o, "night"),
            };
            if (t.Id.Length == 0) throw new FormatException("scenario: \"id\" is missing");
            foreach (char c in t.Id)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-')) throw new FormatException("scenario " + t.Id + ": \"id\" may hold only a-z, 0-9 and '-'");
            if (Array.IndexOf(Kinds, t.Kind) < 0) throw new FormatException("scenario " + t.Id + ": \"kind\" must be one of " + string.Join(", ", Kinds));
            if (t.Title.Length == 0) throw new FormatException("scenario " + t.Id + ": \"title\" is missing");
            if (t.Count < 1 || t.Count > 12) throw new FormatException("scenario " + t.Id + ": \"count\" must be between 1 and 12");
            if (t.Radius < 10 || t.Radius > 120 || t.Height < 4 || t.Height > 60 || t.Spacing < 3 || t.Spacing > 60)
                throw new FormatException("scenario " + t.Id + ": \"radius\" (10 to 120), \"height\" (4 to 60) or \"spacing\" (3 to 60) is out of range");
            return t;
        }
    }

    /// <summary>The same numbers for the same seed on every PC and in every version: a scenario is its template, its place and its seed.</summary>
    public sealed class ScenarioRandom
    {
        private uint _state;

        public ScenarioRandom(int seed, string salt)
        {
            _state = 2166136261u ^ (uint)seed;
            foreach (char c in salt ?? "") _state = (_state ^ c) * 16777619u;
            if (_state == 0) _state = 0x9E3779B9u;
            for (int i = 0; i < 4; i++) Next();
        }

        public uint Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return _state;
        }

        /// <summary>0 up to, not including, <paramref name="below"/>.</summary>
        public int Below(int below) => below <= 1 ? 0 : (int)(Next() % (uint)below);

        public double Between(double low, double high) => low + (high - low) * (Next() / 4294967296.0);

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int k = Below(i + 1);
                T t = list[i];
                list[i] = list[k];
                list[k] = t;
            }
        }
    }

    /// <summary>
    /// Template + place + seed = one concrete scenario (EDU_PLAN §7): an activity like any other, with its objects, its
    /// rubric and the flight its own autopilot flies. A scenario that cannot be laid out on a place is refused with
    /// the reason; one that is built has been checked: everything stands on open ground the start can reach, and
    /// every leg of the reference flight is clear of the place.
    /// </summary>
    public static class ScenarioBuilder
    {
        private const double Deg = Math.PI / 180.0;

        private sealed class Site
        {
            public ScenarioTemplate T;
            public LocationProfile P;
            public ScenarioRandom R;
            public double Cx, Cz, Radius, H, Speed, Roof;
            public bool Indoors;
            public readonly List<object> Objects = new List<object>(), Rubric = new List<object>(), Reference = new List<object>();
            /// <summary>Where the reference flight is now, and how long it has taken so far (an estimate).</summary>
            public double X, Y, Z, Seconds;
            public string Drone = "edu-camera900";
        }

        /// <summary>The concrete scenario as an activity's JSON object. Throws <see cref="InvalidOperationException"/> with the reason when it does not fit the place.</summary>
        public static Dictionary<string, object> Build(ScenarioTemplate t, LocationProfile p, int seed)
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (p == null) throw new ArgumentNullException(nameof(p));
            // The best work area first. On broken ground (a real street, a canyon) the work may not fit there: then the
            // next-best areas are tried in a fixed order, so the same seed still gives the same scenario.
            Dictionary<string, object> first = null;
            InvalidOperationException refused = null;
            try
            {
                first = BuildAt(t, p, seed, null, "");
                if (Validate(first, p).Length == 0) return first;
            }
            catch (InvalidOperationException e) { refused = e; }
            List<double[]> others = OtherSites(t, p);
            for (int i = 0; i < others.Count; i++)
                try
                {
                    Dictionary<string, object> built = BuildAt(t, p, seed, others[i], "#" + (i + 1).ToString(CultureInfo.InvariantCulture));
                    if (Validate(built, p).Length == 0) return built;
                }
                catch (InvalidOperationException) { }
            if (first != null) return first;
            throw refused;
        }

        private static Dictionary<string, object> BuildAt(ScenarioTemplate t, LocationProfile p, int seed, double[] site, string salt)
        {
            var s = new Site { T = t, P = p, R = new ScenarioRandom(seed, t.Id + "@" + p.Place + salt) };
            FindSite(s);
            if (site != null) { s.Cx = site[0]; s.Cz = site[1]; s.Radius = site[2]; s.H = site[3]; }
            switch (t.Kind)
            {
                case "search": Search(s); break;
                case "structure": Structure(s); break;
                case "line": Line(s); break;
                case "fire": Fire(s); break;
                case "flood": Flood(s); break;
                case "patrol": Patrol(s); break;
                case "follow": Follow(s); break;
                case "survey": Survey(s); break;
                case "parcel": Parcel(s); break;
            }
            double flown = s.Seconds;
            // How long it may take: a first attempt takes a pilot two to three times as long as the autopilot.
            s.Rubric.Add(Scored("time", "duration", "Time taken", 10, Math.Round(flown * 1.3), Math.Round(flown * 3.0 + 30), null, "Plan the route before you take off: the shortest way through all the points."));
            var setup = new Dictionary<string, object>
            {
                ["place"] = p.Place, ["drone"] = s.Drone, ["assist"] = "position", ["view"] = "fpv",
                ["end"] = new Dictionary<string, object> { ["landing"] = true, ["crash"] = true, ["steps"] = false },
                ["objects"] = s.Objects,
            };
            if (t.Night) setup["night"] = true;
            if (t.Kind == "flood") setup["payloads"] = (double)CountOf(s.Rubric, "drops_near");
            return new Dictionary<string, object>
            {
                ["format"] = (double)ActivityDefinition.Format,
                ["id"] = t.Id + "." + p.Place.Replace('_', '-') + "." + seed.ToString(CultureInfo.InvariantCulture),
                ["type"] = "scenario",
                ["title"] = t.Title,
                ["briefing"] = t.Briefing,
                ["pass"] = 60.0,
                ["time_limit"] = Math.Round(flown * 3.5 + 60),
                ["scenario"] = new Dictionary<string, object> { ["template"] = t.Id, ["seed"] = (double)seed, ["kind"] = t.Kind, ["x"] = R1(s.Cx), ["z"] = R1(s.Cz), ["radius"] = R1(s.Radius), ["height"] = R1(s.H) },
                ["rubric"] = s.Rubric,
                ["setup"] = setup,
                ["reference"] = s.Reference,
            };
        }

        private static int CountOf(List<object> rubric, string metric)
        {
            foreach (object line in rubric)
                if (line is Dictionary<string, object> l && Json.Str(l, "metric", "") == metric && Json.Arr(Json.Obj(l, "params"), "points") is List<object> points) return points.Count;
            return 1;
        }

        // ------------------------------------------------------------ the place

        /// <summary>
        /// The work area: the most open circle of ground near the start, as large as the template wants or as the place
        /// allows, with a height to fly at that clears everything in it and on the way to it, under the roof if there is one.
        /// It depends on the place and the template only: the seed moves things about inside it.
        /// </summary>
        private static void FindSite(Site s)
        {
            LocationProfile p = s.P;
            double roof = p.RoofNear(20);
            s.Indoors = roof < LocationProfile.OpenSky;
            s.Speed = s.Indoors ? 4 : 6;
            s.Roof = roof;
            string key = p.Place + "|" + p.Side + "|" + s.T.Radius.ToString("0.#", CultureInfo.InvariantCulture) + "|" + s.T.Height.ToString("0.#", CultureInfo.InvariantCulture);
            lock (Sites)
                if (Sites.TryGetValue(key, out KeyValuePair<LocationProfile, double[]> known) && ReferenceEquals(known.Key, p))
                {
                    s.Cx = known.Value[0]; s.Cz = known.Value[1]; s.Radius = known.Value[2]; s.H = known.Value[3];
                    return;
                }
            foreach (double scale in new[] { 1.0, 0.8, 0.62, 0.48, 0.36, 0.27 })
            {
                double r = s.T.Radius * scale;
                if (r < 9) break;
                double bestScore = 0;
                int best = -1;
                foreach (int c in p.OpenCells(0, 0, 95))
                {
                    if ((c % p.Side + c / p.Side) % 2 != 0) continue; // every other cell is plenty
                    p.Centre(c, out double x, out double z);
                    double away = Math.Sqrt(x * x + z * z);
                    if (away < r * 0.6 + 6) continue; // the start stays near the edge of the area or outside it
                    int open = p.OpenCells(x, z, r).Count;
                    double share = open * p.Step * p.Step / (Math.PI * r * r);
                    if (share < 0.72) continue;
                    // Ahead of the start is better than behind it, near is better than far.
                    double score = share * 100 - away * 0.25 + (z > 0 ? 6 : 0);
                    if (score <= bestScore) continue;
                    double h = HeightFor(s, x, z, r, roof);
                    if (h <= 0) continue;
                    bestScore = score;
                    best = c;
                }
                if (best < 0) continue;
                p.Centre(best, out s.Cx, out s.Cz);
                s.Radius = r;
                s.H = HeightFor(s, s.Cx, s.Cz, r, roof);
                lock (Sites) Sites[key] = new KeyValuePair<LocationProfile, double[]>(p, new[] { s.Cx, s.Cz, s.Radius, s.H });
                return;
            }
            throw new InvalidOperationException("no open area large enough near the start of \"" + p.Place + "\"");
        }

        /// <summary>Work areas to fall back on, large ones first: up to six of each size, well apart, best ground first.</summary>
        private static List<double[]> OtherSites(ScenarioTemplate t, LocationProfile p)
        {
            var s = new Site { T = t, P = p };
            var found = new List<double[]>();
            double roof = p.RoofNear(20);
            s.Indoors = roof < LocationProfile.OpenSky;
            foreach (double scale in new[] { 1.0, 0.8, 0.62, 0.48, 0.36, 0.27 })
            {
                double r = t.Radius * scale;
                if (r < 9) break;
                var ranked = new List<double[]>();
                foreach (int c in p.OpenCells(0, 0, 95))
                {
                    if ((c % p.Side + c / p.Side) % 2 != 0) continue;
                    p.Centre(c, out double x, out double z);
                    double away = Math.Sqrt(x * x + z * z);
                    if (away < r * 0.6 + 6) continue;
                    double share = p.OpenCells(x, z, r).Count * p.Step * p.Step / (Math.PI * r * r);
                    if (share >= 0.72) ranked.Add(new[] { x, z, share * 100 - away * 0.25 + (z > 0 ? 6 : 0), c });
                }
                ranked.Sort((a, b) => a[2] != b[2] ? b[2].CompareTo(a[2]) : a[3].CompareTo(b[3]));
                int first = found.Count;
                foreach (double[] q in ranked)
                {
                    bool apart = true;
                    for (int i = first; i < found.Count; i++)
                        if (Flat(found[i][0] - q[0], found[i][1] - q[1]) < Math.Max(9, r * 0.4)) { apart = false; break; }
                    if (!apart) continue;
                    double h = HeightFor(s, q[0], q[1], r, roof);
                    if (h <= 0) continue;
                    found.Add(new[] { q[0], q[1], r, h });
                    if (found.Count - first >= 6) break;
                }
            }
            return found;
        }

        private static readonly Dictionary<string, KeyValuePair<LocationProfile, double[]>> Sites = new Dictionary<string, KeyValuePair<LocationProfile, double[]>>();

        /// <summary>A height that clears the area and the way to it; 0 when there is none.</summary>
        private static double HeightFor(Site s, double cx, double cz, double r, double roof)
        {
            LocationProfile p = s.P;
            double tallest = 0;
            for (int c = 0; c < p.Top.Length; c++)
            {
                if (double.IsNaN(p.Ground[c])) continue;
                p.Centre(c, out double x, out double z);
                bool inArea = (x - cx) * (x - cx) + (z - cz) * (z - cz) <= (r + 6) * (r + 6);
                if (!inArea) continue;
                if (s.Indoors && p.Ceiling[c] > 0 && p.Ground[c] + p.Ceiling[c] < roof) roof = p.Ground[c] + p.Ceiling[c];
                // Under a roof the "top" of an open cell is the roof itself: only what stands on the ground counts there.
                double top = p.Ceiling[c] > 0 && s.Indoors ? 0 : p.Top[c];
                if (p.Ground[c] + top > tallest) tallest = p.Ground[c] + top;
                double wall = Math.Max(p.WallE[c], p.WallN[c]);
                if (wall < LocationProfile.WallToTheRoof && p.Ground[c] + wall > tallest) tallest = p.Ground[c] + wall;
            }
            double h = Math.Max(s.T.Height, tallest + 4);
            if (s.Indoors) h = Math.Min(Math.Max(Math.Min(s.T.Height, roof - 3), tallest + 3), roof - 2.6);
            if (h < 4 || h > 60 || (s.Indoors && h < tallest + 2.6)) return 0;
            h = Math.Round(h);
            if (s.Indoors && h > roof - 2.6) h = Math.Floor(roof - 2.6);
            if (p.ClearFlight(0, 0, cx, cz, h)) return h;
            // Under a roof, something hanging on the way to the area may ask for a lower flight.
            if (s.Indoors)
                for (double lower = h - 1; lower >= Math.Max(4, tallest + 2.6); lower -= 1)
                    if (p.ClearFlight(0, 0, cx, cz, lower)) return lower;
            return 0;
        }

        /// <summary>
        /// Up to <paramref name="n"/> open points in the work area, at least <paramref name="spacing"/> apart and
        /// <paramref name="fromStart"/> from the start, in the order the seed gives; fewer where there is no room.
        /// </summary>
        private static List<double[]> Pick(Site s, int n, double spacing, double fromStart, double inside, Func<double, double, bool> also = null)
        {
            List<int> cells = s.P.OpenCells(s.Cx, s.Cz, s.Radius * inside);
            s.R.Shuffle(cells);
            var picked = new List<double[]>();
            foreach (int c in cells)
            {
                if (picked.Count >= n) break;
                s.P.Centre(c, out double x, out double z);
                // A little off the cell's centre, so no two layouts are on one grid.
                x += s.R.Between(-0.9, 0.9);
                z += s.R.Between(-0.9, 0.9);
                if (!s.P.Open(x, z) || x * x + z * z < fromStart * fromStart) continue;
                bool far = true;
                foreach (double[] q in picked)
                    if ((q[0] - x) * (q[0] - x) + (q[1] - z) * (q[1] - z) < spacing * spacing) far = false;
                if (!far || (also != null && !also(x, z))) continue;
                picked.Add(new[] { x, z });
            }
            return picked;
        }

        /// <summary>The points in the order of a short round trip from where the flight is now: always the nearest next.</summary>
        private static List<double[]> Route(Site s, List<double[]> points)
        {
            var left = new List<double[]>(points);
            var order = new List<double[]>();
            double x = s.X, z = s.Z;
            while (left.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < left.Count; i++)
                    if (Flat(left[i][0] - x, left[i][1] - z) < Flat(left[best][0] - x, left[best][1] - z) - 1e-9) best = i;
                order.Add(left[best]);
                x = left[best][0];
                z = left[best][1];
                left.RemoveAt(best);
            }
            return order;
        }

        // ------------------------------------------------------------ the reference flight

        private static double Flat(double dx, double dz) => Math.Sqrt(dx * dx + dz * dz);
        private static double R1(double v) => Math.Round(v, 1);
        private static double Bearing(double dx, double dz) => (Math.Atan2(dx, dz) / Deg + 360) % 360;
        private static List<object> Xyz(double x, double y, double z) => new List<object> { R1(x), R1(y), R1(z) };

        private static void Command(Site s, double seconds, params object[] pairs)
        {
            var c = new Dictionary<string, object>();
            for (int i = 0; i + 1 < pairs.Length; i += 2) c[(string)pairs[i]] = pairs[i + 1];
            s.Reference.Add(c);
            s.Seconds += seconds;
        }

        private static void TakeOff(Site s)
        {
            Command(s, s.H / 2.0 + 3, "takeoff", R1(s.H), "wait", Math.Round(s.H / 2.0 + 3));
            s.Y = s.H;
        }

        /// <summary>
        /// Straight and level to a point at the height the flight is at, nose where the command says; the leg must be
        /// clear of the place, or the scenario does not fit.
        /// </summary>
        private static void Fly(Site s, double x, double z, double heading, double speed = 0)
        {
            if (speed <= 0) speed = s.Speed;
            if (!s.P.ClearFlight(s.X, s.Z, x, z, s.Y))
            {
                // Something is in the way at this height: over it, if the air above allows.
                double top = s.Indoors ? s.Roof - 2.6 : 60, over = -1;
                for (double step = 1; step <= 60 && over < 0; step += 1)
                    foreach (double y in new[] { Math.Round(s.Y) + step, Math.Round(s.Y) - step })
                        if (over < 0 && y >= 3 && y <= top && s.P.ClearFlight(s.X, s.Z, x, z, y) && s.P.ClearFlight(s.X, s.Z, s.X, s.Z, y)) over = y;
                if (over < 0)
                    throw new InvalidOperationException("the way from (" + R1(s.X) + ", " + R1(s.Z) + ") to (" + R1(x) + ", " + R1(z) + ") is not clear at any height on \"" + s.P.Place + "\"");
                Climb(s, over, double.IsNaN(heading) ? Bearing(x - s.X, z - s.Z) : heading);
            }
            double length = Flat(x - s.X, z - s.Z);
            if (double.IsNaN(heading)) Command(s, length / speed + 2.5, "goto", Xyz(x, s.Y, z), "face", true, "speed", R1(speed), "until_near", true);
            else Command(s, length / speed + 2.5, "goto", Xyz(x, s.Y, z), "heading", R1(heading), "speed", R1(speed), "until_near", true);
            s.X = x;
            s.Z = z;
        }

        /// <summary>Straight up or down where the flight is.</summary>
        private static void Climb(Site s, double y, double heading)
        {
            if (Math.Abs(y - s.Y) < 0.3) return;
            Command(s, Math.Abs(y - s.Y) / 2.0 + 2, "goto", Xyz(s.X, y, s.Z), "heading", R1(heading), "speed", 2.0, "until_near", true);
            s.Y = y;
        }

        private static void Home(Site s)
        {
            double heading = Bearing(-s.X, -s.Z);
            Climb(s, s.H, heading);
            Fly(s, 0, 0, double.NaN);
            Command(s, 1, "gimbal", 0.0, "wait", 0.5);
            Command(s, s.H / 1.2 + 4, "land", true, "until_landed", true);
        }

        private static Dictionary<string, object> Scored(string id, string metric, string label, double weight, double best, double worst, Dictionary<string, object> parameters, string tip, bool required = false)
        {
            var line = new Dictionary<string, object> { ["id"] = id, ["metric"] = metric, ["label"] = label, ["weight"] = weight, ["best"] = best, ["worst"] = worst, ["tip"] = tip };
            if (parameters != null) line["params"] = parameters;
            if (required) line["required"] = true;
            return line;
        }

        private static Dictionary<string, object> Thing(string type, string id, double x, double y, double z, params object[] pairs)
        {
            var o = new Dictionary<string, object> { ["type"] = type, ["id"] = id, ["x"] = R1(x), ["y"] = R1(y), ["z"] = R1(z) };
            for (int i = 0; i + 1 < pairs.Length; i += 2) o[(string)pairs[i]] = pairs[i + 1];
            return o;
        }

        private static double GroundAt(Site s, double x, double z) => s.P.GroundAt(x, z);

        /// <summary>
        /// Looks at a point on the ground from the height the flight is at: flies to where the camera, tilted 55
        /// degrees down, has the point in the middle of the picture, coming from the side the flight is on.
        /// </summary>
        private static void LookAt(Site s, double x, double z, double targetY, string what)
        {
            const double tilt = 55;
            double back = (s.Y - targetY) / Math.Tan(tilt * Deg), dx = x - s.X, dz = z - s.Z, d = Flat(dx, dz);
            if (d < 0.5) { dx = 0; dz = 1; d = 1; }
            double sx = x - dx / d * back, sz = z - dz / d * back, heading = Bearing(dx, dz);
            // Where the drone would stand must itself be inside the scan; if not, look from the area's centre side.
            if (!s.P.ClearFlight(s.X, s.Z, sx, sz, s.Y))
            {
                dx = x - s.Cx; dz = z - s.Cz; d = Math.Max(1, Flat(dx, dz));
                sx = x - dx / d * back; sz = z - dz / d * back; heading = Bearing(dx, dz);
            }
            Fly(s, sx, sz, heading);
            Command(s, 1.5, "gimbal", -tilt, "wait", 1.5);
            Command(s, 1, what, true, "wait", 1.0);
        }

        // ------------------------------------------------------------ the kinds

        private static List<object> Targets(List<double[]> at, Site s, double lift)
        {
            var list = new List<object>();
            foreach (double[] q in at) list.Add(Xyz(q[0], GroundAt(s, q[0], q[1]) + lift, q[1]));
            return list;
        }

        /// <summary>People in a search area, some of them hard to see; by day, or at night with the thermal view.</summary>
        private static void Search(Site s)
        {
            List<double[]> people = Pick(s, s.T.Count, s.T.Spacing, 10, 0.92);
            if (people.Count < Math.Min(2, s.T.Count)) throw new InvalidOperationException("no room for the people on \"" + s.P.Place + "\"");
            s.Objects.Add(Thing("zone", "search", s.Cx, GroundAt(s, s.Cx, s.Cz), s.Cz, "kind", "search", "size", R1(s.Radius * 2)));
            string[] poses = { "wave", "lie", "", "wave", "lie" };
            for (int i = 0; i < people.Count; i++)
                s.Objects.Add(Thing("person", "p" + (i + 1), people[i][0], GroundAt(s, people[i][0], people[i][1]), people[i][1], "kind", poses[(i + s.R.Below(5)) % poses.Length], "heading", R1(s.R.Between(0, 360))));
            List<object> targets = Targets(people, s, 0.7);
            var find = new Dictionary<string, object> { ["targets"] = targets, ["range"] = R1(s.H * 2.2 + 10) };
            if (s.T.Night) find["thermal"] = true;
            s.Rubric.Add(Scored("found", "finds", "People found", 65, people.Count, 0, find, s.T.Night
                ? "Switch the thermal view on (H): a person glows in it. Fly the whole area in strips, then mark each one in the middle of the picture."
                : "Fly the whole area in strips, look down at an angle, and mark each person in the middle of the picture.", true));
            s.Rubric.Add(Scored("false", "false_reports", "False reports", 25, 0, 3, new Dictionary<string, object>(find), "Mark only when the person is in the middle of the picture: a mark at nothing sends the rescuers the wrong way."));

            TakeOff(s);
            if (s.T.Night) Command(s, 1, "thermal", true, "wait", 1.0);
            foreach (double[] q in Route(s, people)) LookAt(s, q[0], q[1], GroundAt(s, q[0], q[1]) + 0.7, "mark");
            if (s.T.Night) Command(s, 0.5, "thermal", false, "wait", 0.5);
            Home(s);
        }

        /// <summary>A mast with marked defects to photograph from the required distance.</summary>
        private static void Structure(Site s)
        {
            double tall = Math.Floor(Math.Min(16, s.H - 2.5)), near = 4, far = 9;
            List<double[]> at = Pick(s, 1, 1, 14, 0.45, (x, z) => s.P.OpenCells(x, z, far + 3).Count * s.P.Step * s.P.Step > 0.85 * Math.PI * (far + 3) * (far + 3));
            if (at.Count == 0 || tall < 5) throw new InvalidOperationException("no room for the mast on \"" + s.P.Place + "\"");
            double mx = at[0][0], mz = at[0][1], ground = GroundAt(s, mx, mz);
            s.Objects.Add(Thing("pole", "mast", mx, ground, mz, "size", 1.2, "height", R1(tall)));
            s.Objects.Add(Thing("zone", "work", mx, ground, mz, "kind", "search", "size", R1((far + 3) * 2)));
            int n = Math.Min(s.T.Count, 6);
            var defects = new List<object>();
            var stops = new List<double[]>();
            double first = s.R.Below(4) * 90;
            for (int i = 0; i < n; i++)
            {
                // Round the mast a quarter turn at a time, each defect at its own height.
                double facing = (first + i * 90) % 360, up = Math.Round(tall * (0.3 + 0.6 * ((i * 2 + s.R.Below(2)) % n) / Math.Max(1, n - 1)) * 2) / 2;
                up = Math.Max(2.5, Math.Min(tall - 0.8, up));
                double dx = Math.Sin(facing * Deg), dz = Math.Cos(facing * Deg);
                s.Objects.Add(Thing("defect", "d" + (i + 1), mx + dx * 0.63, ground + up, mz + dz * 0.63, "size", 0.6, "heading", R1(facing)));
                defects.Add(Xyz(mx + dx * 0.63, ground + up, mz + dz * 0.63));
                stops.Add(new[] { mx + dx * 6.5, ground + up, mz + dz * 6.5, (facing + 180) % 360 });
            }
            var photo = new Dictionary<string, object> { ["event"] = "photo", ["targets"] = defects, ["min_range"] = near, ["range"] = far, ["half_angle"] = 14.0 };
            s.Rubric.Add(Scored("photos", "finds", "Defects photographed from 4 to 9 m", 70, n, 0, photo, "Stop level with the mark, 4 to 9 m from it, with the mark in the middle of the picture, then take the photo (P).", true));
            s.Rubric.Add(Scored("touch", "event_count", "Touching the mast", 20, 0, 2, new Dictionary<string, object> { ["type"] = "contact" }, "Keep your distance from the mast: move sideways round it, never towards it."));

            TakeOff(s);
            Fly(s, stops[0][0], stops[0][2], stops[0][3]);
            foreach (double[] stop in stops)
            {
                // Round the mast at the height the flight is at, then down or up beside the mark.
                if (Flat(stop[0] - s.X, stop[2] - s.Z) > 0.5)
                {
                    // Up over the mast's top, round, and down again beside the next mark.
                    if (s.Y < ground + tall + 2) Climb(s, Math.Min(s.H, ground + tall + 3), stop[3]);
                    Fly(s, stop[0], stop[2], stop[3], 3);
                }
                Climb(s, stop[1], stop[3]);
                Command(s, 1.5, "gimbal", 0.0, "heading", R1(stop[3]), "wait", 1.5);
                Command(s, 1, "photo", true, "wait", 1.0);
            }
            Home(s);
        }

        /// <summary>The longest clear straight line through the area's centre: both ends, as far as open ground and clear air go.</summary>
        private static bool Straight(Site s, double length, double height, out double ax, out double az, out double bx, out double bz, out double heading)
        {
            ax = az = bx = bz = heading = 0;
            var ways = new List<double> { 0, 45, 90, 135, 22.5, 67.5, 112.5, 157.5 };
            int turn = s.R.Below(ways.Count);
            for (int k = 0; k < ways.Count; k++)
            {
                double h = ways[(k + turn) % ways.Count], dx = Math.Sin(h * Deg), dz = Math.Cos(h * Deg), half = length / 2;
                double x0 = s.Cx - dx * half, z0 = s.Cz - dz * half, x1 = s.Cx + dx * half, z1 = s.Cz + dz * half;
                bool open = true;
                for (double u = 0; u <= length && open; u += s.P.Step) open = s.P.Open(x0 + dx * u, z0 + dz * u);
                if (!open || !s.P.ClearFlight(x0, z0, x1, z1, height + GroundAt(s, s.Cx, s.Cz))) continue;
                // The end nearer the start is where the work begins.
                bool swap = Flat(x1, z1) < Flat(x0, z0);
                ax = swap ? x1 : x0; az = swap ? z1 : z0; bx = swap ? x0 : x1; bz = swap ? z0 : z1;
                heading = Bearing(bx - ax, bz - az);
                return true;
            }
            return false;
        }

        /// <summary>A line of poles to follow at a standoff, with faults on some of them to photograph.</summary>
        private static void Line(Site s)
        {
            double standoff = 8, tall = Math.Floor(Math.Min(8, s.H - 2)), length = 0, ax = 0, az = 0, bx = 0, bz = 0, heading = 0;
            bool found = false;
            for (length = Math.Min(80, Math.Floor(s.Radius * 1.7 / 10) * 10 + 20); length >= 20 && !found; length -= 10)
                found = Straight(s, length, tall + 1, out ax, out az, out bx, out bz, out heading);
            length += 10;
            if (!found) throw new InvalidOperationException("no straight open line long enough on \"" + s.P.Place + "\"");
            double dx = (bx - ax) / length, dz = (bz - az) / length;
            // The side to fly on: the one with clear air at the standoff.
            double side = 1;
            double lineAt = GroundAt(s, s.Cx, s.Cz) + tall - 0.6;
            if (!s.P.ClearFlight(ax + dz * standoff, az - dx * standoff, bx + dz * standoff, bz - dx * standoff, lineAt)) side = -1;
            double ox = dz * standoff * side, oz = -dx * standoff * side;
            if (!s.P.ClearFlight(ax + ox, az + oz, bx + ox, bz + oz, lineAt)) throw new InvalidOperationException("no clear air beside the line on \"" + s.P.Place + "\"");
            int poles = (int)(length / 10) + 1;
            var faulty = new List<int>();
            for (int i = 1; i < poles - 1; i++) faulty.Add(i);
            s.R.Shuffle(faulty);
            int faults = Math.Max(1, Math.Min(Math.Min(s.T.Count, faulty.Count), poles / 2));
            faulty = faulty.GetRange(0, faults);
            faulty.Sort();
            var defects = new List<object>();
            var path = new List<object>();
            for (int i = 0; i < poles; i++)
            {
                double x = ax + dx * 10 * i, z = az + dz * 10 * i, ground = GroundAt(s, x, z);
                s.Objects.Add(Thing("pole", "pole" + (i + 1), x, ground, z, "size", 0.35, "height", R1(tall)));
                if (!faulty.Contains(i)) continue;
                double fx = x + dz * side * 0.2, fz = z - dx * side * 0.2;
                s.Objects.Add(Thing("defect", "fault" + (i + 1), fx, ground + tall - 0.6, fz, "size", 0.5, "heading", R1(Bearing(dz * side, -dx * side))));
                defects.Add(Xyz(fx, ground + tall - 0.6, fz));
            }
            path.Add(new List<object> { R1(ax), R1(az) });
            path.Add(new List<object> { R1(bx), R1(bz) });
            s.Rubric.Add(Scored("covered", "line_covered", "Line flown along", 30, 95, 40, new Dictionary<string, object> { ["points"] = path, ["near"] = 3.0, ["far"] = 16.0 },
                "Fly the whole line from the first pole to the last, beside it, never over it.", true));
            s.Rubric.Add(Scored("standoff", "standoff_error", "Keeping 8 m from the line", 25, 1.5, 7, new Dictionary<string, object> { ["points"] = path, ["standoff"] = standoff, ["far"] = 22.0 },
                "Pick a mark on the ground 8 m from the poles and fly along it; small early corrections keep the distance."));
            s.Rubric.Add(Scored("faults", "finds", "Faults photographed", 35, faults, 0, new Dictionary<string, object> { ["event"] = "photo", ["targets"] = defects, ["range"] = 14.0, ["half_angle"] = 14.0 },
                "A fault is a marked patch near the top of a pole. Stop abreast of it, turn to face the pole, and photograph the patch (P)."));

            double face = Bearing(-ox, -oz);
            TakeOff(s);
            Fly(s, ax + ox, az + oz, double.NaN);
            Climb(s, GroundAt(s, s.Cx, s.Cz) + tall - 0.6, face);
            Command(s, 1, "gimbal", 0.0, "heading", R1(face), "wait", 1.0);
            foreach (int i in faulty)
            {
                Fly(s, ax + dx * 10 * i + ox, az + dz * 10 * i + oz, face, 3);
                Command(s, 1.5, "heading", R1(face), "wait", 1.5);
                Command(s, 1, "photo", true, "wait", 1.0);
            }
            Fly(s, bx + ox, bz + oz, face, 3);
            Home(s);
        }

        /// <summary>Seats of fire to locate from a safe distance, and the fire's edge to fly round.</summary>
        private static void Fire(Site s)
        {
            double ring = Math.Min(s.Radius * 0.6, 26), danger = Math.Round(Math.Min(10, ring * 0.36), 1), reach = Math.Round(Math.Max(4, ring * 0.35), 1);
            List<double[]> seats = Pick(s, Math.Min(s.T.Count, 4), Math.Max(4, Math.Min(s.T.Spacing * 0.5, ring * 0.3)), 12, 1, (x, z) => Flat(x - s.Cx, z - s.Cz) < ring - danger - 1.5);
            if (seats.Count == 0) throw new InvalidOperationException("no room for the fire on \"" + s.P.Place + "\"");
            var zones = new List<object>();
            for (int i = 0; i < seats.Count; i++)
            {
                double ground = GroundAt(s, seats[i][0], seats[i][1]);
                s.Objects.Add(Thing("fire", "fire" + (i + 1), seats[i][0], ground, seats[i][1], "size", R1(s.R.Between(2.2, 3.6))));
                s.Objects.Add(Thing("zone", "heat" + (i + 1), seats[i][0], ground, seats[i][1], "kind", "danger", "size", danger * 2));
                zones.Add(new List<object> { R1(seats[i][0]), R1(seats[i][1]), danger });
            }
            // The edge to trace: a ring round all the seats, as twelve straight pieces.
            var edge = new List<object>();
            var corners = new List<double[]>();
            for (int k = 0; k <= 12; k++)
            {
                double a = k * 30 * Deg;
                corners.Add(new[] { s.Cx + Math.Sin(a) * ring, s.Cz + Math.Cos(a) * ring });
                edge.Add(new List<object> { R1(corners[k][0]), R1(corners[k][1]) });
            }
            var find = new Dictionary<string, object> { ["targets"] = Targets(seats, s, 1.0), ["range"] = R1(ring * 2 + s.H) };
            s.Rubric.Add(Scored("seats", "finds", "Seats of fire located", 40, seats.Count, 0, find, "Smoke shows where a seat is. From outside the orange ring, put the flames in the middle of the picture and mark them (F).", true));
            s.Rubric.Add(Scored("edge", "line_covered", "Edge of the fire flown round", 30, 92, 35, new Dictionary<string, object> { ["points"] = edge, ["near"] = 0.0, ["far"] = reach },
                "Fly all the way round the fire area, a steady distance outside the orange rings."));
            s.Rubric.Add(Scored("safe", "inside_zones", "Time too near the fire", 20, 0, 8, new Dictionary<string, object> { ["zones"] = zones, ["top"] = 30.0 },
                "The air over a fire is hot and rough. Stay outside the orange rings, however good the view from inside."));

            TakeOff(s);
            // Onto the ring at its nearest corner, then round it; each seat is marked from the corner nearest to it.
            int nearest = 0;
            for (int k = 1; k < 12; k++)
                if (Flat(corners[k][0], corners[k][1]) < Flat(corners[nearest][0], corners[nearest][1])) nearest = k;
            var markAt = new Dictionary<int, List<double[]>>();
            foreach (double[] seat in seats)
            {
                int best = 0;
                for (int k = 1; k < 12; k++)
                    if (Flat(corners[k][0] - seat[0], corners[k][1] - seat[1]) < Flat(corners[best][0] - seat[0], corners[best][1] - seat[1])) best = k;
                if (!markAt.TryGetValue(best, out List<double[]> list)) markAt[best] = list = new List<double[]>();
                list.Add(seat);
            }
            for (int step = 0; step <= 12; step++)
            {
                int k = (nearest + step) % 12;
                Fly(s, corners[k][0], corners[k][1], double.NaN, 4);
                if (step == 12 || !markAt.TryGetValue(k, out List<double[]> here)) continue;
                foreach (double[] seat in here)
                {
                    double d = Flat(seat[0] - s.X, seat[1] - s.Z), tilt = -Math.Atan2(s.Y - GroundAt(s, seat[0], seat[1]) - 1.0, d) / Deg;
                    Command(s, 2.5, "heading", R1(Bearing(seat[0] - s.X, seat[1] - s.Z)), "wait", 2.5);
                    Command(s, 1.5, "gimbal", R1(tilt), "wait", 1.5);
                    Command(s, 1, "mark", true, "wait", 1.0);
                }
            }
            Home(s);
        }

        /// <summary>Rising water, people stranded in it, and a rescue kit to set down by each of them.</summary>
        private static void Flood(Site s)
        {
            s.Drone = "edu-delivery";
            List<double[]> people = Pick(s, Math.Min(s.T.Count, 5), s.T.Spacing, 14, 0.85);
            if (people.Count == 0) throw new InvalidOperationException("no room for the people on \"" + s.P.Place + "\"");
            double ground = GroundAt(s, s.Cx, s.Cz);
            s.Objects.Add(Thing("water", "flood", s.Cx, ground + 0.03, s.Cz, "size", R1(s.Radius * 2), "speed", 0.25, "height", 0.45));
            var points = new List<object>();
            for (int i = 0; i < people.Count; i++)
            {
                s.Objects.Add(Thing("person", "p" + (i + 1), people[i][0], GroundAt(s, people[i][0], people[i][1]), people[i][1], "kind", "wave", "heading", R1(Bearing(-people[i][0], -people[i][1]))));
                points.Add(new List<object> { R1(people[i][0]), R1(people[i][1]) });
            }
            s.Rubric.Add(Scored("kits", "drops_near", "Kits set down within 4 m of a person", 75, people.Count, 0, new Dictionary<string, object> { ["points"] = points, ["radius"] = 4.0 },
                "Come to a stop over the person, low, and only then let the kit go (B): a kit dropped on the move lands far ahead.", true));
            s.Rubric.Add(Scored("battery", "battery_left", "Battery left", 15, 55, 15, null, "The load costs battery. Take the people in the order of a short round trip."));

            double low = Math.Min(5, s.H);
            TakeOff(s);
            foreach (double[] q in Route(s, people))
            {
                Fly(s, q[0] + 0.8, q[1], double.NaN);
                Climb(s, GroundAt(s, q[0], q[1]) + low, 0);
                Command(s, 2, "hold", true, "wait", 2.0);
                Command(s, 4, "drop", true, "wait", 4.0);
                Climb(s, s.H, 0);
            }
            Home(s);
        }

        /// <summary>A route of checkpoints to fly on schedule, and intruders in the closed area to photograph.</summary>
        private static void Patrol(Site s)
        {
            int n = Math.Max(3, Math.Min(s.T.Count, 8));
            double ring = s.Radius * 0.8, speed = Math.Min(s.Speed, 5);
            var corners = new List<double[]>();
            double first = Bearing(-s.Cx, -s.Cz); // the corner nearest the start comes first
            for (int k = 0; k < n; k++)
            {
                double a = (first + k * 360.0 / n) * Deg;
                corners.Add(new[] { s.Cx + Math.Sin(a) * ring, s.Cz + Math.Cos(a) * ring });
            }
            List<double[]> intruders = Pick(s, Math.Min(2, Math.Max(1, n / 3)), 12, 12, 0.5);
            double ground = GroundAt(s, s.Cx, s.Cz);
            s.Objects.Add(Thing("zone", "closed", s.Cx, ground, s.Cz, "kind", "danger", "size", R1(ring * 1.3)));
            for (int i = 0; i < intruders.Count; i++)
                s.Objects.Add(Thing("person", "i" + (i + 1), intruders[i][0], GroundAt(s, intruders[i][0], intruders[i][1]), intruders[i][1], "heading", R1(s.R.Between(0, 360))));

            // The schedule: the legs at the patrol speed, with a pause at each checkpoint.
            TakeOff(s);
            var schedule = new List<object>();
            var photoAt = new Dictionary<int, List<double[]>>();
            foreach (double[] q in intruders)
            {
                int best = 0;
                for (int k = 1; k < n; k++)
                    if (Flat(corners[k][0] - q[0], corners[k][1] - q[1]) < Flat(corners[best][0] - q[0], corners[best][1] - q[1])) best = k;
                if (!photoAt.TryGetValue(best, out List<double[]> list)) photoAt[best] = list = new List<double[]>();
                list.Add(q);
            }
            for (int k = 0; k < n; k++)
            {
                s.Objects.Add(Thing("checkpoint", "cp" + (k + 1), corners[k][0], GroundAt(s, corners[k][0], corners[k][1]), corners[k][1], "size", 6.0, "height", R1(s.H + 4)));
                Fly(s, corners[k][0], corners[k][1], double.NaN, speed);
                // Due when the patrol gets there at its own pace (the measurement counts from leaving the ground, a
                // moment after the start); it then waits a little, so a pilot who is early can wait too.
                schedule.Add(new List<object> { R1(corners[k][0]), R1(corners[k][1]), Math.Round(s.Seconds - 1.5) });
                Command(s, 4, "wait", 4.0);
                if (photoAt.TryGetValue(k, out List<double[]> here))
                    foreach (double[] q in here)
                    {
                        double d = Flat(q[0] - s.X, q[1] - s.Z), tilt = -Math.Atan2(s.Y - GroundAt(s, q[0], q[1]) - 0.9, d) / Deg;
                        Command(s, 2.5, "heading", R1(Bearing(q[0] - s.X, q[1] - s.Z)), "wait", 2.5);
                        Command(s, 1.5, "gimbal", R1(tilt), "wait", 1.5);
                        Command(s, 1, "photo", true, "wait", 1.0);
                    }
            }
            s.Rubric.Add(Scored("route", "checkpoints_on_time", "Checkpoints reached on time", 55, n, 0, new Dictionary<string, object> { ["points"] = schedule, ["radius"] = 6.0, ["tolerance"] = 12.0 },
                "A patrol keeps to its times: fly at a steady speed, and wait at a checkpoint if you are early.", true));
            s.Rubric.Add(Scored("intruders", "finds", "Intruders photographed", 35, intruders.Count, 0,
                new Dictionary<string, object> { ["event"] = "photo", ["targets"] = Targets(intruders, s, 0.9), ["range"] = R1(ring * 2 + s.H), ["half_angle"] = 16.0 },
                "Anyone inside the orange ring is an intruder. Turn to them, tilt the camera until they are in the middle of the picture, zoom in if you need to, and take the photo (P)."));
            Home(s);
        }

        /// <summary>A moving subject to keep in the picture.</summary>
        private static void Follow(Site s)
        {
            double height = Math.Min(10, s.H), beside = 10, length = 0, ax = 0, az = 0, bx = 0, bz = 0, heading = 0;
            bool found = false;
            for (length = Math.Min(60, Math.Floor(s.Radius * 1.5 / 5) * 5 + 10); length >= 20 && !found; length -= 5)
                found = Straight(s, length, height, out ax, out az, out bx, out bz, out heading);
            length += 5;
            if (!found) throw new InvalidOperationException("no straight open line for the subject on \"" + s.P.Place + "\"");
            double dx = (bx - ax) / length, dz = (bz - az) / length, side = 1, flyAt = height + GroundAt(s, s.Cx, s.Cz);
            if (!s.P.ClearFlight(ax + dz * beside, az - dx * beside, bx + dz * beside, bz - dx * beside, flyAt)) side = -1;
            double ox = dz * beside * side, oz = -dx * beside * side;
            if (!s.P.ClearFlight(ax + ox, az + oz, bx + ox, bz + oz, flyAt)) throw new InvalidOperationException("no clear air beside the subject's way on \"" + s.P.Place + "\"");
            double walk = 2.0, face = Bearing(-ox, -oz), tilt = -Math.Atan2(height - 1.0, beside) / Deg;

            TakeOff(s);
            Fly(s, ax + ox, az + oz, double.NaN);
            Climb(s, flyAt, face);
            Command(s, 3, "gimbal", R1(tilt), "heading", R1(face), "wait", 3.0);
            // The subject sets off when the drone is surely in place (the reference waits for that moment of the
            // attempt's clock), and the film runs while it walks there and back.
            double start = Math.Ceiling(s.Seconds * 1.2 + 8), filmed = 2 * length / walk;
            Command(s, 0, "until_clock", start);
            Fly(s, bx + ox, bz + oz, face, walk);
            s.Seconds = start + length / walk;
            Command(s, 0, "until_clock", start + length / walk);
            Fly(s, ax + ox, az + oz, face, walk);
            s.Seconds = start + filmed;

            var path = new List<object> { Xyz(ax, GroundAt(s, ax, az), az), Xyz(bx, GroundAt(s, bx, bz), bz) };
            s.Objects.Add(Thing("person", "subject", ax, GroundAt(s, ax, az), az, "speed", walk, "loop", true, "start_after", start, "path", path));
            s.Objects.Add(Thing("marker", "from", ax, GroundAt(s, ax, az), az, "size", 1.5));
            s.Objects.Add(Thing("marker", "to", bx, GroundAt(s, bx, bz), bz, "size", 1.5));
            var film = new Dictionary<string, object>
            {
                ["path"] = new List<object> { Xyz(ax, GroundAt(s, ax, az) + 1.0, az), Xyz(bx, GroundAt(s, bx, bz) + 1.0, bz) },
                ["speed"] = walk, ["loop"] = true, ["start"] = start, ["from"] = start, ["to"] = start + filmed, ["range"] = 40.0, ["min_range"] = 5.0,
            };
            s.Rubric.Add(Scored("framed", "time_in_frame", "Subject in the picture", 65, 85, 20, film,
                "Fly beside the walker at their speed, 8 to 15 m away, camera tilted down at them; follow with small, early movements.", true));
            s.Rubric.Add(Scored("smooth", "smoothness", "Smooth sticks", 25, 0.5, 2.5, new Dictionary<string, object> { ["from"] = start, ["to"] = start + filmed },
                "A film shot is spoiled by jerks. Move the sticks slowly, and let the drone settle before you correct again."));
            Home(s);
        }

        /// <summary>An area to photograph in overlapping strips at a set height.</summary>
        private static void Survey(Site s)
        {
            double h = s.H, half = Math.Tan(30 * Deg) * h, spacing = Math.Max(4, Math.Floor(half * 2 * 0.75)), side = Math.Floor(s.Radius * 1.3 / spacing) * spacing;
            // The start stays outside the area: taking off and landing are not part of the survey.
            while (side >= spacing * 2 && Math.Abs(s.Cx) < side / 2 + 3 && Math.Abs(s.Cz) < side / 2 + 3) side -= spacing;
            if (side < spacing * 2) throw new InvalidOperationException("the area is too small to survey on \"" + s.P.Place + "\"");
            double x0 = s.Cx - side / 2, z0 = s.Cz - side / 2;
            s.Objects.Add(Thing("zone", "area", s.Cx, GroundAt(s, s.Cx, s.Cz), s.Cz, "kind", "survey", "size", R1(side), "depth", R1(side)));
            s.Rubric.Add(Scored("covered", "area_covered", "Area covered", 60, 95, 45, new Dictionary<string, object> { ["x"] = R1(s.Cx), ["z"] = R1(s.Cz), ["width"] = R1(side), ["depth"] = R1(side), ["cell"] = 3.0, ["low"] = h - 3, ["high"] = h + 3 },
                "Fly straight strips side by side, each a little less than the picture's width from the last, right across the green area.", true));
            s.Rubric.Add(Scored("height", "height_in_band", "Height kept within 3 m", 30, 95, 50, new Dictionary<string, object> { ["low"] = h - 3, ["high"] = h + 3, ["xmin"] = R1(x0), ["xmax"] = R1(x0 + side), ["zmin"] = R1(z0), ["zmax"] = R1(z0 + side) },
                "A map is made of pictures taken from one height. Hold the height with the altitude hold and leave the left stick alone."));

            TakeOff(s);
            Command(s, 1, "gimbal", -90.0, "wait", 1.0);
            // Strips along z, from the corner nearest the start.
            int strips = (int)Math.Round(side / spacing);
            bool fromEast = Math.Abs(x0 + side) < Math.Abs(x0), up = Math.Abs(z0) < Math.Abs(z0 + side);
            for (int i = 0; i < strips; i++)
            {
                double x = (fromEast ? x0 + side - spacing * (i + 0.5) : x0 + spacing * (i + 0.5));
                double za = up ? z0 : z0 + side, zb = up ? z0 + side : z0;
                Fly(s, x, za, double.NaN);
                Fly(s, x, zb, double.NaN, 5);
                up = !up;
            }
            Home(s);
        }

        /// <summary>A parcel to carry round no-fly zones and set down on the mark.</summary>
        private static void Parcel(Site s)
        {
            s.Drone = "edu-delivery";
            // The mark: the open point of the area farthest from the start; the zones stand on the straight way to it.
            double bestD = 0, mx = s.Cx, mz = s.Cz;
            foreach (int c in s.P.OpenCells(s.Cx, s.Cz, s.Radius * 0.85))
            {
                s.P.Centre(c, out double x, out double z);
                if (Flat(x, z) > bestD) { bestD = Flat(x, z); mx = x; mz = z; }
            }
            if (bestD < 25) throw new InvalidOperationException("the mark would be too near the start on \"" + s.P.Place + "\"");
            double ux = mx / bestD, uz = mz / bestD, zone = Math.Min(9, bestD * 0.14), flyAt = s.H;
            int zones = bestD > 60 && s.T.Count > 1 ? 2 : 1;
            var closed = new List<object>();
            var way = new List<double[]>();
            for (int i = 0; i < zones; i++)
            {
                double along = bestD * (zones == 1 ? 0.5 : i == 0 ? 0.36 : 0.66), offset = s.R.Between(-0.35, 0.35) * zone;
                double zx = ux * along + uz * offset, zz = uz * along - ux * offset, ground = GroundAt(s, zx, zz);
                s.Objects.Add(Thing("zone", "nofly" + (i + 1), zx, ground, zz, "kind", "nofly", "size", R1(zone * 2), "height", R1(Math.Min(60, s.H + 12))));
                closed.Add(new List<object> { R1(zx), R1(zz), R1(zone) });
                // Round it on the side with clear air, with room to spare.
                double clear = zone + 6, sideways = offset >= 0 ? -1 : 1;
                double wx = zx + uz * clear * sideways, wz = zz - ux * clear * sideways;
                double fromX = way.Count > 0 ? way[way.Count - 1][0] : 0, fromZ = way.Count > 0 ? way[way.Count - 1][1] : 0;
                if (!s.P.ClearFlight(fromX, fromZ, wx, wz, flyAt)) { sideways = -sideways; clear = zone + 6 + Math.Abs(offset) * 2; wx = zx + uz * clear * sideways; wz = zz - ux * clear * sideways; }
                way.Add(new[] { wx, wz });
            }
            double markGround = GroundAt(s, mx, mz);
            s.Objects.Add(Thing("pad", "mark", mx, markGround, mz, "size", 3.0));
            s.Rubric.Add(Scored("delivered", "drops_near", "Parcel within 2.5 m of the mark", 55, 1, 0, new Dictionary<string, object> { ["points"] = new List<object> { new List<object> { R1(mx), R1(mz) } }, ["radius"] = 2.5 },
                "Stop over the mark, come down low, and let the parcel go (B) only when the drone is still.", true));
            s.Rubric.Add(Scored("nofly", "inside_zones", "Time inside a no-fly zone", 25, 0, 4, new Dictionary<string, object> { ["zones"] = closed },
                "The red volumes are closed air. Plan a way round them before you take off; cutting a corner costs more than it saves."));
            s.Rubric.Add(Scored("battery", "battery_left", "Battery left", 10, 55, 15, null, "A heavy drone drinks its battery. Fly the short way round, at a steady speed."));

            TakeOff(s);
            foreach (double[] w in way) Fly(s, w[0], w[1], double.NaN);
            Fly(s, mx, mz, double.NaN);
            Climb(s, markGround + Math.Min(4, s.H), 0);
            Command(s, 2, "hold", true, "wait", 2.0);
            Command(s, 4, "drop", true, "wait", 4.0);
            Climb(s, s.H, 0);
            for (int i = way.Count - 1; i >= 0; i--) Fly(s, way[i][0], way[i][1], double.NaN);
            Home(s);
        }

        // ------------------------------------------------------------ the check

        /// <summary>
        /// Checks a built scenario against the place: every person, vehicle, fire, pad, pole and checkpoint stands on
        /// open ground the start can reach, and the scenario reads as an activity. "" when all is well, else the reason.
        /// </summary>
        public static string Validate(Dictionary<string, object> scenario, LocationProfile p)
        {
            ActivityDefinition a;
            try { a = ActivityDefinition.Parse(Json.Write(scenario)); }
            catch (FormatException e) { return e.Message; }
            if (a.Setup.Place != p.Place) return "the scenario is for \"" + a.Setup.Place + "\", the profile for \"" + p.Place + "\"";
            foreach (ActivityObject o in a.Setup.Objects)
            {
                if (o.Type == "zone" || o.Type == "water" || o.Type == "defect" || o.Type == "box") continue;
                if (!p.Open(o.X, o.Z, o.Type == "pole" ? o.Height + 1 : 2.5)) return o.Type + " " + o.Id + " at (" + R1(o.X) + ", " + R1(o.Z) + ") does not stand on open ground";
                foreach (double[] q in o.Path)
                    if (!p.Open(q[0], q[2])) return o.Type + " " + o.Id + " walks over ground that is not open";
            }
            if (!(scenario.TryGetValue("reference", out object reference) && reference is List<object> commands) || commands.Count < 3) return "no reference flight";
            return "";
        }
    }
}
