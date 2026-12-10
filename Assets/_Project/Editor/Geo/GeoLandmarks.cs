using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Ushqyr.Geo;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// Landmarks (LOCATIONS_PLAN.md §9): each is a model made on its own (by `python -m grgeo landmarks`, by an
    /// artist, or from a scan), put at its anchor. The generic buildings on the outlines it replaces are left out by
    /// <see cref="BuildingLayer"/>. A landmark whose model does not exist yet stays a generic building, with a note.
    /// </summary>
    public sealed class LandmarkLayer : ILayerGenerator
    {
        public const string PalettePrefix = "geo_";   // a material of this name takes a colour of the shared palette
        public LocationLayers Layer => LocationLayers.Landmarks;

        /// <summary>Acceptance (LOCATIONS_PLAN.md §9): the share of ground common to the model and the mapped outline.</summary>
        public const float MinOverlap = 0.8f;

        /// <summary>
        /// Ground common to a model (its mesh in its own axes: x right, y up, z front) and an outline (x right, y front),
        /// as a share of the ground either of them covers. Measured on a grid of at most 0.5 m.
        /// </summary>
        public static float Overlap(Mesh model, Vector2[] outline)
        {
            var v = model.vertices;
            var t = model.triangles;
            float x0 = outline.Min(p => p.x), x1 = outline.Max(p => p.x), z0 = outline.Min(p => p.y), z1 = outline.Max(p => p.y);
            foreach (var p in v) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
            float step = Mathf.Max(0.1f, Mathf.Min(0.5f, Mathf.Max(x1 - x0, z1 - z0) / 60f));
            int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step);
            var covered = new bool[nx * nz];
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector2 a = new(v[t[i]].x, v[t[i]].z), b = new(v[t[i + 1]].x, v[t[i + 1]].z), c = new(v[t[i + 2]].x, v[t[i + 2]].z);
                float den = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(den) < 1e-6f) continue;          // a wall: no ground under it
                int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - x0) / step)), i1 = Mathf.Min(nx - 1, Mathf.FloorToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - x0) / step));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - z0) / step)), j1 = Mathf.Min(nz - 1, Mathf.FloorToInt((Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - z0) / step));
                for (int ix = i0; ix <= i1; ix++)
                    for (int iz = j0; iz <= j1; iz++)
                    {
                        if (covered[ix * nz + iz]) continue;
                        float x = x0 + (ix + 0.5f) * step, z = z0 + (iz + 0.5f) * step;
                        float wa = ((b.y - c.y) * (x - c.x) + (c.x - b.x) * (z - c.y)) / den, wb = ((c.y - a.y) * (x - c.x) + (a.x - c.x) * (z - c.y)) / den;
                        if (wa >= 0f && wb >= 0f && wa + wb <= 1f) covered[ix * nz + iz] = true;
                    }
            }
            int both = 0, either = 0;
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    bool m = GeoPolygon.Contains(outline, new Vector2(x0 + (ix + 0.5f) * step, z0 + (iz + 0.5f) * step)), l = covered[ix * nz + iz];
                    if (m && l) both++;
                    if (m || l) either++;
                }
            return either == 0 ? 0f : both / (float)either;
        }

        public static bool HasModel(Geodatabase.Landmark lm) => !string.IsNullOrEmpty(lm.Model) && File.Exists(lm.Model);

        /// <summary>Map ids of the buildings that landmarks with a model stand in place of.</summary>
        public static HashSet<string> Replaced(Geodatabase db) => new(db.Landmarks.Where(HasModel).SelectMany(l => l.Replaces));

        public void Generate(BuildContext ctx, LayerReport report)
        {
            var db = ctx.Db;
            var parent = new GameObject("Landmarks").transform;
            parent.SetParent(ctx.Root, false);
            ulong hash = 1469598103934665603UL;
            foreach (var lm in db.Landmarks.OrderBy(l => l.Id, StringComparer.Ordinal))
            {
                if (!ctx.InReach(lm.Position.x, lm.Position.y)) continue;
                if (!HasModel(lm))
                {
                    ctx.Report.Notes.Add($"landmark {lm.Id} has no model yet ({lm.Model}): its outline stays a generic building");
                    continue;
                }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(lm.Model);
                if (model == null)
                {
                    ctx.Report.Notes.Add($"landmark {lm.Id}: {lm.Model} is not imported as a model");
                    continue;
                }
                var go = Place(ctx, lm, model, parent, out int triangles, ref hash);
                if (go == null) continue;
                report.Features++;
                report.Objects++;
                report.Triangles += triangles;
            }
            report.MeshHash = hash.ToString("x16");
        }

        private static GameObject Place(BuildContext ctx, Geodatabase.Landmark lm, GameObject model, Transform parent, out int triangles, ref ulong hash)
        {
            triangles = 0;
            var parts = new Dictionary<string, MeshFilter>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
                foreach (string suffix in new[] { "LOD0", "LOD1", "LOD2", "COL" })
                    if (mf.name.EndsWith("_" + suffix, StringComparison.Ordinal) && mf.sharedMesh != null) parts[suffix] = mf;
            if (!parts.ContainsKey("LOD0"))
            {
                ctx.Report.Notes.Add($"landmark {lm.Id}: the model has no {lm.Id}_LOD0");
                return null;
            }

            // it stands on the highest ground under it, like a generic building; its own base goes below that
            float y = ctx.GroundY(lm.Position.x, lm.Position.y);
            float turn = lm.Heading * Mathf.Deg2Rad;
            foreach (var p in lm.Outline)
            {
                float e = lm.Position.x + p.x * Mathf.Cos(turn) + p.y * Mathf.Sin(turn), n = lm.Position.y - p.x * Mathf.Sin(turn) + p.y * Mathf.Cos(turn);
                y = Mathf.Max(y, ctx.GroundY(e, n));
            }
            var go = new GameObject(lm.Id) { isStatic = true };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(lm.Position.x, y, lm.Position.y), Quaternion.Euler(0f, lm.Heading, 0f));
            var anchor = go.AddComponent<GeoAnchor>();
            anchor.landmarkId = lm.Id;
            anchor.nameKk = lm.Name?.Kk;
            anchor.nameRu = lm.Name?.Ru;
            anchor.nameEn = lm.Name?.En;
            anchor.tier = lm.Tier;
            anchor.mode = lm.Mode;
            anchor.latitude = lm.Latitude;
            anchor.longitude = lm.Longitude;
            anchor.heading = lm.Heading;
            anchor.replaces = lm.Replaces;
            anchor.outlineOverlap = lm.Outline.Length >= 3 ? Overlap(Baked(parts.TryGetValue("COL", out var shape) ? shape : parts["LOD0"], model.transform, out _), lm.Outline) : 1f;
            if (anchor.outlineOverlap < MinOverlap)
                ctx.Report.Notes.Add($"landmark {lm.Id}: its model shares only {anchor.outlineOverlap:0.00} of its ground outline with the map's ({MinOverlap:0.0} is required)");

            var levels = new List<LOD>();
            float[] shares = { 0.12f, 0.03f, 0.004f };       // of the screen's height: below the last the landmark is not drawn
            int k = 0;
            foreach (string suffix in new[] { "LOD0", "LOD1", "LOD2" })
            {
                if (!parts.TryGetValue(suffix, out var mf)) continue;
                var child = new GameObject(lm.Id + "_" + suffix) { isStatic = true };
                child.transform.SetParent(go.transform, false);
                var mesh = Baked(mf, model.transform, out Material[] materials);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                levels.Add(new LOD(shares[Mathf.Min(k, shares.Length - 1)], new Renderer[] { renderer }));
                if (k == 0) triangles = mesh.triangles.Length / 3;
                foreach (var v in mesh.vertices) unchecked { hash = (hash ^ (ulong)Mathf.RoundToInt(v.x * 100f + v.y * 1000f + v.z * 10f)) * 1099511628211UL; }
                k++;
            }
            if (levels.Count > 0)
            {
                var last = levels[levels.Count - 1];
                levels[levels.Count - 1] = new LOD(shares[shares.Length - 1], last.renderers);
                var group = go.AddComponent<LODGroup>();
                group.SetLODs(levels.ToArray());
                group.RecalculateBounds();
            }
            if (ctx.Options.Colliders)
            {
                var solid = new GameObject(lm.Id + "_COL") { isStatic = true };
                solid.transform.SetParent(go.transform, false);
                solid.AddComponent<MeshCollider>().sharedMesh = Baked(parts.TryGetValue("COL", out var col) ? col : parts["LOD0"], model.transform, out _);
            }
            return go;
        }

        /// <summary>
        /// A copy of a model's mesh in the model's own axes (whatever the importer put on the child), with the
        /// palette colours written into the texture coordinates of the parts whose material is named geo_&lt;colour&gt;.
        /// </summary>
        private static Mesh Baked(MeshFilter source, Transform root, out Material[] materials)
        {
            var from = source.sharedMesh;
            Matrix4x4 m = root.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var vertices = from.vertices;
            var normals = from.normals;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = m.MultiplyPoint3x4(vertices[i]);
            for (int i = 0; i < normals.Length; i++) normals[i] = m.MultiplyVector(normals[i]).normalized;
            var uv = from.uv.Length == vertices.Length ? from.uv : new Vector2[vertices.Length];
            var own = source.GetComponent<MeshRenderer>()?.sharedMaterials ?? new Material[0];
            var triangles = new List<int[]>();
            var used = new List<Material>();
            var palette = new List<int>();
            for (int s = 0; s < from.subMeshCount; s++)
            {
                int[] t = from.GetTriangles(s);
                string name = s < own.Length && own[s] != null ? own[s].name : PalettePrefix + "building";
                if (name.StartsWith(PalettePrefix, StringComparison.Ordinal))
                {
                    string colour = name.Substring(PalettePrefix.Length);
                    Vector2 at = GeoPalette.Has(colour) ? GeoPalette.Uv(colour) : GeoPalette.Uv("building");
                    foreach (int i in t) uv[i] = at;
                    palette.AddRange(t);
                }
                else
                {
                    triangles.Add(t);
                    used.Add(own[s]);
                }
            }
            if (palette.Count > 0)
            {
                triangles.Insert(0, palette.ToArray());
                used.Insert(0, GeoPalette.Material());
            }
            var mesh = new Mesh { name = from.name, indexFormat = vertices.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.vertices = vertices;
            if (normals.Length == vertices.Length) mesh.normals = normals;
            mesh.uv = uv;
            mesh.subMeshCount = triangles.Count;
            for (int s = 0; s < triangles.Count; s++) mesh.SetTriangles(triangles[s], s);
            if (normals.Length != vertices.Length) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            materials = used.ToArray();
            return mesh;
        }
    }
}
