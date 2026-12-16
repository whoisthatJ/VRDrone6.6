using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The structures a scenario inspects (EDU_PLAN §7): a steel mast, and the poles of a power line with their arms,
    /// insulators and wires; and the fault on them. Only the pole itself is solid, of the size the activity gives it:
    /// the rest is a picture, and changes nothing in the flight or the grade.
    /// </summary>
    internal static class EduStructures
    {
        private static readonly Color Steel = new Color(0.46f, 0.48f, 0.49f), Dark = new Color(0.10f, 0.10f, 0.11f), Glass = new Color(0.16f, 0.30f, 0.26f);

        /// <summary>A pole is a structure to inspect when the activity has faults to photograph; otherwise it is a pole to fly round.</summary>
        public static bool Inspected(List<ActivityObject> objects) => objects.Exists(o => o.Type == "defect");

        public static void Build(ActivityObject pole, List<ActivityObject> objects, Transform holder, int layer, List<Object> made)
        {
            float radius = (float)pole.Size * 0.5f, tall = (float)pole.Height;
            var solid = new GameObject("Solid") { layer = layer };
            solid.transform.SetParent(holder, false);
            var capsule = solid.AddComponent<CapsuleCollider>(); // what the plain pole had
            capsule.radius = radius;
            capsule.height = Mathf.Max(tall, 2f * radius);
            capsule.center = new Vector3(0f, tall * 0.5f, 0f);
            if (radius >= 0.4f) Mast(holder, radius, tall, made);
            else PowerPole(pole, objects, holder, radius, tall, made);
        }

        private static void Mast(Transform holder, float radius, float tall, List<Object> made)
        {
            // Painted in wide red and white bands, as tall masts are, with flanges where its sections meet.
            int bands = Mathf.Max(3, Mathf.RoundToInt(tall / 2.4f) | 1);
            for (int i = 0; i < bands; i++)
            {
                float y0 = tall * i / bands, y1 = tall * (i + 1) / bands;
                Put(holder, "Section", Tube(radius, radius, y0, y1, 40, made), "Structure", i % 2 == 0 ? new Color(0.52f, 0.055f, 0.04f) : new Color(0.78f, 0.78f, 0.76f), true);
                if (i > 0) Put(holder, "Flange", Tube(radius + 0.035f, radius + 0.035f, y0 - 0.05f, y0 + 0.05f, 40, made, true), "Structure", Steel, false);
            }
            Put(holder, "Base", Tube(radius + 0.35f, radius + 0.35f, -0.3f, 0.18f, 40, made, true), "Concrete", Color.white, true);
            Put(holder, "Deck", Tube(radius + 0.1f, radius + 0.1f, tall - 0.06f, tall + 0.02f, 40, made, true), "Structure", Steel, true);
            // A ladder between the quarters the faults face.
            Transform ladder = new GameObject("Ladder").transform;
            ladder.SetParent(holder, false);
            ladder.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var bars = new List<(Vector3, Vector3)>();
            for (int s = -1; s <= 1; s += 2) bars.Add((new Vector3(s * 0.2f, tall * 0.5f + 0.4f, radius + 0.13f), new Vector3(0.035f, tall - 0.2f, 0.035f)));
            for (float y = 0.6f; y < tall + 0.8f; y += 0.3f) bars.Add((new Vector3(0f, y, radius + 0.13f), new Vector3(0.4f, 0.022f, 0.022f)));
            for (float y = 1.2f; y < tall; y += 2.4f)
                for (int s = -1; s <= 1; s += 2) bars.Add((new Vector3(s * 0.2f, y, radius + 0.06f), new Vector3(0.03f, 0.03f, 0.16f)));
            Put(ladder, "Bars", Boxes(bars, made), "Structure", Steel, true);
            // Aerials and a lamp on the top.
            bars = new List<(Vector3, Vector3)> { (new Vector3(0f, tall + 0.9f, 0f), new Vector3(0.05f, 1.8f, 0.05f)), (new Vector3(radius * 0.5f, tall + 0.5f, 0f), new Vector3(0.03f, 1f, 0.03f)), (new Vector3(-radius * 0.5f, tall + 0.45f, radius * 0.3f), new Vector3(0.18f, 0.9f, 0.09f)) };
            Put(holder, "Aerials", Boxes(bars, made), "Structure", new Color(0.7f, 0.71f, 0.72f), true);
            Put(holder, "Lamp", Tube(0.07f, 0.05f, tall + 1.8f, tall + 1.95f, 12, made, true), "Structure", new Color(0.8f, 0.03f, 0.02f), false);
        }

        private static void PowerPole(ActivityObject pole, List<ActivityObject> objects, Transform holder, float radius, float tall, List<Object> made)
        {
            // The way the line runs: to the nearest pole.
            ActivityObject next = null, near = null;
            double best = double.MaxValue;
            int index = objects.IndexOf(pole);
            for (int i = 0; i < objects.Count; i++)
            {
                ActivityObject p = objects[i];
                if (p == pole || p.Type != "pole") continue;
                double d = (p.X - pole.X) * (p.X - pole.X) + (p.Z - pole.Z) * (p.Z - pole.Z);
                if (d < best) { best = d; near = p; }
                if (next == null && i > index) next = p;
            }
            Vector3 run = near == null ? Vector3.forward : new Vector3((float)(near.X - pole.X), 0f, (float)(near.Z - pole.Z)).normalized;
            // The same way for every pole of the line, whichever neighbour is the nearer.
            if (run.x < -0.001f || (Mathf.Abs(run.x) <= 0.001f && run.z < 0f)) run = -run;
            Put(holder, "Pole", Tube(radius, radius * 0.72f, -0.3f, tall, 20, made, true), "Concrete", new Color(0.9f, 0.89f, 0.86f), true);
            Transform top = new GameObject("Arms").transform;
            top.SetParent(holder, false);
            Quaternion undo = Quaternion.Inverse(holder.localRotation);
            top.localRotation = undo * Quaternion.LookRotation(run, Vector3.up);
            float arm = tall - 0.12f;
            Put(top, "Arm", Boxes(new List<(Vector3, Vector3)> { (new Vector3(0f, arm, 0f), new Vector3(2.2f, 0.09f, 0.09f)), (new Vector3(0f, arm - 0.05f, 0f), new Vector3(2f * radius + 0.06f, 0.06f, 2f * radius + 0.06f)) }, made), "Structure", Steel, true);
            Vector3[] ends = { new Vector3(-1f, arm, 0f), new Vector3(1f, arm, 0f), new Vector3(0f, tall, 0f) };
            foreach (Vector3 at in ends)
            {
                Transform cup = new GameObject("Insulator").transform;
                cup.SetParent(top, false);
                cup.localPosition = at;
                Put(cup, "Glass", Tube(0.075f, 0.045f, 0.06f, 0.26f, 14, made, true), "Structure", Glass, false);
                Put(cup, "Skirt", Tube(0.10f, 0.06f, 0.10f, 0.16f, 14, made, true), "Structure", Glass, false);
            }
            if (next == null) return;
            // The wires to the next pole: they hang.
            var step = new Vector3((float)(next.X - pole.X), (float)(next.Y - pole.Y + next.Height - pole.Height), (float)(next.Z - pole.Z));
            if (new Vector2(step.x, step.z).magnitude > 40f) return;
            Vector3 across = Quaternion.Inverse(top.localRotation) * undo * step;
            var points = new List<Vector3>();
            var faces = new List<int>();
            var uvs = new List<Vector2>();
            foreach (Vector3 at in ends)
            {
                const int cuts = 10;
                for (int i = 0; i <= cuts; i++)
                {
                    float u = i / (float)cuts;
                    Vector3 c = at + across * u + new Vector3(0f, 0.27f - 4f * u * (1f - u) * across.magnitude * 0.022f, 0f);
                    int k = points.Count;
                    for (int q = 0; q < 3; q++)
                    {
                        float a = q * 2.0944f;
                        points.Add(c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.011f);
                        uvs.Add(new Vector2(q, u));
                        if (i == cuts) continue;
                        int r = (q + 1) % 3;
                        faces.AddRange(new[] { k + q, k + r, k + q + 3, k + r, k + r + 3, k + q + 3 });
                    }
                }
            }
            Mesh wires = EduProps.Finish("Wires", points, uvs, faces);
            made.Add(wires);
            Put(top, "Wires", wires, "Structure", Dark, false);
        }

        /// <summary>
        /// The fault: a square patch "size" across that faces along the holder's forward. Round a thick mast it is bent to
        /// the mast (radius above 0: the holder stands that far from the axis), else it is flat.
        /// </summary>
        public static Mesh Patch(float size, float radius, float forward)
        {
            const int cells = 12;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            for (int j = 0; j <= cells; j++)
                for (int i = 0; i <= cells; i++)
                {
                    float u = i * 2f / cells - 1f, v = j * 2f / cells - 1f, x = u * size * 0.5f, y = v * size * 0.5f, z = 0f;
                    if (radius > 0f)
                    {
                        float a = x / radius;
                        x = Mathf.Sin(a) * radius;
                        z = (Mathf.Cos(a) - 1f) * radius;
                    }
                    points.Add(new Vector3(x, y, z + forward));
                    uvs.Add(new Vector2(u, v));
                    if (i == cells || j == cells) continue;
                    int k = j * (cells + 1) + i;
                    faces.AddRange(new[] { k, k + 1, k + cells + 1, k + 1, k + cells + 2, k + cells + 1 });
                }
            return EduProps.Finish("Fault", points, uvs, faces);
        }

        private static void Put(Transform parent, string name, Mesh mesh, string material, Color colour, bool shadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = EduProps.Material(material);
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            r.SetPropertyBlock(block);
        }

        /// <summary>A tube along the upright, uv in metres; with a lid when asked.</summary>
        private static Mesh Tube(float below, float above, float y0, float y1, int sides, List<Object> made, bool lid = false)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                points.Add(d * below + Vector3.up * y0);
                points.Add(d * above + Vector3.up * y1);
                uvs.Add(new Vector2(a * below, y0));
                uvs.Add(new Vector2(a * below, y1));
                if (i == sides) continue;
                int k = i * 2;
                faces.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
            if (lid)
            {
                int c = points.Count;
                points.Add(Vector3.up * y1);
                uvs.Add(Vector2.zero);
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * 2f * Mathf.PI / sides;
                    points.Add(new Vector3(Mathf.Sin(a) * above, y1, Mathf.Cos(a) * above));
                    uvs.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * above);
                    if (i < sides) faces.AddRange(new[] { c, c + 1 + i, c + 2 + i });
                }
            }
            Mesh mesh = EduProps.Finish("Tube", points, uvs, faces);
            // The seam: its two edges are one place and share a normal.
            Vector3[] n = mesh.normals;
            for (int s = 0; s < 2; s++) n[s] = n[sides * 2 + s] = (n[s] + n[sides * 2 + s]).normalized;
            mesh.normals = n;
            made.Add(mesh);
            return mesh;
        }

        private static Mesh Boxes(List<(Vector3 at, Vector3 size)> boxes, List<Object> made)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach ((Vector3 at, Vector3 size) in boxes)
                foreach (Vector3 n in normals)
                {
                    Vector3 a = n.y != 0f ? Vector3.forward : Vector3.up, b = Vector3.Cross(n, a);
                    int k = points.Count;
                    for (int s = 0; s < 4; s++)
                    {
                        float p = s < 2 ? -1f : 1f, q = s % 2 == 0 ? -1f : 1f;
                        points.Add(at + Vector3.Scale(n + a * p + b * q, size) * 0.5f);
                        uvs.Add(new Vector2(p, q));
                    }
                    faces.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
            Mesh mesh = EduProps.Finish("Bars", points, uvs, faces);
            made.Add(mesh);
            return mesh;
        }
    }
}
