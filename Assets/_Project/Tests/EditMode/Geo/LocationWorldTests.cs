using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Ushqyr.EditorTools.Geo;
using Ushqyr.Geo;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>A generated location is kept once on disk, outside its scenes (D-L53), on TestTown.</summary>
    public class LocationWorldTests
    {
        private const string Id = "testtown";
        private BuildReport report;
        private GameObject prefab;

        [OneTimeSetUp]
        public void Save()
        {
            report = LocationWorld.Save(Id, LayerMask.NameToLayer(LocationWorld.SolidLayer));
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LocationWorld.PrefabPath(Id));
        }

        [Test]
        public void TheWorldIsAPrefabThatSaysWhatItWasMadeFrom()
        {
            Assert.IsNull(report.Root, "the built objects are left in the open scene");
            Assert.IsNotNull(prefab);
            var marker = prefab.GetComponent<GeoLocationRoot>();
            Assert.AreEqual(Id, marker.locationId);
            Assert.AreEqual(report.ContentHash, marker.contentHash);
            Assert.Greater(marker.flightRadius, 0f);
            Assert.Greater(marker.flightCeiling, LocationFlight.CeilingOverGround - 1f);
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true)) Assert.AreEqual(LayerMask.NameToLayer(LocationWorld.SolidLayer), t.gameObject.layer, t.name);
        }

        [Test]
        public void EveryMeshIsInALayersFileAndNoneInThePrefab()
        {
            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.Greater(filters.Length, 20);
            foreach (var f in filters)
            {
                string path = AssetDatabase.GetAssetPath(f.sharedMesh);
                Transform top = f.transform;
                while (top.parent != prefab.transform) top = top.parent;
                bool own = path == LocationWorld.MeshPath(Id, top.name);
                // a mesh the builder did not make (none today) would be an asset elsewhere; none may live in the prefab
                Assert.IsTrue(own, $"{f.name}: its mesh is in '{path}'");
            }
            foreach (var c in prefab.GetComponentsInChildren<MeshCollider>(true))
                StringAssert.StartsWith(LocationWorld.FolderOf(Id) + "/", AssetDatabase.GetAssetPath(c.sharedMesh), c.name);
            Assert.Less(new FileInfo(LocationWorld.PrefabPath(Id)).Length, 2 * 1024 * 1024, "the prefab holds mesh data");
        }

        [Test]
        public void NothingTheWorldIsDrawnWithIsLeftInMemory()
        {
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, r.name + " has no material");
                    Assert.IsNotNull(m.shader, r.name);
                    foreach (int property in m.GetTexturePropertyNameIDs())
                    {
                        var texture = m.GetTexture(property);
                        if (texture != null) Assert.IsTrue(AssetDatabase.Contains(texture), $"{r.name}: {texture.name} is not saved");
                    }
                }
            // the ground has its own picture of what lies where
            var ground = prefab.transform.Find("Terrain").GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial).Distinct().ToArray();
            Assert.IsTrue(ground.Any(m => m.mainTexture != null && AssetDatabase.GetAssetPath(m) == LocationWorld.MeshPath(Id, "Terrain")));
        }

        [Test]
        public void TheMeshFilesAreBinaryAndLean()
        {
            string path = LocationWorld.MeshPath(Id, "Buildings");          // a layer that holds meshes only
            var head = new byte[5];
            using (var file = File.OpenRead(path)) file.Read(head, 0, 5);
            Assert.AreNotEqual("%YAML", System.Text.Encoding.ASCII.GetString(head), "the mesh file is text: twice the size");
            Assert.IsInstanceOf<GeoMeshStore>(AssetDatabase.LoadMainAssetAtPath(path));
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>()) Assert.AreEqual(24, mesh.GetVertexBufferStride(0), mesh.name);
            long vertices = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Sum(m => (long)m.vertexCount);
            long indices = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Sum(m => (long)m.GetIndexCount(0) * (m.indexFormat == IndexFormat.UInt16 ? 2 : 4));
            Assert.Less(new FileInfo(path).Length, (vertices * 24 + indices) * 1.2 + 100000, "more on disk than the meshes hold");
        }

        [Test]
        public void APlacedWorldStandsAsBuiltAndStaysLinked()
        {
            var world = LocationWorld.Place(Id, null);
            try
            {
                Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(world));
                Assert.IsEmpty(PrefabUtility.GetObjectOverrides(world, false).Where(o => !(o.instanceObject is Transform)).ToList());
                var fresh = LocationBuilder.Build(Id);
                try
                {
                    Assert.AreEqual(fresh.Root.GetComponentsInChildren<MeshFilter>(true).Length, world.GetComponentsInChildren<MeshFilter>(true).Length);
                    Assert.AreEqual(fresh.Root.GetComponentsInChildren<MeshFilter>(true).Sum(f => (long)f.sharedMesh.vertexCount), world.GetComponentsInChildren<MeshFilter>(true).Sum(f => (long)f.sharedMesh.vertexCount));
                    Assert.AreEqual(fresh.Root.GetComponentsInChildren<Collider>(true).Length, world.GetComponentsInChildren<Collider>(true).Length);
                    Assert.AreEqual(fresh.Root.GetComponentsInChildren<LODGroup>(true).Length, world.GetComponentsInChildren<LODGroup>(true).Length);
                }
                finally { Object.DestroyImmediate(fresh.Root); }
                // the ground is solid where the pilot starts
                Assert.IsTrue(Physics.Raycast(new Vector3(0.5f, 500f, 0.5f), Vector3.down, out var hit, 1000f, 1 << LayerMask.NameToLayer(LocationWorld.SolidLayer)));
                Assert.IsNotNull(hit.collider.GetComponentInParent<GeoLocationRoot>());
            }
            finally { Object.DestroyImmediate(world); }
        }

        [Test]
        public void NothingIsLeftToUnitysOwnStaticBatching()
        {
            // it does not carry the packed directions of these meshes: the city came out unlit in play mode
            foreach (var r in prefab.GetComponentsInChildren<MeshRenderer>(true))
                Assert.AreEqual(0, (int)(GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic), r.name);
        }
    }
}
