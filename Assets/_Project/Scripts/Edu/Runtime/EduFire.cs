using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ushqyr.Edu
{
    /// <summary>
    /// A seat of fire in a scenario (EDU_PLAN §7): simulated flames on sheets that turn to the eye, a pile of charred
    /// timber that glows in its cracks, burnt ground laid over the terrain, sparks, a flickering light, and a column of
    /// smoke that the wind leans. In the thermal view the flames and the embers are the brightest thing and the smoke
    /// is nearly gone, as it is for a real thermal camera. The smoke always starts at the seat, so it stays a sign to fly to.
    /// </summary>
    public sealed class EduFire : MonoBehaviour
    {
        private static readonly int ThermalId = Shader.PropertyToID("_EduThermal"), SoftId = Shader.PropertyToID("_EduSoft"), WindId = Shader.PropertyToID("_EduSmokeWind");
        private static Mesh _sheet;

        private Light _glow;
        private float _bright, _phase;
        private ParticleSystem _smoke;
        private Vector3 _wind;

        /// <summary>The wind of the weather now, in the world (m/s).</summary>
        public static Vector3 Wind { get; private set; }

        internal static void SetWind(Vector3 wind)
        {
            Wind = wind;
            Shader.SetGlobalVector(WindId, Vector3.ClampMagnitude(new Vector3(wind.x, 0f, wind.z), 9f));
        }

        /// <summary>Tells the shaders of fire, smoke and water what the picture is.</summary>
        internal static void SetPicture(bool thermal)
        {
            Shader.SetGlobalFloat(ThermalId, thermal ? 1f : 0f);
            Shader.SetGlobalFloat(SoftId, GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && urp.supportsCameraDepthTexture ? 1f : 0f);
        }

        /// <summary>Builds a seat of fire "size" metres across under the holder.</summary>
        public static void Build(Transform holder, float size, LayerMask ground, List<Object> made)
        {
            SetPicture(EduThermal.On);
            var fire = holder.gameObject.AddComponent<EduFire>();
            fire._phase = Mathf.Abs(holder.position.x * 7.3f + holder.position.z * 3.1f) % 100f;

            Mesh burnt = EduProps.Draped(holder, size * 1.25f, 18, ground, 0.06f);
            made.Add(burnt);
            Part("Burnt Ground", holder, burnt, EduProps.Material("Scorch"));

            GameObject pile = EduProps.Model("Pile", holder);
            if (pile != null) pile.transform.localScale = Vector3.one * size * 0.42f;

            // The heat itself. It stands apart from the flames and the embers: their shaders know the thermal view.
            var heat = new GameObject("Heat").AddComponent<EduHeatSource>();
            heat.Temperature = 400f;
            heat.transform.SetParent(holder, false);

            // One large sheet in the middle and smaller ones round it, each at its own moment of the burning.
            Material flames = EduProps.Material("Flame");
            for (int k = 0; k < 5; k++)
            {
                float a = k * 1.2566f + fire._phase, r = k == 0 ? 0f : size * 0.27f, tall = size * (k == 0 ? 1.75f : 0.95f + 0.13f * k);
                Transform t = Part("Flame", holder, Sheet, flames);
                t.localPosition = new Vector3(Mathf.Cos(a) * r, 0.02f * size, Mathf.Sin(a) * r);
                t.localScale = new Vector3(tall, tall, tall);
            }

            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(holder, false);
            glow.transform.localPosition = new Vector3(0f, size * 0.55f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.5f, 0.17f);
            glow.range = size * 7f;
            fire._bright = size * 7f;
            glow.intensity = fire._bright;
            fire._glow = glow;
            Sparks(holder, size);
            fire._smoke = Smoke(holder, size);
            fire.Blow(Wind, true);
        }

        /// <summary>A quad one metre wide that stands on its lower edge; its bounds leave room to turn and to lean.</summary>
        private static Mesh Sheet
        {
            get
            {
                if (_sheet != null) return _sheet;
                _sheet = new Mesh { name = "Flame Sheet", hideFlags = HideFlags.DontSave };
                _sheet.SetVertices(new[] { new Vector3(-0.5f, 0f), new Vector3(-0.5f, 0.5f), new Vector3(-0.5f, 1f), new Vector3(0.5f, 0f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, 1f) });
                _sheet.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(1f, 0.5f), new Vector2(1f, 1f) });
                _sheet.SetTriangles(new[] { 0, 1, 4, 0, 4, 3, 1, 2, 5, 1, 5, 4 }, 0);
                _sheet.bounds = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1.8f, 2.4f));
                return _sheet;
            }
        }

        private static Transform Part(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        private static ParticleSystem Smoke(Transform parent, float size)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, size * 0.6f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var smoke = go.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = smoke.main;
            main.duration = 14f;
            main.prewarm = true;                                 // the column stands when the pilot first looks
            main.startLifetime = new ParticleSystem.MinMaxCurve(12f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.9f, size * 1.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f); // a little only: the light on a puff comes from above
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.44f, 0.42f, 0.41f, 0.8f), new Color(0.62f, 0.60f, 0.58f, 0.65f));
            main.maxParticles = 170;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = 10f;
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 5f;
            shape.radius = size * 0.2f;
            ParticleSystem.SizeOverLifetimeModule grow = smoke.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f, 0f, 3.2f), new Keyframe(1f, 4.2f, 2.6f, 0f)));
            ParticleSystem.RotationOverLifetimeModule turn = smoke.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            ParticleSystem.VelocityOverLifetimeModule drift = smoke.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            ParticleSystem.NoiseModule noise = smoke.noise;
            noise.enabled = true;
            noise.strength = 0.55f;
            noise.frequency = 0.12f;
            noise.scrollSpeed = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            ParticleSystem.ColorOverLifetimeModule fade = smoke.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            // Lit from below by the fire at first, then its own grey, paler as it thins.
            gradient.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.55f, 0.3f), 0f), new GradientColorKey(new Color(0.62f, 0.58f, 0.56f), 0.07f), new GradientColorKey(Color.white, 0.6f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.16f, 0.04f), new GradientAlphaKey(0.75f, 0.14f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0.22f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystem.TextureSheetAnimationModule sheet = smoke.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 8;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.985f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = EduProps.Material("Smoke");
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend });
            renderer.flip = new Vector3(0.5f, 0f, 0f);
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.maxParticleSize = 4f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return smoke;
        }

        private static void Sparks(Transform parent, float size)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, size * 0.25f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var sparks = go.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.12f), new Color(1f, 0.7f, 0.3f));
            main.maxParticles = 50;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.rateOverTime = 14f;
            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = size * 0.3f;
            ParticleSystem.NoiseModule noise = sparks.noise;
            noise.enabled = true;
            noise.strength = 1.6f;
            noise.frequency = 0.7f;
            ParticleSystem.ColorOverLifetimeModule fade = sparks.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.35f, 0.1f), 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = EduProps.Material("Spark");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            sparks.Play();
        }

        private void Blow(Vector3 wind, bool atOnce)
        {
            _wind = wind;
            if (_smoke == null) return;
            // Still air has a breath of its own, or the column would be a ruler.
            float x = Mathf.Clamp(wind.x, -12f, 12f) + 0.35f, z = Mathf.Clamp(wind.z, -12f, 12f) + 0.15f;
            ParticleSystem.VelocityOverLifetimeModule drift = _smoke.velocityOverLifetime;
            var rising = AnimationCurve.EaseInOut(0f, 0.25f, 0.5f, 1f); // slower by the ground
            drift.x = new ParticleSystem.MinMaxCurve(x, rising);
            drift.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, -1.1f)); // it cools, and climbs slower
            drift.z = new ParticleSystem.MinMaxCurve(z, rising);
            if (!atOnce) return;
            _smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _smoke.Play();
        }

        private void Update()
        {
            if (_glow != null)
            {
                float t = Time.time * 7f + _phase;
                _glow.intensity = _bright * (0.72f + 0.42f * Mathf.PerlinNoise(t, _phase) + 0.18f * (Mathf.PerlinNoise(t * 2.7f, _phase + 5f) - 0.5f));
            }
            if ((Wind - _wind).sqrMagnitude > 1f) Blow(Wind, false);
        }
    }
}
