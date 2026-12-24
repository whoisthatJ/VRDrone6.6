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
    /// A generated location kept once on disk (D-L53): its meshes in FBX files, one per layer (D-L82), and its
    /// objects as a prefab that refers to them. The materials and pictures a layer makes for itself (the ground's)
    /// are in an asset file beside its FBX file. The scenes of a location (the benchmark scene, the flight scene)
    /// hold only an instance of that prefab, so they are small and share the same meshes. Everything is written under
    /// <c>Generated/World</c>.
    /// </summary>
    public static class LocationWorld
    {
        public const string SolidLayer = "TrackGeometry";

        public static string FolderOf(string id) => LocationScenes.FolderOf(id) + "/World";
        public static string PrefabPath(string id) => $"{FolderOf(id)}/{id}.prefab";
        public static string MeshPath(string id, string layer) => $"{FolderOf(id)}/{layer}.fbx";
        /// <summary>The file of the materials and pictures a layer made for itself; most layers have none.</summary>
        public static string LooksPath(string id, string layer) => $"{FolderOf(id)}/{layer}.asset";

        /// <summary>
        /// Builds the location and writes it as its world prefab, every object on <paramref name="layer"/>. The
        /// report's root is gone afterwards: <see cref="Place"/> puts the world into a scene.
        /// </summary>
        public static BuildReport Save(string id, int layer, BuildOptions options = null)
        {
            var db = Geodatabase.Load(Geodatabase.FolderOf(id));
            var report = LocationBuilder.Build(db, LocationLayers.All, options ?? new BuildOptions());
            try
            {
                foreach (var t in report.Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
                var marker = report.Root.GetComponent<GeoLocationRoot>();
                marker.flightRadius = db.RingRadius - LocationFlight.EdgeMargin;
                marker.flightCeiling = LocationFlight.HighestGround(db) + LocationFlight.CeilingOverGround;

                Directory.CreateDirectory(FolderOf(id));
                long bytes = StoreMeshes(report.Root, id, layerName => MeshPath(id, layerName), layerName => LooksPath(id, layerName));
                PrefabUtility.SaveAsPrefabAsset(report.Root, PrefabPath(id), out bool written);
                if (!written) throw new IOException(PrefabPath(id) + " was not written");
                report.Notes.Add($"world written to {PrefabPath(id)}: meshes {bytes / (1024 * 1024)} MB, objects {new FileInfo(PrefabPath(id)).Length / (1024 * 1024)} MB");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(report.Root);
                report.Root = null;
            }
            return report;
        }

        /// <summary>An instance of the location's saved world under <paramref name="parent"/>; the scene keeps only the link to the prefab.</summary>
        public static GameObject Place(string id, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(id));
            if (prefab == null) throw new FileNotFoundException("no saved world: " + PrefabPath(id));
            var world = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Physics.SyncTransforms();
            return world;
        }

        /// <summary>
        /// Moves every mesh, material and texture under <paramref name="root"/> that lives only in memory into files,
        /// for each child of the root (a layer) an FBX file of its meshes and, where it made materials or pictures
        /// for itself, an asset file of those; the objects then refer to the saved ones. (What is left in memory is
        /// lost when the prefab is written: the ground would be drawn without a material.) Returns the bytes written.
        /// </summary>
        public static long StoreMeshes(GameObject root, string locationId, Func<string, string> meshPathOf, Func<string, string> looksPathOf)
        {
            long total = 0;
            var everySaved = new Dictionary<Mesh, Mesh>();
            foreach (Transform layer in root.transform)
            {
                var filters = layer.GetComponentsInChildren<MeshFilter>(true);
                var colliders = layer.GetComponentsInChildren<MeshCollider>(true);
                Refer(filters, colliders, everySaved);          // a mesh an earlier layer has saved already
                var meshes = new List<Mesh>();
                var seen = new HashSet<Mesh>();
                foreach (var mesh in filters.Select(f => f.sharedMesh).Concat(colliders.Select(c => c.sharedMesh)))
                    if (mesh != null && !AssetDatabase.Contains(mesh) && seen.Add(mesh)) meshes.Add(mesh);
                // and what the layer made for itself to draw them with: the ground's materials and the pictures on them
                var looks = new List<UnityEngine.Object>();
                foreach (var material in layer.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials))
                {
                    if (material == null || AssetDatabase.Contains(material) || looks.Contains(material)) continue;
                    foreach (int property in material.GetTexturePropertyNameIDs())
                    {
                        var texture = material.GetTexture(property);
                        if (texture != null && !AssetDatabase.Contains(texture) && !looks.Contains(texture)) looks.Add(texture);
                    }
                    looks.Add(material);
                }

                string meshPath = meshPathOf(layer.name), looksPath = looksPathOf(layer.name);
                if (File.Exists(meshPath)) AssetDatabase.DeleteAsset(meshPath);
                if (File.Exists(looksPath)) AssetDatabase.DeleteAsset(looksPath);
                if (meshes.Count > 0)
                {
                    Dictionary<Mesh, Mesh> saved = GeoFbx.Write(meshPath, meshes);
                    Refer(filters, colliders, saved);
                    foreach (var pair in saved) everySaved[pair.Key] = pair.Value;
                    total += new FileInfo(meshPath).Length;
                }
                if (looks.Count > 0)
                {
                    var store = ScriptableObject.CreateInstance<GeoMeshStore>();
                    store.locationId = locationId;
                    store.layer = layer.name;
                    store.meshes = meshes.Count;
                    AssetDatabase.CreateAsset(store, looksPath);
                    foreach (var look in looks) AssetDatabase.AddObjectToAsset(look, store);       // a picture before the material that shows it
                    AssetDatabase.SaveAssetIfDirty(store);
                    AssetDatabase.ImportAsset(looksPath, ImportAssetOptions.ForceSynchronousImport);
                    total += new FileInfo(looksPath).Length;
                }
            }
            foreach (Mesh built in everySaved.Keys) UnityEngine.Object.DestroyImmediate(built);       // their place is taken by the files
            return total;
        }

        private static void Refer(IEnumerable<MeshFilter> filters, IEnumerable<MeshCollider> colliders, Dictionary<Mesh, Mesh> saved)
        {
            foreach (MeshFilter f in filters)
                if (f.sharedMesh != null && saved.TryGetValue(f.sharedMesh, out Mesh mesh)) f.sharedMesh = mesh;
            foreach (MeshCollider c in colliders)
                if (c.sharedMesh != null && saved.TryGetValue(c.sharedMesh, out Mesh mesh)) c.sharedMesh = mesh;
        }

        /// <summary>
        /// Moves the meshes of a location that was saved before D-L82 out of its asset files into FBX files, without
        /// building it again: the world is the one that was built and tried. Returns what was done, a line a layer.
        /// A location already in FBX files is left as it is.
        /// </summary>
        public static string ConvertToFbx(string id)
        {
            var lines = new System.Text.StringBuilder();
            var written = new List<string>();
            var emptied = new List<(string path, List<Mesh> meshes)>();
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath(id));
            try
            {
                // a world with a mesh missing is not one to convert: what is missing would stay missing
                foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
                    if (f.sharedMesh == null) throw new InvalidDataException($"{id}: '{f.name}' has no mesh; the saved world is not whole");
                foreach (MeshCollider c in root.GetComponentsInChildren<MeshCollider>(true))
                    if (c.sharedMesh == null) throw new InvalidDataException($"{id}: the collider of '{c.name}' has no mesh; the saved world is not whole");
                // every layer's file first: nothing of the saved world is touched until all of them have come back whole
                foreach (Transform layer in root.transform)
                {
                    string old = LooksPath(id, layer.name);
                    var filters = layer.GetComponentsInChildren<MeshFilter>(true);
                    var colliders = layer.GetComponentsInChildren<MeshCollider>(true);
                    var meshes = new List<Mesh>();
                    var seen = new HashSet<Mesh>();
                    foreach (var mesh in filters.Select(f => f.sharedMesh).Concat(colliders.Select(c => c.sharedMesh)))
                        if (mesh != null && AssetDatabase.GetAssetPath(mesh) == old && seen.Add(mesh)) meshes.Add(mesh);
                    if (meshes.Count == 0) continue;
                    long before = new FileInfo(old).Length, vertices = meshes.Sum(m => (long)m.vertexCount);
                    written.Add(MeshPath(id, layer.name));
                    Dictionary<Mesh, Mesh> saved = GeoFbx.Write(MeshPath(id, layer.name), meshes);
                    Refer(filters, colliders, saved);
                    emptied.Add((old, AssetDatabase.LoadAllAssetsAtPath(old).OfType<Mesh>().ToList()));
                    lines.Append($"{layer.name}: {meshes.Count} meshes, vertices {vertices} -> {saved.Values.Distinct().Sum(m => (long)m.vertexCount)}, {before / 1048576.0:0.0} -> {new FileInfo(MeshPath(id, layer.name)).Length / 1048576.0:0.0} MB\n");
                }
                if (emptied.Count == 0) return "already in FBX files";
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(id), out bool ok);
                if (!ok) throw new IOException(PrefabPath(id) + " was not written");
            }
            catch
            {
                foreach (string path in written) if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                throw;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            // the old files keep only what is not a mesh; one with nothing left goes
            foreach ((string path, List<Mesh> meshes) in emptied)
            {
                foreach (Mesh mesh in meshes) UnityEngine.Object.DestroyImmediate(mesh, true);
                if (AssetDatabase.LoadAllAssetsAtPath(path).Any(o => o != null && !(o is GeoMeshStore) && !(o is Mesh)))
                {
                    var main = AssetDatabase.LoadMainAssetAtPath(path);
                    EditorUtility.SetDirty(main);
                    AssetDatabase.SaveAssetIfDirty(main);          // this file only
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    lines.Append($"{Path.GetFileName(path)} keeps its materials and pictures: {new FileInfo(path).Length / 1048576.0:0.0} MB\n");
                }
                else AssetDatabase.DeleteAsset(path);
            }
            return lines.ToString();
        }
    }
}
