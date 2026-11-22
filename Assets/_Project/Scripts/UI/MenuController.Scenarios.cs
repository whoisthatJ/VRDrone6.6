using System;
using System.Collections.Generic;
using System.Globalization;
using Ushqyr.Core;
using Ushqyr.Edu;
using Ushqyr.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ushqyr.UI
{
    /// <summary>
    /// The scenarios page of the training hub (EDU_PLAN §7): the ten ready scenarios, each laid out on the place the
    /// pilot chooses. The layout number is the seed: the same number gives the same layout on every PC, another
    /// number moves everything about.
    /// </summary>
    public sealed partial class MenuController
    {
        private int _scnPlace, _scnLayout = 1;
        private const int ScenarioLayouts = 9;

        /// <summary>The places a scenario can be laid out on: those of the catalogue that have been scanned.</summary>
        private List<string> ScenarioPlaces()
        {
            var places = new List<string>();
            if (tracks == null) return places;
            foreach (TrackCatalog.EnvironmentScene venue in tracks.Environments)
                if (EduSession.Place(venue.Environment) != null) places.Add(venue.Environment);
            return places;
        }

        private void ShowScenarios()
        {
            RectTransform p = NewPage(L.T("Scenarios"));
            BackButton(p, ShowTraining);
            UiKit.Label(p, StudentLabel(), new Vector2(Width - Margin - 700f, -40f), new Vector2(700f, 60f), 28f, TextAlignmentOptions.MidlineRight, UiKit.DimTextColor);
            List<string> places = ScenarioPlaces();
            if (places.Count == 0)
            {
                UiKit.Label(p, L.T("No place has been prepared for scenarios."), new Vector2(Margin, -140f), new Vector2(ContentWidth, 60f), 30f, TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
                return;
            }
            _scnPlace = Mathf.Clamp(_scnPlace, 0, places.Count - 1);
            string place = places[_scnPlace];
            var placeNames = new string[places.Count];
            for (int i = 0; i < places.Count; i++)
            {
                TrackCatalog.EnvironmentScene venue = tracks.Venue(places[i]);
                placeNames[i] = L.F("Place: {0}", venue != null && !string.IsNullOrEmpty(venue.DisplayName) ? L.T(venue.DisplayName) : places[i]);
            }
            var layouts = new string[ScenarioLayouts];
            for (int i = 0; i < ScenarioLayouts; i++) layouts[i] = L.F("Layout {0}", i + 1);
            Stepper(p, Margin, 640f, placeNames, _scnPlace, i => { _scnPlace = i; ShowScenarios(); }, -118f);
            Stepper(p, Margin + 660f, 420f, layouts, _scnLayout - 1, i => { _scnLayout = i + 1; ShowScenarios(); }, -118f);

            EduStore store = Students(out _);
            long user = 0;
            try { if (store != null && EduSession.CurrentUser != null) user = EduSession.CurrentUserId; } catch (Exception) { /* shown without results */ }
            var best = new Dictionary<string, double>();
            if (user != 0)
                foreach (AttemptRecord attempt in store.Attempts(user))
                    if (!best.TryGetValue(attempt.ActivityId, out double known) || attempt.Score > known) best[attempt.ActivityId] = attempt.Score;

            float y = -190f;
            foreach (ScenarioTemplate template in EduSession.Scenarios)
            {
                ScenarioTemplate t = template;
                ActivityDefinition a = EduSession.Scenario(t, place, _scnLayout, out _);
                Button row = UiKit.Button(p, "", new Vector2(Margin, y), new Vector2(ContentWidth, 62f), () =>
                {
                    if (a != null) StartExercise(a, true);
                }, 26f);
                row.interactable = a != null;
                UiKit.Label(row.transform, t.Number.ToString(CultureInfo.InvariantCulture) + "   " + L.T(t.Title), new Vector2(20f, 0f), new Vector2(620f, 62f), 27f, TextAlignmentOptions.MidlineLeft,
                    a != null ? UiKit.TextColor : UiKit.DimTextColor);
                bool delivery = a != null && a.Setup.Drone == DeliveryDrone;
                UiKit.Label(row.transform, a == null ? L.T("does not fit this place") : delivery ? L.T("Delivery drone") : L.T("Camera drone"), new Vector2(650f, 0f), new Vector2(520f, 62f), 21f,
                    TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
                bool flown = a != null && best.TryGetValue(a.Id, out double score);
                best.TryGetValue(a != null ? a.Id : "", out double shown);
                UiKit.Label(row.transform, a == null ? "" : flown ? L.F("Best: {0}", Math.Round(shown).ToString(CultureInfo.InvariantCulture)) : L.T("not flown"), new Vector2(ContentWidth - 330f, 0f),
                    new Vector2(310f, 62f), 25f, TextAlignmentOptions.MidlineRight, flown && shown >= (a != null ? a.PassMark : 60) ? UiKit.TextColor : UiKit.DimTextColor);
                y -= 67f;
            }
        }

        private const string DeliveryDrone = "edu-delivery";
    }
}
