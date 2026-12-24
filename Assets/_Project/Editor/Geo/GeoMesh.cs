using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>Collects triangles for one mesh. Every vertex carries a palette colour through its UV (see <see cref="GeoPalette"/>).</summary>
    public sealed class GeoMeshBuilder
    {
        public readonly List<Vector3> Vertices = new();
        public readonly List<Vector3> Normals = new();
        public readonly List<Vector2> Uvs = new();
        public readonly List<int> Triangles = new();

        public int TriangleCount => Triangles.Count / 3;
        public bool IsEmpty => Triangles.Count == 0;

        public int Vertex(Vector3 p, Vector3 normal, Vector2 uv)
        {
            Vertices.Add(p);
            Normals.Add(normal);
            Uvs.Add(uv);
            return Vertices.Count - 1;
        }

        /// <summary>A flat triangle a, b, c; the face is seen from the side where they run clockwise.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 uv)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = Vertex(a, n, uv);
            Vertex(b, n, uv);
            Vertex(c, n, uv);
            Triangles.Add(i);
            Triangles.Add(i + 1);
            Triangles.Add(i + 2);
        }

        /// <summary>A flat quad a, b, c, d; the face is seen from the side where they run clockwise.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (n == Vector3.zero) n = Vector3.Cross(c - a, d - a).normalized;
            int i = Vertex(a, n, uv);
            Vertex(b, n, uv);
            Vertex(c, n, uv);
            Vertex(d, n, uv);
            Triangles.Add(i); Triangles.Add(i + 1); Triangles.Add(i + 2);
            Triangles.Add(i); Triangles.Add(i + 2); Triangles.Add(i + 3);
        }

        /// <summary>A flat quad with its own texture place at every corner.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = Vertex(a, n, ua);
            Vertex(b, n, ub);
            Vertex(c, n, uc);
            Vertex(d, n, ud);
            Triangles.Add(i); Triangles.Add(i + 1); Triangles.Add(i + 2);
            Triangles.Add(i); Triangles.Add(i + 2); Triangles.Add(i + 3);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            Pack(mesh, Vertices, Normals, Uvs);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct Packed
        {
            public Vector3 Position;
            public sbyte Nx, Ny, Nz, Nw;
            public Vector2 Uv;
        }

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };

        /// <summary>Writes the vertices at 24 bytes each, not 32: a direction needs no more than a byte an axis (half a degree).</summary>
        private static void Pack(Mesh mesh, IReadOnlyList<Vector3> vertices, IReadOnlyList<Vector3> normals, IReadOnlyList<Vector2> uvs)
        {
            int n = vertices.Count;
            var packed = new Unity.Collections.NativeArray<Packed>(n, Unity.Collections.Allocator.Temp, Unity.Collections.NativeArrayOptions.UninitializedMemory);
            for (int i = 0; i < n; i++)
            {
                Vector3 d = normals[i];
                packed[i] = new Packed { Position = vertices[i], Nx = Byte(d.x), Ny = Byte(d.y), Nz = Byte(d.z), Nw = 0, Uv = uvs[i] };
            }
            mesh.SetVertexBufferParams(n, Layout);
            mesh.SetVertexBufferData(packed, 0, 0, n);
            packed.Dispose();
        }

        /// <summary>Gives a built mesh the directions of a smooth surface (each vertex the mean of its faces), kept as lean as the rest.</summary>
        public static void SmoothNormals(Mesh mesh)
        {
            int[] triangles = mesh.triangles;
            mesh.RecalculateNormals();
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            Vector2[] uvs = mesh.uv;
            Pack(mesh, vertices, normals, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>Puts a mesh of one part (positions, directions, one set of texture coordinates) into the 24-byte form, its triangles kept.</summary>
        public static void PackLean(Mesh mesh)
        {
            int[] triangles = mesh.triangles;
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            Vector2[] uvs = mesh.uv;
            if (normals.Length != vertices.Length) normals = new Vector3[vertices.Length];
            if (uvs.Length != vertices.Length) uvs = new Vector2[vertices.Length];
            var format = mesh.indexFormat;
            mesh.Clear();
            mesh.indexFormat = format;
            Pack(mesh, vertices, normals, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private static sbyte Byte(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f);

        /// <summary>A number that changes when any vertex position (to the millimetre) or triangle changes.</summary>
        public ulong Hash()
        {
            ulong h = 1469598103934665603UL;
            void Mix(long v) { unchecked { h = (h ^ (ulong)v) * 1099511628211UL; } }
            foreach (var v in Vertices)
            {
                Mix((long)Math.Round(v.x * 1000.0));
                Mix((long)Math.Round(v.y * 1000.0));
                Mix((long)Math.Round(v.z * 1000.0));
            }
            foreach (int t in Triangles) Mix(t);
            return h;
        }
    }

    /// <summary>Plane geometry on (east, north) points.</summary>
    public static class GeoPolygon
    {
        public static float SignedArea(IReadOnlyList<Vector2> p)
        {
            double a = 0;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += (double)p[j].x * p[i].y - (double)p[i].x * p[j].y;
            return (float)(a * 0.5);
        }

        public static bool Contains(IReadOnlyList<Vector2> poly, Vector2 q)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].y > q.y) != (poly[j].y > q.y) && q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-12f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        public static float DistanceToPath(Vector2 p, IReadOnlyList<Vector2> path, bool closed)
        {
            float best = float.MaxValue;
            int n = path.Count;
            for (int i = 0; i < (closed ? n : n - 1); i++) best = Mathf.Min(best, DistanceToSegment(p, path[i], path[(i + 1) % n]));
            return best;
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        private static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float d1 = Cross(c, d, a), d2 = Cross(c, d, b), d3 = Cross(a, b, c), d4 = Cross(a, b, d);
            return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
        }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(a, b, p), d2 = Cross(b, c, p), d3 = Cross(c, a, p);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>
        /// Triangles of a polygon with holes, by ear clipping. Returns the points used (the outline anticlockwise, then
        /// each hole) and index triples that run anticlockwise seen from above (east right, north up).
        /// </summary>
        public static List<int> Triangulate(Vector2[] outer, Vector2[][] holes, out List<Vector2> points)
        {
            points = new List<Vector2>();
            var ring = new List<int>();
            var o = new List<Vector2>(outer);
            if (SignedArea(o) < 0) o.Reverse();
            foreach (var p in o) { ring.Add(points.Count); points.Add(p); }

            if (holes != null && holes.Length > 0)
            {
                var hs = new List<List<int>>();
                foreach (var hole in holes)
                {
                    if (hole == null || hole.Length < 3) continue;
                    var h = new List<Vector2>(hole);
                    if (SignedArea(h) > 0) h.Reverse();                    // holes run clockwise
                    var idx = new List<int>();
                    foreach (var p in h) { idx.Add(points.Count); points.Add(p); }
                    hs.Add(idx);
                }
                var pts = points;
                hs.Sort((a, b) => MaxX(b, pts).CompareTo(MaxX(a, pts)));   // the rightmost hole first
                foreach (var h in hs) ring = Bridge(ring, h, points, hs);
            }

            var tris = new List<int>();
            int guard = ring.Count * ring.Count + 16;
            while (ring.Count > 3 && guard-- > 0)
            {
                bool cut = false;
                for (int i = 0; i < ring.Count; i++)
                {
                    int ia = ring[(i + ring.Count - 1) % ring.Count], ib = ring[i], ic = ring[(i + 1) % ring.Count];
                    Vector2 a = points[ia], b = points[ib], c = points[ic];
                    if (Cross(a, b, c) <= 1e-9f) continue;                // a reflex or flat corner is not an ear
                    bool empty = true;
                    for (int k = 0; k < ring.Count && empty; k++)
                    {
                        int ip = ring[k];
                        if (ip == ia || ip == ib || ip == ic) continue;
                        // only an inward corner can block an ear; the two ends of a cut share a place, and this tells them apart
                        Vector2 p = points[ip], before = points[ring[(k + ring.Count - 1) % ring.Count]], after = points[ring[(k + 1) % ring.Count]];
                        if (Cross(before, p, after) > 1e-9f) continue;
                        if (InTriangle(p, a, b, c)) empty = false;
                    }
                    if (!empty) continue;
                    tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    ring.RemoveAt(i);
                    cut = true;
                    break;
                }
                if (!cut)
                {
                    // numerically stuck (a sliver): drop the flattest corner and go on
                    int worst = 0;
                    float least = float.MaxValue;
                    for (int i = 0; i < ring.Count; i++)
                    {
                        float c = Mathf.Abs(Cross(points[ring[(i + ring.Count - 1) % ring.Count]], points[ring[i]], points[ring[(i + 1) % ring.Count]]));
                        if (c < least) { least = c; worst = i; }
                    }
                    ring.RemoveAt(worst);
                }
            }
            if (ring.Count == 3 && Cross(points[ring[0]], points[ring[1]], points[ring[2]]) > 1e-9f) { tris.Add(ring[0]); tris.Add(ring[1]); tris.Add(ring[2]); }
            return tris;
        }

        private static float MaxX(List<int> ring, List<Vector2> pts)
        {
            float m = float.MinValue;
            foreach (int i in ring) m = Mathf.Max(m, pts[i].x);
            return m;
        }

        /// <summary>Joins a hole to the outline by a two-way cut between two points that see each other.</summary>
        private static List<int> Bridge(List<int> ring, List<int> hole, List<Vector2> pts, List<List<int>> allHoles)
        {
            int hi = 0;
            for (int i = 1; i < hole.Count; i++) if (pts[hole[i]].x > pts[hole[hi]].x) hi = i;
            Vector2 hp = pts[hole[hi]];
            int best = -1;
            float bestD = float.MaxValue;
            for (int pass = 0; pass < 2 && best < 0; pass++)
                for (int i = 0; i < ring.Count; i++)
                {
                    Vector2 rp = pts[ring[i]];
                    float d = (rp - hp).sqrMagnitude;
                    if (d >= bestD) continue;
                    if (pass == 0 && !Sees(hp, rp, ring, pts, allHoles)) continue;
                    best = i;
                    bestD = d;
                }
            var merged = new List<int>(ring.Count + hole.Count + 2);
            for (int i = 0; i <= best; i++) merged.Add(ring[i]);
            for (int k = 0; k <= hole.Count; k++) merged.Add(hole[(hi + k) % hole.Count]);
            for (int i = best; i < ring.Count; i++) merged.Add(ring[i]);
            return merged;
        }

        private static bool Sees(Vector2 a, Vector2 b, List<int> ring, List<Vector2> pts, List<List<int>> holes)
        {
            for (int i = 0; i < ring.Count; i++)
                if (SegmentsCross(a, b, pts[ring[i]], pts[ring[(i + 1) % ring.Count]])) return false;
            foreach (var h in holes)
                for (int i = 0; i < h.Count; i++)
                    if (SegmentsCross(a, b, pts[h[i]], pts[h[(i + 1) % h.Count]])) return false;
            // a cut that only touches a corner on its way is no good either
            foreach (var p in pts)
                if (p != a && p != b && DistanceToSegment(p, a, b) < 1e-4f) return false;
            return true;
        }
    }

    /// <summary>
    /// The colours and façades of generated geometry: one texture, one material. The lower part of the texture is plain
    /// colour swatches (one row each); above them lie the façade bands, one per building kit and colour variant. A band
    /// is four window bays wide and repeats sideways; upwards it holds the ground floor and the floors over it, so a
    /// wall takes as many floors of its band as it is high. Everything generated shares this material, so a city is
    /// drawn in few batches (the L0 performance spike: draw calls are the limit). The texture is drawn by this code.
    /// </summary>
    public static partial class GeoPalette
    {
        public const int Width = 512, Height = 16384, SwatchPx = 16, SwatchSlots = 128, FloorPx = 64, Bays = 4;
        public const string TexturePath = "Assets/_Project/Art/Materials/Geo/GeoPalette.png";
        public const string MaterialPath = "Assets/_Project/Art/Materials/Geo/M_GeoPalette.mat";

        public static readonly (string name, Color32 colour)[] Entries =
        {
            ("ground", new Color32(146, 136, 116, 255)), ("carriageway", new Color32(76, 75, 73, 255)), ("sidewalk", new Color32(158, 154, 148, 255)),
            ("footway", new Color32(170, 160, 146, 255)), ("median", new Color32(102, 120, 74, 255)), ("building", new Color32(120, 116, 110, 255)),
            ("water", new Color32(64, 104, 132, 255)), ("grass", new Color32(104, 120, 72, 255)), ("forest", new Color32(62, 96, 58, 255)),
            ("bare", new Color32(162, 150, 126, 255)), ("crop", new Color32(150, 150, 92, 255)), ("yard", new Color32(144, 134, 116, 255)),
            ("shrub", new Color32(124, 132, 92, 255)), ("paved", new Color32(150, 148, 144, 255)), ("wetland", new Color32(96, 118, 100, 255)),
            ("rock", new Color32(128, 124, 120, 255)), ("snow", new Color32(236, 240, 244, 255)), ("sand", new Color32(206, 190, 150, 255)),
            ("park", new Color32(92, 118, 68, 255)),
            ("wall_panel_a", new Color32(196, 192, 182, 255)), ("wall_panel_b", new Color32(178, 184, 188, 255)), ("wall_panel_c", new Color32(204, 196, 170, 255)),
            ("wall_brick_a", new Color32(212, 208, 198, 255)), ("wall_brick_b", new Color32(168, 108, 86, 255)), ("wall_brick_c", new Color32(226, 220, 204, 255)),
            ("wall_house_a", new Color32(232, 226, 210, 255)), ("wall_house_b", new Color32(214, 200, 170, 255)), ("wall_house_c", new Color32(190, 204, 208, 255)),
            ("wall_public_a", new Color32(218, 200, 150, 255)), ("wall_public_b", new Color32(226, 216, 196, 255)), ("wall_public_c", new Color32(200, 170, 150, 255)),
            ("wall_generic_a", new Color32(186, 182, 174, 255)), ("wall_generic_b", new Color32(170, 172, 170, 255)), ("wall_generic_c", new Color32(198, 188, 172, 255)),
            ("wall_glass", new Color32(120, 150, 170, 255)), ("plinth", new Color32(132, 126, 118, 255)),
            ("roof_flat", new Color32(88, 86, 88, 255)), ("roof_red", new Color32(150, 74, 60, 255)), ("roof_green", new Color32(78, 112, 92, 255)),
            ("roof_grey", new Color32(128, 130, 134, 255)), ("roof_blue", new Color32(72, 100, 140, 255)),
            ("trunk", new Color32(92, 74, 58, 255)), ("leaf_poplar", new Color32(84, 110, 58, 255)), ("leaf_elm", new Color32(72, 98, 52, 255)),
            ("leaf_ash", new Color32(92, 114, 60, 255)), ("leaf_birch", new Color32(104, 124, 66, 255)), ("leaf_pine", new Color32(46, 84, 58, 255)),
            ("concrete", new Color32(168, 166, 160, 255)), ("metal", new Color32(96, 100, 106, 255)), ("marking", new Color32(232, 232, 226, 255)),
            ("plate", new Color32(22, 70, 150, 255)),
            ("wall_shop_a", new Color32(206, 200, 190, 255)), ("wall_shop_b", new Color32(188, 180, 170, 255)), ("wall_shop_c", new Color32(214, 206, 186, 255)),
            ("wall_office_a", new Color32(150, 158, 164, 255)), ("wall_office_b", new Color32(96, 100, 106, 255)), ("wall_office_c", new Color32(170, 160, 140, 255)),
            ("wall_modern_a", new Color32(216, 200, 168, 255)), ("wall_modern_b", new Color32(156, 118, 90, 255)), ("wall_modern_c", new Color32(224, 224, 218, 255)),
            ("wall_stalin_a", new Color32(214, 178, 110, 255)), ("wall_stalin_b", new Color32(216, 172, 152, 255)), ("wall_stalin_c", new Color32(226, 208, 160, 255)),
            ("wall_industrial_a", new Color32(150, 160, 166, 255)), ("wall_industrial_b", new Color32(150, 110, 84, 255)), ("wall_industrial_c", new Color32(196, 196, 188, 255)),
            ("wall_historic_a", new Color32(176, 128, 92, 255)), ("wall_historic_b", new Color32(196, 166, 124, 255)), ("wall_historic_c", new Color32(204, 172, 132, 255)),
            ("wall_religious_a", new Color32(236, 232, 222, 255)), ("wall_religious_b", new Color32(206, 220, 228, 255)), ("wall_religious_c", new Color32(228, 214, 184, 255)),
            ("roof_gold", new Color32(196, 160, 72, 255)),
            ("rock_granite", new Color32(146, 140, 134, 255)), ("rock_red", new Color32(178, 112, 78, 255)), ("water_glacial", new Color32(46, 118, 124, 255)),
            // further wall colours, read off photographs of the ten cities (Docs/locations/<id>/photos.md)
            ("wall_brick_d", new Color32(196, 168, 130, 255)), ("wall_brick_e", new Color32(206, 188, 152, 255)),
            ("wall_panel_d", new Color32(218, 204, 172, 255)), ("wall_panel_e", new Color32(222, 222, 216, 255)),
            ("wall_house_d", new Color32(186, 150, 122, 255)),
            ("wall_public_d", new Color32(230, 228, 220, 255)), ("wall_public_e", new Color32(192, 182, 164, 255)),
            ("wall_generic_d", new Color32(206, 178, 142, 255)),
            ("wall_office_d", new Color32(212, 212, 206, 255)),
            ("wall_modern_d", new Color32(222, 206, 178, 255)), ("wall_modern_e", new Color32(190, 190, 184, 255)),
            ("wall_shop_d", new Color32(176, 180, 182, 255)),
            ("wall_stalin_d", new Color32(150, 146, 142, 255)), ("wall_stalin_e", new Color32(206, 212, 190, 255)),
            ("wall_curtain_a", new Color32(86, 142, 140, 255)), ("wall_curtain_b", new Color32(82, 124, 158, 255)),
            ("wall_curtain_c", new Color32(64, 82, 96, 255)), ("wall_curtain_d", new Color32(112, 156, 150, 255)),
            ("wall_band_a", new Color32(234, 236, 236, 255)), ("wall_band_b", new Color32(222, 216, 202, 255)),
            ("roof_bitumen", new Color32(112, 112, 112, 255)), ("roof_light", new Color32(162, 160, 154, 255)), ("roof_slate", new Color32(142, 142, 138, 255)),
            ("coping", new Color32(172, 172, 168, 255)),
            // what landmarks are made of
            ("lm_white", new Color32(238, 238, 232, 255)), ("lm_marble", new Color32(222, 220, 210, 255)), ("lm_cream", new Color32(226, 212, 182, 255)),
            ("lm_limestone", new Color32(214, 198, 164, 255)), ("lm_granite_red", new Color32(134, 82, 72, 255)), ("lm_granite_dark", new Color32(82, 80, 82, 255)), ("lm_granite_grey", new Color32(158, 156, 152, 255)),
            ("lm_gold", new Color32(204, 160, 62, 255)), ("lm_bronze", new Color32(112, 84, 52, 255)), ("lm_steel", new Color32(196, 200, 204, 255)),
            ("lm_turquoise", new Color32(58, 150, 160, 255)), ("lm_blue", new Color32(44, 92, 152, 255)),
            ("lm_brick", new Color32(192, 152, 108, 255)), ("lm_brick_red", new Color32(160, 82, 62, 255)),
            ("lm_shadow", new Color32(52, 50, 50, 255)), ("lm_membrane", new Color32(226, 226, 214, 255)), ("lm_granite_pink", new Color32(178, 148, 132, 255)), ("lm_tile_blue", new Color32(74, 138, 178, 255)), ("lm_clay", new Color32(184, 156, 118, 255)), ("lm_brick_shade", new Color32(146, 112, 80, 255)), ("lm_pale_blue", new Color32(176, 198, 222, 255)), ("lm_teal", new Color32(34, 148, 132, 255)),
            ("glass_clear", new Color32(74, 94, 110, 255)), ("glass_teal", new Color32(62, 146, 152, 255)), ("glass_blue", new Color32(62, 108, 156, 255)),
            ("glass_gold", new Color32(186, 146, 66, 255)), ("glass_dark", new Color32(44, 54, 64, 255)), ("glass_copper", new Color32(178, 112, 78, 255)),
        };

        private static readonly Dictionary<string, Vector2> uvs = new();
        private static readonly Dictionary<string, Kit> kits = new();
        private static Material material;

        static GeoPalette()
        {
            int row = SwatchSlots * SwatchPx;
            foreach (var k in Kits)
            {
                k.Row0 = row;
                row += k.Rows;
                kits[k.Name] = k;
            }
            if (row > Height) throw new InvalidOperationException("the façade bands do not fit the texture");
            for (int i = 0; i < Entries.Length; i++) uvs[Entries[i].name] = new Vector2(0.5f, (i + 0.5f) * SwatchPx / Height);
        }

        public static bool Has(string name) => uvs.ContainsKey(name);

        public static Vector2 Uv(string name) => uvs.TryGetValue(name, out Vector2 uv) ? uv : uvs["ground"];

        public static Color32 Colour(string name)
        {
            foreach (var e in Entries) if (e.name == name) return e.colour;
            return Entries[0].colour;
        }

        public static Kit KitOf(string name) => kits.TryGetValue(name ?? "", out var k) ? k : kits["generic"];

        /// <summary>
        /// The texture place of a point on a wall: <paramref name="along"/> metres along the outline and
        /// <paramref name="up"/> metres over the wall's foot, on a wall <paramref name="wallHeight"/> metres high.
        /// A wall higher than its band has floors is stretched to fit, so the top floor is never cut off the band.
        /// </summary>
        public static Vector2 WallUv(Kit kit, int variant, float along, float up, float wallHeight)
        {
            float floors = up / kit.FloorM, all = wallHeight / kit.FloorM;
            if (all > kit.Floors) floors *= kit.Floors / all;
            float row = kit.Row0 + variant * kit.Floors * FloorPx + Mathf.Clamp(floors, 0f, kit.Floors) * FloorPx;
            // half a pixel inside the band at both ends, so a neighbouring band never shows
            row = Mathf.Clamp(row, kit.Row0 + variant * kit.Floors * FloorPx + 0.5f, kit.Row0 + (variant + 1) * kit.Floors * FloorPx - 0.5f);
            return new Vector2(along / (kit.BayM * Bays), row / Height);
        }

        public static Texture2D Texture()
        {
            var px = Pixels();
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8, name = "GeoPalette" };
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>The palette's pixels, row 0 first: the swatches, then every kit's façade bands (GeoFacades.cs).</summary>
        public static Color32[] Pixels() => Paint().Colour;

        /// <summary>The shared material: the saved asset when it exists, otherwise one made in memory (tests, a clean clone).</summary>
        public static Material Material()
        {
            if (material != null) return material;
            material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) { GeoCityLook.Apply(material); return material; }
            material = Lit(Texture(), "M_GeoPalette");
            return material;
        }

        public static Material Lit(Texture2D texture, string name)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.08f);
            m.enableInstancing = true;
            return m;
        }

        /// <summary>Writes the texture and the material into the project (run again after changing the colours or the façades).</summary>
        [UnityEditor.MenuItem("Ushqyr/Locations/Write Palette Material")]
        public static void WriteAssets()
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(TexturePath));
            var tex = Texture();
            System.IO.File.WriteAllBytes(TexturePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEditor.AssetDatabase.ImportAsset(TexturePath);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(TexturePath);
            importer.maxTextureSize = 16384;
            importer.npotScale = UnityEditor.TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (existing == null) UnityEditor.AssetDatabase.CreateAsset(Lit(saved, "M_GeoPalette"), MaterialPath);
            else { existing.SetTexture("_BaseMap", saved); UnityEditor.EditorUtility.SetDirty(existing); }
            GeoCityLook.WriteAssets();
            GeoCityLook.Apply(UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MaterialPath));
            UnityEditor.AssetDatabase.SaveAssets();
            material = null;
        }
    }
}
