using System;
using System.Collections.Generic;

namespace Ushqyr.Edu
{
    /// <summary>One subclass of drone soccer (F9A-A with 40 cm balls, F9A-B with 20 cm): the ball, the field and the rings. Metres and kilograms.</summary>
    public sealed class SoccerClass
    {
        public string Id = "";
        public double Ball, BallTolerance, Weight;
        public int Cells;
        public double PropellerInches;
        /// <summary>The flying zone: its long side (goal to goal) and its short side.</summary>
        public double Length, Width, Cage;
        public double RingOuter, RingInner, RingThickness;
        /// <summary>How far inside the baseline a ring hangs, and the height of the bottom of its opening.</summary>
        public double RingInset, RingBottom;
        public double StartWidth;
        public int StripLights;

        public double BallRadius => Ball / 2;
        /// <summary>The height of a ring's centre above the floor.</summary>
        public double RingHeight => RingBottom + RingInner / 2;
        /// <summary>How far from the centre line a ring's plane stands.</summary>
        public double RingZ => Length / 2 - RingInset;
    }

    /// <summary>
    /// The rules of drone soccer as data (D5): read from a rules file that names the FAI edition it was taken from
    /// (<c>Docs/reference/fai/f9a_values.md</c>). The organiser's choices (players a side, how a tied match is settled)
    /// are set for a match, within what the rules allow.
    /// </summary>
    public sealed class SoccerRules
    {
        public const int Format = 1;
        public static readonly string[] TieBreaks = { "none", "coin", "overtime", "shootout" };

        public string Edition = "";
        public bool Provisional;
        public int Sets = 3;
        public double SetSeconds = 180, BreakSeconds = 150, ArmToSignalMin = 3, ArmToSignalMax = 5, PenaltySeconds = 10;
        public int MinPlayers = 3, MaxPlayers = 5, ExtraOnList = 2, ShootoutShots = 5;
        public int PointsWin = 3, PointsTie = 1, PointsLoss;
        public readonly Dictionary<string, SoccerClass> Classes = new Dictionary<string, SoccerClass>();

        public SoccerClass Class(string id) => Classes.TryGetValue(id ?? "", out SoccerClass c) ? c : throw new ArgumentException("the rules have no class \"" + id + "\"");

        private static double Need(Dictionary<string, object> o, string key, string where)
        {
            double v = Json.Num(o, key, double.NaN);
            if (double.IsNaN(v) || v <= 0) throw new FormatException(where + ": \"" + key + "\" must be a number above zero");
            return v;
        }

        /// <summary>Reads a rules file; every fault is said in words its author can act on.</summary>
        public static SoccerRules Parse(string json)
        {
            Dictionary<string, object> o = Json.ParseObject(json);
            const string where = "soccer rules";
            if ((int)Json.Num(o, "format", 0) != Format) throw new FormatException(where + ": \"format\" must be " + Format);
            var r = new SoccerRules { Edition = Json.Str(o, "edition", ""), Provisional = Json.Flag(o, "provisional") };
            if (r.Edition.Length == 0) throw new FormatException(where + ": \"edition\" must name the FAI edition the values were read from");
            r.Sets = (int)Need(o, "sets", where);
            r.SetSeconds = Need(o, "set_seconds", where);
            r.BreakSeconds = Need(o, "break_seconds", where);
            r.PenaltySeconds = Need(o, "penalty_seconds", where);
            r.ShootoutShots = (int)Need(o, "shootout_shots", where);
            r.ExtraOnList = (int)Json.Num(o, "extra_on_list", 2);
            List<object> arm = Json.Arr(o, "arm_to_signal"), players = Json.Arr(o, "players");
            if (arm == null || arm.Count != 2 || !(arm[0] is double a0) || !(arm[1] is double a1) || a0 <= 0 || a1 < a0)
                throw new FormatException(where + ": \"arm_to_signal\" must be two numbers of seconds, the shortest first");
            r.ArmToSignalMin = (double)arm[0];
            r.ArmToSignalMax = (double)arm[1];
            if (players == null || players.Count != 2 || !(players[0] is double p0) || !(players[1] is double p1) || p0 < 1 || p1 < p0)
                throw new FormatException(where + ": \"players\" must be the fewest and the most active players of a team");
            r.MinPlayers = (int)(double)players[0];
            r.MaxPlayers = (int)(double)players[1];
            Dictionary<string, object> points = Json.Obj(o, "points");
            if (points != null)
            {
                r.PointsWin = (int)Json.Num(points, "win", 3);
                r.PointsTie = (int)Json.Num(points, "tie", 1);
                r.PointsLoss = (int)Json.Num(points, "loss", 0);
            }
            Dictionary<string, object> classes = Json.Obj(o, "classes");
            if (classes == null || classes.Count == 0) throw new FormatException(where + ": \"classes\" is missing");
            foreach (KeyValuePair<string, object> kv in classes)
            {
                if (!(kv.Value is Dictionary<string, object> c)) throw new FormatException(where + ": class \"" + kv.Key + "\" is not an object");
                string at = where + ", class " + kv.Key;
                List<object> field = Json.Arr(c, "field");
                if (field == null || field.Count != 2 || !(field[0] is double) || !(field[1] is double)) throw new FormatException(at + ": \"field\" must be the long side and the short side in metres");
                var k = new SoccerClass
                {
                    Id = kv.Key, Ball = Need(c, "ball", at), BallTolerance = Json.Num(c, "ball_tolerance", 0), Weight = Need(c, "weight", at),
                    Cells = (int)Need(c, "cells", at), PropellerInches = Need(c, "propeller_inches", at),
                    Length = (double)field[0], Width = (double)field[1], Cage = Need(c, "cage", at),
                    RingOuter = Need(c, "ring_outer", at), RingInner = Need(c, "ring_inner", at), RingThickness = Need(c, "ring_thickness", at),
                    RingInset = Need(c, "ring_inset", at), RingBottom = Need(c, "ring_bottom", at), StartWidth = Need(c, "start_width", at),
                    StripLights = (int)Json.Num(c, "strip_lights", 0),
                };
                // The rules allow another field size, but the long side is twice the short one (F9A.2.2).
                if (Math.Abs(k.Length - 2 * k.Width) > 1e-6) throw new FormatException(at + ": the long side of the field must be twice the short side");
                if (k.RingInner >= k.RingOuter) throw new FormatException(at + ": the ring's opening must be smaller than the ring");
                if (k.RingInner <= k.Ball + k.BallTolerance) throw new FormatException(at + ": the ball does not fit through the ring");
                if (k.RingBottom + k.RingInner + (k.RingOuter - k.RingInner) / 2 > k.Cage) throw new FormatException(at + ": the ring does not fit under the cage's ceiling");
                if (k.RingInset * 2 >= k.Length) throw new FormatException(at + ": the rings stand past the centre line");
                r.Classes[k.Id] = k;
            }
            return r;
        }
    }
}
