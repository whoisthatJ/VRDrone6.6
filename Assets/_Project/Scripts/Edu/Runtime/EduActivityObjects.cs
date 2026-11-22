using System.Collections.Generic;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The things an activity puts into the scene (EDU_PLAN §4, "on-screen guidance"): a see-through box to hover in,
    /// a pad to land on, poles and flags to fly round, gates to fly through, targets to point the camera at, markers
    /// on the ground; and what a scenario needs (§7): people who stand, wave, lie or walk, vehicles, fires with their
    /// smoke, flood water, zones, the checkpoints of a route, marked defects. They are built from simple shapes
    /// where the activity's frame puts them. Poles, flags, gates, targets and vehicles are solid; the rest are only
    /// pictures.
    /// </summary>
    public static class EduActivityObjects
    {
        private static readonly Color Guide = new Color(0.25f, 0.85f, 1f, 0.16f);
        private static readonly Color GuideEdge = new Color(0.25f, 0.85f, 1f, 0.9f);
        private static readonly Color Solid = new Color(1f, 0.55f, 0.15f);

        public static Transform Build(List<ActivityObject> objects, FlightFrame frame, Transform parent, LayerMask trackGeometry, List<Object> made)
        {
            var root = new GameObject("Activity Objects").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(new Vector3(frame.X, frame.Y, frame.Z), Quaternion.Euler(0f, frame.HeadingDeg, 0f));
            if (objects == null || objects.Count == 0) return root;

            // Solid objects go on a layer the drone's collision sweep looks at.
            int solidLayer = 0;
            for (int i = 0; i < 32; i++)
                if ((trackGeometry.value & (1 << i)) != 0) { solidLayer = i; break; }
            Material clear = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit")) { name = "Activity Guide" };
            Material paint = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default")) { name = "Activity Paint" };
            made.Add(clear);
            made.Add(paint);

            foreach (ActivityObject o in objects)
            {
                var holder = new GameObject(o.Type + (o.Id.Length > 0 ? " " + o.Id : "")).transform;
                holder.SetParent(root, false);
                holder.localPosition = new Vector3((float)o.X, (float)o.Y, (float)o.Z);
                // A target's mouth faces along its heading, lifted by its tilt; everything else only turns about the upright.
                holder.localRotation = Quaternion.Euler(0f, (float)o.HeadingDeg, 0f) * Quaternion.Euler(o.Type == "target" ? -(float)o.TiltDeg : 0f, 0f, 0f);
                float size = (float)o.Size, height = (float)o.Height;
                switch (o.Type)
                {
                    case "box":
                        // A volume in the air: faint faces and bright edges, so its limits can be judged from any side.
                        Shape(PrimitiveType.Cube, holder, Vector3.zero, new Vector3(size, height, size), clear, Guide, false, 0);
                        Edges(holder, new Vector3(size, height, size), clear);
                        break;
                    case "pad":
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0.01f, 0f), new Vector3(size, 0.02f, size), paint, new Color(0.15f, 0.16f, 0.18f), false, 0);
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0.022f, 0f), new Vector3(size * 0.72f, 0.004f, size * 0.72f), paint, Color.white, false, 0);
                        if (PadColour(o.Kind, out Color padColour))
                            // A pad of a colour: the whole top in that colour, the same in any light, so a camera's program can tell it.
                            Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0.03f, 0f), new Vector3(size * 0.9f, 0.004f, size * 0.9f), clear, padColour, false, 0);
                        else Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0.026f, 0f), new Vector3(size * 0.5f, 0.004f, size * 0.5f), paint, Solid, false, 0);
                        break;
                    case "marker":
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0.012f, 0f), new Vector3(size, 0.02f, size), paint, GuideEdge, false, 0);
                        break;
                    case "pole":
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, height * 0.5f, 0f), new Vector3(size, height, size), paint, Solid, true, solidLayer);
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, height - 0.15f, 0f), new Vector3(size * 1.15f, 0.2f, size * 1.15f), paint, Color.white, false, 0);
                        break;
                    case "flag":
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.04f, height, 0.04f), paint, Color.white, true, solidLayer);
                        Shape(PrimitiveType.Cube, holder, new Vector3(size * 0.25f, height - size * 0.2f, 0f), new Vector3(size * 0.5f, size * 0.35f, 0.01f), paint, Solid, false, 0);
                        break;
                    case "gate":
                    {
                        // An opening "size" wide and "height" tall, its bottom at the object's own height.
                        float post = 0.08f;
                        foreach (float side in new[] { -1f, 1f })
                            Shape(PrimitiveType.Cube, holder, new Vector3(side * (size + post) * 0.5f, height * 0.5f, 0f), new Vector3(post, height + post, post), paint, Solid, true, solidLayer);
                        Shape(PrimitiveType.Cube, holder, new Vector3(0f, height + post * 0.5f, 0f), new Vector3(size + 2f * post, post, post), paint, Solid, true, solidLayer);
                        if (o.Y > 0.05)
                            Shape(PrimitiveType.Cube, holder, new Vector3(0f, -post * 0.5f, 0f), new Vector3(size + 2f * post, post, post), paint, Solid, true, solidLayer);
                        break;
                    }
                    case "heat":
                    {
                        // Something warm and hard to see: dull in the ordinary picture, glowing in the thermal view.
                        // "height" is its temperature in degrees (37 when not given).
                        Transform body = Shape(PrimitiveType.Capsule, holder, new Vector3(0f, size * 0.25f, 0f), new Vector3(size * 0.5f, size * 0.5f, size), paint,
                            new Color(0.2f, 0.22f, 0.16f), false, 0, new Vector3(90f, 0f, 0f));
                        body.gameObject.AddComponent<EduHeatSource>().Temperature = height > 1f ? height : 37f;
                        break;
                    }
                    case "person":
                    {
                        // A simple figure, "size" tall (1.7 m when 1 is given): a body, a head, two arms. Warm.
                        float tall = size > 1.01f ? size : 1.7f;
                        Color cloth = Cloth[Mathf.Abs((o.Id + o.X.ToString("0.0") + o.Z.ToString("0.0")).GetHashCode()) % Cloth.Length];
                        Transform figure = new GameObject("Figure").transform;
                        figure.SetParent(holder, false);
                        bool lying = o.Kind == "lie";
                        if (lying)
                        {
                            figure.localRotation = Quaternion.Euler(90f, 0f, 0f);
                            figure.localPosition = new Vector3(0f, 0.14f, -tall * 0.5f);
                        }
                        Shape(PrimitiveType.Capsule, figure, new Vector3(0f, tall * 0.45f, 0f), new Vector3(tall * 0.24f, tall * 0.42f, tall * 0.18f), paint, cloth, false, 0);
                        Shape(PrimitiveType.Sphere, figure, new Vector3(0f, tall * 0.92f, 0f), Vector3.one * tall * 0.15f, paint, new Color(0.85f, 0.68f, 0.55f), false, 0);
                        Transform shoulder = new GameObject("Arm").transform;
                        shoulder.SetParent(figure, false);
                        shoulder.localPosition = new Vector3(tall * 0.13f, tall * 0.78f, 0f);
                        Shape(PrimitiveType.Capsule, shoulder, new Vector3(0f, -tall * 0.17f, 0f), new Vector3(tall * 0.06f, tall * 0.18f, tall * 0.06f), paint, cloth, false, 0);
                        Shape(PrimitiveType.Capsule, figure, new Vector3(-tall * 0.15f, tall * 0.6f, 0f), new Vector3(tall * 0.06f, tall * 0.18f, tall * 0.06f), paint, cloth, false, 0);
                        if (o.Kind == "wave") figure.gameObject.AddComponent<EduWave>().Arm = shoulder;
                        figure.gameObject.AddComponent<EduHeatSource>().Temperature = 37f;
                        if (o.Path.Count > 1) holder.gameObject.AddComponent<EduMover>().Configure(o.Path, o.Speed, o.Loop, o.StartAfter, 0f);
                        break;
                    }
                    case "vehicle":
                    {
                        // A car: a body "size" long and a cabin. Its engine is warm.
                        float length = size > 1.01f ? size : 4.2f;
                        Color body = Cloth[Mathf.Abs((o.Id + o.X.ToString("0.0")).GetHashCode()) % Cloth.Length];
                        Transform car = new GameObject("Car").transform;
                        car.SetParent(holder, false);
                        Shape(PrimitiveType.Cube, car, new Vector3(0f, 0.55f, 0f), new Vector3(1.8f, 0.7f, length), paint, body, true, solidLayer);
                        Shape(PrimitiveType.Cube, car, new Vector3(0f, 1.15f, -length * 0.08f), new Vector3(1.6f, 0.55f, length * 0.5f), paint, new Color(0.1f, 0.12f, 0.15f), true, solidLayer);
                        foreach (float side in new[] { -1f, 1f })
                            foreach (float end in new[] { -1f, 1f })
                                Shape(PrimitiveType.Cylinder, car, new Vector3(side * 0.9f, 0.32f, end * length * 0.32f), new Vector3(0.64f, 0.2f, 0.64f), paint, new Color(0.05f, 0.05f, 0.05f), false, 0, new Vector3(0f, 0f, 90f));
                        Transform engine = Shape(PrimitiveType.Cube, car, new Vector3(0f, 0.75f, length * 0.33f), new Vector3(1.5f, 0.35f, length * 0.3f), paint, body, false, 0);
                        engine.gameObject.AddComponent<EduHeatSource>().Temperature = 75f;
                        if (o.Path.Count > 1) holder.gameObject.AddComponent<EduMover>().Configure(o.Path, o.Speed, o.Loop, o.StartAfter, 0f);
                        break;
                    }
                    case "fire":
                    {
                        // A seat of fire "size" across: flames that flicker, a column of smoke, a light, and a lot of heat.
                        for (int k = 0; k < 5; k++)
                        {
                            float a = k * 72f * Mathf.Deg2Rad, r = k == 0 ? 0f : size * 0.28f, h = size * (k == 0 ? 0.9f : 0.55f + 0.08f * k);
                            Transform flame = Shape(PrimitiveType.Sphere, holder, new Vector3(Mathf.Cos(a) * r, h * 0.5f, Mathf.Sin(a) * r), new Vector3(size * 0.42f, h, size * 0.42f), clear,
                                k % 2 == 0 ? new Color(1f, 0.45f, 0.05f, 0.92f) : new Color(1f, 0.8f, 0.15f, 0.85f), false, 0);
                            flame.gameObject.AddComponent<EduFlicker>();
                            flame.gameObject.AddComponent<EduHeatSource>().Temperature = 400f;
                        }
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0.02f, 0f), new Vector3(size * 1.5f, 0.03f, size * 1.5f), paint, new Color(0.06f, 0.05f, 0.05f), false, 0);
                        var glow = new GameObject("Glow").AddComponent<Light>();
                        glow.transform.SetParent(holder, false);
                        glow.transform.localPosition = new Vector3(0f, size * 0.6f, 0f);
                        glow.type = LightType.Point;
                        glow.color = new Color(1f, 0.55f, 0.2f);
                        glow.range = size * 6f;
                        glow.intensity = 6f;
                        Smoke(holder, size, made);
                        break;
                    }
                    case "water":
                    {
                        // Flood water: a flat sheet "size" across, rising "speed" metres a minute to "height" above where it starts.
                        Transform sheet = Shape(PrimitiveType.Cube, holder, Vector3.zero, new Vector3(size, 0.04f, o.Depth > 0 ? (float)o.Depth : size), clear, new Color(0.12f, 0.32f, 0.5f, 0.82f), false, 0);
                        var water = sheet.gameObject.AddComponent<EduWater>();
                        water.StartY = 0f;
                        water.RisePerMinute = (float)o.Speed;
                        water.HighestRise = o.Speed > 0 ? height : 0f;
                        break;
                    }
                    case "zone":
                    {
                        // Where to search (blue), where a survey is flown (green), where it is not safe (orange): a line on
                        // the ground. Where not to fly: a red volume "height" tall.
                        Color line = o.Kind == "nofly" ? new Color(1f, 0.15f, 0.1f, 0.95f) : o.Kind == "danger" ? new Color(1f, 0.6f, 0.1f, 0.95f)
                            : o.Kind == "survey" ? new Color(0.3f, 1f, 0.45f, 0.95f) : new Color(0.25f, 0.6f, 1f, 0.95f);
                        float depth = (float)o.Depth, thick = Mathf.Clamp(size * 0.008f, 0.12f, 0.6f);
                        if (depth > 0f)
                        {
                            foreach (float side in new[] { -1f, 1f })
                            {
                                Shape(PrimitiveType.Cube, holder, new Vector3(side * size * 0.5f, 0.06f, 0f), new Vector3(thick, 0.05f, depth), clear, line, false, 0);
                                Shape(PrimitiveType.Cube, holder, new Vector3(0f, 0.06f, side * depth * 0.5f), new Vector3(size, 0.05f, thick), clear, line, false, 0);
                            }
                            if (o.Kind == "nofly") Shape(PrimitiveType.Cube, holder, new Vector3(0f, height * 0.5f, 0f), new Vector3(size, height, depth), clear, new Color(1f, 0.15f, 0.1f, 0.13f), false, 0);
                        }
                        else
                        {
                            const int pieces = 48;
                            float r = size * 0.5f, piece = 2f * Mathf.PI * r / pieces * 1.03f;
                            for (int k = 0; k < pieces; k++)
                            {
                                float a = (k + 0.5f) / pieces * 2f * Mathf.PI;
                                Shape(PrimitiveType.Cube, holder, new Vector3(Mathf.Sin(a) * r, 0.06f, Mathf.Cos(a) * r), new Vector3(piece, 0.05f, thick), clear, line, false, 0, new Vector3(0f, a * Mathf.Rad2Deg, 0f));
                            }
                            if (o.Kind == "nofly") Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, height * 0.5f, 0f), new Vector3(size, height, size), clear, new Color(1f, 0.15f, 0.1f, 0.13f), false, 0);
                        }
                        break;
                    }
                    case "wall":
                        // A solid wall "size" wide and "height" tall, across the heading, 30 cm thick.
                        Shape(PrimitiveType.Cube, holder, new Vector3(0f, height * 0.5f, 0f), new Vector3(size, height, 0.3f), paint, new Color(0.78f, 0.74f, 0.66f), true, solidLayer);
                        break;
                    case "checkpoint":
                        // A point of a route: a ring on the ground and a faint beam "height" tall that is seen from afar.
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0.03f, 0f), new Vector3(size, 0.04f, size), clear, new Color(0.25f, 0.85f, 1f, 0.5f), false, 0);
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.18f, height, 0.18f), clear, new Color(0.25f, 0.85f, 1f, 0.3f), false, 0);
                        break;
                    case "defect":
                        // Something to photograph on a structure: a marked patch "size" across, facing along the heading.
                        Shape(PrimitiveType.Cube, holder, Vector3.zero, new Vector3(size, size, 0.03f), paint, new Color(0.95f, 0.85f, 0.1f), false, 0);
                        Shape(PrimitiveType.Cube, holder, new Vector3(0f, 0f, 0.02f), new Vector3(size * 0.55f, size * 0.55f, 0.03f), paint, new Color(0.85f, 0.1f, 0.1f), false, 0);
                        break;
                    case "target":
                        // A bucket on a stand: the camera must look into its mouth, which faces along the object's heading.
                        if (o.TiltDeg < 45 && o.Y > 0.3)
                            Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, -0.5f * (float)o.Y, 0f), new Vector3(0.05f, Mathf.Max(0.05f, (float)o.Y), 0.05f), paint, Color.white, true, solidLayer);
                        Shape(PrimitiveType.Cylinder, holder, Vector3.zero, new Vector3(size, size * 0.6f, size), paint, new Color(0.9f, 0.9f, 0.92f), true, solidLayer, new Vector3(90f, 0f, 0f));
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0f, size * 0.305f), new Vector3(size * 0.8f, 0.004f, size * 0.8f), paint, new Color(0.1f, 0.1f, 0.12f), false, 0, new Vector3(90f, 0f, 0f));
                        Shape(PrimitiveType.Cylinder, holder, new Vector3(0f, 0f, size * 0.31f), new Vector3(size * 0.3f, 0.004f, size * 0.3f), paint, Solid, false, 0, new Vector3(90f, 0f, 0f));
                        break;
                }
            }
            return root;
        }

        /// <summary>The colours a pad can be given by its "kind"; they are the colours the image helpers of the Python package know.</summary>
        public static bool PadColour(string kind, out Color colour)
        {
            switch (kind)
            {
                case "red": colour = new Color(1f, 0f, 0f); return true;
                case "green": colour = new Color(0f, 1f, 0f); return true;
                case "blue": colour = new Color(0f, 0.2f, 1f); return true;
                case "orange": colour = new Color(1f, 0.5f, 0f); return true;
                case "yellow": colour = new Color(1f, 1f, 0f); return true;
                default: colour = default; return false;
            }
        }

        private static readonly Color[] Cloth =
        {
            new Color(0.85f, 0.2f, 0.15f), new Color(0.15f, 0.35f, 0.75f), new Color(0.95f, 0.75f, 0.1f), new Color(0.2f, 0.55f, 0.3f),
            new Color(0.55f, 0.25f, 0.6f), new Color(0.9f, 0.9f, 0.9f), new Color(0.25f, 0.25f, 0.28f),
        };

        /// <summary>The smoke of a fire: a slow grey column that the wind does not move (it is a sign to fly to, not weather).</summary>
        private static void Smoke(Transform parent, float size, List<Object> made)
        {
            // A soft round puff, drawn here: a particle with no picture of its own is a square.
            const int n = 32;
            var puff = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Smoke Puff", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)) / 15.5f;
                    float a = Mathf.Clamp01(1f - d);
                    pixels[y * n + x] = new Color(1f, 1f, 1f, a * a);
                }
            puff.SetPixels32(pixels);
            puff.Apply();
            var material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit")) { name = "Smoke", mainTexture = puff };
            made.Add(puff);
            made.Add(material);
            var go = new GameObject("Smoke");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, size * 0.8f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var smoke = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = smoke.main;
            main.startLifetime = 9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.9f, size * 1.6f);
            main.startColor = new Color(0.22f, 0.22f, 0.23f, 0.55f);
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = 7f;
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = size * 0.3f;
            ParticleSystem.SizeOverLifetimeModule grow = smoke.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.6f));
            ParticleSystem.ColorOverLifetimeModule fade = smoke.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static MaterialPropertyBlock _block;

        private static Transform Shape(PrimitiveType type, Transform parent, Vector3 position, Vector3 size, Material material, Color color, bool solid, int layer, Vector3 euler = default)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Transform t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localEulerAngles = euler;
            t.localScale = type == PrimitiveType.Cylinder ? new Vector3(size.x, size.y * 0.5f, size.z) : size;
            Collider collider = go.GetComponent<Collider>();
            if (!solid) Object.Destroy(collider);
            else go.layer = layer;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = solid ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColor, color);
            _block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(_block);
            return t;
        }

        /// <summary>The twelve edges of a box, as thin bright bars.</summary>
        private static void Edges(Transform parent, Vector3 size, Material material)
        {
            const float w = 0.03f;
            Vector3 h = size * 0.5f;
            foreach (float a in new[] { -1f, 1f })
                foreach (float b in new[] { -1f, 1f })
                {
                    Shape(PrimitiveType.Cube, parent, new Vector3(0f, a * h.y, b * h.z), new Vector3(size.x, w, w), material, GuideEdge, false, 0);
                    Shape(PrimitiveType.Cube, parent, new Vector3(a * h.x, 0f, b * h.z), new Vector3(w, size.y, w), material, GuideEdge, false, 0);
                    Shape(PrimitiveType.Cube, parent, new Vector3(a * h.x, b * h.y, 0f), new Vector3(w, w, size.z), material, GuideEdge, false, 0);
                }
        }
    }
}
