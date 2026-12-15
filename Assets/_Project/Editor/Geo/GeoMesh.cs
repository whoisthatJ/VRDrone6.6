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
    public static class GeoPalette
    {
        public const int Width = 256, Height = 8192, SwatchPx = 32, SwatchSlots = 76, FloorPx = 36, Bays = 4;
        public const string TexturePath = "Assets/_Project/Art/Materials/Geo/GeoPalette.png";
        public const string MaterialPath = "Assets/_Project/Art/Materials/Geo/M_GeoPalette.mat";

        public static readonly (string name, Color32 colour)[] Entries =
        {
            ("ground", new Color32(150, 138, 112, 255)), ("carriageway", new Color32(72, 72, 76, 255)), ("sidewalk", new Color32(160, 158, 152, 255)),
            ("footway", new Color32(176, 168, 150, 255)), ("median", new Color32(110, 132, 86, 255)), ("building", new Color32(120, 116, 110, 255)),
            ("water", new Color32(64, 104, 132, 255)), ("grass", new Color32(108, 134, 78, 255)), ("forest", new Color32(62, 96, 58, 255)),
            ("bare", new Color32(176, 160, 126, 255)), ("crop", new Color32(150, 150, 92, 255)), ("yard", new Color32(144, 134, 116, 255)),
            ("shrub", new Color32(124, 132, 92, 255)), ("paved", new Color32(150, 148, 144, 255)), ("wetland", new Color32(96, 118, 100, 255)),
            ("rock", new Color32(128, 124, 120, 255)), ("snow", new Color32(236, 240, 244, 255)), ("sand", new Color32(206, 190, 150, 255)),
            ("park", new Color32(98, 136, 80, 255)),
            ("wall_panel_a", new Color32(196, 192, 182, 255)), ("wall_panel_b", new Color32(178, 184, 188, 255)), ("wall_panel_c", new Color32(204, 196, 170, 255)),
            ("wall_brick_a", new Color32(212, 208, 198, 255)), ("wall_brick_b", new Color32(168, 108, 86, 255)), ("wall_brick_c", new Color32(226, 220, 204, 255)),
            ("wall_house_a", new Color32(232, 226, 210, 255)), ("wall_house_b", new Color32(214, 200, 170, 255)), ("wall_house_c", new Color32(190, 204, 208, 255)),
            ("wall_public_a", new Color32(218, 200, 150, 255)), ("wall_public_b", new Color32(226, 216, 196, 255)), ("wall_public_c", new Color32(200, 170, 150, 255)),
            ("wall_generic_a", new Color32(186, 182, 174, 255)), ("wall_generic_b", new Color32(170, 172, 170, 255)), ("wall_generic_c", new Color32(198, 188, 172, 255)),
            ("wall_glass", new Color32(120, 150, 170, 255)), ("plinth", new Color32(104, 100, 96, 255)),
            ("roof_flat", new Color32(88, 86, 88, 255)), ("roof_red", new Color32(150, 74, 60, 255)), ("roof_green", new Color32(78, 112, 92, 255)),
            ("roof_grey", new Color32(128, 130, 134, 255)), ("roof_blue", new Color32(72, 100, 140, 255)),
            ("trunk", new Color32(92, 74, 58, 255)), ("leaf_poplar", new Color32(86, 128, 66, 255)), ("leaf_elm", new Color32(72, 112, 60, 255)),
            ("leaf_ash", new Color32(98, 132, 72, 255)), ("leaf_birch", new Color32(112, 144, 78, 255)), ("leaf_pine", new Color32(46, 84, 58, 255)),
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
        };

        /// <summary>A building kit's façade: which swatch family colours its walls, how many floors its band holds, and its measures.</summary>
        public sealed class Kit
        {
            public string Name, Family;
            public int Floors;
            public float FloorM, BayM;
            public int Row0;                 // the first pixel row of variant a; variants b and c follow
        }

        public static readonly Kit[] Kits =
        {
            // a tall wall repeats the floors over its ground floor (GeoLayers.Walls), so a band need not be as high as its buildings
            new Kit { Name = "panel5", Family = "wall_brick", Floors = 5, FloorM = 2.8f, BayM = 3.2f },
            new Kit { Name = "panel9", Family = "wall_panel", Floors = 7, FloorM = 2.8f, BayM = 3.2f },
            new Kit { Name = "private_house", Family = "wall_house", Floors = 2, FloorM = 2.9f, BayM = 3.4f },
            new Kit { Name = "public_soviet", Family = "wall_public", Floors = 5, FloorM = 3.6f, BayM = 3.6f },
            new Kit { Name = "generic", Family = "wall_generic", Floors = 6, FloorM = 3.0f, BayM = 3.2f },
            new Kit { Name = "office", Family = "wall_office", Floors = 6, FloorM = 3.4f, BayM = 3.0f },
            new Kit { Name = "modern_housing", Family = "wall_modern", Floors = 8, FloorM = 3.0f, BayM = 3.3f },
            new Kit { Name = "shop", Family = "wall_shop", Floors = 2, FloorM = 4.0f, BayM = 4.0f },
            new Kit { Name = "stalin", Family = "wall_stalin", Floors = 4, FloorM = 3.3f, BayM = 3.4f },
            new Kit { Name = "industrial", Family = "wall_industrial", Floors = 2, FloorM = 4.5f, BayM = 5.0f },
            new Kit { Name = "historic_south", Family = "wall_historic", Floors = 2, FloorM = 3.2f, BayM = 3.6f },
            new Kit { Name = "religious_generic", Family = "wall_religious", Floors = 3, FloorM = 4.0f, BayM = 4.0f },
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
                row += 3 * k.Floors * FloorPx;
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

        private static readonly HashSet<int> panes = new();
        private static int Key(Color32 c) => c.r << 16 | c.g << 8 | c.b;

        /// <summary>Whether a palette pixel is a window pane (known once the pixels have been painted).</summary>
        public static bool IsGlass(Color32 c) => panes.Contains(Key(c));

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

        /// <summary>The palette's pixels, row 0 first: the swatches, then every kit's façade bands.</summary>
        public static Color32[] Pixels()
        {
            var px = new Color32[Width * Height];
            var none = new Color32(255, 0, 255, 255);
            for (int i = 0; i < px.Length; i++) px[i] = none;
            for (int i = 0; i < Entries.Length; i++) Fill(px, 0, i * SwatchPx, Width, (i + 1) * SwatchPx, Entries[i].colour);
            foreach (var k in Kits)
                for (int v = 0; v < 3; v++)
                    Band(px, k, v);
            return px;
        }

        private static void Fill(Color32[] px, int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(Height, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(Width, x1); x++)
                    px[y * Width + x] = c;
        }

        private static Color32 Shade(Color32 c, float f) =>
            new((byte)Mathf.Clamp(c.r * f, 0, 255), (byte)Mathf.Clamp(c.g * f, 0, 255), (byte)Mathf.Clamp(c.b * f, 0, 255), 255);

        private static int Noise(int a, int b, int c)
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (int)(h & 0xff);
        }

        /// <summary>Paints one band: the wall, and on every floor of every bay a window, with what the kit adds (entrances, balconies, shop fronts, glass).</summary>
        private static void Band(Color32[] px, Kit k, int variant)
        {
            Color32 wall = Colour(k.Family + "_" + "abc"[variant]);
            int y0 = k.Row0 + variant * k.Floors * FloorPx, bay = Width / Bays;
            Fill(px, 0, y0, Width, y0 + k.Floors * FloorPx, wall);
            Color32 frame = new Color32(236, 236, 230, 255), door = new Color32(78, 62, 52, 255);
            bool panel = k.Name == "panel5" || k.Name == "panel9";
            Color32[] officeGlass = { new Color32(70, 110, 140, 255), new Color32(52, 62, 74, 255), new Color32(150, 126, 72, 255) };
            for (int f = 0; f < k.Floors; f++)
            {
                int fy = y0 + f * FloorPx;
                for (int b = 0; b < Bays; b++)
                {
                    int bx = b * bay, n = Noise(b, f, variant * 7 + k.Floors);
                    // a pane: dark, some with a pale curtain, a few warm
                    Color32 glass = n < 150 ? new Color32(56, 68, 82, 255) : n < 225 ? new Color32(104, 114, 120, 255) : new Color32(150, 136, 104, 255);
                    void Window(float x0, float y0f, float x1, float y1f, Color32 g, bool cross)
                    {
                        int ax = bx + Mathf.RoundToInt(x0 * bay), bx1 = bx + Mathf.RoundToInt(x1 * bay), ay = fy + Mathf.RoundToInt(y0f * FloorPx), by = fy + Mathf.RoundToInt(y1f * FloorPx);
                        Fill(px, ax - 1, ay - 1, bx1 + 1, by + 1, frame);
                        Fill(px, ax, ay, bx1, by, g);
                        panes.Add(Key(g));
                        Fill(px, ax, by - 1, bx1, by, Shade(g, 0.55f));                          // the lintel's shadow on the pane
                        if (cross) Fill(px, (ax + bx1) / 2, ay, (ax + bx1) / 2 + 1, by, frame);
                    }
                    void Box(float x0, float y0f, float x1, float y1f, Color32 c) =>
                        Fill(px, bx + Mathf.RoundToInt(x0 * bay), fy + Mathf.RoundToInt(y0f * FloorPx), bx + Mathf.RoundToInt(x1 * bay), fy + Mathf.RoundToInt(y1f * FloorPx), c);

                    if (panel)
                    {
                        Box(0f, 0f, 1f, 0.03f, Shade(wall, 0.86f));                              // the seam between floors
                        Box(0f, 0f, 0.016f, 1f, Shade(wall, 0.86f));                             // and between panels
                        if (f == 0 && b == 0) { Box(0.3f, 0f, 0.7f, 0.78f, door); Box(0.2f, 0.8f, 0.8f, 0.88f, Shade(wall, 0.7f)); }       // an entrance under its canopy
                        else if (f > 0 && (b % 2 == 1))
                        {
                            Window(0.2f, 0.36f, 0.8f, 0.84f, glass, true);
                            Box(0.1f, 0.04f, 0.9f, 0.4f, Shade(wall, n % 3 == 0 ? 0.8f : 1.08f));   // a balcony, glazed or painted as its owner liked
                            Box(0.1f, 0.38f, 0.9f, 0.41f, Shade(wall, 0.6f));
                        }
                        else Window(0.24f, 0.3f, 0.76f, 0.8f, glass, true);
                    }
                    else if (k.Name == "office")
                    {
                        Color32 pane = Shade(officeGlass[variant], 0.85f + (n % 5) * 0.05f);
                        panes.Add(Key(pane));
                        Box(0f, 0f, 1f, 1f, pane);
                        Box(0f, 0f, 1f, 0.1f, wall);                                             // the floor slab
                        Box(0f, 0f, 0.03f, 1f, wall);                                            // a mullion
                    }
                    else if (k.Name == "modern_housing")
                    {
                        Color32 seam = Shade(wall, 0.88f), tinted = new Color32(74, 96, 112, 255);
                        if (f == 0)
                        {
                            // shops in the podium: a glazed front under a dark band, a door in the first bay
                            Color32 podium = Shade(wall, 0.62f);
                            Box(0f, 0f, 1f, 1f, podium);
                            if (b == 0) { Box(0.32f, 0f, 0.68f, 0.76f, door); Box(0.49f, 0f, 0.51f, 0.76f, Shade(door, 0.6f)); }
                            else Window(0.06f, 0.05f, 0.94f, 0.74f, tinted, true);
                        }
                        else
                        {
                            Box(0f, 0f, 1f, 0.03f, seam);                                        // cassette cladding: a joint at every floor
                            Box(0f, 0f, 0.012f, 1f, seam);                                       // and every half bay
                            Box(0.5f, 0f, 0.512f, 1f, seam);
                            if (b % 2 == 1)
                            {
                                // a glazed balcony the full width of the bay, the same on every floor
                                Window(0.08f, 0.06f, 0.92f, 0.9f, Shade(tinted, 0.9f + (n % 4) * 0.06f), false);
                                Box(0.08f, 0.06f, 0.92f, 0.34f, Shade(wall, 0.78f));              // its solid lower part
                                Box(0.36f, 0.34f, 0.37f, 0.9f, frame);
                                Box(0.64f, 0.34f, 0.65f, 0.9f, frame);
                            }
                            else Window(0.22f, 0.26f, 0.78f, 0.84f, glass, false);
                        }
                    }
                    else if (k.Name == "shop")
                    {
                        if (f == 0) { Window(0.06f, 0.06f, 0.94f, 0.72f, new Color32(64, 80, 92, 255), true); Box(0.03f, 0.78f, 0.97f, 0.95f, Shade(wall, 0.72f)); }   // a shop front under a blank sign band
                        else Window(0.2f, 0.25f, 0.8f, 0.75f, glass, true);
                    }
                    else if (k.Name == "public_soviet")
                    {
                        if (f == 0 && b == 0) { Box(0.25f, 0f, 0.75f, 0.8f, door); Box(0.49f, 0f, 0.51f, 0.8f, Shade(door, 0.6f)); Box(0.15f, 0.82f, 0.85f, 0.9f, Shade(wall, 0.75f)); }
                        else Window(0.25f, 0.2f, 0.75f, 0.86f, glass, true);
                        Box(0f, 0.96f, 1f, 1f, Shade(wall, 0.9f));                               // a string course
                    }
                    else if (k.Name == "stalin")
                    {
                        Color32 trim = Shade(wall, 1.14f), groove = Shade(wall, 0.84f);
                        if (f == 0)
                        {
                            // a rusticated ground floor: grooves in the plaster, a door, and an arch into the yard
                            Box(0f, 0f, 1f, 1f, Shade(wall, 0.92f));
                            for (int g = 1; g < 6; g++) Box(0f, g / 6f, 1f, g / 6f + 0.03f, groove);
                            if (b == 0) { Box(0.32f, 0f, 0.68f, 0.78f, door); Box(0.26f, 0.78f, 0.74f, 0.86f, trim); }
                            else if (b == 2) { Box(0.16f, 0f, 0.84f, 0.74f, Shade(wall, 0.36f)); Box(0.24f, 0.74f, 0.76f, 0.84f, Shade(wall, 0.36f)); }
                            else Window(0.3f, 0.26f, 0.7f, 0.8f, glass, true);
                        }
                        else
                        {
                            Window(0.3f, 0.2f, 0.7f, 0.8f, glass, true);
                            Box(0.24f, 0.84f, 0.76f, 0.89f, trim);                               // a moulding over the window
                            Box(0.26f, 0.13f, 0.74f, 0.17f, trim);                               // and a sill under it
                            if (b % 2 == 0) { Box(0f, 0f, 0.05f, 1f, trim); Box(0.95f, 0f, 1f, 1f, trim); }      // pilasters
                        }
                        Box(0f, 0.95f, 1f, 1f, trim);                                            // a cornice at every floor
                    }
                    else if (k.Name == "industrial")
                    {
                        // corrugated sheet: a ridge every eighth of a bay
                        for (int s = 1; s < 8; s += 2) Box(s / 8f, 0f, (s + 1) / 8f, 1f, Shade(wall, 0.92f));
                        if (f == 0)
                        {
                            Box(0f, 0f, 1f, 0.07f, Shade(wall, 0.6f));                           // a concrete base
                            if (b % 2 == 0)
                            {
                                Box(0.14f, 0f, 0.86f, 0.8f, Shade(wall, 0.52f));                 // a gate of two leaves
                                Box(0.495f, 0f, 0.505f, 0.8f, Shade(wall, 0.36f));
                                Box(0.12f, 0.8f, 0.88f, 0.84f, Shade(wall, 0.7f));
                            }
                        }
                        else if (b % 2 == 1) Window(0.08f, 0.46f, 0.92f, 0.74f, glass, false);   // a strip of glazing under the eaves
                        if (f == k.Floors - 1) Box(0f, 0.95f, 1f, 1f, Shade(wall, 0.7f));
                    }
                    else if (k.Name == "historic_south")
                    {
                        // fired brick in courses, few and small openings set deep
                        for (int g = 0; g < 9; g++) Box(0f, g / 9f, 1f, g / 9f + 0.028f, Shade(wall, 0.88f));
                        if (f == 0 && b == 0)
                        {
                            Box(0.3f, 0f, 0.7f, 0.82f, Shade(wall, 0.8f));                       // a portal niche round the door
                            Box(0.38f, 0f, 0.62f, 0.7f, door);
                        }
                        else if (b % 2 == 1) Window(0.36f, 0.34f, 0.64f, 0.76f, new Color32(48, 52, 58, 255), false);
                    }
                    else if (k.Name == "religious_generic")
                    {
                        Color32 trim = Shade(wall, 0.86f);
                        if (f == 0 && b == 0)
                        {
                            Box(0.24f, 0f, 0.76f, 0.9f, trim);                                   // a portal
                            Box(0.34f, 0f, 0.66f, 0.76f, door);
                            Box(0.495f, 0f, 0.505f, 0.76f, Shade(door, 0.6f));
                        }
                        else
                        {
                            // a tall narrow window that narrows towards its head
                            Window(0.38f, 0.14f, 0.62f, 0.76f, glass, false);
                            Window(0.42f, 0.76f, 0.58f, 0.86f, glass, false);
                        }
                        Box(0f, 0.96f, 1f, 1f, trim);
                        if (f == 0) Box(0f, 0f, 1f, 0.08f, trim);
                    }
                    else if (k.Name == "private_house")
                    {
                        if (f == 0 && b == 0) Box(0.36f, 0f, 0.64f, 0.72f, door);
                        else Window(0.3f, 0.3f, 0.7f, 0.76f, glass, true);
                        if (f == 0) Box(0f, 0f, 1f, 0.1f, Shade(wall, 0.72f));                   // a painted base
                    }
                    else
                    {
                        if (f == 0 && b == 0) Box(0.34f, 0f, 0.66f, 0.76f, door);
                        else Window(0.25f, 0.3f, 0.75f, 0.78f, glass, true);
                    }
                }
            }
        }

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
            importer.maxTextureSize = 8192;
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
