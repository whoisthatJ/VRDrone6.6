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
            Assert.IsTrue(ground.Any(m => m.mainTexture != null && AssetDatabase.GetAssetPath(m) == LocationWorld.LooksPath(Id, "Terrain")));
        }

        [Test]
        public void TheMeshFilesAreFbxAndTheirMeshesLean()
        {
            string path = LocationWorld.MeshPath(Id, "Buildings");          // a layer that holds meshes only
            StringAssert.EndsWith(".fbx", path);
            var head = new byte[18];
            using (var file = File.OpenRead(path)) file.Read(head, 0, 18);
            Assert.AreEqual("Kaydara FBX Binary", System.Text.Encoding.ASCII.GetString(head), "the mesh file is not a binary FBX file");
            Assert.IsFalse(File.Exists(LocationWorld.LooksPath(Id, "Buildings")), "a layer without materials of its own has an asset file");
            var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
            Assert.Greater(meshes.Length, 0);
            foreach (var mesh in meshes)
            {
                Assert.AreEqual(24, mesh.GetVertexBufferStride(0), mesh.name);          // as the builder packs them, not as Unity imports a model
                Assert.IsTrue(GeoFbx.IsLean(mesh), mesh.name);
            }
            // the ground's file of materials and pictures holds no mesh
            Assert.IsInstanceOf<GeoMeshStore>(AssetDatabase.LoadMainAssetAtPath(LocationWorld.LooksPath(Id, "Terrain")));
            Assert.IsEmpty(AssetDatabase.LoadAllAssetsAtPath(LocationWorld.LooksPath(Id, "Terrain")).OfType<Mesh>().ToArray());
        }

        [Test]
        public void TextureCoordinatesOfFourNumbersAndColoursComeBackFromAFile()
        {
            // what the name plates carry; FBX itself holds two numbers a set
            var mesh = new Mesh { name = "Plate" };
            mesh.SetVertices(new[] { new Vector3(900f, 2f, -700f), new Vector3(901f, 2f, -700f), new Vector3(901f, 3f, -700f), new Vector3(900f, 3f, -700f) });
            mesh.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetUVs(0, new[] { new Vector4(0f, 0f, 0.25f, 7f), new Vector4(1f, 0f, 0.5f, 7f), new Vector4(1f, 1f, 0.75f, 7f), new Vector4(0f, 1f, 1f, 7f) });
            mesh.SetUVs(1, new[] { new Vector2(0.1f, 0.2f), new Vector2(0.3f, 0.4f), new Vector2(0.5f, 0.6f), new Vector2(0.7f, 0.8f) });
            mesh.SetColors(new[] { new Color32(255, 0, 0, 255), new Color32(0, 255, 0, 255), new Color32(0, 0, 255, 255), new Color32(10, 20, 30, 128) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            string path = LocationWorld.FolderOf(Id) + "/_FourNumbers.fbx";
            try
            {
                Mesh back = GeoFbx.Write(path, new[] { mesh })[mesh];          // throws when the surface differs
                Assert.AreEqual(4, back.GetVertexAttributeDimension(VertexAttribute.TexCoord0));
                Assert.AreEqual(2, back.GetVertexAttributeDimension(VertexAttribute.TexCoord1));
                Assert.IsFalse(back.HasVertexAttribute(VertexAttribute.TexCoord2), "the set that carried the other two numbers is still there");
                var uv = new System.Collections.Generic.List<Vector4>();
                back.GetUVs(0, uv);
                CollectionAssert.AreEquivalent(new[] { 0.25f, 0.5f, 0.75f, 1f }, uv.Select(v => v.z).ToArray());
                Assert.IsTrue(uv.All(v => Mathf.Approximately(v.w, 7f)));
                CollectionAssert.Contains(back.colors32.Select(c => (c.r, c.g, c.b, c.a)).ToArray(), ((byte)10, (byte)20, (byte)30, (byte)128));
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
                Object.DestroyImmediate(mesh);
            }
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
                    // the files keep the surface, not the count of vertices: vertices alike in every respect come back as one
                    long builtVertices = fresh.Root.GetComponentsInChildren<MeshFilter>(true).Sum(f => (long)f.sharedMesh.vertexCount);
                    long savedVertices = world.GetComponentsInChildren<MeshFilter>(true).Sum(f => (long)f.sharedMesh.vertexCount);
                    Assert.LessOrEqual(savedVertices, builtVertices);
                    Assert.Greater(savedVertices, builtVertices / 2);
                    long builtTriangles = fresh.Root.GetComponentsInChildren<MeshFilter>(true).Sum(f => (long)f.sharedMesh.GetIndexCount(0) / 3);
                    long savedTriangles = world.GetComponentsInChildren<MeshFilter>(true).Sum(f => (long)f.sharedMesh.GetIndexCount(0) / 3);
                    // triangles without area, which the builder leaves here and there and nothing draws, do not come back
                    Assert.That(savedTriangles, Is.InRange(builtTriangles - builtTriangles / 200 - 1, builtTriangles));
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
