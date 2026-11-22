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
            p.FindReach();
            p.FindStructures();
            return p;
        }
    }
}
