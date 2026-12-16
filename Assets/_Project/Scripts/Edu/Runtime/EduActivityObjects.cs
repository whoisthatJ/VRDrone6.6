using System.Collections.Generic;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The things an activity puts into the scene (EDU_PLAN §4, "on-screen guidance"): a see-through box to hover in,
    /// a pad to land on, poles and flags to fly round, gates to fly through, targets to point the camera at, markers
    /// on the ground; and what a scenario needs (§7): people who stand, wave, lie or walk, vehicles, fires with their
    /// smoke, flood water, zones, the checkpoints of a route, marked defects. The signs of a course are simple shapes;
    /// people, cars, fire, water and structures are models (<see cref="EduProps"/>). All stand where the activity's frame puts them. Poles, flags, gates, targets and vehicles are solid; the rest are only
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
                        if (EduStructures.Inspected(objects))
                        {
                            EduStructures.Build(o, objects, holder, solidLayer, made);
                            break;
                        }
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
                        // The size of a person: somebody lies there in dull clothes. Anything else is a warm lump.
                        bool body = size > 1.2f && size < 2.3f && height <= 45f;
                        GameObject lying = body ? EduProps.Model("Person_C", new GameObject("Figure").transform) : null;
                        Transform warmth;
                        if (lying != null)
                        {
                            warmth = lying.transform.parent;
                            warmth.SetParent(holder, false);
                            warmth.localScale = Vector3.one * (size / 1.75f);
                            warmth.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                            warmth.localPosition = new Vector3(0f, 0.105f * size / 1.75f, size * 0.5f);
                            EduProps.Tint(lying, "Cloth", new Color(0.20f, 0.22f, 0.16f));
                            EduProps.Tint(lying, "Trousers", new Color(0.18f, 0.18f, 0.14f));
                            warmth.gameObject.AddComponent<EduPerson>().Configure(lying, "lie");
                        }
                        else warmth = Shape(PrimitiveType.Capsule, holder, new Vector3(0f, size * 0.25f, 0f), new Vector3(size * 0.5f, size * 0.5f, size), paint, new Color(0.2f, 0.22f, 0.16f), false, 0, new Vector3(90f, 0f, 0f));
                        warmth.gameObject.AddComponent<EduHeatSource>().Temperature = height > 1f ? height : 37f;
                        break;
                    }
                    case "person":
                    {
                        // A jointed figure, "size" tall (1.75 m when 1 is given), in clothes of its own colour. Warm.
                        float tall = size > 1.01f ? size : 1.75f;
                        int look = Mathf.Abs((o.Id + o.X.ToString("0.0") + o.Z.ToString("0.0")).GetHashCode() % 10000);
                        Transform figure = new GameObject("Figure").transform;
                        figure.SetParent(holder, false);
                        figure.localScale = Vector3.one * (tall / 1.75f);
                        if (o.Kind == "lie")
                        {
                            figure.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                            figure.localPosition = new Vector3(0f, 0.105f * tall / 1.75f, tall * 0.5f);
                        }
                        GameObject model = EduProps.Model("Person_" + (o.Kind == "lie" ? "BC"[look % 2] : "ABC"[look % 3]), figure);
                        if (model != null)
                        {
                            EduProps.Tint(model, "Cloth", Cloth[look / 3 % Cloth.Length]);
                            EduProps.Tint(model, "Trousers", Trousers[look / 21 % Trousers.Length]);
                            figure.gameObject.AddComponent<EduPerson>().Configure(model, o.Kind);
                        }
                        figure.gameObject.AddComponent<EduHeatSource>().Temperature = 37f;
                        if (o.Path.Count > 1) holder.gameObject.AddComponent<EduMover>().Configure(o.Path, o.Speed, o.Loop, o.StartAfter, 0f);
                        break;
                    }
                    case "vehicle":
                    {
                        // A family car "size" long. Its engine is warm.
                        float length = size > 1.01f ? size : 4.2f;
                        Transform car = new GameObject("Car").transform;
                        car.SetParent(holder, false);
                        // Solid as it always was: the body and the cabin.
                        Solids(car, solidLayer, (new Vector3(0f, 0.55f, 0f), new Vector3(1.8f, 0.7f, length)), (new Vector3(0f, 1.15f, -length * 0.08f), new Vector3(1.6f, 0.55f, length * 0.5f)));
                        GameObject model = EduProps.Model("Car", car);
                        if (model != null)
                        {
                            model.transform.localScale = new Vector3(1f, 1f, length / 4.2f);
                            EduProps.Tint(model, "Paint", Paints[Mathf.Abs((o.Id + o.X.ToString("0.0")).GetHashCode() % 10000) % Paints.Length]);
                            car.gameObject.AddComponent<EduWheels>().Configure(model);
                        }
                        // The warm bonnet, seen in the thermal view only.
                        Transform engine = Shape(PrimitiveType.Sphere, car, new Vector3(0f, 0.72f, length * 0.345f), new Vector3(1.45f, 0.52f, length * 0.26f), paint, Color.black, false, 0);
                        var warm = engine.gameObject.AddComponent<EduHeatSource>();
                        warm.Temperature = 75f;
                        warm.ThermalOnly = true;
                        if (o.Path.Count > 1) holder.gameObject.AddComponent<EduMover>().Configure(o.Path, o.Speed, o.Loop, o.StartAfter, 0f);
                        break;
                    }
                    case "fire":
                    {
                        // A seat of fire "size" across: flames, embers, burnt ground, sparks, a light and a column of smoke.
                        EduFire.Build(holder, size, trackGeometry, made);
                        break;
                    }
                    case "water":
                    {
                        // Flood water: a flat sheet "size" across, rising "speed" metres a minute to "height" above where it starts.
                        EduFire.SetPicture(EduThermal.On);
                        Transform sheet = Shape(PrimitiveType.Cube, holder, Vector3.zero, new Vector3(size, 0.04f, o.Depth > 0 ? (float)o.Depth : size), EduProps.Material("Flood") ?? clear, new Color(0.12f, 0.32f, 0.5f, 0.82f), false, 0);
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
                            float w = size * 0.5f, d = depth * 0.5f;
                            GroundLine(holder, new List<Vector2> { new Vector2(-w, -d), new Vector2(-w, d), new Vector2(w, d), new Vector2(w, -d) }, thick, clear, line, trackGeometry, made);
                            if (o.Kind == "nofly") Shape(PrimitiveType.Cube, holder, new Vector3(0f, height * 0.5f, 0f), new Vector3(size, height, depth), clear, new Color(1f, 0.15f, 0.1f, 0.13f), false, 0);
                        }
                        else
                        {
                            var round = new List<Vector2>();
                            int pieces = Mathf.Clamp(Mathf.CeilToInt(size * 1.6f), 48, 360);
                            for (int k = 0; k < pieces; k++)
                            {
                                float a = k * 2f * Mathf.PI / pieces;
                                round.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * size * 0.5f);
                            }
                            GroundLine(holder, round, thick, clear, line, trackGeometry, made);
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
                        // Something to photograph on a structure, "size" across, facing along the heading: rust and cracks in a
                        // ring of paint. It is bent round a mast; on a power pole it is on the box of a switch.
                        Defect(holder, size, objects, o, paint, made);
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
            // Outdoor clothes as they are sold: colours that are found from the air, none that glow.
            new Color(0.62f, 0.15f, 0.11f), new Color(0.15f, 0.27f, 0.47f), new Color(0.76f, 0.52f, 0.14f), new Color(0.20f, 0.36f, 0.24f),
            new Color(0.40f, 0.20f, 0.38f), new Color(0.66f, 0.65f, 0.62f), new Color(0.20f, 0.21f, 0.24f),
        };

        private static readonly Color[] Trousers = { new Color(0.17f, 0.21f, 0.30f), new Color(0.24f, 0.22f, 0.20f), new Color(0.40f, 0.35f, 0.27f), new Color(0.15f, 0.15f, 0.16f) };

        private static readonly Color[] Paints = { new Color(0.75f, 0.76f, 0.77f), new Color(0.03f, 0.035f, 0.04f), new Color(0.30f, 0.32f, 0.34f), new Color(0.35f, 0.03f, 0.03f), new Color(0.04f, 0.10f, 0.26f), new Color(0.48f, 0.50f, 0.52f) };

        private static void Solids(Transform parent, int layer, params (Vector3 at, Vector3 size)[] boxes)
        {
            foreach ((Vector3 at, Vector3 size) in boxes)
            {
                var go = new GameObject("Solid") { layer = layer };
                go.transform.SetParent(parent, false);
                var box = go.AddComponent<BoxCollider>();
                box.center = at;
                box.size = size;
            }
        }

        /// <summary>A line of a zone, laid over the ground.</summary>
        private static void GroundLine(Transform holder, List<Vector2> line, float width, Material material, Color colour, LayerMask ground, List<Object> made)
        {
            Mesh mesh = EduProps.Ribbon(holder, line, width, ground, 0.07f);
            made.Add(mesh);
            var go = new GameObject("Line");
            go.transform.SetParent(holder, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Colour(renderer, colour);
        }

        private static void Defect(Transform holder, float size, List<ActivityObject> objects, ActivityObject o, Material paint, List<Object> made)
        {
            float radius = 0f;
            foreach (ActivityObject p in objects)
            {
                double r = p.Size * 0.5, d = System.Math.Sqrt((p.X - o.X) * (p.X - o.X) + (p.Z - o.Z) * (p.Z - o.Z));
                if (p.Type == "pole" && d < r + 0.2) radius = (float)r;
            }
            bool box = radius > 0f && radius < 0.4f;
            // The box of a switch: it stands proud of the pole, and the fault is on its door.
            if (box) Shape(PrimitiveType.Cube, holder, new Vector3(0f, 0f, 0.05f), new Vector3(size * 0.98f, size * 1.04f, 0.2f), paint, new Color(0.42f, 0.44f, 0.43f), false, 0);
            Mesh mesh = EduStructures.Patch(size, radius >= 0.4f ? radius + 0.02f : 0f, box ? 0.155f : 0f);
            made.Add(mesh);
            var go = new GameObject("Fault");
            go.transform.SetParent(holder, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = EduProps.Material("Defect");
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
            if (!solid && Application.isPlaying) Object.Destroy(collider);
            else if (!solid) Object.DestroyImmediate(collider);
            else go.layer = layer;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = solid ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            Colour(renderer, color);
            return t;
        }

        private static void Colour(Renderer renderer, Color color)
        {
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColor, color);
            _block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(_block);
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
