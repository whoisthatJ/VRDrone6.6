using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Ushqyr.Track;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// Gate courses over a generated location (D-L55), as the Sphere District has them: a Sprint and a Pro, each a
    /// closed line with gates along it, flown in the location's flight scene. Nobody draws them: a course is a loop
    /// along the Core's real streets, found on the street graph and tested against what was built. It flies 3 m over
    /// the street where there is room, and climbs over the roofs, wires and trees where there is not.
    /// </summary>
    public static class LocationCourses
    {
        public sealed class Kind
        {
            public string Key, Name;
            /// <summary>Metres round, and the most the Core's size allows (times the side of a square of the Core's area).</summary>
            public float Length, Sides;
            public int Laps;
            /// <summary>Stretches flown over the roofs whether the street is free or not, as shares of the way round.</summary>
            public (float from, float to)[] Over;
        }

        public static readonly Kind Sprint = new() { Key = "sprint", Name = "Sprint", Length = 1500f, Sides = 2.2f, Laps = 2, Over = new (float, float)[0] };
        public static readonly Kind Pro = new() { Key = "pro", Name = "Pro", Length = 2900f, Sides = 3.4f, Laps = 2, Over = new[] { (0.28f, 0.4f), (0.62f, 0.76f) } };
        public static readonly Kind[] Kinds = { Sprint, Pro };

        public const float Low = 3f;              // the line's height over a street
        public const float Room = 2.2f;           // nothing solid within this of the line
        public const float OverTops = 7f;         // the line's height over whatever is highest near it, where it climbs
        public const float HopReach = 9f, HopOver = 4f;      // a hop clears what is within 9 m of the line by 4 m (a narrower hop was tried: its ramps met more)
        public const float Steepest = 0.5f;       // the line climbs or drops at most 1 m in 2
        public const float GateEvery = 115f;
        public const float Beyond = 150f;         // how far outside a narrow Core its side streets may be followed
        public const float FarBeyond = 450f;      // the same, in the last round of the search
        public const float MinStreet = 5f;      // a narrower street is not flown along

        /// <summary>Why each loop tried by the last <see cref="Build"/> was not taken.</summary>
        public static readonly List<string> Refused = new();

        public static string TrackId(string id, Kind kind) => kind.Key + "-" + id;
        public static string TrackPath(string id, Kind kind) => $"{Ushqyr.EditorTools.Builders.CourseLibrary.TrackDir}/{TrackId(id, kind)}.json";

        /// <summary>Writes the courses that can be laid over the built location; removes the file of one that cannot.</summary>
        public static List<string> WriteAll(Geodatabase db, GameObject root)
        {
            var written = new List<string>();
            foreach (var kind in Kinds)
            {
                var track = Build(db, root, kind);
                string path = TrackPath(db.Id, kind);
                if (track == null)
                {
                    if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                    continue;
                }
                File.WriteAllText(path, track.ToJson().Replace("\r\n", "\n"));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                written.Add(path);
            }
            return written;
        }

        /// <summary>The course of a kind over a built location, or null when its streets give no clear loop.</summary>
        public static TrackData Build(Geodatabase db, GameObject root, Kind kind)
        {
            Physics.SyncTransforms();
            Refused.Clear();
            var graph = new Streets(db);
            if (graph.Count < 8) return null;
            var air = new Air(db);
            float side = Mathf.Sqrt(Mathf.Max(db.CoreArea, 1f));
            float want = Mathf.Min(kind.Length, kind.Sides * side);
            Vector2 centre = LocationFlight.Centroid(db.Core);
            // every loop the streets give round a few centres, at several sizes; the one nearest the wanted length that is clear
            // first round the middle of the Core; if that gives nothing (a long, narrow Core has no middle to go round), round every part of it
            // and if that gives nothing either (a Core that is half river), look further outside it, for wider loops with fewer crossings
            for (int round = 0; round < 3; round++)
            {
                if (round > 0) graph = new Streets(db, round == 1 ? Beyond : FarBeyond);
                var found = round == 2 ? Loops(graph, Everywhere(db, side), side, 0.7f, 3, 4, 5) : Loops(graph, round == 0 ? Middle(centre, side) : Everywhere(db, side), side);
                foreach (var loop in found.Where(l => l.length >= want * 0.6f && l.length <= want * 1.4f).OrderBy(l => Mathf.Abs(l.length - want)).ThenBy(l => l.order).Take(24))
                {
                    var track = Course(db, air, kind, Knots(loop.points));
                    if (track != null) return track;
                }
            }
            return null;
        }

        /// <summary>The Core's centre and four places a little off it.</summary>
        public static Vector2[] Middle(Vector2 centre, float side)
        {
            float shift = side * 0.15f;
            return new[] { centre, centre + new Vector2(shift, 0f), centre - new Vector2(shift, 0f), centre + new Vector2(0f, shift), centre - new Vector2(0f, shift) };
        }

        /// <summary>Places all over the Core, a fifth of its side apart.</summary>
        public static Vector2[] Everywhere(Geodatabase db, float side)
        {
            var places = new List<Vector2>();
            float step = side * 0.2f;
            float west = db.Core.Min(p => p.x), east = db.Core.Max(p => p.x), south = db.Core.Min(p => p.y), north = db.Core.Max(p => p.y);
            for (float z = south + step / 2f; z < north; z += step)
                for (float x = west + step / 2f; x < east; x += step)
                    if (db.InCore(new Vector2(x, z))) places.Add(new Vector2(x, z));
            return places.ToArray();
        }

        /// <summary>The closed ways along the streets that the search finds, each once, with its length.</summary>
        public static List<(List<Vector2> points, float length, int order)> Loops(Streets graph, Vector2[] centres, float side, float widest = 0.46f, params int[] stopCounts)
        {
            if (stopCounts.Length == 0) stopCounts = new[] { 4, 5, 6 };
            var found = new List<(List<Vector2> points, float length, int order)>();
            var lengths = new HashSet<int>();
            foreach (var from in centres)
                for (float radius = side * 0.1f; radius <= side * widest; radius += side * 0.03f)
                    foreach (int stops in stopCounts)
                        for (int turn = 0; turn < 4; turn++)
                        {
                            var loop = graph.Loop(from, radius, turn * 2f * Mathf.PI / (stops * 4f), stops);
                            if (loop == null) continue;
                            float length = Length(loop);
                            if (lengths.Add(Mathf.RoundToInt(length))) found.Add((loop, length, found.Count));
                        }
            return found;
        }

        private static float Length(List<Vector2> loop)
        {
            float sum = 0f;
            for (int i = 0; i < loop.Count; i++) sum += Vector2.Distance(loop[i], loop[(i + 1) % loop.Count]);
            return sum;
        }

        /// <summary>A loop of street points as the knots of a line a quad can follow: corners cut, long runs divided.</summary>
        public static List<Vector2> Knots(List<Vector2> loop)
        {
            // only the points where the street turns
            var bends = new List<Vector2>();
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 a = loop[(i + loop.Count - 1) % loop.Count], b = loop[i], c = loop[(i + 1) % loop.Count];
                if (Vector2.Angle(b - a, c - b) > 8f) bends.Add(b);
            }
            if (bends.Count < 3) return new List<Vector2>(loop);
            // a corner becomes two points, one before it and one after: the line then rounds it inside the street crossing
            var cut = new List<Vector2>();
            for (int i = 0; i < bends.Count; i++)
            {
                Vector2 a = bends[(i + bends.Count - 1) % bends.Count], b = bends[i], c = bends[(i + 1) % bends.Count];
                float before = Vector2.Distance(a, b), after = Vector2.Distance(b, c);
                if (Vector2.Angle(b - a, c - b) < 30f || before < 6f || after < 6f) { cut.Add(b); continue; }
                cut.Add(b + (a - b).normalized * Mathf.Min(14f, before * 0.4f));
                cut.Add(b + (c - b).normalized * Mathf.Min(14f, after * 0.4f));
            }
            var knots = new List<Vector2>();
            for (int i = 0; i < cut.Count; i++)
            {
                Vector2 a = cut[i], b = cut[(i + 1) % cut.Count];
                if (knots.Count == 0 || Vector2.Distance(knots[^1], a) > 4f) knots.Add(a);
                int parts = Mathf.CeilToInt(Vector2.Distance(a, b) / 45f);
                for (int k = 1; k < parts; k++) knots.Add(Vector2.Lerp(a, b, k / (float)parts));
            }
            if (knots.Count > 1 && Vector2.Distance(knots[^1], knots[0]) <= 4f) knots.RemoveAt(knots.Count - 1);
            return knots;
        }

        private static TrackData Course(Geodatabase db, Air air, Kind kind, List<Vector2> flat)
        {
            int n = flat.Count;
            if (n < 6) return null;
            var ground = flat.Select(p => db.Y(db.Ground(p.x, p.y))).ToArray();
            // 0 = over the street, 1 = a hop over what stands in the street (a wire, a crown), 2 = over the roofs beside it
            var level = new int[n];
            var along = new float[n];
            for (int i = 1; i < n; i++) along[i] = along[i - 1] + Vector2.Distance(flat[i - 1], flat[i]);
            float flatLength = along[n - 1] + Vector2.Distance(flat[n - 1], flat[0]);
            foreach (var (from, to) in kind.Over)
                for (int i = 0; i < n; i++)
                    if (along[i] >= from * flatLength && along[i] <= to * flatLength) level[i] = 2;

            TrackData track = null;
            TrackRoute route = null;
            for (int pass = 0; pass < 8; pass++)
            {
                track = new TrackData { Id = TrackId(db.Id, kind), Name = db.Id + " " + kind.Name, Author = "Ushqyr", Environment = db.Id, Laps = kind.Laps };
                var r = track.Route;
                r.AirCourse = true;
                r.CorridorWidth = 5f;
                r.FlightHeight = 1.8f;
                r.GroundHeight = Mathf.Floor(ground.Min()) - 1f;          // gates hang 1.8 m under the line wherever it is
                var height = new float[n];
                for (int i = 0; i < n; i++)
                    height[i] = level[i] == 2 ? air.Top(flat[i], 25f) + OverTops : level[i] == 1 ? air.Top(flat[i], HopReach) + HopOver : ground[i] + Low;
                // no wall of a climb: the knots before and after something tall rise towards it (only ever upwards, so nothing cleared is lost)
                for (int sweep = 0; sweep < 4; sweep++)
                    for (int i = 0; i < 2 * n; i++)
                    {
                        int a = i % n, forward = (a + 1) % n, back = (a + n - 1) % n;
                        height[a] = Mathf.Max(height[a], height[forward] - Steepest * Vector2.Distance(flat[a], flat[forward]), height[back] - Steepest * Vector2.Distance(flat[a], flat[back]));
                    }
                for (int i = 0; i < n; i++)
                    r.Knots.Add(new RouteKnot { Position = new Vector3(flat[i].x, Mathf.Round(height[i] * 10f) / 10f, flat[i].y) });
                route = new TrackRoute(r);
                bool blocked = false;
                var was = (int[])level.Clone();
                for (float d = 0f; d < route.Length; d += 2f)
                {
                    Vector3 p = route.Sample(d).Position;
                    if (!air.Blocked(p)) continue;
                    // the knots either side of the place climb over it
                    int nearest = 0;
                    for (int i = 1; i < n; i++)
                        if ((r.Knots[i].Position - p).sqrMagnitude < (r.Knots[nearest].Position - p).sqrMagnitude) nearest = i;
                    int next = (nearest + 1) % n, previous = (nearest + n - 1) % n;
                    if (was[nearest] == 2 && was[next] == 2 && was[previous] == 2) { Refused.Add($"{flatLength:0} m: not clear at {p} even over the tops"); return null; }      // already over everything there, and still not clear
                    foreach (int i in new[] { nearest, next, previous }) level[i] = Mathf.Min(2, was[i] + 1);
                    blocked = true;
                }
                if (!blocked) break;
                if (pass == 7) { Refused.Add($"{flatLength:0} m: still not clear after 8 tries"); return null; }
            }
            if (kind.Over.Length == 0 && level.Count(l => l == 2) > n * 0.3f) { Refused.Add($"{flatLength:0} m: {level.Count(l => l == 2)} of {n} knots would be over the roofs"); return null; }      // a Sprint is a street course

            // the finish: a low, straight stretch of street with room for the start pad before it
            float finish = -1f;
            for (int i = 0; i < n && finish < 0f; i++)
            {
                bool calm = true;
                for (int k = -2; k <= 1; k++) calm &= level[((i + k) % n + n) % n] == 0;
                if (!calm) continue;
                float at = route.ClosestDistance(track.Route.Knots[i].Position);
                Vector3 ahead = route.Sample(at).FlatForward;
                for (float d = -40f; d <= 20f && calm; d += 4f)
                {
                    var p = route.Sample(route.Wrap(at + d));
                    calm = Vector3.Angle(p.FlatForward, ahead) < 12f && Mathf.Abs(p.Forward.y) < 0.12f;
                }
                if (calm) finish = at;
            }
            if (finish < 0f) { Refused.Add($"{flatLength:0} m: no low straight stretch for the start and finish"); return null; }

            var rd = track.Route;
            rd.Obstacles.Add(new RouteObstacle { Type = "Finish", Distance = finish, Color = "", IsCheckpoint = true });
            int gates = Mathf.Max(5, Mathf.RoundToInt(route.Length / GateEvery));
            for (int g = 1; g < gates; g++)
            {
                float d = route.Wrap(finish + route.Length * g / gates);
                var p = route.Sample(d);
                float over = p.Position.y - db.Y(db.Ground(p.Position.x, p.Position.z));
                if (over < Low + 1.5f && Mathf.Abs(p.Forward.y) < 0.1f)
                    rd.Obstacles.Add(new RouteObstacle { Type = g % 4 == 0 ? "Double" : "Single", Distance = d, Color = "red", IsCheckpoint = true });
                else
                    rd.Obstacles.Add(new RouteObstacle { Type = "HoloRing", Distance = d, Color = "", IsCheckpoint = true, Align3D = true });
            }
            rd.Obstacles.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            rd.FinishObstacle = rd.Obstacles.FindIndex(o => o.Type == "Finish");

            var pad = route.Sample(route.Wrap(finish - 26f));
            float padGround = db.Y(db.Ground(pad.Position.x, pad.Position.z));
            track.Spawn.Position = new Vector3(Round(pad.Position.x), Round(padGround + 0.15f), Round(pad.Position.z));
            track.Spawn.Yaw = Mathf.Round(Mathf.Atan2(pad.FlatForward.x, pad.FlatForward.z) * Mathf.Rad2Deg * 10f) / 10f;
            foreach (float back in new[] { -4.2f, 4.2f })
            {
                Vector3 at = pad.Position + pad.Right * 3f + pad.FlatForward * back;
                track.Props.Add(new PropData { Type = "Flag", Position = new Vector3(Round(at.x), Round(db.Y(db.Ground(at.x, at.z))), Round(at.z)), Euler = new Vector3(0f, track.Spawn.Yaw, 0f) });
            }
            return track;
        }

        private static float Round(float v) => Mathf.Round(v * 100f) / 100f;

        /// <summary>What a line through the air must keep clear of: everything with a collider, and the trees, which have none.</summary>
        public sealed class Air
        {
            private readonly Geodatabase db;
            private readonly Dictionary<(int, int), List<(Vector2 at, float foot, float bare, float top, float reach)>> trees = new();
            private const float Cell = 16f;

            public Air(Geodatabase db)
            {
                this.db = db;
                foreach (var t in db.Trees)
                {
                    float h = Mathf.Clamp(t.Height, 2f, 45f), crown = Mathf.Clamp(t.Crown, 1.5f, 14f);
                    bool pine = t.Species == "pine" || t.Species == "spruce" || t.Species == "fir";
                    float foot = db.Y(db.Ground(t.Position.x, t.Position.y));
                    var key = (Mathf.FloorToInt(t.Position.x / Cell), Mathf.FloorToInt(t.Position.y / Cell));
                    if (!trees.TryGetValue(key, out var list)) trees[key] = list = new();
                    list.Add((t.Position, foot, foot + (pine ? 0.25f : t.Species == "poplar" ? 0.18f : 0.35f) * h, foot + h, crown * 0.65f));
                }
            }

            private IEnumerable<(Vector2 at, float foot, float bare, float top, float reach)> Near(Vector2 p, float within)
            {
                int span = Mathf.CeilToInt((within + 10f) / Cell);
                int cx = Mathf.FloorToInt(p.x / Cell), cz = Mathf.FloorToInt(p.y / Cell);
                for (int x = cx - span; x <= cx + span; x++)
                    for (int z = cz - span; z <= cz + span; z++)
                        if (trees.TryGetValue((x, z), out var list))
                            foreach (var t in list) yield return t;
            }

            /// <summary>Whether a quad at a place would be within <see cref="Room"/> of something solid, or in a tree's crown.</summary>
            public bool Blocked(Vector3 p)
            {
                if (Physics.CheckSphere(p, Room)) return true;
                var flat = new Vector2(p.x, p.z);
                foreach (var t in Near(flat, 8f))
                {
                    float away = Vector2.Distance(flat, t.at);
                    if (away < 1.2f && p.y < t.top + 1f) return true;                                  // the trunk
                    if (away < t.reach + 1.2f && p.y > t.bare - 1.2f && p.y < t.top + 1.2f) return true;
                }
                return false;
            }

            /// <summary>The height of the highest thing within <paramref name="within"/> metres of a place: roofs, wires, crowns, the ground itself.</summary>
            public float Top(Vector2 p, float within)
            {
                float top = db.Y(db.Ground(p.x, p.y));
                for (float x = -within; x <= within; x += 5f)
                    for (float z = -within; z <= within; z += 5f)
                    {
                        if (x * x + z * z > within * within) continue;
                        // a ball wide enough that no wire slips between two of these lines
                        if (Physics.SphereCast(new Vector3(p.x + x, 5000f, p.y + z), 3f, Vector3.down, out var hit, 10000f)) top = Mathf.Max(top, hit.point.y);
                    }
                foreach (var t in Near(p, within))
                    if (Vector2.Distance(p, t.at) < within + t.reach) top = Mathf.Max(top, t.top);
                return top;
            }
        }

        /// <summary>The Core's streets wide enough to fly along, as a graph of their points.</summary>
        public sealed class Streets
        {
            private readonly List<Vector2> points = new();
            private readonly List<List<(int to, float cost)>> edges = new();
            private readonly Dictionary<(int, int), int> index = new();

            public int Count => points.Count;
            /// <summary>Why the last <see cref="Loop"/> gave nothing.</summary>
            public string Why = "";

            /// <param name="beyond">How far outside the Core a street may still be used (a narrow Core's side streets leave it at once).</param>
            public Streets(Geodatabase db, float beyond = 0f)
            {
                bool Inside(Vector2 p)
                {
                    if (db.InCore(p)) return true;
                    if (beyond <= 0f) return false;
                    for (int k = 0; k < 8; k++)
                        if (db.InCore(p + beyond * new Vector2(Mathf.Cos(k * Mathf.PI / 4f), Mathf.Sin(k * Mathf.PI / 4f)))) return true;
                    return false;
                }

                foreach (var road in db.Roads.OrderBy(r => r.Id, StringComparer.Ordinal))
                {
                    if (road.Tunnel || road.Bridge || road.Width < MinStreet || road.Centre.Length < 2) continue;
                    int last = -1;
                    foreach (var c in road.Centre)
                    {
                        var p = new Vector2(c.x, c.z);
                        if (!Inside(p)) { last = -1; continue; }
                        var key = (Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.y * 2f));
                        if (!index.TryGetValue(key, out int node))
                        {
                            index[key] = node = points.Count;
                            points.Add(p);
                            edges.Add(new List<(int, float)>());
                        }
                        if (last >= 0 && last != node)
                        {
                            // a wide street is the better way: there is room in it
                            float cost = Vector2.Distance(points[last], p) * (road.Width < 8f ? 1.6f : 1f);
                            edges[last].Add((node, cost));
                            edges[node].Add((last, cost));
                        }
                        last = node;
                    }
                }
                // only the largest piece of the network: a loop cannot leave it, and a stop must not land outside it
                var piece = new int[points.Count];
                int pieces = 0, largest = 0, largestSize = 0;
                for (int i = 0; i < points.Count; i++)
                {
                    if (piece[i] != 0) continue;
                    int size = 0;
                    var open = new Stack<int>();
                    open.Push(i);
                    piece[i] = ++pieces;
                    while (open.Count > 0)
                    {
                        int node = open.Pop();
                        size++;
                        foreach (var (next, _) in edges[node])
                            if (piece[next] == 0) { piece[next] = pieces; open.Push(next); }
                    }
                    if (size > largestSize) { largestSize = size; largest = pieces; }
                }
                for (int i = 0; i < points.Count; i++)
                    if (piece[i] != largest) edges[i].Clear();
                Connected = largestSize;
            }

            /// <summary>How many street points the largest connected piece has.</summary>
            public int Connected { get; private set; }

            private int Nearest(Vector2 p, float within)
            {
                int best = -1;
                float bestSqr = within * within;
                for (int i = 0; i < points.Count; i++)
                {
                    float sqr = (points[i] - p).sqrMagnitude;
                    if (sqr < bestSqr && edges[i].Count >= 3) { bestSqr = sqr; best = i; }      // a crossing: a way can leave it in more than one direction
                }
                return best;
            }

            /// <summary>
            /// A closed way along the streets round <paramref name="centre"/>: the street points nearest to
            /// <paramref name="stops"/> places on a circle, joined in order by the shortest ways that do not touch a
            /// point already used. Null when the streets give none.
            /// </summary>
            public List<Vector2> Loop(Vector2 centre, float radius, float phase, int stops)
            {
                var targets = new List<int>();
                for (int i = 0; i < stops; i++)
                {
                    float a = phase - i * 2f * Mathf.PI / stops;              // clockwise seen from above
                    int node = Nearest(centre + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius, radius * 0.9f);
                    if (node < 0 || targets.Contains(node)) { Why = node < 0 ? $"no street near stop {i}" : $"stops {i} and {targets.IndexOf(node)} are the same place"; return null; }
                    targets.Add(node);
                }
                var used = new HashSet<int>();
                var loop = new List<Vector2>();
                for (int i = 0; i < stops; i++)
                {
                    int from = targets[i], to = targets[(i + 1) % stops];
                    var barred = new HashSet<int>(used);
                    foreach (int t in targets) if (t != from && t != to) barred.Add(t);
                    barred.Remove(to);
                    var way = Way(from, to, barred);
                    if (way == null)
                    {
                        // how far the search got: the points it could reach from this stop
                        var seen = new HashSet<int> { from };
                        var open = new Stack<int>();
                        open.Push(from);
                        while (open.Count > 0)
                            foreach (var (next, _) in edges[open.Pop()])
                                if (!barred.Contains(next) && seen.Add(next)) open.Push(next);
                        Why = $"no way from stop {i} at {points[from]} (degree {edges[from].Count}) to {points[to]} (degree {edges[to].Count}): {seen.Count} points in reach, {barred.Count} barred; stops " + string.Join(" ", targets.Select(t => points[t].ToString("0")));
                        return null;
                    }
                    for (int k = 0; k < way.Count - 1; k++)
                    {
                        loop.Add(points[way[k]]);
                        if (k > 0 || i > 0) used.Add(way[k]);
                    }
                    if (i == 0) used.Remove(targets[0]);
                }
                return loop;
            }

            private List<int> Way(int from, int to, HashSet<int> barred)
            {
                var cost = new Dictionary<int, float> { [from] = 0f };
                var back = new Dictionary<int, int>();
                var open = new SortedSet<(float, int)> { (0f, from) };
                while (open.Count > 0)
                {
                    var (c, node) = open.Min;
                    open.Remove(open.Min);
                    if (node == to) break;
                    if (c > cost[node]) continue;
                    foreach (var (next, step) in edges[node])
                    {
                        if (barred.Contains(next)) continue;
                        float total = c + step;
                        if (cost.TryGetValue(next, out float known) && known <= total) continue;
                        cost[next] = total;
                        back[next] = node;
                        open.Add((total, next));
                    }
                }
                if (!back.ContainsKey(to)) return null;
                var way = new List<int> { to };
                while (way[^1] != from) way.Add(back[way[^1]]);
                way.Reverse();
                return way;
            }
        }
    }
}
