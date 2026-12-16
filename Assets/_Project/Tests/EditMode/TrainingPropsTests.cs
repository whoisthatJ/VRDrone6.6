using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Ushqyr.Edu.Tests
{
    /// <summary>The people, cars, fire, water and structures of the scenarios (EDU_PLAN §7): they load, and they are as solid as the grade expects.</summary>
    public class TrainingPropsTests
    {
        private readonly List<Object> _made = new List<Object>();
        private Transform _root;

        [TearDown]
        public void Clean()
        {
            if (_root != null) Object.DestroyImmediate(_root.gameObject);
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            EduThermal.Set(false);
        }

        private Transform Build(params ActivityObject[] objects)
        {
            _root = EduActivityObjects.Build(objects.ToList(), new FlightFrame { X = 5000, Y = 900, Z = 5000 }, null, 1, _made);
            Physics.SyncTransforms();
            return _root;
        }

        [TestCase("Flame")] [TestCase("Smoke")] [TestCase("Spark")] [TestCase("Embers")] [TestCase("Scorch")] [TestCase("Flood")] [TestCase("Defect")]
        [TestCase("Structure")] [TestCase("Concrete")] [TestCase("Cloth")] [TestCase("Paint")]
        public void MaterialsShipWithTheBuild(string name)
        {
            Material m = Resources.Load<Material>("Training/M_Training_" + name);
            Assert.IsNotNull(m);
            Assert.IsTrue(m.shader.isSupported, m.shader.name);
            Assert.AreNotEqual("Hidden/InternalErrorShader", m.shader.name);
            if (name == "Flame" || name == "Smoke") Assert.AreEqual(2048, m.GetTexture("_Sheet").width);
        }

        [TestCase("Person_A")] [TestCase("Person_B")] [TestCase("Person_C")]
        public void APersonHasEveryJointAndOurMaterials(string name)
        {
            GameObject g = Resources.Load<GameObject>("Training/" + name);
            string[] names = g.GetComponentsInChildren<Transform>().Select(t => t.name).ToArray();
            foreach (string joint in new[] { "Torso", "Head", "UpperArmL", "UpperArmR", "ForearmL", "ForearmR", "ThighL", "ThighR", "ShinL", "ShinR" }) CollectionAssert.Contains(names, joint);
            foreach (Material m in g.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials)) StringAssert.StartsWith("M_Training_", m.name);
        }

        [TestCase("", 1.6f, 1.95f)] [TestCase("wave", 1.9f, 2.5f)] [TestCase("lie", 0.2f, 0.9f)]
        public void APersonStandsWavesOrLies(string pose, float least, float most)
        {
            Transform t = Build(new ActivityObject { Type = "person", Id = "p", Kind = pose, Size = 1 });
            var all = new Bounds(t.position, Vector3.zero);
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) all.Encapsulate(r.bounds);
            Assert.That(all.max.y - 900f, Is.InRange(least, most));
            Assert.Greater(all.min.y, 900f - 0.2f);
            Assert.IsEmpty(t.GetComponentsInChildren<Collider>());
            Assert.AreEqual(1, t.GetComponentsInChildren<EduHeatSource>().Length);
        }

        [Test]
        public void ACarIsSolidAndItsEngineShowsInTheThermalViewOnly()
        {
            Transform t = Build(new ActivityObject { Type = "vehicle", Id = "v", Size = 4.2 });
            Assert.AreEqual(2, t.GetComponentsInChildren<BoxCollider>().Length);
            Assert.AreEqual(1.8f, t.GetComponentsInChildren<BoxCollider>()[0].size.x, 1e-4f);
            EduHeatSource engine = t.GetComponentInChildren<EduHeatSource>();
            Assert.IsTrue(engine.ThermalOnly);
            Assert.IsFalse(engine.GetComponent<Renderer>().enabled);
        }

        [TestCase(1.2, 12.0)] [TestCase(0.35, 8.0)]
        public void AnInspectedPoleIsAsSolidAsAPlainOne(double size, double height)
        {
            var pole = new ActivityObject { Type = "pole", Id = "a", Size = size, Height = height };
            var next = new ActivityObject { Type = "pole", Id = "b", X = 10, Size = size, Height = height };
            Bounds plain = Build(pole, next).GetComponentsInChildren<Collider>()[0].bounds;
            Object.DestroyImmediate(_root.gameObject);
            Transform t = Build(pole, next, new ActivityObject { Type = "defect", Id = "d", Z = size / 2 + 0.03, Y = height - 1, Size = 0.5 });
            Collider[] solid = t.GetComponentsInChildren<Collider>();
            Assert.AreEqual(2, solid.Length);
            Assert.AreEqual(plain.size.y, solid[0].bounds.size.y, 0.01f);
            Assert.AreEqual(plain.size.x, solid[0].bounds.size.x, 0.01f);
            Assert.AreEqual(plain.center.y, solid[0].bounds.center.y, 0.01f);
        }

        [Test]
        public void AFireHasFlamesSmokeAndHeatButNothingToHit()
        {
            Transform t = Build(new ActivityObject { Type = "fire", Id = "f", Size = 3 });
            Assert.AreEqual(5, t.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == "Flame"));
            Assert.AreEqual(2, t.GetComponentsInChildren<ParticleSystem>().Length);
            Assert.AreEqual(400f, t.GetComponentInChildren<EduHeatSource>().Temperature);
            Assert.IsEmpty(t.GetComponentsInChildren<Collider>());
        }

        [Test]
        public void AZoneLineLiesOnTheGround()
        {
            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(slope);
            slope.transform.position = new Vector3(5000, 900, 5000);
            slope.transform.rotation = Quaternion.Euler(0, 0, 10);
            slope.transform.localScale = new Vector3(100, 1, 100);
            Physics.SyncTransforms();
            Transform t = Build(new ActivityObject { Type = "zone", Id = "z", Kind = "search", Size = 40 });
            Mesh line = t.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "Line").sharedMesh;
            Assert.Greater(line.bounds.max.y, 3f);
            Assert.Less(line.bounds.min.y, -2.5f);
        }
    }
}
