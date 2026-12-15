using System.Collections.Generic;
using TMPro;
using Ushqyr.Core;
using Ushqyr.Game;
using UnityEngine;
using UnityEngine.UI;

namespace Ushqyr.UI
{
    /// <summary>The menu's map of the real places of Kazakhstan: a pin for each one this copy of the simulator has.</summary>
    public sealed partial class MenuController
    {
        private static Texture2D _country;

        private List<TrackCatalog.EnvironmentScene> RealPlaces() => tracks.Environments.FindAll(v => v.Card != null && v.Card.Has);

        private void ShowPlaces()
        {
            var p = NewPage(L.T("Real places of Kazakhstan"));
            List<TrackCatalog.EnvironmentScene> places = RealPlaces();
            const float top = 125f, tall = 735f, nameHeight = 46f, pin = 22f;
            var map = new Vector2(Mathf.Min(ContentWidth, tall * PlacesMap.Aspect), tall);
            float left = (Width - map.x) / 2f;
            if (_country == null) _country = PlacesMap.Picture(1360, new Color32(38, 52, 66, 255), new Color32(120, 150, 175, 255));
            RectTransform box = UiKit.Rect(p, "Map", new Vector2(left, -top), map);
            var image = box.gameObject.AddComponent<RawImage>();
            image.texture = _country;
            image.raycastTarget = false;

            var at = new List<Vector2>();
            var widths = new List<float>();
            foreach (TrackCatalog.EnvironmentScene v in places)
            {
                at.Add(PlacesMap.At(v.Card.Lat, v.Card.Lon));
                widths.Add(PlacesMap.NameWidth(VenueName(v)));
            }
            var (pins, names) = PlacesMap.Layout(at, widths, map, pin, nameHeight);
            string selected = SelectedEnvironment();
            for (int i = 0; i < places.Count; i++)
            {
                TrackCatalog.EnvironmentScene v = places[i];
                RectTransform dot = UiKit.Rect(box, "Pin", new Vector2(pins[i].x - pin / 2f, -pins[i].y + pin / 2f), new Vector2(pin, pin));
                UiKit.Image(dot, v.Environment == selected ? UiKit.SelectedColor : UiKit.AccentColor, false);
                dot.pivot = new Vector2(0.5f, 0.5f);
                dot.anchoredPosition = new Vector2(pins[i].x, -pins[i].y);
                dot.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Button b = UiKit.Button(box, VenueName(v), new Vector2(names[i].x, -names[i].y), names[i].size, () =>
                {
                    _venue = v.Environment;
                    _trackPage = 0;
                    ShowVenue();
                }, 22f);
                var label = b.GetComponentInChildren<TMP_Text>();
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = 14f;
                label.fontSizeMax = 22f;
                if (v.Environment == selected) UiKit.SetButtonColor(b, UiKit.SelectedColor);
            }
            UiKit.Label(p, L.T("Outline of the country: © OpenStreetMap contributors. For choosing a place only."), new Vector2(Margin + 270f, -(Height - 110f)), new Vector2(ContentWidth - 270f, 70f), 20f,
                TextAlignmentOptions.MidlineRight, UiKit.DimTextColor);
            BackButton(p, ShowTracks);
        }
    }
}
