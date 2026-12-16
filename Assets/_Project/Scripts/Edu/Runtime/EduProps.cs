using System.Collections.Generic;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The models and materials of the training scenarios (<c>Resources/Training</c>, made by Tools/Blender/training and
    /// the editor's Training Props step), and the shapes that follow the ground.
    /// </summary>
    public static class EduProps
    {
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        public static Material Material(string name)
        {
            if (Materials.TryGetValue(name, out Material m) && m != null) return m;
            m = Resources.Load<Material>("Training/M_Training_" + name);
            if (m == null) Debug.LogWarning("[Edu] no training material " + name);
            return Materials[name] = m;
        }

        /// <summary>A copy of a training model under the parent, its front along the parent's forward; null when it is missing.</summary>
        public static GameObject Model(string name, Transform parent)
        {
            var asset = Resources.Load<GameObject>("Training/" + name);
            if (asset == null)
            {
                Debug.LogWarning("[Edu] no training model " + name);
                return null;
            }
            GameObject go = Object.Instantiate(asset, parent, false);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // the exporter leaves a model's front at -z
            return go;
        }

        /// <summary>Colours the faces of one material of a model, leaving the material itself as it is.</summary>
        public static void Tint(GameObject model, string material, Color colour)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] own = r.sharedMaterials;
                for (int i = 0; i < own.Length; i++)
                    if (own[i] != null && own[i].name == "M_Training_" + material) r.SetPropertyBlock(block, i);
            }
        }

        /// <summary>
        /// The height of the ground under a point of the world: the lowest surface below it, with the paving that lies on
        /// it (a roof or a tree over the point is not the ground), or the given height where there is none.
        /// </summary>
        public static float Ground(float x, float z, float near, LayerMask ground, float reach = 25f)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(x, near + reach, z), Vector3.down, Hits, reach * 2f, ground, QueryTriggerInteraction.Ignore);
            float y = float.MaxValue;
            for (int i = 0; i < n; i++) y = Mathf.Min(y, Hits[i].point.y);
            if (n == 0) return near;
            float top = y;
            for (int i = 0; i < n; i++)
                if (Hits[i].point.y < y + 0.4f) top = Mathf.Max(top, Hits[i].point.y);
            return top;
        }

        /// <summary>A round patch that lies on the ground round the holder; uv runs from -1 to 1 across it.</summary>
        public static Mesh Draped(Transform holder, float radius, int cells, LayerMask ground, float lift)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            float y = holder.position.y;
            for (int j = 0; j <= cells; j++)
                for (int i = 0; i <= cells; i++)
                {
                    var uv = new Vector2(i * 2f / cells - 1f, j * 2f / cells - 1f);
                    Vector3 w = holder.TransformPoint(new Vector3(uv.x * radius, 0f, uv.y * radius));
                    w.y = Mathf.Clamp(Ground(w.x, w.z, y, ground, 4f), y - radius, y + radius) + lift;
                    points.Add(holder.InverseTransformPoint(w));
                    uvs.Add(uv);
                    if (i == cells || j == cells) continue;
                    int k = j * (cells + 1) + i;
                    faces.AddRange(new[] { k, k + cells + 1, k + 1, k + 1, k + cells + 1, k + cells + 2 });
                }
            return Finish("Draped Patch", points, uvs, faces);
        }

        /// <summary>A flat band along a closed line of points (in the holder's frame) that follows the ground.</summary>
        public static Mesh Ribbon(Transform holder, List<Vector2> line, float width, LayerMask ground, float lift)
        {
            // Long straight sides are cut, so that they can follow the ground between their ends.
            var path = new List<Vector2>();
            int n = line.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = line[i], b = line[(i + 1) % n];
                int cuts = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 2.5f), 1, 200);
                for (int k = 0; k < cuts; k++) path.Add(Vector2.Lerp(a, b, k / (float)cuts));
            }
            path.Add(line[0]);
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            float y = holder.position.y;
            int last = path.Count - 1;
            for (int i = 0; i <= last; i++)
            {
                Vector2 before = path[i > 0 ? i - 1 : last - 1], after = path[i < last ? i + 1 : 1];
                Vector2 d = (after - before).normalized, side = new Vector2(d.y, -d.x) * width * 0.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 q = path[i] + side * s;
                    Vector3 w = holder.TransformPoint(new Vector3(q.x, 0f, q.y));
                    w.y = Ground(w.x, w.z, y, ground) + lift;
                    points.Add(holder.InverseTransformPoint(w));
                    uvs.Add(new Vector2(s, i));
                }
                if (i == last) continue;
                int k = i * 2;
                faces.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
            return Finish("Ground Line", points, uvs, faces);
        }

        internal static Mesh Finish(string name, List<Vector3> points, List<Vector2> uvs, List<int> faces)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            var white = new Color32[points.Count];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            mesh.SetColors(white);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>
    /// A person of a scenario: stands, waves both arms for help, lies, or walks when it is moved along. The pose is set on
    /// the joints of the model, from the clock of the picture only: nothing in the grade depends on it.
    /// </summary>
    public sealed class EduPerson : MonoBehaviour
    {
        private static readonly string[] Names = { "Torso", "Head", "UpperArmL", "UpperArmR", "ForearmL", "ForearmR", "ThighL", "ThighR", "ShinL", "ShinR" };
        private readonly Transform[] _joint = new Transform[Names.Length];
        private readonly Quaternion[] _rest = new Quaternion[Names.Length];
        private string _pose;
        private float _phase, _stride, _pace;
        private Vector3 _last, _torso;

        public void Configure(GameObject model, string pose)
        {
            _pose = pose;
            foreach (Transform t in model.GetComponentsInChildren<Transform>())
            {
                int i = System.Array.IndexOf(Names, t.name);
                if (i < 0) continue;
                _joint[i] = t;
            }
            // The pieces lie side by side in the model: hang each on the one it belongs to.
            int[] on = { -1, 0, 0, 0, 2, 3, 0, 0, 6, 7 };
            for (int i = 1; i < on.Length; i++)
                if (_joint[i] != null && _joint[on[i]] != null) _joint[i].SetParent(_joint[on[i]], true);
            for (int i = 0; i < _joint.Length; i++)
                if (_joint[i] != null) _rest[i] = _joint[i].localRotation;
            if (_joint[0] != null) _torso = _joint[0].localPosition;
            _phase = Mathf.Abs(transform.position.x * 3.7f + transform.position.z * 1.9f) % 10f;
            _last = transform.position;
            Set(0f);
        }

        /// <summary>Turns a joint from its rest by angles in the figure's own frame: x forward and back, z to the side.</summary>
        private void Turn(int i, float x, float y, float z)
        {
            // The model stands turned round by 180 degrees: x and z change sign.
            if (_joint[i] != null) _joint[i].localRotation = _rest[i] * Quaternion.Euler(-x, y, -z);
        }

        private void Update() => Set(Time.deltaTime);

        private void Set(float dt)
        {
            Vector3 step = transform.position - _last;
            _last = transform.position;
            step.y = 0f;
            float speed = dt > 0f ? Mathf.Min(step.magnitude / dt, 6f) : 0f, t = Time.time + _phase;
            _pace = Mathf.Lerp(_pace, speed, 1f - Mathf.Exp(-6f * dt));
            _stride += _pace * dt * (2f * Mathf.PI / 1.5f);
            float breath = Mathf.Sin(t * 1.6f);
            if (_pose == "lie")
            {
                Turn(1, 4f, 28f, 0f);
                Turn(2, 8f, 0f, -34f); Turn(4, -52f, 0f, 0f);
                Turn(3, -10f, 0f, 62f); Turn(5, -24f, 0f, 0f);
                Turn(6, -38f, 0f, -12f); Turn(8, 66f, 0f, 0f);
                Turn(7, -4f, 0f, 9f); Turn(9, 10f, 0f, 0f);
                return;
            }
            if (_pace > 0.15f)
            {
                float go = Mathf.Clamp01(_pace / 1.3f), s = Mathf.Sin(_stride), c = Mathf.Cos(_stride);
                Turn(0, 3f * go, 4f * s * go, 0f);
                Turn(1, -2f * go, -4f * s * go, 0f);
                Turn(6, -27f * s * go, 0f, 0f); Turn(8, (8f + 46f * Mathf.Max(0f, c)) * go, 0f, 0f);
                Turn(7, 27f * s * go, 0f, 0f); Turn(9, (8f + 46f * Mathf.Max(0f, -c)) * go, 0f, 0f);
                Turn(2, 24f * s * go, 0f, -6f); Turn(4, (-16f - 10f * Mathf.Max(0f, -s)) * go, 0f, 0f);
                Turn(3, -24f * s * go, 0f, 6f); Turn(5, (-16f - 10f * Mathf.Max(0f, s)) * go, 0f, 0f);
                if (_joint[0] != null) _joint[0].localPosition = _torso - _joint[0].parent.InverseTransformVector(Vector3.up) * ((0.012f + 0.022f * Mathf.Abs(s)) * go * transform.lossyScale.y);
                return;
            }
            if (_joint[0] != null) _joint[0].localPosition = _torso;
            Turn(0, 0f, 0f, 0f);
            for (int leg = 6; leg < 10; leg++) Turn(leg, 0f, 0f, leg == 6 ? -3f : leg == 7 ? 3f : 0f);
            if (_pose == "wave")
            {
                // Both arms above the head, opening and crossing: the sign for "I need help".
                float swing = Mathf.Sin(t * 4.2f);
                Turn(1, -14f, 8f * Mathf.Sin(t * 0.7f), 0f);
                Turn(2, 0f, 0f, -146f - 10f * swing); Turn(4, 0f, 0f, 4f - 32f * swing);
                Turn(3, 0f, 0f, 146f + 10f * swing); Turn(5, 0f, 0f, -4f + 32f * swing);
                return;
            }
            Turn(1, 2f * breath, 18f * Mathf.Sin(t * 0.43f), 0f);
            Turn(2, -2f + breath, 0f, -7f); Turn(4, -14f, 0f, 0f);
            Turn(3, -2f - breath, 0f, 7f); Turn(5, -14f, 0f, 0f);
        }
    }

    /// <summary>Turns the wheels of a car by the way it has gone.</summary>
    public sealed class EduWheels : MonoBehaviour
    {
        private readonly List<Transform> _wheels = new List<Transform>();
        private Vector3 _last;

        public void Configure(GameObject car)
        {
            foreach (Transform t in car.GetComponentsInChildren<Transform>())
                if (t.name.StartsWith("Wheel")) _wheels.Add(t);
            _last = transform.position;
        }

        private void Update()
        {
            float way = Vector3.Dot(transform.position - _last, transform.forward);
            _last = transform.position;
            if (Mathf.Abs(way) < 1e-5f || Mathf.Abs(way) > 5f) return;
            foreach (Transform w in _wheels) w.Rotate(-way / 0.318f * Mathf.Rad2Deg, 0f, 0f, Space.Self);
        }
    }
}
