using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ushqyr.Edu
{
    /// <summary>A tall thing of a place: where it stands (in the place's own frame), how tall it is, how wide.</summary>
    public sealed class LocationStructure
    {
        public double X, Z, Height, Size;
    }

    /// <summary>
    /// What a scenario needs to know about a place to lay itself out there (EDU_PLAN §7): the ground round the start
    /// point as a grid of cells, each with its height, whether somebody could stand there, and how much free air
    /// there is above it; which of it can be reached from the start over open ground; and the tall things.
    /// All of it is in the place's own frame: metres from the start point, x to the right, z ahead, y up.
    /// It is made by scanning the place (Ushqyr &gt; Edu &gt; Scan This Place) and kept as a file beside the scenarios.
    /// </summary>
    public sealed class LocationProfile
    {
        public const int Format = 1;
        /// <summary>The free air of a cell under the open sky.</summary>
        public const double OpenSky = 999;

        public string Place = "";
        /// <summary>The side of a cell, metres, and how many cells there are each way from the start.</summary>
        public double Step = 3;
        public int Half = 50;
        /// <summary>Per cell: the ground's height above the start point's ground, metres; NaN where there is no ground.</summary>
        public double[] Ground = new double[0];
        /// <summary>Per cell: free air above the ground, metres; 0 where something stands on it.</summary>
        public double[] Ceiling = new double[0];
        /// <summary>Per cell: the top of the highest thing over the ground there (a crate, a roof, a tree's crown), metres above that ground; 0 under the open sky.</summary>
        public double[] Top = new double[0];
        /// <summary>
        /// Per cell: how tall the wall (or fence) is between this cell and the next one to the east (+x) and to the
        /// north (+z), metres above the ground; 0 for none, <see cref="WallToTheRoof"/> for one with no way over.
        /// </summary>
        public double[] WallE = new double[0], WallN = new double[0];
        public const double WallToTheRoof = 99;
        /// <summary>Per cell: open ground that can be walked to from the start without climbing or going through a wall.</summary>
        public bool[] Reach = new bool[0];
        public readonly List<LocationStructure> Structures = new List<LocationStructure>();

        // ---- what only a real place has (LOCATIONS_PLAN §11); a hand-built venue's file leaves all of it out ----

        /// <summary>True when the file says where on Earth the start point is.</summary>
        public bool HasGeo;
        /// <summary>The start point: degrees north and east, metres above sea level; and where "ahead" points, degrees clockwise from north.</summary>
        public double Latitude, Longitude, AltitudeMsl, NorthHeadingDeg;
        /// <summary>The air's density at that height in the standard atmosphere, kg/m³.</summary>
        public double AirDensity = SeaLevelDensity;
        public const double SeaLevelDensity = 1.225;
        /// <summary>What the place is and allows, as plain words: "generated", "real_place", "outdoor", "free_flight".</summary>
        public readonly List<string> Flags = new List<string>();
        /// <summary>
        /// The obstacle map: cells <see cref="ObstacleStep"/> metres wide, <see cref="ObstacleHalf"/> each way from the
        /// start; per cell the top of the highest thing standing there, in half metres above its own ground (255 = 127.5 m or more).
        /// </summary>
        public double ObstacleStep = 2;
        public int ObstacleHalf;
        public byte[] Obstacles = new byte[0];
        /// <summary>Teaching no-fly zones: outlines in the place's frame (x, z pairs) with a name each.</summary>
        public readonly List<NoFlyZone> NoFly = new List<NoFlyZone>();

        public sealed class NoFlyZone
        {
            public string Name = "";
            public double[] Outline = new double[0];
        }

        /// <summary>Street names for the map, each once, the widest street first.</summary>
        public readonly List<MapLabel> Labels = new List<MapLabel>();

        public sealed class MapLabel
        {
            public string Kk = "", Ru = "", En = "";
            /// <summary>Where the name stands, and how far it is turned from "left to right" on the map, anticlockwise, -90 to 90 degrees.</summary>
            public double X, Z, Deg;
            /// <summary>How many metres of the street there are to write along.</summary>
            public double Room;

            /// <summary>
            /// The middle of the part of the street that lies inside a window of the map, and that part's length in metres;
            /// false when the street does not pass there.
            /// </summary>
            public bool Within(double x0, double z0, double x1, double z1, out double x, out double z, out double length)
            {
                double dx = Math.Cos(Deg * Math.PI / 180), dz = Math.Sin(Deg * Math.PI / 180), from = -Room / 2, to = Room / 2;
                x = X; z = Z; length = 0;
                foreach (var (at, way, low, high) in new[] { (X, dx, x0, x1), (Z, dz, z0, z1) })
                {
                    if (Math.Abs(way) < 1e-9)
                    {
                        if (at < low || at > high) return false;
                        continue;
                    }
                    double a = (low - at) / way, b = (high - at) / way;
                    from = Math.Max(from, Math.Min(a, b));
                    to = Math.Min(to, Math.Max(a, b));
                }
                length = to - from;
                if (length <= 0) return false;
                x = X + dx * (from + to) / 2;
                z = Z + dz * (from + to) / 2;
                return true;
            }

            /// <summary>The name in a language; where the map has none in it, Kazakh, then Russian, then English.</summary>
            public string In(string language)
            {
                string own = language == "ru" ? Ru : language == "en" ? En : Kk;
                return own.Length > 0 ? own : Kk.Length > 0 ? Kk : Ru.Length > 0 ? Ru : En;
            }
        }

        public int ObstacleSide => 2 * ObstacleHalf + 1;

        /// <summary>The top of the highest thing at a point, metres above the ground there; 0 in the open and outside the map.</summary>
        public double ObstacleAt(double x, double z)
        {
            if (Obstacles.Length == 0) return 0;
            int i = (int)Math.Round(x / ObstacleStep) + ObstacleHalf, j = (int)Math.Round(z / ObstacleStep) + ObstacleHalf;
            return i < 0 || j < 0 || i >= ObstacleSide || j >= ObstacleSide ? 0 : Obstacles[j * ObstacleSide + i] * 0.5;
        }

        /// <summary>The standard atmosphere's density at a height above sea level (the troposphere's formula).</summary>
        public static double StandardDensity(double altitudeMsl)
        {
            double t = 288.15 - 0.0065 * altitudeMsl, p = 101325.0 * Math.Pow(t / 288.15, 5.25588);
            return p / (287.058 * t);
        }

        public int Side => 2 * Half + 1;

        public int Cell(double x, double z)
        {
            int i = (int)Math.Round(x / Step) + Half, j = (int)Math.Round(z / Step) + Half;
            return i < 0 || j < 0 || i >= Side || j >= Side ? -1 : j * Side + i;
        }

        public void Centre(int cell, out double x, out double z)
        {
            x = (cell % Side - Half) * Step;
            z = (cell / Side - Half) * Step;
        }

        /// <summary>The ground's height at a point; 0 outside the scan.</summary>
        public double GroundAt(double x, double z)
        {
            int c = Cell(x, z);
            return c < 0 || double.IsNaN(Ground[c]) ? 0 : Ground[c];
        }

        /// <summary>Open ground, reachable from the start, with at least <paramref name="air"/> metres of free air above it.</summary>
        public bool Open(double x, double z, double air = 2.5)
        {
            int c = Cell(x, z);
            return c >= 0 && Reach[c] && Ceiling[c] >= air;
        }

        /// <summary>
        /// Can a drone fly level at <paramref name="height"/> metres above the start's ground straight from one point
        /// to the other, keeping <paramref name="margin"/> metres from whatever is below and above it?
        /// </summary>
        public bool ClearFlight(double x0, double z0, double x1, double z1, double height, double margin = 2.5)
        {
            double length = Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
            int steps = Math.Max(1, (int)Math.Ceiling(length / (Step * 0.4)));
            int before = -1;
            for (int k = 0; k <= steps; k++)
            {
                double u = (double)k / steps, x = x0 + (x1 - x0) * u, z = z0 + (z1 - z0) * u;
                // A wall between the cell just left and the one entered must be low enough to pass over.
                int now = Cell(x, z);
                if (now < 0) return false;
                if (before >= 0 && now != before && WallBetween(before, now) > 0 && height < WallBetween(before, now) + GroundAtCell(now) + margin) return false;
                before = now;
                // The drone has width: its neighbours across the line are looked at too.
                for (int side = -1; side <= 1; side++)
                {
                    double ox = length > 0 ? -(z1 - z0) / length * side * Step * 0.6 : 0, oz = length > 0 ? (x1 - x0) / length * side * Step * 0.6 : 0;
                    int c = Cell(x + ox, z + oz);
                    if (c < 0 || double.IsNaN(Ground[c])) return false;
                    // Above everything there, or between the ground and the lowest roof over it.
                    bool over = height >= Ground[c] + Top[c] + margin;
                    bool under = Ceiling[c] > 0 && height >= Ground[c] + margin && height <= Ground[c] + Ceiling[c] - margin;
                    if (!over && !under) return false;
                }
            }
            return true;
        }

        private double GroundAtCell(int c) => double.IsNaN(Ground[c]) ? 0 : Ground[c];

        /// <summary>The tallest wall on the way from one cell to a neighbour of it (a corner neighbour: by either way round).</summary>
        public double WallBetween(int a, int b)
        {
            int side = Side, ai = a % side, aj = a / side, bi = b % side, bj = b / side;
            if (WallE.Length == 0 || Math.Abs(ai - bi) > 1 || Math.Abs(aj - bj) > 1) return 0;
            double east(int i, int j) => WallE[j * side + i];
            double north(int i, int j) => WallN[j * side + i];
            if (aj == bj) return ai == bi ? 0 : east(Math.Min(ai, bi), aj);
            if (ai == bi) return north(ai, Math.Min(aj, bj));
            // Across a corner: the lower of the two ways round it, each as tall as its taller wall.
            int i0 = Math.Min(ai, bi), j0 = Math.Min(aj, bj);
            double viaRow = Math.Max(east(i0, aj), north(bi, j0)), viaColumn = Math.Max(north(ai, j0), east(i0, bj));
            return Math.Min(viaRow, viaColumn);
        }

        /// <summary>
        /// The lowest roof over the open ground within <paramref name="radius"/> of the start, when the start is indoors
        /// (most of that ground is under a roof); <see cref="OpenSky"/> outdoors.
        /// </summary>
        public double RoofNear(double radius)
        {
            double lowest = OpenSky;
            int cells = 0, roofed = 0;
            for (int c = 0; c < Ground.Length; c++)
            {
                if (!Reach[c]) continue;
                Centre(c, out double x, out double z);
                if (x * x + z * z > radius * radius) continue;
                cells++;
                if (Ceiling[c] >= OpenSky) continue;
                roofed++;
                if (Ceiling[c] < lowest) lowest = Ceiling[c];
            }
            // A tree or an awning by the start does not make the place a hall: most of the ground has to be covered.
            return roofed * 2 > cells ? lowest : OpenSky;
        }

        /// <summary>Every open, reachable cell with the air asked for, within the circle; in a fixed order.</summary>
        public List<int> OpenCells(double cx, double cz, double radius, double air = 2.5)
        {
            var cells = new List<int>();
            for (int c = 0; c < Ground.Length; c++)
            {
                if (!Reach[c] || Ceiling[c] < air) continue;
                Centre(c, out double x, out double z);
                if ((x - cx) * (x - cx) + (z - cz) * (z - cz) <= radius * radius) cells.Add(c);
            }
            return cells;
        }

        /// <summary>
        /// Finds what can be walked to from the start: open cells joined to it through open cells, the ground between
        /// two neighbours never stepping more than a metre.
        /// </summary>
        public void FindReach()
        {
            Reach = new bool[Ground.Length];
            int start = Cell(0, 0);
            if (start < 0 || Ground.Length == 0) return;
            // The start cell itself may hold the start pad: begin from the nearest open cell.
            int from = -1;
            double best = double.MaxValue;
            for (int c = 0; c < Ground.Length; c++)
            {
                if (double.IsNaN(Ground[c]) || Ceiling[c] < 2.5) continue;
                Centre(c, out double x, out double z);
                double d = x * x + z * z;
                if (d < best && Math.Abs(Ground[c]) < 1.5)
                {
                    best = d;
                    from = c;
                }
            }
            if (from < 0 || best > 15 * 15) return;
            var queue = new Queue<int>();
            Reach[from] = true;
            queue.Enqueue(from);
            int side = Side;
            while (queue.Count > 0)
            {
                int c = queue.Dequeue(), i = c % side, j = c / side;
                for (int k = 0; k < 4; k++)
                {
                    int ni = i + (k == 0 ? 1 : k == 1 ? -1 : 0), nj = j + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (ni < 0 || nj < 0 || ni >= side || nj >= side) continue;
                    int n = nj * side + ni;
                    if (Reach[n] || double.IsNaN(Ground[n]) || Ceiling[n] < 2.5 || Math.Abs(Ground[n] - Ground[c]) > 1.0 || WallBetween(c, n) > 0.6) continue;
                    Reach[n] = true;
                    queue.Enqueue(n);
                }
            }
        }

        /// <summary>Gathers the cells with something tall standing on them into structures: neighbours are one structure.</summary>
        public void FindStructures(double tallerThan = 5)
        {
            Structures.Clear();
            int side = Side;
            var seen = new bool[Top.Length];
            for (int c0 = 0; c0 < Top.Length; c0++)
            {
                if (seen[c0] || Top[c0] < tallerThan || Ceiling[c0] > 0) continue;
                var queue = new Queue<int>();
                queue.Enqueue(c0);
                seen[c0] = true;
                double sx = 0, sz = 0, height = 0;
                int n = 0;
                while (queue.Count > 0)
                {
                    int c = queue.Dequeue(), i = c % side, j = c / side;
                    Centre(c, out double x, out double z);
                    sx += x;
                    sz += z;
                    n++;
                    if (Top[c] > height) height = Top[c];
                    for (int k = 0; k < 4; k++)
                    {
                        int ni = i + (k == 0 ? 1 : k == 1 ? -1 : 0), nj = j + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (ni < 0 || nj < 0 || ni >= side || nj >= side) continue;
                        int m = nj * side + ni;
                        if (seen[m] || Top[m] < tallerThan || Ceiling[m] > 0) continue;
                        seen[m] = true;
                        queue.Enqueue(m);
                    }
                }
                Structures.Add(new LocationStructure { X = sx / n, Z = sz / n, Height = height, Size = Math.Sqrt(n) * Step });
            }
        }

        // ------------------------------------------------------------ the file

        public string ToJson()
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("{\n  \"format\": ").Append(Format).Append(",\n  \"place\": \"").Append(Place).Append("\",\n  \"step\": ").Append(Step.ToString("0.###", inv))
                .Append(",\n  \"half\": ").Append(Half).Append(",\n");
            // Decimetres, one row of cells a line; -9999 where there is no ground.
            void Rows(string name, Func<int, int> value)
            {
                sb.Append("  \"").Append(name).Append("\": [\n");
                for (int j = 0; j < Side; j++)
                {
                    sb.Append("    ");
                    for (int i = 0; i < Side; i++)
                    {
                        sb.Append(value(j * Side + i));
                        if (j < Side - 1 || i < Side - 1) sb.Append(',');
                    }
                    sb.Append('\n');
                }
                sb.Append("  ],\n");
            }
            Rows("ground", c => double.IsNaN(Ground[c]) ? -9999 : (int)Math.Round(Ground[c] * 10));
            Rows("ceiling", c => Ceiling[c] >= OpenSky ? 9990 : (int)Math.Round(Ceiling[c] * 10));
            Rows("top", c => (int)Math.Round(Top[c] * 10));
            Rows("wall_e", c => (int)Math.Round(WallE[c] * 10));
            Rows("wall_n", c => (int)Math.Round(WallN[c] * 10));
            if (HasGeo)
            {
                sb.Append("  \"geo\": {\"lat\": ").Append(Latitude.ToString("0.0000000", inv)).Append(", \"lon\": ").Append(Longitude.ToString("0.0000000", inv))
                    .Append(", \"alt_msl\": ").Append(AltitudeMsl.ToString("0.0", inv)).Append(", \"north_heading\": ").Append(NorthHeadingDeg.ToString("0.##", inv))
                    .Append(", \"air_density\": ").Append(AirDensity.ToString("0.0000", inv)).Append("},\n");
                sb.Append("  \"flags\": [");
                for (int i = 0; i < Flags.Count; i++) sb.Append(i > 0 ? ", " : "").Append('"').Append(Flags[i]).Append('"');
                sb.Append("],\n");
                sb.Append("  \"obstacles\": {\"step\": ").Append(ObstacleStep.ToString("0.###", inv)).Append(", \"half\": ").Append(ObstacleHalf)
                    .Append(", \"half_metres\": \"").Append(Convert.ToBase64String(Obstacles)).Append("\"},\n");
                sb.Append("  \"no_fly\": [");
                for (int i = 0; i < NoFly.Count; i++)
                {
                    sb.Append(i > 0 ? ", " : "").Append("{\"name\": \"").Append(NoFly[i].Name.Replace("\\", "").Replace("\"", "'")).Append("\", \"outline\": [");
                    for (int k = 0; k < NoFly[i].Outline.Length; k++) sb.Append(k > 0 ? ", " : "").Append(NoFly[i].Outline[k].ToString("0.#", inv));
                    sb.Append("]}");
                }
                sb.Append("],\n");
                if (Labels.Count > 0)
                {
                    string Plain(string s) => s.Replace("\\", "").Replace("\"", "'");
                    sb.Append("  \"labels\": [\n");
                    for (int i = 0; i < Labels.Count; i++)
                    {
                        MapLabel l = Labels[i];
                        sb.Append(i > 0 ? ",\n" : "").Append("    {\"x\": ").Append(l.X.ToString("0.#", inv)).Append(", \"z\": ").Append(l.Z.ToString("0.#", inv)).Append(", \"deg\": ").Append(l.Deg.ToString("0.#", inv))
                            .Append(", \"room\": ").Append(l.Room.ToString("0", inv)).Append(", \"kk\": \"").Append(Plain(l.Kk)).Append("\", \"ru\": \"").Append(Plain(l.Ru)).Append("\", \"en\": \"").Append(Plain(l.En)).Append("\"}");
                    }
                    sb.Append("\n  ],\n");
                }
            }
            sb.Length -= 2;
            sb.Append("\n}\n");
            return sb.ToString();
        }

        public static LocationProfile Parse(string json)
        {
            Dictionary<string, object> o = Json.ParseObject(json);
            if (Json.Num(o, "format", -1) != Format) throw new FormatException("location: \"format\" must be " + Format);
            var p = new LocationProfile { Place = Json.Str(o, "place", ""), Step = Json.Num(o, "step", 3), Half = (int)Json.Num(o, "half", 0) };
            if (p.Place.Length == 0 || p.Step <= 0 || p.Half < 1 || p.Half > 400) throw new FormatException("location: a place, a step above 0 and a half between 1 and 400 are needed");
            int cells = p.Side * p.Side;
            double[] Read(string name)
            {
                List<object> raw = Json.Arr(o, name);
                if (raw == null || raw.Count != cells) throw new FormatException("location " + p.Place + ": \"" + name + "\" must hold " + cells + " numbers");
                var values = new double[cells];
                for (int i = 0; i < cells; i++) values[i] = raw[i] is double v ? v : throw new FormatException("location " + p.Place + ": \"" + name + "\" holds something that is not a number");
                return values;
            }
            p.Ground = Read("ground");
            p.Ceiling = Read("ceiling");
            p.Top = Read("top");
            p.WallE = Read("wall_e");
            p.WallN = Read("wall_n");
            for (int i = 0; i < cells; i++)
            {
                p.WallE[i] /= 10.0;
                p.WallN[i] /= 10.0;
                p.Ground[i] = p.Ground[i] <= -9999 ? double.NaN : p.Ground[i] / 10.0;
                p.Ceiling[i] = p.Ceiling[i] >= 9990 ? OpenSky : p.Ceiling[i] / 10.0;
                p.Top[i] /= 10.0;
            }
            Dictionary<string, object> geo = Json.Obj(o, "geo");
            if (geo != null)
            {
                p.HasGeo = true;
                p.Latitude = Json.Num(geo, "lat", 0);
                p.Longitude = Json.Num(geo, "lon", 0);
                p.AltitudeMsl = Json.Num(geo, "alt_msl", 0);
                p.NorthHeadingDeg = Json.Num(geo, "north_heading", 0);
                p.AirDensity = Json.Num(geo, "air_density", SeaLevelDensity);
                if (Math.Abs(p.Latitude) > 90 || Math.Abs(p.Longitude) > 180 || p.AirDensity <= 0.3 || p.AirDensity > 1.5)
                    throw new FormatException("location " + p.Place + ": \"geo\" holds a place that is not on Earth or air that is not air");
                List<object> flags = Json.Arr(o, "flags");
                if (flags != null) foreach (object f in flags) if (f is string word) p.Flags.Add(word);
                Dictionary<string, object> obstacles = Json.Obj(o, "obstacles");
                if (obstacles != null)
                {
                    p.ObstacleStep = Json.Num(obstacles, "step", 2);
                    p.ObstacleHalf = (int)Json.Num(obstacles, "half", 0);
                    try { p.Obstacles = Convert.FromBase64String(Json.Str(obstacles, "half_metres", "")); }
                    catch (FormatException) { throw new FormatException("location " + p.Place + ": the obstacle map cannot be read"); }
                    if (p.ObstacleStep <= 0 || p.ObstacleHalf < 1 || p.Obstacles.Length != p.ObstacleSide * p.ObstacleSide)
                        throw new FormatException("location " + p.Place + ": the obstacle map must hold " + p.ObstacleSide * p.ObstacleSide + " cells");
                }
                List<object> zones = Json.Arr(o, "no_fly");
                if (zones != null)
                    foreach (object z in zones)
                    {
                        if (!(z is Dictionary<string, object> zone)) continue;
                        List<object> outline = Json.Arr(zone, "outline");
                        if (outline == null || outline.Count < 6 || outline.Count % 2 != 0) throw new FormatException("location " + p.Place + ": a no-fly zone needs an outline of three points or more");
                        var points = new double[outline.Count];
                        for (int i = 0; i < points.Length; i++) points[i] = outline[i] is double v ? v : throw new FormatException("location " + p.Place + ": a no-fly outline holds something that is not a number");
                        p.NoFly.Add(new NoFlyZone { Name = Json.Str(zone, "name", ""), Outline = points });
                    }
                List<object> labels = Json.Arr(o, "labels");
                if (labels != null)
                    foreach (object item in labels)
                        if (item is Dictionary<string, object> l)
                            p.Labels.Add(new MapLabel { X = Json.Num(l, "x", 0), Z = Json.Num(l, "z", 0), Deg = Json.Num(l, "deg", 0), Room = Json.Num(l, "room", 0), Kk = Json.Str(l, "kk", ""), Ru = Json.Str(l, "ru", ""), En = Json.Str(l, "en", "") });
            }
            p.FindReach();
            p.FindStructures();
            return p;
        }
    }
}
