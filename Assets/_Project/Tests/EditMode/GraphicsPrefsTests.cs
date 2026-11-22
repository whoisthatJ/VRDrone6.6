using Ushqyr.Core;
using NUnit.Framework;
using UnityEngine;

namespace Ushqyr.Tests
{
    public class GraphicsPrefsTests
    {
        [Test]
        public void FirstLaunch_DefaultsToHigh()
        {
            Assert.AreEqual("High", GraphicsQuality.DefaultPreset);
            var first = new GraphicsPrefs().WithPreset(GraphicsQuality.DefaultPreset);
            Assert.AreEqual("High", first.Preset);
            Assert.AreEqual(2, first.Shadows);
            Assert.AreEqual(ScreenDisplay.Fullscreen, first.DisplayMode);
        }

        [Test]
        public void Presets_ScaleUpFromLowToUltra()
        {
            var low = GraphicsPrefs.ForPreset("Low");
            var medium = GraphicsPrefs.ForPreset("Medium");
            var high = GraphicsPrefs.ForPreset("High");
            var ultra = GraphicsPrefs.ForPreset("Ultra");
            Assert.IsFalse(low.Ssao || medium.Ssao);
            Assert.Less(low.Shadows, medium.Shadows);
            Assert.Less(low.RenderScale, medium.RenderScale);
            Assert.Less(low.Vegetation, medium.Vegetation);
            Assert.IsTrue(high.Ssao && ultra.Ssao);
            Assert.Less(medium.Shadows, high.Shadows);
            Assert.Less(high.Shadows, ultra.Shadows);
            Assert.Less(medium.Vegetation, ultra.Vegetation);
            Assert.AreEqual("High", GraphicsPrefs.ForPreset("nonsense").Preset);
        }

        [Test]
        public void Clamp_KeepsValuesInRange()
        {
            var p = new GraphicsPrefs { Preset = "Extreme", RenderScale = 3f, AntiAliasing = 9, Shadows = -2, Vegetation = 4f };
            p.Clamp();
            Assert.AreEqual("High", p.Preset);
            Assert.AreEqual(1f, p.RenderScale);
            Assert.AreEqual(3, p.AntiAliasing);
            Assert.AreEqual(0, p.Shadows);
            Assert.AreEqual(1f, p.Vegetation);
        }

        [Test]
        public void GameSettings_ClampCreatesGraphicsPrefsForOldSaves()
        {
            var s = new GameSettings { Graphics = null };
            s.Clamp();
            Assert.IsNotNull(s.Graphics);
        }

        [Test]
        public void Display_DefaultsToFullscreenAtNative_AndSurvivesPresetChanges()
        {
            var p = GraphicsPrefs.ForPreset("High");
            Assert.AreEqual(ScreenDisplay.Fullscreen, p.DisplayMode, "the build opens fullscreen");
            var native = new Vector2Int(2560, 1440);
            Assert.AreEqual(native, ScreenDisplay.TargetSize(p, native));

            p.DisplayMode = ScreenDisplay.Windowed;
            Assert.AreEqual(new Vector2Int(1920, 1080), ScreenDisplay.TargetSize(p, native), "a native window gets 75 %");
            p.ResolutionWidth = 1600;
            p.ResolutionHeight = 900;
            Assert.AreEqual(new Vector2Int(1600, 900), ScreenDisplay.TargetSize(p, native));
            p.DisplayMode = ScreenDisplay.Maximized;
            Assert.AreEqual(native, ScreenDisplay.TargetSize(p, native), "maximized fills the desktop");

            var low = p.WithPreset("Low");
            Assert.AreEqual(ScreenDisplay.Maximized, low.DisplayMode);
            Assert.AreEqual(1600, low.ResolutionWidth);
            Assert.AreEqual(0, low.Shadows, "quality values come from the preset");

            var bad = new GraphicsPrefs { DisplayMode = 7, ResolutionWidth = 100, ResolutionHeight = 50 };
            bad.Clamp();
            Assert.AreEqual(ScreenDisplay.Windowed, bad.DisplayMode);
            Assert.AreEqual(0, bad.ResolutionWidth);
        }
    
        [Test]
        public void TheSchoolPreset_IsTheLightest_AndIsWhereBuiltInGraphicsStart()
        {
            var school = GraphicsPrefs.ForPreset(GraphicsQuality.SchoolPreset);
            var low = GraphicsPrefs.ForPreset("Low");
            Assert.AreEqual(GraphicsQuality.SchoolPreset, GraphicsQuality.Presets[0]);
            Assert.AreEqual(1280, school.ResolutionWidth);
            Assert.AreEqual(720, school.ResolutionHeight);
            Assert.AreEqual(0, school.Shadows);
            Assert.IsFalse(school.Ssao);
            Assert.IsFalse(school.PostProcessing);
            Assert.AreEqual(0, school.AntiAliasing);
            Assert.AreEqual(0f, school.Vegetation);
            Assert.AreEqual(60, school.FrameCap);
            Assert.LessOrEqual(school.Vegetation, low.Vegetation);
            school.Clamp();
            Assert.AreEqual(GraphicsQuality.SchoolPreset, school.Preset, "a preset the settings keep");
            // Choosing it sets the resolution; leaving it for another keeps what the player had.
            var player = new GraphicsPrefs { ResolutionWidth = 1920, ResolutionHeight = 1080, DisplayMode = 2 };
            Assert.AreEqual(1280, player.WithPreset(GraphicsQuality.SchoolPreset).ResolutionWidth);
            Assert.AreEqual(2, player.WithPreset(GraphicsQuality.SchoolPreset).DisplayMode);
            Assert.AreEqual(1920, player.WithPreset("Medium").ResolutionWidth);

            Assert.IsTrue(GraphicsQuality.IsIntegrated("Intel(R) UHD Graphics 630", 1024));
            Assert.IsTrue(GraphicsQuality.IsIntegrated("Intel(R) Iris(R) Xe Graphics", 8000));
            Assert.IsTrue(GraphicsQuality.IsIntegrated("AMD Radeon(TM) Graphics", 512));
            Assert.IsTrue(GraphicsQuality.IsIntegrated("Microsoft Basic Render Driver", 0));
            Assert.IsFalse(GraphicsQuality.IsIntegrated("NVIDIA GeForce GTX 1650 Ti", 4096));
            Assert.IsFalse(GraphicsQuality.IsIntegrated("AMD Radeon RX 6600", 8192));
            Assert.IsFalse(GraphicsQuality.IsIntegrated("Intel(R) Arc(TM) A750 Graphics", 8192));
        }
    }
}
