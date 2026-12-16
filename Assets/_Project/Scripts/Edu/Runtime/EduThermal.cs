using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ushqyr.Edu
{
    /// <summary>
    /// Something warm, for the thermal view of a camera drone (EDU_PLAN F3): a person, an engine, a fire. In the
    /// ordinary picture it looks as it is; in the thermal view it glows, the warmer the brighter.
    /// </summary>
    public sealed class EduHeatSource : MonoBehaviour
    {
        /// <summary>Degrees Celsius; 20 is the surroundings, 37 a person, 80 and more an engine or a fire.</summary>
        public float Temperature = 37f;

        /// <summary>Shown in the thermal view only: the warmth of a thing whose own surface is drawn by something else.</summary>
        public bool ThermalOnly
        {
            get => _thermalOnly;
            set
            {
                _thermalOnly = value;
                Show(EduThermal.On);
            }
        }

        private bool _thermalOnly;

        internal static readonly List<EduHeatSource> All = new List<EduHeatSource>();
        private Renderer[] _renderers;
        private Material[][] _own;
        private MaterialPropertyBlock[] _ownColour;
        private static MaterialPropertyBlock _hotColour;
        private static readonly int ColorId = Shader.PropertyToID("_Color"), BaseColorId = Shader.PropertyToID("_BaseColor");

        private void OnEnable()
        {
            All.Add(this);
            if (EduThermal.On) Show(true);
        }

        private void OnDisable()
        {
            All.Remove(this);
            Show(false);
        }

        /// <summary>How bright the source is in the thermal picture, 0 to 1.</summary>
        public float Glow => Mathf.Clamp01(Mathf.InverseLerp(22f, 80f, Temperature) * 0.6f + 0.4f);

        internal void Show(bool thermal)
        {
            if (_renderers == null)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
                _own = new Material[_renderers.Length][];
                _ownColour = new MaterialPropertyBlock[_renderers.Length];
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] == null) continue;
                    _own[i] = _renderers[i].sharedMaterials;
                    // A renderer may carry a colour of its own on top of its material: that is kept, and put back.
                    _ownColour[i] = new MaterialPropertyBlock();
                    _renderers[i].GetPropertyBlock(_ownColour[i]);
                }
            }
            if (_hotColour == null) _hotColour = new MaterialPropertyBlock();
            float v = 0.75f + 2.5f * Glow;
            _hotColour.SetColor(ColorId, new Color(v, v, v, 1f));
            _hotColour.SetColor(BaseColorId, new Color(v, v, v, 1f));
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                if (ThermalOnly) r.enabled = thermal;
                if (!thermal)
                {
                    r.sharedMaterials = _own[i];
                    r.SetPropertyBlock(_ownColour[i]);
                    continue;
                }
                r.SetPropertyBlock(_hotColour);
                var hot = new Material[_own[i].Length];
                for (int k = 0; k < hot.Length; k++) hot[k] = EduThermal.HotMaterial(Glow);
                r.sharedMaterials = hot;
            }
        }
    }

    /// <summary>
    /// Night, for a scenario that is flown in the dark (EDU_PLAN §7): the whole picture is turned down and a little
    /// blue. The thermal view, which sits above it, is not darkened by it: at night it is the way to see.
    /// </summary>
    public static class EduNight
    {
        private static Volume _volume;

        public static bool On { get; private set; }

        public static void Set(bool on)
        {
            if (On == on && (!on || _volume != null)) return;
            On = on;
            if (on && _volume == null)
            {
                var go = new GameObject("Night");
                Object.DontDestroyOnLoad(go);
                _volume = go.AddComponent<Volume>();
                _volume.isGlobal = true;
                _volume.priority = 400f;
                VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
                ColorAdjustments colour = profile.Add<ColorAdjustments>(true);
                colour.postExposure.Override(-3.4f);
                colour.saturation.Override(-35f);
                colour.colorFilter.Override(new Color(0.62f, 0.72f, 1f));
                _volume.sharedProfile = profile;
            }
            if (_volume != null) _volume.enabled = on;
        }
    }

    /// <summary>
    /// The thermal view: the scene goes dark and colourless, as a cold world looks to a thermal camera, and the
    /// heat sources in it glow white. It is a picture for finding warm things, not a measurement: nothing that is
    /// not marked as a heat source shows as warm, however sunlit it is.
    /// </summary>
    public static class EduThermal
    {
        private static Volume _volume;
        private static readonly Dictionary<int, Material> Hot = new Dictionary<int, Material>();

        public static bool On { get; private set; }

        internal static Material HotMaterial(float glow)
        {
            int step = Mathf.RoundToInt(glow * 10f);
            if (Hot.TryGetValue(step, out Material m) && m != null) return m;
            // An unlit shader that every build has: the glow does not depend on the light that falls on it.
            m = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit")) { name = "Thermal " + step };
            float v = 0.75f + 2.5f * step / 10f; // above 1: it stays the brightest thing after the scene is darkened
            m.color = new Color(v, v, v, 1f);
            Hot[step] = m;
            return m;
        }

        public static void Set(bool on)
        {
            if (On == on) return;
            On = on;
            if (on && _volume == null)
            {
                var go = new GameObject("Thermal View");
                Object.DontDestroyOnLoad(go);
                _volume = go.AddComponent<Volume>();
                _volume.isGlobal = true;
                _volume.priority = 500f;
                VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
                ColorAdjustments colour = profile.Add<ColorAdjustments>(true);
                colour.saturation.Override(-100f);
                colour.postExposure.Override(-1.6f);
                colour.contrast.Override(20f);
                _volume.sharedProfile = profile;
            }
            if (_volume != null) _volume.enabled = on;
            foreach (EduHeatSource source in EduHeatSource.All) source.Show(on);
            EduFire.SetPicture(on);
        }
    }
}
