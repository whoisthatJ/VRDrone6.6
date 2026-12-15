using System.Collections.Generic;
using UnityEngine;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// The rock kit of a natural place (LOCATIONS_PLAN.md §10): boulders, slabs and bedded towers, put where the
    /// pipeline's slope rules say (grgeo/nature.py). Every shape is made here from its own number; none is a copy of
    /// a real rock. Rocks of a metre and more are solid.
    /// </summary>
    public sealed class RockLayer : ILayerGenerator
    {
        public const float SolidFrom = 1f, SeenTo = 900f, FarBeyond = 160f;
        public LocationLayers Layer => LocationLayers.Rocks;

        public void Generate(BuildContext ctx, LayerReport report)
        {
            Vector2 uv = GeoPalette.Uv(GeoPalette.Has(ctx.Db.LookOf("cliff")) ? ctx.Db.LookOf("cliff") : "rock_granite");
            var solid = new Dictionary<(int, int, int), GeoMeshBuilder>();
            foreach (var r in ctx.Db.Rocks)
            {
                float x = r.Position.x, z = r.Position.y;
                if (!ctx.InReach(x, z)) continue;
                var near = ctx.Chunk(x, z);
                var far = ctx.ChunkFar(x, z);
                // it stands in the lowest ground under it, so that no edge hangs over a slope
                float reach = r.Kind == "tower" ? r.Size * 0.3f : r.Size * 0.4f, y = ctx.GroundY(x, z);
                for (int k = 0; k < 4; k++) y = Mathf.Min(y, ctx.GroundY(x + (k == 0 ? reach : k == 1 ? -reach : 0f), z + (k == 2 ? reach : k == 3 ? -reach : 0f)));
                var foot = new Vector3(x, y, z);
                if (r.Kind == "tower")
                {
                    float buried = Mathf.Min(ctx.GroundY(x, z) - y, 12f) + 1f;
                    Tower(near, foot + Vector3.down, r.Size + buried, r.Seed, 11, 18, uv);
                    Tower(far, foot + Vector3.down, r.Size + buried, r.Seed, 6, 6, uv);
                }
                else
                {
                    bool round = r.Kind == "boulder";
                    Boulder(near, foot, r.Size, r.Seed, round, r.Size > 2.5f ? 2 : 1, uv);
                    Boulder(far, foot, r.Size, r.Seed, round, 0, uv);
                }
                if (ctx.Options.Colliders && r.Size >= SolidFrom)
                {
                    var key = ctx.ChunkKey(x, z);
                    if (!solid.TryGetValue(key, out var c)) solid[key] = c = new GeoMeshBuilder();
                    if (r.Kind == "tower") Tower(c, foot + Vector3.down, r.Size + Mathf.Min(ctx.GroundY(x, z) - y, 12f) + 1f, r.Seed, 8, 10, uv);
                    else Boulder(c, foot, r.Size, r.Seed, r.Kind == "boulder", 1, uv);
                }
                report.Features++;
            }
            ctx.Flush("Rocks", report, GeoPalette.Material(), false, SeenTo, true, FarBeyond);
            if (solid.Count == 0) return;
            var parent = new GameObject("RocksSolid").transform;
            parent.SetParent(ctx.Root, false);
            var keys = new List<(int, int, int)>(solid.Keys);
            keys.Sort();
            foreach (var key in keys)
            {
                var go = new GameObject($"RocksSolid_{(key.Item1 == 0 ? "c" : "r")}_{key.Item2}_{key.Item3}") { isStatic = true };
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshCollider>().sharedMesh = solid[key].ToMesh(go.name);
            }
        }

        private static float Rand(int seed, int k)
        {
            uint n = (uint)(seed * 7919 + k * 104729 + 13);
            n ^= n >> 13; n *= 0x5bd1e995; n ^= n >> 15; n *= 0x5bd1e995; n ^= n >> 13;
            return (n & 0xffff) / 65535f;
        }

        // an icosahedron split `level` times: 20, 80 or 320 faces
        private static readonly Dictionary<int, (Vector3[] points, int[] faces)> Balls = new();

        private static (Vector3[] points, int[] faces) Ball(int level)
        {
            if (Balls.TryGetValue(level, out var known)) return known;
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var p = new List<Vector3> { new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1) };
            for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
            var f = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int l = 0; l < level; l++)
            {
                var mids = new Dictionary<(int, int), int>();
                int Mid(int a, int b)
                {
                    var key = a < b ? (a, b) : (b, a);
                    if (!mids.TryGetValue(key, out int m)) { mids[key] = m = p.Count; p.Add(((p[a] + p[b]) * 0.5f).normalized); }
                    return m;
                }
                var g = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    g.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = g;
            }
            return Balls[level] = (p.ToArray(), f.ToArray());
        }

        /// <summary>
        /// A block <paramref name="size"/> metres across, a third of it in the ground: a ball cut by flat planes. A
        /// worn boulder is cut a little by six of them and shaded round; a slab is cut deep by nine, and its edges stay sharp.
        /// </summary>
        public static void Boulder(GeoMeshBuilder b, Vector3 foot, float size, int seed, bool round, int level, Vector2 uv)
        {
            var (points, faces) = Ball(level);
            int cuts = round ? 6 : 9;
            var planes = new Vector4[cuts];
            for (int k = 0; k < cuts; k++)
            {
                float lon = (k + Rand(seed, k) * 0.8f) * 2.4f, up = Rand(seed, k + 20) * 1.8f - 0.9f, flat = Mathf.Sqrt(1f - up * up);
                planes[k] = new Vector4(Mathf.Cos(lon) * flat, up, Mathf.Sin(lon) * flat, round ? 0.72f + 0.2f * Rand(seed, k + 40) : 0.45f + 0.4f * Rand(seed, k + 40));
            }
            float turn = Rand(seed, 60) * 360f;
            var scale = new Vector3(0.5f + 0.12f * Rand(seed, 61), round ? 0.38f + 0.16f * Rand(seed, 62) : 0.26f + 0.24f * Rand(seed, 62), 0.4f + 0.14f * Rand(seed, 63)) * size;
            var rot = Quaternion.Euler(round ? 0f : (Rand(seed, 64) - 0.5f) * 40f, turn, round ? 0f : (Rand(seed, 65) - 0.5f) * 40f);
            var at = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 d = points[i];
                float reach = 1f;
                foreach (var q in planes)
                {
                    float along = d.x * q.x + d.y * q.y + d.z * q.z;
                    if (along > 1e-3f) reach = Mathf.Min(reach, q.w / along);
                }
                at[i] = foot + Vector3.up * scale.y * 0.35f + rot * Vector3.Scale(d * reach, scale);
            }
            if (round)
            {
                int first = b.Vertices.Count;
                var normals = new Vector3[points.Length];
                for (int i = 0; i < faces.Length; i += 3)
                {
                    Vector3 n = Vector3.Cross(at[faces[i + 1]] - at[faces[i]], at[faces[i + 2]] - at[faces[i]]);
                    for (int k = 0; k < 3; k++) normals[faces[i + k]] += n;
                }
                for (int i = 0; i < points.Length; i++) b.Vertex(at[i], normals[i].normalized, uv);
                for (int i = 0; i < faces.Length; i++) b.Triangles.Add(first + faces[i]);
            }
            else
                for (int i = 0; i < faces.Length; i += 3) b.Triangle(at[faces[i]], at[faces[i + 1]], at[faces[i + 2]], uv);
        }

        /// <summary>
        /// A tower of bedded rock: rings one over the other, the hard beds standing out and the soft ones worn back,
        /// narrower to the top, its outline bent in and out the same way all the way up.
        /// </summary>
        public static void Tower(GeoMeshBuilder b, Vector3 foot, float height, int seed, int sides, int rings, Vector2 uv)
        {
            float radius = height * (0.2f + 0.12f * Rand(seed, 1));
            int first = b.Vertices.Count;
            for (int j = 0; j <= rings; j++)
            {
                float v = j / (float)rings;
                // the beds belong to the height, not to the ring: every detail level has the same ones
                float bed = Mathf.Sin(v * (9f + 5f * Rand(seed, 2)) * 2f + Rand(seed, 3) * 6f) * 0.09f + Mathf.Sin(v * 47f + seed) * 0.035f;
                float wide = radius * (Mathf.Lerp(1.15f, 0.55f, Mathf.Pow(v, 0.8f)) + bed) * (v > 0.94f ? 0.72f : 1f);
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    float bulge = 1f + 0.2f * Mathf.Sin(a * 2f + Rand(seed, 4) * 6f) + 0.13f * Mathf.Sin(a * 5f + Rand(seed, 5) * 6f + v * 1.5f);
                    b.Vertex(foot + new Vector3(Mathf.Cos(a) * wide * bulge + (Rand(seed, 6) - 0.5f) * height * 0.12f * v, height * v, Mathf.Sin(a) * wide * bulge), new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a)).normalized, uv);
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < sides; i++)
                {
                    int p = first + j * sides + i, q = first + j * sides + (i + 1) % sides, r = p + sides, s = q + sides;
                    b.Triangles.Add(p); b.Triangles.Add(r); b.Triangles.Add(q);
                    b.Triangles.Add(q); b.Triangles.Add(r); b.Triangles.Add(s);
                }
            Vector3 top = Vector3.zero;
            for (int i = 0; i < sides; i++) top += b.Vertices[first + rings * sides + i];
            int cap = b.Vertex(top / sides + Vector3.up * height * 0.02f, Vector3.up, uv);
            for (int i = 0; i < sides; i++) { b.Triangles.Add(cap); b.Triangles.Add(first + rings * sides + (i + 1) % sides); b.Triangles.Add(first + rings * sides + i); }
        }
    }
}
