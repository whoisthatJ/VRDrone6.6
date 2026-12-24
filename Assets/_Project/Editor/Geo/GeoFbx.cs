using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// The meshes of a generated location as FBX files (D-L82), one file per layer, so that they open in Blender or
    /// Maya. A file is written with Unity's FBX Exporter and read back by Unity's model importer; what the importer
    /// makes is then put back into the form the builder made (<see cref="GeoFbxImport"/>): the same surface,
    /// 24 bytes a vertex where the builder packed them, and texture coordinates of four numbers whole again.
    ///
    /// <para>FBX holds texture coordinates of two numbers only, and numbers the sets it holds from nought without
    /// gaps. A set with more numbers (the name plates carry four) is written as two sets: its first two numbers in
    /// its own place, the other two in a set after all the others. Which set went where is in the name of the node
    /// the mesh hangs under ("full uv0+2": the rest of set 0 is in set 2), and the importer joins them again.</para>
    /// </summary>
    public static class GeoFbx
    {
        /// <summary>The node that holds the meshes the builder packed at 24 bytes a vertex, and the one that holds the rest.</summary>
        public const string LeanGroup = "lean", FullGroup = "full";

        public static bool Managed(string assetPath) =>
            assetPath.StartsWith("Assets/_Project/Locations/", StringComparison.Ordinal) && assetPath.Contains("/Generated/")
            && assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

        public static bool IsLean(Mesh mesh) =>
            mesh.HasVertexAttribute(VertexAttribute.Normal) && mesh.GetVertexAttributeFormat(VertexAttribute.Normal) == VertexAttributeFormat.SNorm8;

        /// <summary>
        /// Writes <paramref name="meshes"/> into the FBX file at <paramref name="assetPath"/> and imports it. Returns,
        /// for each mesh given, the mesh of the file that takes its place. Throws when a mesh does not come back
        /// with the surface it went in with.
        /// </summary>
        public static Dictionary<Mesh, Mesh> Write(string assetPath, IReadOnlyList<Mesh> meshes)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(assetPath));
            var made = new List<Mesh>();
            var nameOf = new Dictionary<Mesh, string>();
            try
            {
                var lean = new GameObject(LeanGroup).transform;
                var full = new GameObject(FullGroup).transform;
                lean.SetParent(root.transform, false);
                full.SetParent(root.transform, false);
                var used = new HashSet<string>(StringComparer.Ordinal);
                foreach (Mesh mesh in meshes)
                {
                    string name = string.IsNullOrEmpty(mesh.name) ? "mesh" : mesh.name;
                    for (int n = 2; !used.Add(name); n++) name = mesh.name + "~" + n;
                    nameOf[mesh] = name;
                    var node = new GameObject(name);
                    Mesh written = Split(mesh, out string where);
                    if (written != mesh) made.Add(written);
                    Transform group = IsLean(mesh) ? lean : full;
                    if (where.Length > 0)
                    {
                        string groupName = FullGroup + where;
                        group = root.transform.Find(groupName);
                        if (group == null) { group = new GameObject(groupName).transform; group.SetParent(root.transform, false); }
                    }
                    node.transform.SetParent(group, false);
                    node.AddComponent<MeshFilter>().sharedMesh = written;
                    node.AddComponent<MeshRenderer>();
                }
                if (File.Exists(assetPath)) AssetDatabase.DeleteAsset(assetPath);
                var options = new ExportModelOptions
                {
                    ExportFormat = ExportFormat.Binary, ModelAnimIncludeOption = Include.Model, ObjectPosition = ObjectPosition.WorldAbsolute,
                    UseMayaCompatibleNames = false, ExportUnrendered = true, KeepInstances = false,
                };
                if (ModelExporter.ExportObject(Path.GetFullPath(assetPath), root, options) == null) throw new IOException(assetPath + " was not written");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                foreach (Mesh m in made) UnityEngine.Object.DestroyImmediate(m);
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var read = new Dictionary<string, Mesh>(StringComparer.Ordinal);
            foreach (Mesh m in AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Mesh>())
            {
                if (read.ContainsKey(m.name)) throw new InvalidDataException($"{assetPath}: two meshes came back named '{m.name}'");
                read[m.name] = m;
            }
            var result = new Dictionary<Mesh, Mesh>();
            foreach (Mesh mesh in meshes)
            {
                if (!read.TryGetValue(nameOf[mesh], out Mesh back)) throw new InvalidDataException($"{assetPath}: '{nameOf[mesh]}' did not come back");
                string difference = Difference(mesh, back);
                if (difference != null) throw new InvalidDataException($"{assetPath}: '{nameOf[mesh]}' came back changed: {difference}");
                result[mesh] = back;
            }
            return result;
        }

        /// <summary>
        /// The mesh itself, or a copy of it whose texture coordinates of more than two numbers are spread over two sets
        /// and whose sets are numbered without gaps; <paramref name="where"/> says how (" uv0+2"), empty for the mesh itself.
        /// </summary>
        private static Mesh Split(Mesh mesh, out string where)
        {
            where = "";
            var sets = new List<int>();
            for (int set = 0; set < 8; set++) if (mesh.HasVertexAttribute(VertexAttribute.TexCoord0 + set)) sets.Add(set);
            bool wide = sets.Any(s => mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + s) > 2);
            if (!wide) return mesh;
            if (IsLean(mesh)) throw new NotSupportedException(mesh.name + ": a packed mesh with texture coordinates of more than two numbers");
            for (int i = 0; i < sets.Count; i++) if (sets[i] != i) throw new NotSupportedException(mesh.name + ": its texture coordinate sets are not numbered from nought without gaps");
            Mesh copy = UnityEngine.Object.Instantiate(mesh);
            copy.name = mesh.name;
            var four = new List<Vector4>();
            int next = sets.Count;
            foreach (int set in sets)
            {
                if (mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + set) <= 2) continue;
                if (next > 7) throw new NotSupportedException(mesh.name + ": no texture coordinate set is left free");
                mesh.GetUVs(set, four);
                copy.SetUVs(set, four.Select(v => new Vector2(v.x, v.y)).ToList());
                copy.SetUVs(next, four.Select(v => new Vector2(v.z, v.w)).ToList());
                where += $" uv{set}+{next}";
                next++;
            }
            return copy;
        }

        /// <summary>The pairs (set, set that holds its other two numbers) in a group node's name.</summary>
        public static List<(int set, int rest)> Joins(string groupName)
        {
            var joins = new List<(int, int)>();
            foreach (string word in groupName.Split(' '))
            {
                if (!word.StartsWith("uv", StringComparison.Ordinal)) continue;
                string[] parts = word.Substring(2).Split('+');
                if (parts.Length == 2 && int.TryParse(parts[0], out int set) && int.TryParse(parts[1], out int rest)) joins.Add((set, rest));
            }
            return joins;
        }

        /// <summary>
        /// What differs between a mesh as built and as it came back from its file; null when nothing does. The file
        /// does not keep the order of the vertices, and vertices that are the same in every respect come back as one,
        /// so it is the surface that is compared: its triangles, their area, where they are, which way they face,
        /// how the picture lies on them and their colours.
        /// </summary>
        public static string Difference(Mesh built, Mesh back)
        {
            if (built.subMeshCount != back.subMeshCount) return $"parts {built.subMeshCount} -> {back.subMeshCount}";
            if (back.vertexCount > built.vertexCount) return $"vertices {built.vertexCount} -> {back.vertexCount}";
            for (int set = 0; set < 8; set++)
            {
                var attribute = VertexAttribute.TexCoord0 + set;
                int da = built.HasVertexAttribute(attribute) ? built.GetVertexAttributeDimension(attribute) : 0;
                int db = back.HasVertexAttribute(attribute) ? back.GetVertexAttributeDimension(attribute) : 0;
                if (da != db) return $"texture coordinates {set}: {da} numbers -> {db}";
            }
            if (built.HasVertexAttribute(VertexAttribute.Color) != back.HasVertexAttribute(VertexAttribute.Color)) return "colours";
            if (IsLean(built) != IsLean(back)) return "packing";
            if (IsLean(built) && built.GetVertexBufferStride(0) != back.GetVertexBufferStride(0)) return $"bytes a vertex {built.GetVertexBufferStride(0)} -> {back.GetVertexBufferStride(0)}";
            Surface a = Surface.Of(built), b = Surface.Of(back);
            // A sliver of less than a square centimetre can close up on the centimetre grid of the file and is then
            // gone; more than one in two thousand triangles, or any triangle of a size to be seen, is a fault.
            long lost = a.Triangles - b.Triangles;
            if (lost < 0 || lost > Math.Max(1L, a.Triangles / 2000)) return $"triangles {a.Triangles} -> {b.Triangles}";
            double shift = a.Triangles > 0 ? (double)lost / a.Triangles : 0;        // how far a mean over the triangles may move for that
            // The file keeps positions in centimetres at single precision, so a vertex comes back up to a step of that
            // grid away: a tenth of a millimetre one kilometre out, half a millimetre four kilometres out.
            double far = Math.Max(built.bounds.min.magnitude, built.bounds.max.magnitude);
            double slip = 1e-4 + 1e-6 * far;
            double areaSlip = 1e-3 * Math.Max(1.0, a.Area) + 4.0 * slip * Math.Sqrt(Math.Max(1.0, a.Area) * Math.Max(1L, a.Triangles));
            if (Math.Abs(a.Area - b.Area) > areaSlip) return $"area {a.Area:0.###} -> {b.Area:0.###} m2";
            if ((a.Centre - b.Centre).magnitude > 2.0 * slip + shift * built.bounds.size.magnitude) return $"moved {(a.Centre - b.Centre).magnitude:0.#####} m";
            if ((a.Facing - b.Facing).magnitude > 2.0 * areaSlip) return "faces another way";
            // Unity's importer makes one vertex of two that stand in the same place and face within a degree or two of each other
            if ((a.Shading - b.Shading).magnitude > 3e-2 + 2.0 * shift) return "is shaded another way";
            if ((a.Picture - b.Picture).magnitude > (2e-3 + 2.0 * shift) * Math.Max(1f, a.Picture.magnitude)) return "its picture lies otherwise";
            if ((a.Colour - b.Colour).magnitude > (2e-2 + 2.0 * shift) * Math.Max(1f, a.Colour.magnitude)) return "is coloured otherwise";
            if ((built.bounds.min - back.bounds.min).magnitude > 4.0 * slip || (built.bounds.max - back.bounds.max).magnitude > 4.0 * slip) return "bounds";
            return null;
        }

        /// <summary>Sums over the triangles of a mesh that do not depend on the order of its vertices or triangles.</summary>
        private struct Surface
        {
            public long Triangles;
            public double Area;
            public Vector3 Centre, Facing, Shading;
            public Vector4 Picture, Colour;

            public static Surface Of(Mesh mesh)
            {
                var s = new Surface();
                Vector3[] p = mesh.vertices, n = mesh.normals;
                var uv = new List<Vector4>();
                mesh.GetUVs(0, uv);
                Color[] c = mesh.colors;
                double cx = 0, cy = 0, cz = 0, fx = 0, fy = 0, fz = 0, hx = 0, hy = 0, hz = 0, ux = 0, uy = 0, uz = 0, uw = 0, r = 0, g = 0, bl = 0, al = 0;
                for (int part = 0; part < mesh.subMeshCount; part++)
                {
                    int[] t = mesh.GetTriangles(part);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        int i0 = t[i], i1 = t[i + 1], i2 = t[i + 2];
                        Vector3 cross = Vector3.Cross(p[i1] - p[i0], p[i2] - p[i0]);
                        double area = cross.magnitude * 0.5;
                        if (area <= 1e-12) continue;                 // a triangle without area is not drawn, and the file may drop it
                        s.Triangles++;
                        s.Area += area;
                        Vector3 mid = (p[i0] + p[i1] + p[i2]) / 3f;
                        cx += mid.x; cy += mid.y; cz += mid.z;
                        fx += cross.x * 0.5; fy += cross.y * 0.5; fz += cross.z * 0.5;
                        if (n.Length == p.Length) { Vector3 m = (n[i0].normalized + n[i1].normalized + n[i2].normalized) / 3f; hx += m.x; hy += m.y; hz += m.z; }
                        if (uv.Count == p.Length) { Vector4 m = (uv[i0] + uv[i1] + uv[i2]) / 3f; ux += m.x; uy += m.y; uz += m.z; uw += m.w; }
                        if (c.Length == p.Length) { Color m = (c[i0] + c[i1] + c[i2]) / 3f; r += m.r; g += m.g; bl += m.b; al += m.a; }
                    }
                }
                double k = s.Triangles > 0 ? 1.0 / s.Triangles : 0;     // means over the triangles, each counting the same: a small one is not lost in the rounding of a large one
                s.Centre = new Vector3((float)(cx * k), (float)(cy * k), (float)(cz * k));
                s.Facing = new Vector3((float)fx, (float)fy, (float)fz);
                s.Shading = new Vector3((float)(hx * k), (float)(hy * k), (float)(hz * k));
                s.Picture = new Vector4((float)(ux * k), (float)(uy * k), (float)(uz * k), (float)(uw * k));
                s.Colour = new Vector4((float)(r * k), (float)(g * k), (float)(bl * k), (float)(al * k));
                return s;
            }
        }
    }

    /// <summary>How Unity reads the FBX files of generated locations, and what it does to the meshes afterwards (see <see cref="GeoFbx"/>).</summary>
    public sealed class GeoFbxImport : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => 50;
        public override uint GetVersion() => 5;

        private void OnPreprocessModel()
        {
            if (!GeoFbx.Managed(assetPath)) return;
            var m = (ModelImporter)assetImporter;
            m.globalScale = 1f;
            m.useFileScale = true;
            m.bakeAxisConversion = false;
            m.importBlendShapes = false;
            m.importVisibility = false;
            m.importCameras = false;
            m.importLights = false;
            m.preserveHierarchy = true;
            m.sortHierarchyByName = false;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.isReadable = true;
            m.optimizeMeshPolygons = false;
            m.optimizeMeshVertices = false;
            m.addCollider = false;
            m.keepQuads = false;
            m.weldVertices = false;
            m.indexFormat = ModelImporterIndexFormat.Auto;
            m.importNormals = ModelImporterNormals.Import;
            m.importBlendShapeNormals = ModelImporterNormals.None;
            m.importTangents = ModelImporterTangents.None;
            m.swapUVChannels = false;
            m.generateSecondaryUV = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = false;
            m.importConstraints = false;
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!GeoFbx.Managed(assetPath)) return;
            var two = new List<Vector2>();
            var rest = new List<Vector2>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null) continue;
                mesh.name = filter.name;
                string group = filter.transform.parent != null ? filter.transform.parent.name : "";
                // texture coordinates that were spread over two sets are one set again
                foreach ((int set, int other) in GeoFbx.Joins(group))
                {
                    mesh.GetUVs(set, two);
                    mesh.GetUVs(other, rest);
                    if (rest.Count != two.Count) throw new InvalidDataException($"{assetPath}: '{mesh.name}' has no texture coordinate set {other}");
                    var four = new List<Vector4>(two.Count);
                    for (int i = 0; i < two.Count; i++) four.Add(new Vector4(two[i].x, two[i].y, rest[i].x, rest[i].y));
                    mesh.SetUVs(set, four);
                    mesh.SetUVs(other, (List<Vector2>)null);
                }
                bool lean = group == GeoFbx.LeanGroup;
                if (lean) GeoMeshBuilder.PackLean(mesh);
                mesh.RecalculateBounds();
                // the file is a store of meshes: nothing draws the model itself
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer != null) UnityEngine.Object.DestroyImmediate(renderer, true);
            }
        }
    }
}
