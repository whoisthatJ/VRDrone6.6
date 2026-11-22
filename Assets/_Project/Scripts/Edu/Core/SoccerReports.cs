using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The protocol of a soccer match (EDU_PLAN §6): the result, the sets, and every goal, penalty shot and card in
    /// the order they happened, as a PDF in the language of the simulator.
    /// </summary>
    public static class SoccerReports
    {
        /// <summary>The keys of the protocol's own texts (the language sheets must hold each of them).</summary>
        public static readonly string[] Texts =
        {
            "Match protocol", "Drone soccer, 40 cm balls", "Drone soccer, 20 cm balls", "Date", "Red", "Blue", "Result", "Sets", "Set", "Set {0}", "Overtime", "Penalty shoot-out",
            "tied", "Winner", "A tied match", "Time", "Team", "Player", "What happened", "Note", "Players", "Striker",
            "Goal", "No goal", "Penalty shot given", "Penalty shot begins", "Penalty shot ends", "Warning", "Yellow card", "Red card", "Early start", "Ball down",
            "Start signal", "End of the set", "End of the match", "New Striker", "Goal cancelled", "Time-out", "Coin toss",
            "the team was not back in its own half", "defending in its own ring", "left the ground before the signal", "moved before the signal", "not the Striker",
            "by the referee", "in the shoot-out", "scored", "The rules", "{0} against {1}", "Referee", "the simulator", "the referee, on the simulator's calls", "the referee alone",
        };

        private static readonly Dictionary<string, string> EventNames = new Dictionary<string, string>
        {
            [SoccerMatch.Goal] = "Goal", [SoccerMatch.NoGoal] = "No goal", [SoccerMatch.PenaltyGiven] = "Penalty shot given", [SoccerMatch.PenaltyStart] = "Penalty shot begins",
            [SoccerMatch.PenaltyEnd] = "Penalty shot ends", [SoccerMatch.Warning] = "Warning", [SoccerMatch.Yellow] = "Yellow card", [SoccerMatch.Red] = "Red card",
            [SoccerMatch.EarlyStart] = "Early start", [SoccerMatch.BallDown] = "Ball down", [SoccerMatch.Signal] = "Start signal", [SoccerMatch.SetEnd] = "End of the set",
            [SoccerMatch.MatchEnd] = "End of the match", [SoccerMatch.NewStriker] = "New Striker", [SoccerMatch.GoalCancelled] = "Goal cancelled", [SoccerMatch.TimeOut] = "Time-out",
            [SoccerMatch.Coin] = "Coin toss",
        };

        private static readonly Dictionary<string, string> NoteNames = new Dictionary<string, string>
        {
            [SoccerMatch.NotReturned] = "the team was not back in its own half", [SoccerMatch.DefendingInRing] = "defending in its own ring",
            [SoccerMatch.LeftEarly] = "left the ground before the signal", [SoccerMatch.MovedEarly] = "moved before the signal", [SoccerMatch.NonStriker] = "not the Striker",
            [SoccerMatch.ByReferee] = "by the referee", ["shootout"] = "in the shoot-out", [SoccerMatch.Goal] = "scored",
        };

        /// <summary>The lines of the protocol that are worth a row: "Arm your quads" is left out, it comes before every start.</summary>
        public static List<SoccerEvent> Lines(SoccerMatch m)
        {
            var list = new List<SoccerEvent>();
            foreach (SoccerEvent e in m.Events)
                if (e.Type != SoccerMatch.Arm && EventNames.ContainsKey(e.Type)) list.Add(e);
            return list;
        }

        private static string Cut(PdfWriter pdf, string s, float size, float room)
        {
            if (pdf.TextWidth(s, size) <= room) return s;
            while (s.Length > 1 && pdf.TextWidth(s + "…", size) > room) s = s.Substring(0, s.Length - 1);
            return s + "…";
        }

        private static string Clock(double seconds)
        {
            int s = (int)Math.Floor(Math.Max(0, seconds));
            return (s / 60).ToString(CultureInfo.InvariantCulture) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        private static string SetName(SoccerMatch m, int set, Func<string, string> text)
        {
            if (set > m.Rules.Sets) return m.Shootout ? text("Penalty shoot-out") : text("Overtime");
            return string.Format(text("Set {0}"), set);
        }

        /// <summary>
        /// The protocol. <paramref name="names"/> gives a player's name by its number (a person's name, or the
        /// player's own short one where nobody was named).
        /// </summary>
        public static PdfWriter Pdf(SoccerMatch m, byte[] trueTypeFont, Func<string, string> text, string school, DateTime date, PdfImage logo = null, Func<int, string> names = null)
        {
            var pdf = new PdfWriter(trueTypeFont, "LiberationSans");
            CultureInfo inv = CultureInfo.InvariantCulture;
            const float left = 50, right = PdfWriter.PageWidth - 50;
            string Who(int id)
            {
                SoccerPlayer p = m.Player(id);
                if (p == null) return "";
                string given = names != null ? names(id) : null;
                return string.IsNullOrEmpty(given) ? p.Name : given;
            }
            string Side(int team) => team == 0 ? text("Red") : team == 1 ? text("Blue") : "";

            pdf.AddPage();
            float y = 60;
            if (logo != null) pdf.Image(logo, right - 110, 36, 110, 70, true);
            if (!string.IsNullOrEmpty(school)) { pdf.Text(left, y, 11, Cut(pdf, school, 11, right - left - 120)); y += 22; }
            pdf.Text(left, y + 8, 22, text("Match protocol"), true);
            y += 38;
            pdf.Text(left, y, 11, text(m.Class.Id == "f9a-a" ? "Drone soccer, 40 cm balls" : "Drone soccer, 20 cm balls") + ",  " + string.Format(text("{0} against {1}"), m.PerTeam, m.PerTeam)
                                  + "      " + text("Date") + ": " + date.ToString("dd.MM.yyyy", inv));
            y += 16;
            pdf.Text(left, y, 9, text("The rules") + ": " + Cut(pdf, m.Rules.Edition, 9, right - left - 60));
            y += 14;
            pdf.Text(left, y, 9, text("Referee") + ": " + text(m.Referee == SoccerReferee.Auto ? "the simulator" : m.Referee == SoccerReferee.Assisted ? "the referee, on the simulator's calls" : "the referee alone"));
            y += 30;

            // The result.
            string result = m.Phase != SoccerPhase.Over ? "" : m.Tied ? text("A tied match") : text("Winner") + ": " + Side(m.Winner);
            pdf.Text(left, y, 16, Side(0) + "  " + m.SetsWon(0).ToString(inv) + " : " + m.SetsWon(1).ToString(inv) + "  " + Side(1) + (result.Length > 0 ? "        " + result : ""), true);
            y += 30;
            pdf.Text(left, y, 10, text("Set"), true);
            pdf.Text(left + 150, y, 10, Side(0), true);
            pdf.Text(left + 230, y, 10, Side(1), true);
            pdf.Text(left + 310, y, 10, text("Result"), true);
            pdf.Line(left, y + 6, right, y + 6, 0.8f);
            y += 20;
            for (int set = 1; set <= m.SetsPlayed; set++)
            {
                int winner = m.SetWinner(set);
                pdf.Text(left, y, 11, SetName(m, set, text));
                pdf.Text(left + 150, y, 11, m.Goals(set, 0).ToString(inv), winner == 0);
                pdf.Text(left + 230, y, 11, m.Goals(set, 1).ToString(inv), winner == 1);
                pdf.Text(left + 310, y, 11, winner < 0 ? text("tied") : Side(winner));
                pdf.Line(left, y + 5, right, y + 5, 0.2f);
                y += 18;
            }
            if (m.Shootout || m.ShootoutShots(0) + m.ShootoutShots(1) > 0)
            {
                pdf.Text(left, y, 11, text("Penalty shoot-out"));
                pdf.Text(left + 150, y, 11, m.ShootoutGoals(0).ToString(inv));
                pdf.Text(left + 230, y, 11, m.ShootoutGoals(1).ToString(inv));
                y += 18;
            }

            // The teams.
            y += 14;
            pdf.Text(left, y, 12, text("Players"), true);
            y += 18;
            for (int team = 0; team < 2; team++)
            {
                var line = new List<string>();
                foreach (SoccerPlayer p in m.Players)
                    if (p.Team == team) line.Add(Who(p.Id) + (p.Striker ? " (" + text("Striker") + ")" : ""));
                pdf.Text(left, y, 10, Side(team) + ":", true);
                pdf.Text(left + 70, y, 10, Cut(pdf, string.Join(",  ", line), 10, right - left - 70));
                y += 16;
            }

            // Everything that happened, in order.
            y += 16;
            void Head()
            {
                pdf.Text(left, y, 10, text("Set"), true);
                pdf.Text(left + 78, y, 10, text("Time"), true);
                pdf.Text(left + 122, y, 10, text("What happened"), true);
                pdf.Text(left + 262, y, 10, text("Team"), true);
                pdf.Text(left + 322, y, 10, text("Player"), true);
                pdf.Text(left + 392, y, 10, text("Note"), true);
                pdf.Line(left, y + 6, right, y + 6, 0.8f);
                y += 19;
            }
            Head();
            foreach (SoccerEvent e in Lines(m))
            {
                if (y > PdfWriter.PageHeight - 60)
                {
                    pdf.AddPage();
                    y = 60;
                    Head();
                }
                bool strong = e.Type == SoccerMatch.Goal || e.Type == SoccerMatch.Red || e.Type == SoccerMatch.Yellow || e.Type == SoccerMatch.SetEnd || e.Type == SoccerMatch.MatchEnd;
                string note = NoteNames.TryGetValue(e.Note, out string known) ? text(known) : e.Note;
                pdf.Text(left, y, 9.5f, Cut(pdf, SetName(m, e.Set, text), 9.5f, 74));
                pdf.Text(left + 78, y, 9.5f, Clock(e.At));
                pdf.Text(left + 122, y, 9.5f, Cut(pdf, text(EventNames[e.Type]), 9.5f, 136), strong);
                pdf.Text(left + 262, y, 9.5f, Side(e.Team));
                pdf.Text(left + 322, y, 9.5f, Cut(pdf, Who(e.Player), 9.5f, 66));
                pdf.Text(left + 392, y, 9.5f, Cut(pdf, note, 9.5f, right - left - 392));
                pdf.Line(left, y + 4.5f, right, y + 4.5f, 0.15f);
                y += 15.5f;
            }
            return pdf;
        }
    }
}
