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
    /// A generated location kept once on disk (D-L53): its meshes in binary asset files, one per layer, and its
    /// objects as a prefab that refers to them. The scenes of a location (the benchmark scene, the flight scene)
    /// hold only an instance of that prefab, so they are small and share the same meshes. Everything is written under
    /// <c>Generated/World</c>, which is not kept in the repository.
    /// </summary>
    public static class LocationWorld
    {
        public const string SolidLayer = "TrackGeometry";

        public static string FolderOf(string id) => LocationScenes.FolderOf(id) + "/World";
        public static string PrefabPath(string id) => $"{FolderOf(id)}/{id}.prefab";
        public static string MeshPath(string id, string layer) => $"{FolderOf(id)}/{layer}.asset";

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
                long bytes = StoreMeshes(report.Root, id, layerName => MeshPath(id, layerName));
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
        /// Moves every mesh, material and texture under <paramref name="root"/> that lives only in memory into an asset
        /// file, one file per child of the root (a layer); the objects then refer to the saved ones. (What is left in
        /// memory is lost when the prefab is written: the ground would be drawn without a material.) Returns the bytes written. The
        /// files are binary (see <see cref="GeoMeshStore"/>).
        /// </summary>
        public static long StoreMeshes(GameObject root, string locationId, Func<string, string> pathOf)
        {
            long total = 0;
            foreach (Transform layer in root.transform)
            {
                var meshes = new List<Mesh>();
                var seen = new HashSet<Mesh>();
                foreach (var mesh in layer.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh)
                             .Concat(layer.GetComponentsInChildren<MeshCollider>(true).Select(c => c.sharedMesh)))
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
                string path = pathOf(layer.name);
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                if (meshes.Count == 0 && looks.Count == 0) continue;

                var store = ScriptableObject.CreateInstance<GeoMeshStore>();
                store.locationId = locationId;
                store.layer = layer.name;
                store.meshes = meshes.Count;
                AssetDatabase.CreateAsset(store, path);
                foreach (var look in looks) AssetDatabase.AddObjectToAsset(look, store);       // a picture before the material that shows it
                foreach (var mesh in meshes) AssetDatabase.AddObjectToAsset(mesh, store);
                AssetDatabase.SaveAssetIfDirty(store);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                total += new FileInfo(path).Length;
            }
            return total;
        }
    }
}
