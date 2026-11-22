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
    /// The hub's page for drone soccer (EDU_PLAN §6): a match against the computer with the 40 cm or the 20 cm balls,
    /// one to five players a side, and the best result at each.
    /// </summary>
    public sealed partial class MenuController
    {
        private static readonly string[] SoccerRows = { "40 cm balls, field 14 by 7 m", "20 cm balls, field 6 by 3 m" };

        /// <summary>
        /// The teacher's PC opens a session and calls every connected seat into it (ten at most); the lobby then
        /// shows who has come, and the match is chosen and started there. The teacher's PC referees and flies no ball.
        /// </summary>
        private void CallClassToSoccer()
        {
            if (LicenceCloses("soccer")) return;
            EduClassroom room = EduClassroom.Instance;
            if (room == null || room.Host == null) return;
            GameFlow.Catalog = tracks;
            if (!Ushqyr.Net.OnlineLobby.InSession)
            {
                var list = OnlineTracks();
                if (list.Count == 0 || !Ushqyr.Net.OnlineLobby.HostDirect(list[0].Id, list[0].DisplayName))
                {
                    _tMessage = Ushqyr.Net.OnlineLobby.LastError;
                    ShowTeacherClass();
                    return;
                }
            }
            int called = 0;
            foreach (ClassSeatInfo seat in room.Host.Seats())
                if (seat.Connected && called < Ushqyr.Net.OnlineRules.MaxSeats && room.CallToRace(seat.Name, Ushqyr.Net.NetRace.DefaultPort)) called++;
            _lobbyGame = 2;            // the 20 cm balls: the small field, the gentler ball
            _lobbyOnlyReferee = true;
            StartOnline();
            ShowOnlineLobby();
        }

        private void ShowSoccer()
        {
            if (LicenceCloses("soccer")) return;
            RectTransform p = NewPage(L.T("Drone soccer"));
            BackButton(p, ShowTraining);
            UiKit.Label(p, StudentLabel(), new Vector2(Width - Margin - 700f, -40f), new Vector2(700f, 60f), 28f, TextAlignmentOptions.MidlineRight, UiKit.DimTextColor);
            UiKit.Label(p, L.T("A match against the computer by the FAI's rules: choose the balls and how many play on each side. Your ball is the red team's Striker."),
                new Vector2(Margin, -118f), new Vector2(ContentWidth, 50f), 24f, TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
            EduStore store = Students(out _);
            long user = 0;
            try { if (store != null && EduSession.CurrentUser != null) user = EduSession.CurrentUserId; } catch (Exception) { /* shown without results */ }
            var best = new Dictionary<string, double>();
            if (user != 0)
                foreach (AttemptRecord attempt in store.Attempts(user))
                    if (SoccerActivities.TryParseId(attempt.ActivityId, out _, out _) && (!best.TryGetValue(attempt.ActivityId, out double known) || attempt.Score > known))
                        best[attempt.ActivityId] = attempt.Score;

            float y = -200f, bw = (ContentWidth - 4f * 12f) / 5f;
            for (int row = 0; row < SoccerActivities.Classes.Length; row++)
            {
                string classId = SoccerActivities.Classes[row];
                UiKit.Label(p, L.T(SoccerRows[row]), new Vector2(Margin, y), new Vector2(ContentWidth, 44f), 28f, TextAlignmentOptions.MidlineLeft);
                y -= 52f;
                for (int players = 1; players <= 5; players++)
                {
                    string id = SoccerActivities.IdOf(classId, players);
                    Button b = UiKit.Button(p, "", new Vector2(Margin + (players - 1) * (bw + 12f), y), new Vector2(bw, 110f), () =>
                    {
                        if (EduSession.Find(id, out ActivityDefinition a)) StartExercise(a, true);
                    }, 26f);
                    string sides = players.ToString(CultureInfo.InvariantCulture);
                    UiKit.Label(b.transform, L.F("{0} against {1}", sides, sides), new Vector2(0f, -8f), new Vector2(bw, 52f), 30f, TextAlignmentOptions.Center);
                    bool flown = best.TryGetValue(id, out double score);
                    UiKit.Label(b.transform, flown ? L.F("Best: {0}", Math.Round(score).ToString(CultureInfo.InvariantCulture)) : L.T("not flown"), new Vector2(0f, -60f), new Vector2(bw, 40f), 22f,
                        TextAlignmentOptions.Center, flown && score >= 40 ? UiKit.TextColor : UiKit.DimTextColor);
                }
                y -= 150f;
            }
            if (EduSoccer.LastProtocol.Length > 0)
            {
                UiKit.Label(p, L.F("The protocol of the last match: {0}", EduSoccer.LastProtocol), new Vector2(Margin, y), new Vector2(ContentWidth, 44f), 20f, TextAlignmentOptions.MidlineLeft);
                y -= 50f;
            }
            UiKit.Label(p, L.T("Position and height holding are off in soccer: the rules forbid them. A match by the rules has three to five players a side; fewer is practice."),
                new Vector2(Margin, y), new Vector2(ContentWidth, 50f), 22f, TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
        }
    }
}
