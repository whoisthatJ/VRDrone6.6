using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ushqyr.Core
{
    /// <summary>Graphics options (Windows monitor build). Saved with the rest of <see cref="GameSettings"/>.</summary>
    [Serializable]
    public sealed class GraphicsPrefs
    {
        /// <summary>Quality level: "Low", "Medium", "High" or "Ultra". Empty = first launch, which starts on <see cref="GraphicsQuality.DefaultPreset"/>.</summary>
        public string Preset = "";
        [Range(0.5f, 1f)] public float RenderScale = 1f;
        /// <summary>0 off, 1 SMAA, 2 MSAA 2×, 3 MSAA 4×.</summary>
        public int AntiAliasing = 3;
        /// <summary>0 off, 1 low, 2 medium, 3 high.</summary>
        public int Shadows = 2;
        public bool Ssao = true;
        /// <summary>Terrain grass density, 0..1.</summary>
        [Range(0f, 1f)] public float Vegetation = 0.85f;
        public bool PostProcessing = true;
        public bool VSync = true;
        /// <summary>Frame-rate cap when VSync is off; 0 = uncapped.</summary>
        public int FrameCap;
        /// <summary>Window mode, see <see cref="ScreenDisplay.Modes"/>: 0 fullscreen (borderless), 1 exclusive, 2 maximized, 3 window.</summary>
        public int DisplayMode;
        /// <summary>Render resolution; 0 = the monitor's native resolution.</summary>
        public int ResolutionWidth, ResolutionHeight;

        /// <summary>Choices offered for <see cref="FrameCap"/>.</summary>
        public static readonly int[] FrameCaps = { 0, 60, 120, 144, 165, 240 };

        public static GraphicsPrefs ForPreset(string preset) => preset switch
        {
            // A school PC with graphics built into the processor (EDU_PLAN §10): 720p, the smallest textures, no
            // shadows, no ambient occlusion, no post-processing, no grass, sixty pictures a second at most.
            GraphicsQuality.SchoolPreset => new GraphicsPrefs
            {
                Preset = GraphicsQuality.SchoolPreset, RenderScale = 1f, AntiAliasing = 0, Shadows = 0, Ssao = false, Vegetation = 0f, PostProcessing = false,
                ResolutionWidth = 1280, ResolutionHeight = 720, VSync = false, FrameCap = 60,
            },
            "Low" => new GraphicsPrefs { Preset = "Low", RenderScale = 0.85f, AntiAliasing = 1, Shadows = 0, Ssao = false, Vegetation = 0.25f },
            "Medium" => new GraphicsPrefs { Preset = "Medium", RenderScale = 1f, AntiAliasing = 1, Shadows = 1, Ssao = false, Vegetation = 0.5f },
            "Ultra" => new GraphicsPrefs { Preset = "Ultra", RenderScale = 1f, AntiAliasing = 3, Shadows = 3, Ssao = true, Vegetation = 1f },
            _ => new GraphicsPrefs { Preset = "High", RenderScale = 1f, AntiAliasing = 3, Shadows = 2, Ssao = true, Vegetation = 0.85f },
        };

        public void Clamp()
        {
            if (!string.IsNullOrEmpty(Preset) && Array.IndexOf(GraphicsQuality.Presets, Preset) < 0) Preset = "High";
            RenderScale = Mathf.Clamp(RenderScale, 0.5f, 1f);
            AntiAliasing = Mathf.Clamp(AntiAliasing, 0, 3);
            Shadows = Mathf.Clamp(Shadows, 0, 3);
            Vegetation = Mathf.Clamp01(Vegetation);
            if (Array.IndexOf(FrameCaps, FrameCap) < 0) FrameCap = 0;
            DisplayMode = Mathf.Clamp(DisplayMode, 0, ScreenDisplay.Modes.Length - 1);
            if (ResolutionWidth < 640 || ResolutionHeight < 360) ResolutionWidth = ResolutionHeight = 0;
        }

        /// <summary>A preset's quality values, keeping this player's display mode, resolution and frame limit.</summary>
        public GraphicsPrefs WithPreset(string preset)
        {
            var p = ForPreset(preset);
            p.DisplayMode = DisplayMode;
            // The school preset brings its own resolution and frame limit: they are what makes it light.
            if (preset == GraphicsQuality.SchoolPreset) return p;
            p.ResolutionWidth = ResolutionWidth;
            p.ResolutionHeight = ResolutionHeight;
            p.VSync = VSync;
            p.FrameCap = FrameCap;
            return p;
        }
    }

    /// <summary>
    /// Applies <see cref="GraphicsPrefs"/>: the quality level (one URP asset per preset, see Settings/PC), then the
    /// player's overrides on the active URP asset (render scale, MSAA, shadows, SSAO) and per scene (cameras: AA and
    /// post-processing; terrains: grass density and distance). Runs before the first scene and after every scene load.
    /// In the editor the URP assets are restored when Play mode ends so playing never dirties them.
    /// </summary>
    public static class GraphicsQuality
    {
        public const string SchoolPreset = "School PC";
        public static readonly string[] Presets = { SchoolPreset, "Low", "Medium", "High", "Ultra" };

        /// <summary>
        /// True for graphics built into the processor, where the school preset is the one to start on: Intel's UHD,
        /// HD and Iris, AMD's Radeon Graphics without a model number, or anything with under 1.5 GB of its own memory.
        /// </summary>
        public static bool IsIntegrated(string deviceName, int memoryMb)
        {
            string name = (deviceName ?? "").ToLowerInvariant();
            if (name.Contains("intel") && !name.Contains("arc")) return true;
            if (name.Contains("radeon(tm) graphics") || name.Contains("radeon graphics") || name.Contains("vega")) return true;
            if (name.Contains("microsoft basic")) return true;
            return memoryMb > 0 && memoryMb < 1500;
        }

        private struct ShadowLevel
        {
            public float Distance;
            public int Resolution;
            public int Cascades;
        }

        private static readonly ShadowLevel[] ShadowLevels =
        {
            new ShadowLevel { Distance = 0f, Resolution = 1024, Cascades = 1 },
            new ShadowLevel { Distance = 70f, Resolution = 1024, Cascades = 2 },
            new ShadowLevel { Distance = 150f, Resolution = 2048, Cascades = 4 },
            new ShadowLevel { Distance = 220f, Resolution = 4096, Cascades = 4 },
        };

        public static GraphicsPrefs Current { get; private set; }

        /// <summary>Preset every first launch starts on; players lower it in Settings > Graphics if needed.</summary>
        public const string DefaultPreset = "High";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            var settings = SaveSystem.Settings;
            settings.Graphics ??= new GraphicsPrefs();
            // -quality "School PC" (or Low, Medium…): the installer's or an administrator's choice for this start.
            string asked = null;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++) if (string.Equals(args[i], "-quality", StringComparison.OrdinalIgnoreCase)) asked = args[i + 1];
            if (asked != null && Array.IndexOf(Presets, asked) >= 0) settings.Graphics = settings.Graphics.WithPreset(asked);
            if (string.IsNullOrEmpty(settings.Graphics.Preset))
            {
                // The first start: the school preset where the graphics are built into the processor.
                string first = IsIntegrated(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize) ? SchoolPreset : DefaultPreset;
                settings.Graphics = settings.Graphics.WithPreset(first);
                Debug.Log($"[Ushqyr] Graphics preset {first} (first start) on {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB)");
            }
            Apply(settings.Graphics);
            ScreenDisplay.Apply(settings.Graphics);
            SceneManager.sceneLoaded += (_, _) => ApplyScene();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged += state =>
            {
                if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode) RestoreAssets();
            };
#endif
        }

        /// <summary>
        /// A scene seen from high up and far away (a generated city) needs its shadows further out than a track does:
        /// the shadow distance of the player's shadow setting is multiplied by this while that scene is loaded.
        /// </summary>
        public static float SceneShadowScale { get; private set; } = 1f;

        public static void SetSceneShadowScale(float scale)
        {
            scale = Mathf.Clamp(scale, 1f, 4f);
            if (Mathf.Approximately(scale, SceneShadowScale)) return;
            SceneShadowScale = scale;
            if (Current != null) Apply(Current);
        }

        public static void Apply(GraphicsPrefs prefs)
        {
            prefs.Clamp();
            Current = prefs;
            bool school = prefs.Preset == SchoolPreset;
            int level = Array.IndexOf(QualitySettings.names, string.IsNullOrEmpty(prefs.Preset) ? "High" : school ? "Low" : prefs.Preset);
            if (level >= 0 && level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, true);
            // The school preset is the Low level with the smallest textures (a quarter of the size each way).
            QualitySettings.globalTextureMipmapLimit = school ? 2 : 0;
            QualitySettings.vSyncCount = prefs.VSync ? 1 : 0;
            Application.targetFrameRate = !prefs.VSync && prefs.FrameCap > 0 ? prefs.FrameCap : -1;

            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                Remember(urp);
                urp.renderScale = prefs.RenderScale;
                urp.msaaSampleCount = prefs.AntiAliasing == 3 ? 4 : prefs.AntiAliasing == 2 ? 2 : 1;
                var shadows = ShadowLevels[prefs.Shadows];
                urp.shadowDistance = shadows.Distance * SceneShadowScale;
                urp.mainLightShadowmapResolution = shadows.Resolution;
                urp.shadowCascadeCount = shadows.Cascades;
                foreach (var data in urp.rendererDataList)
                {
                    if (data == null) continue;
                    foreach (var feature in data.rendererFeatures)
                        if (feature is ScreenSpaceAmbientOcclusion) feature.SetActive(prefs.Ssao);
                }
            }
            ApplyScene();
        }

        private static readonly System.Collections.Generic.HashSet<Camera> s_Fixed = new System.Collections.Generic.HashSet<Camera>();

        /// <summary>
        /// This camera keeps the settings its owner gave it, whatever the graphics preferences say. For cameras that
        /// are measuring instruments (the AI Bench drone camera): their picture must not depend on the player's
        /// choices, and URP's dithering changes with the frame counter, so it is not the same picture twice.
        /// </summary>
        public static void LeaveAlone(Camera cam)
        {
            s_Fixed.RemoveWhere(c => c == null);
            if (cam != null) s_Fixed.Add(cam);
        }

        /// <summary>Per-scene part: camera AA / post-processing and terrain grass.</summary>
        public static void ApplyScene()
        {
            var prefs = Current;
            if (prefs == null) return;
            foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (cam.targetTexture != null && cam.cameraType != CameraType.Game) continue;
                if (s_Fixed.Contains(cam)) continue;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data == null || data.renderType == CameraRenderType.Overlay) continue;
                data.renderPostProcessing = prefs.PostProcessing;
                data.antialiasing = prefs.AntiAliasing == 1 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.stopNaN = prefs.PostProcessing;
                data.dithering = prefs.PostProcessing;
                cam.allowMSAA = prefs.AntiAliasing >= 2;
            }
            foreach (var terrain in Terrain.activeTerrains)
            {
                terrain.detailObjectDensity = prefs.Vegetation;
                terrain.detailObjectDistance = Mathf.Lerp(50f, 150f, prefs.Vegetation);
            }
        }

        // ---------- editor: keep the URP assets clean ----------

        private struct Snapshot
        {
            public float RenderScale, ShadowDistance;
            public int Msaa, ShadowResolution, Cascades;
            public Dictionary<ScriptableRendererFeature, bool> Features;
        }

        private static readonly Dictionary<UniversalRenderPipelineAsset, Snapshot> Snapshots = new Dictionary<UniversalRenderPipelineAsset, Snapshot>();

        private static void Remember(UniversalRenderPipelineAsset urp)
        {
            if (!Application.isEditor || Snapshots.ContainsKey(urp)) return;
            var features = new Dictionary<ScriptableRendererFeature, bool>();
            foreach (var data in urp.rendererDataList)
                if (data != null)
                    foreach (var f in data.rendererFeatures)
                        if (f != null) features[f] = f.isActive;
            Snapshots[urp] = new Snapshot
            {
                RenderScale = urp.renderScale,
                Msaa = urp.msaaSampleCount,
                ShadowDistance = urp.shadowDistance,
                ShadowResolution = urp.mainLightShadowmapResolution,
                Cascades = urp.shadowCascadeCount,
                Features = features,
            };
        }

        private static void RestoreAssets()
        {
            foreach (var kv in Snapshots)
            {
                var urp = kv.Key;
                if (urp == null) continue;
                var s = kv.Value;
                urp.renderScale = s.RenderScale;
                urp.msaaSampleCount = s.Msaa;
                urp.shadowDistance = s.ShadowDistance;
                urp.mainLightShadowmapResolution = s.ShadowResolution;
                urp.shadowCascadeCount = s.Cascades;
                foreach (var f in s.Features)
                    if (f.Key != null) f.Key.SetActive(f.Value);
            }
            Snapshots.Clear();
        }
    }
}
