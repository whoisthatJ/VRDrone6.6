using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Ushqyr.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The pilot's map and checklist in a scenario (EDU_PLAN §7, "pilot tools"): Tab shows the place from above with
    /// what the pilot is told beforehand (the zones, the checkpoints, the pads, the poles, the start) and where the
    /// drone is and which way it points; beside it, what the scenario is scored on. What has to be found (people,
    /// fires, defects) is not on the map.
    /// </summary>
    public sealed class EduPilotMap : MonoBehaviour
    {
        private const float Size = 420f;
        private static readonly Dictionary<string, Texture2D> Maps = new Dictionary<string, Texture2D>();
        private static Texture2D _disc, _ring;

        private EduActivityRunner _runner;
        private RectTransform _panel, _drone;
        private double _cx, _cz, _span;
        private float _scale;

        public bool Shown => _panel != null && _panel.gameObject.activeSelf;

        public static EduPilotMap Create(EduActivityRunner runner, Transform canvas)
        {
            var go = new GameObject("Pilot Map");
            go.transform.SetParent(runner.transform, false);
            var map = go.AddComponent<EduPilotMap>();
            map._runner = runner;
            map.Build(canvas);
            return map;
        }

        private static Texture2D PlaceMap(string place)
        {
            if (Maps.TryGetValue(place, out Texture2D known) && known != null) return known;
            string file = Path.Combine(Application.streamingAssetsPath, "Edu/Locations", place + ".png");
            if (!File.Exists(file)) return null;
            var map = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            if (!map.LoadImage(File.ReadAllBytes(file))) return null;
            Maps[place] = map;
            return map;
        }

        private static void MakeMarks()
        {
            if (_disc != null) return;
            const int n = 64;
            _disc = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            _ring = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var disc = new Color32[n * n];
            var ring = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f;
                    disc[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 16f));
                    ring[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 16f) * Mathf.Clamp01((d - 0.88f) * 16f) + (d < 0.9f ? 0.1f : 0f));
                }
            _disc.SetPixels32(disc);
            _disc.Apply();
            _ring.SetPixels32(ring);
            _ring.Apply();
        }

        private Vector2 OnMap(double x, double z) => new Vector2((float)(x - _cx + _span) * _scale, (float)(z - _cz + _span) * _scale);

        private RectTransform Mark(Transform parent, double x, double z, float size, Texture2D shape, Color colour)
        {
            RectTransform rt = EduUi.Rect(parent, "Mark", 0f, 0f, size, size);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = OnMap(x, z);
            var image = rt.gameObject.AddComponent<RawImage>();
            image.texture = shape;
            image.color = colour;
            image.raycastTarget = false;
            return rt;
        }

        /// <summary>The names of the streets along them, in the player's language; a name that has no room on this map is left out.</summary>
        public static void WriteStreets(RectTransform map, LocationProfile profile, double midX, double midZ, double span, float pixelsPerMetre, Func<double, double, Vector2> onMap, Vector2 anchor, float size)
        {
            foreach (LocationProfile.MapLabel l in profile.Labels)
            {
                if (!l.Within(midX - span, midZ - span, midX + span, midZ + span, out double x, out double z, out double length)) continue;
                TextMeshProUGUI t = EduUi.Text(map, l.In(L.Current), 0f, 0f, 10f, size * 1.4f, size, new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Center);
                float wide = t.GetPreferredValues().x + 4f;
                if (wide > (float)length * pixelsPerMetre * 1.1f) { Destroy(t.gameObject); continue; }
                t.outlineWidth = 0.25f;
                t.outlineColor = new Color32(0, 0, 0, 220);
                RectTransform rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = anchor;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(wide, size * 1.4f);
                rt.anchoredPosition = onMap(x, z);
                rt.localRotation = Quaternion.Euler(0f, 0f, (float)l.Deg);
            }
        }

        private void Build(Transform canvas)
        {
            ActivityDefinition a = _runner.Activity;
            MakeMarks();
            // As much of the place as holds the start and everything the pilot is told about.
            double minX = -5, maxX = 5, minZ = -5, maxZ = 5;
            foreach (ActivityObject o in a.Setup.Objects)
            {
                if (!Told(o)) continue;
                double r = o.Type == "zone" ? Math.Max(o.Size, o.Depth) / 2 : 3;
                minX = Math.Min(minX, o.X - r); maxX = Math.Max(maxX, o.X + r);
                minZ = Math.Min(minZ, o.Z - r); maxZ = Math.Max(maxZ, o.Z + r);
            }
            _cx = (minX + maxX) / 2;
            _cz = (minZ + maxZ) / 2;
            _span = Math.Max(20, Math.Max(maxX - minX, maxZ - minZ) / 2 + 8);
            _scale = Size / (float)(2 * _span);

            _panel = EduUi.Panel(canvas, "Pilot Map", 0f, 0f, Size + 20f + 400f, Size + 20f, new Color(0.05f, 0.06f, 0.08f, 0.88f), false);
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(0f, 0f);
            _panel.anchoredPosition = new Vector2(30f, 110f);
            RectTransform box = EduUi.Rect(_panel, "Map", 10f, 10f, Size, Size);
            box.gameObject.AddComponent<RectMask2D>();
            LocationProfile profile = EduSession.Place(a.Setup.Place);
            Texture2D picture = PlaceMap(a.Setup.Place);
            var image = box.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            if (profile != null && picture != null)
            {
                double half = profile.Half * profile.Step + profile.Step * 0.5;
                image.texture = picture;
                image.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                image.uvRect = new Rect((float)((_cx - _span + half) / (2 * half)), (float)((_cz - _span + half) / (2 * half)), (float)(_span / half), (float)(_span / half));
            }
            else image.color = new Color(0.12f, 0.14f, 0.17f, 1f);

            if (profile != null) WriteStreets(box, profile, _cx, _cz, _span, _scale, OnMap, Vector2.zero, 14f);

            int checkpoint = 0;
            foreach (ActivityObject o in a.Setup.Objects)
            {
                if (!Told(o)) continue;
                if (o.Type == "zone")
                {
                    Color line = o.Kind == "nofly" ? new Color(1f, 0.2f, 0.15f) : o.Kind == "danger" ? new Color(1f, 0.6f, 0.1f) : o.Kind == "survey" ? new Color(0.3f, 1f, 0.45f) : new Color(0.3f, 0.6f, 1f);
                    Mark(box, o.X, o.Z, Mathf.Max(10f, (float)o.Size * _scale), _ring, line);
                }
                else if (o.Type == "checkpoint")
                {
                    RectTransform m = Mark(box, o.X, o.Z, 22f, _disc, new Color(0.3f, 0.85f, 1f));
                    checkpoint++;
                    EduUi.Text(m, checkpoint.ToString(System.Globalization.CultureInfo.InvariantCulture), 0f, 0f, 22f, 22f, 15f, Color.black, TextAlignmentOptions.Center);
                }
                else if (o.Type == "pad") Mark(box, o.X, o.Z, 18f, _disc, new Color(1f, 0.6f, 0.2f));
                else Mark(box, o.X, o.Z, 9f, _disc, new Color(0.75f, 0.55f, 0.35f));
            }
            Mark(box, 0, 0, 14f, _disc, Color.white);
            // The drone: a dot with a line ahead of it.
            _drone = Mark(box, 0, 0, 16f, _disc, EduUi.Accent);
            RectTransform nose = EduUi.Panel(_drone, "Nose", 6.5f, -22f, 3f, 24f, EduUi.Accent, false);
            nose.SetAsFirstSibling();

            // The checklist: what the scenario is scored on.
            EduUi.Text(_panel, L.T("Checklist"), Size + 30f, 10f, 380f, 34f, 24f, EduUi.Accent);
            float y = 50f;
            foreach (Criterion c in a.Criteria)
            {
                TextMeshProUGUI line = EduUi.Text(_panel, "·  " + L.T(c.Label), Size + 30f, y, 380f, 30f, 20f, Color.white);
                line.textWrappingMode = TextWrappingModes.NoWrap;
                line.enableAutoSizing = true;
                line.fontSizeMin = 13f;
                line.fontSizeMax = 20f;
                y += 32f;
                if (y > Size - 20f) break;
            }
            _panel.gameObject.SetActive(false);
        }

        /// <summary>What the pilot knows before the flight: where to work and where not to fly; not what has to be found.</summary>
        private static bool Told(ActivityObject o) => o.Type == "zone" || o.Type == "checkpoint" || o.Type == "pad" || o.Type == "pole";

        private void Update()
        {
            if (_panel == null || _runner == null) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame && _runner.State == EduActivityRunner.Phase.Flying && EduReplayViewer.Current == null)
                _panel.gameObject.SetActive(!_panel.gameObject.activeSelf);
            if (!_panel.gameObject.activeSelf || _runner.Vehicle == null) return;
            FlightFrame f = _runner.Frame;
            Vector3 p = _runner.Vehicle.transform.position;
            f.ToLocal(p.x, p.y, p.z, out float x, out _, out float z);
            _drone.anchoredPosition = OnMap(x, z);
            _drone.localRotation = Quaternion.Euler(0f, 0f, -(_runner.Vehicle.transform.eulerAngles.y - f.HeadingDeg));
        }

        private void OnDestroy()
        {
            if (_panel != null) Destroy(_panel.gameObject);
        }
    }
}
