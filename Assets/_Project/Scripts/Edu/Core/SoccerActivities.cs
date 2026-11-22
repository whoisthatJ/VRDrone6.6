using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ushqyr.Edu
{
    /// <summary>
    /// A soccer match as an activity (D1): built from the subclass and the number of players a side, so it can be
    /// opened, assigned and kept in the journal like any other. Its id is <c>soccer.&lt;class&gt;.&lt;players&gt;</c>.
    /// The grade is the team's: sets won, goals, and the penalty shots the player's own fouls gave away.
    /// </summary>
    public static class SoccerActivities
    {
        public const string Type = "soccer";
        /// <summary>Notes in the recording that the grade is read from.</summary>
        public const string SetWon = "soccer_set_won", GoalFor = "soccer_goal_for", GoalAgainst = "soccer_goal_against", MyGoal = "soccer_my_goal",
            MyFoul = "soccer_my_foul", Won = "soccer_won", Lost = "soccer_lost", TiedMatch = "soccer_tied";
        public static readonly string[] Classes = { "f9a-a", "f9a-b" };

        public static string IdOf(string classId, int perTeam) => "soccer." + classId + "." + perTeam.ToString(CultureInfo.InvariantCulture);

        public static bool TryParseId(string id, out string classId, out int perTeam)
        {
            classId = "";
            perTeam = 0;
            string[] parts = (id ?? "").Split('.');
            if (parts.Length != 3 || parts[0] != "soccer" || Array.IndexOf(Classes, parts[1]) < 0) return false;
            if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out perTeam) || perTeam < 1 || perTeam > 5) return false;
            classId = parts[1];
            return true;
        }

        private static Dictionary<string, object> Line(string id, string type, string label, double weight, double best, double worst, string tip) => new Dictionary<string, object>
        {
            ["id"] = id, ["metric"] = "event_count", ["label"] = label, ["weight"] = weight, ["best"] = best, ["worst"] = worst, ["tip"] = tip,
            ["params"] = new Dictionary<string, object> { ["type"] = type },
        };

        /// <summary>The match as an activity's JSON object.</summary>
        public static Dictionary<string, object> Build(string classId, int perTeam, string place = "hangar")
        {
            if (Array.IndexOf(Classes, classId) < 0) throw new ArgumentException("there is no soccer class " + classId);
            if (perTeam < 1 || perTeam > 5) throw new ArgumentException("a team has 1 to 5 players");
            bool big = classId == "f9a-a";
            return new Dictionary<string, object>
            {
                ["format"] = (double)ActivityDefinition.Format,
                ["id"] = IdOf(classId, perTeam),
                ["type"] = Type,
                ["title"] = big ? "Drone soccer, 40 cm balls" : "Drone soccer, 20 cm balls",
                ["briefing"] = "Three sets of three minutes. Only the Striker scores, by flying the whole ball through the other team's ring from the front. After a goal the whole team goes back to its own half before it can score again. Stay on the ground until the signal.",
                ["pass"] = 40.0,
                ["time_limit"] = 1500.0,
                ["soccer"] = new Dictionary<string, object>
                {
                    ["class"] = classId, ["per_team"] = (double)perTeam, ["tie_break"] = "none", ["referee"] = "auto", ["break_seconds"] = 8.0,
                    ["bot_speed"] = big ? 3.0 : 2.0,
                },
                ["rubric"] = new List<object>
                {
                    Line("sets", SetWon, "Sets won by your team", 40, 2, 0, "A set goes to the team with more goals. Keep one player near your own ring while the Striker attacks."),
                    Line("goals", GoalFor, "Goals of your team", 30, 3, 0, "Line the ball up in front of the ring first, then fly straight through: the whole ball must pass inside the opening."),
                    Line("fair", MyFoul, "Penalty shots you gave away", 30, 0, 2, "Stay on the ground until the signal, go back to your own half after a goal, and do not sit in your own ring unless you are the Striker."),
                },
                ["setup"] = new Dictionary<string, object>
                {
                    ["place"] = place, ["drone"] = big ? "edu-ball40" : "edu-ball20", ["assist"] = "off", ["view"] = "chase",
                    ["end"] = new Dictionary<string, object> { ["landing"] = false, ["crash"] = false, ["steps"] = false },
                    ["objects"] = new List<object>(),
                },
            };
        }
    }
}
