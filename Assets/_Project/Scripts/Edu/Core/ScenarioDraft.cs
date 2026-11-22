using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ushqyr.Edu
{
    /// <summary>One thing a teacher has put on the map of a scenario.</summary>
    public sealed class DraftObject
    {
        /// <summary>One of <see cref="ScenarioDraft.Tools"/>: an object type, with a zone's kind after a colon ("zone:nofly").</summary>
        public string Tool = "person";
        public double X, Z, Size = 1, Height = 1, HeadingDeg;
        /// <summary>A person: "", "wave" or "lie".</summary>
        public string Pose = "";
        /// <summary>A person or a vehicle that moves goes from where it stands to this point and back, at <see cref="Speed"/>.</summary>
        public bool Moves;
        public double ToX, ToZ, Speed = 1.5;
    }

    /// <summary>
    /// A scenario as a teacher makes it in the editor (EDU_PLAN §7): a place, the things put on its map, the drone,
    /// the weather, the time allowed and the instructions. What it is scored on follows from what is on the map:
    /// people are to be found, defects photographed, loads set down on pads, checkpoints flown in order, a survey
    /// area covered, a mover kept in the picture, and red and orange zones kept out of.
    /// It is kept as an ordinary activity (a `.grscenario` file is that activity's JSON), so everything that works
    /// for an exercise works for it: the journal, starting it on the seats, the replay.
    /// </summary>
    public sealed class ScenarioDraft
    {
        public static readonly string[] Tools =
        {
            "person", "vehicle", "fire", "defect", "pole", "pad", "checkpoint", "heat",
            "zone:search", "zone:survey", "zone:danger", "zone:nofly", "water",
        };
        public static readonly string[] Drones = { "edu-camera900", "edu-delivery" };
        public static readonly string[] Poses = { "", "wave", "lie" };
        public const string Extension = ".grscenario";

        public string Id = "", Title = "", Briefing = "", Place = "field";
        public string Drone = "edu-camera900";
        public bool Night;
        /// <summary>A steady wind in metres a second; 0 for calm.</summary>
        public double Wind;
        /// <summary>Seconds allowed.</summary>
        public double TimeLimit = 300;
        /// <summary>The height the camera work is expected at: sets how far a find may be marked from.</summary>
        public double Height = 18;
        public readonly List<DraftObject> Objects = new List<DraftObject>();

        /// <summary>The default size and height of a newly placed thing.</summary>
        public static DraftObject New(string tool, double x, double z)
        {
            var o = new DraftObject { Tool = tool, X = Math.Round(x, 1), Z = Math.Round(z, 1) };
            switch (tool)
            {
                case "vehicle": o.Size = 4.2; break;
                case "fire": o.Size = 3; break;
                case "defect": o.Size = 0.6; o.Height = 4; break;
                case "pole": o.Size = 0.6; o.Height = 10; break;
                case "pad": o.Size = 3; break;
                case "checkpoint": o.Size = 6; o.Height = 22; break;
                case "heat": o.Size = 1.7; o.Height = 37; break;
                case "zone:search": o.Size = 60; break;
                case "zone:survey": o.Size = 40; o.Height = 40; break;
                case "zone:danger": o.Size = 20; break;
                case "zone:nofly": o.Size = 16; o.Height = 30; break;
                case "water": o.Size = 80; o.Height = 0.4; break;
            }
            return o;
        }

        /// <summary>A name fit to be an id and a file name, from the title (any alphabet) and a few letters of its hash.</summary>
        public static string MakeId(string title)
        {
            var sb = new StringBuilder("t-");
            foreach (char c in (title ?? "").ToLowerInvariant())
            {
                if (c >= 'a' && c <= 'z' || c >= '0' && c <= '9') sb.Append(c);
                else if (sb.Length > 2 && sb[sb.Length - 1] != '-') sb.Append('-');
                if (sb.Length >= 26) break;
            }
            uint hash = 2166136261u;
            foreach (char c in title ?? "") hash = (hash ^ c) * 16777619u;
            if (sb[sb.Length - 1] != '-') sb.Append('-');
            sb.Append((hash % 46656u).ToString("x4", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static double R1(double v) => Math.Round(v, 1);
        private static List<object> Xyz(double x, double y, double z) => new List<object> { R1(x), R1(y), R1(z) };

        private static Dictionary<string, object> Scored(string id, string metric, string label, double best, double worst, Dictionary<string, object> parameters, bool required = false)
        {
            var line = new Dictionary<string, object> { ["id"] = id, ["metric"] = metric, ["label"] = label, ["weight"] = 1.0, ["best"] = best, ["worst"] = worst };
            if (parameters != null) line["params"] = parameters;
            if (required) line["required"] = true;
            return line;
        }

        /// <summary>
        /// The scenario as an activity. With <paramref name="place"/> the things are stood on the ground of the place
        /// (a slope, a step); without it, on the level of the start. Throws <see cref="InvalidOperationException"/>
        /// when there is nothing on the map to score.
        /// </summary>
        public Dictionary<string, object> ToActivity(LocationProfile place = null)
        {
            if (string.IsNullOrWhiteSpace(Title)) throw new InvalidOperationException("the scenario needs a name");
            double Ground(double x, double z) => place != null ? place.GroundAt(x, z) : 0;
            var objects = new List<object>();
            var people = new List<object>();
            var seats = new List<object>();
            var defects = new List<object>();
            var pads = new List<object>();
            var route = new List<object>();
            var closed = new List<object>();
            var rubric = new List<object>();
            int n = 0, movers = 0;
            foreach (DraftObject d in Objects)
            {
                n++;
                string[] tool = d.Tool.Split(':');
                string type = tool[0];
                double ground = Ground(d.X, d.Z), y = type == "defect" ? ground + d.Height : type == "water" ? ground + 0.03 : ground;
                var o = new Dictionary<string, object> { ["type"] = type, ["id"] = type + n, ["x"] = R1(d.X), ["y"] = R1(y), ["z"] = R1(d.Z), ["size"] = R1(d.Size), ["heading"] = R1(d.HeadingDeg) };
                if (tool.Length > 1) o["kind"] = tool[1];
                switch (type)
                {
                    case "person":
                    case "vehicle":
                        if (type == "person")
                        {
                            o["size"] = 1.0;
                            if (d.Pose.Length > 0 && !d.Moves) o["kind"] = d.Pose;
                        }
                        if (d.Moves)
                        {
                            movers++;
                            o["speed"] = R1(Math.Max(0.3, d.Speed));
                            o["loop"] = true;
                            o["start_after"] = 20.0;
                            o["path"] = new List<object> { Xyz(d.X, ground, d.Z), Xyz(d.ToX, Ground(d.ToX, d.ToZ), d.ToZ) };
                            rubric.Add(Scored("framed" + movers, "time_in_frame", "Subject in the picture", 85, 20, new Dictionary<string, object>
                            {
                                ["path"] = new List<object> { Xyz(d.X, ground + 1, d.Z), Xyz(d.ToX, Ground(d.ToX, d.ToZ) + 1, d.ToZ) },
                                ["speed"] = R1(Math.Max(0.3, d.Speed)), ["loop"] = true, ["start"] = 20.0, ["from"] = 20.0, ["range"] = 45.0, ["min_range"] = 4.0,
                            }));
                        }
                        else if (type == "person") people.Add(Xyz(d.X, ground + 0.7, d.Z));
                        break;
                    case "fire":
                        seats.Add(Xyz(d.X, ground + 1, d.Z));
                        break;
                    case "defect":
                        defects.Add(Xyz(d.X, ground + d.Height, d.Z));
                        break;
                    case "pole":
                    case "checkpoint":
                        o["height"] = R1(d.Height);
                        if (type == "checkpoint") route.Add(new List<object> { R1(d.X), R1(d.Z), 0.0 });
                        break;
                    case "heat":
                        o["height"] = R1(Math.Max(22, d.Height));
                        people.Add(Xyz(d.X, ground + 0.4, d.Z));
                        break;
                    case "pad":
                        pads.Add(new List<object> { R1(d.X), R1(d.Z) });
                        break;
                    case "water":
                        o["speed"] = 0.25;
                        o["height"] = R1(Math.Max(0.1, d.Height));
                        break;
                    case "zone":
                        if (tool[1] == "survey")
                        {
                            o["depth"] = R1(d.Height);
                            rubric.Add(Scored("covered" + n, "area_covered", "Area covered", 95, 45, new Dictionary<string, object>
                            {
                                ["x"] = R1(d.X), ["z"] = R1(d.Z), ["width"] = R1(d.Size), ["depth"] = R1(d.Height), ["heading"] = R1(d.HeadingDeg), ["cell"] = 3.0,
                                ["low"] = Math.Max(3, Height - 4), ["high"] = Height + 4,
                            }));
                        }
                        else if (tool[1] == "nofly")
                        {
                            o["height"] = R1(d.Height);
                            closed.Add(new List<object> { R1(d.X), R1(d.Z), R1(d.Size / 2) });
                        }
                        else if (tool[1] == "danger") closed.Add(new List<object> { R1(d.X), R1(d.Z), R1(d.Size / 2) });
                        break;
                }
                objects.Add(o);
            }

            double range = Math.Round(Height * 2.2 + 10);
            if (people.Count > 0)
            {
                var find = new Dictionary<string, object> { ["targets"] = people, ["range"] = range };
                if (Night) find["thermal"] = true;
                rubric.Insert(0, Scored("found", "finds", "People found", people.Count, 0, find, true));
                rubric.Add(Scored("false", "false_reports", "False reports", 0, 3, new Dictionary<string, object>(find)));
            }
            if (seats.Count > 0) rubric.Add(Scored("seats", "finds", "Seats of fire located", seats.Count, 0, new Dictionary<string, object> { ["targets"] = seats, ["range"] = range + 20 }, people.Count == 0));
            if (defects.Count > 0)
                rubric.Add(Scored("photos", "finds", "Defects photographed from 4 to 9 m", defects.Count, 0,
                    new Dictionary<string, object> { ["event"] = "photo", ["targets"] = defects, ["min_range"] = 4.0, ["range"] = 9.0, ["half_angle"] = 14.0 }));
            if (pads.Count > 0 && Drone == "edu-delivery")
                rubric.Add(Scored("delivered", "drops_near", "Loads set down within 3 m of a pad", pads.Count, 0, new Dictionary<string, object> { ["points"] = pads, ["radius"] = 3.0 }, true));
            if (route.Count > 1)
                rubric.Add(Scored("route", "checkpoints_on_time", "Checkpoints reached in order", route.Count, 0, new Dictionary<string, object> { ["points"] = route, ["radius"] = 6.0, ["tolerance"] = 100000.0 }));
            if (closed.Count > 0) rubric.Add(Scored("zones", "inside_zones", "Time inside a closed zone", 0, 6, new Dictionary<string, object> { ["zones"] = closed, ["top"] = 60.0 }));
            if (rubric.Count == 0) throw new InvalidOperationException("put something on the map to be scored on: people, defects, a pad, checkpoints, a survey area");
            // The main lines weigh the most; the last line is the time.
            foreach (object item in rubric)
            {
                var line = (Dictionary<string, object>)item;
                string metric = Json.Str(line, "metric", "");
                line["weight"] = metric == "false_reports" || metric == "inside_zones" ? 15.0 : 40.0;
            }
            rubric.Add(Scored("time", "duration", "Time taken", Math.Round(TimeLimit * 0.4), Math.Round(TimeLimit), null));
            ((Dictionary<string, object>)rubric[rubric.Count - 1])["weight"] = 10.0;

            var setup = new Dictionary<string, object>
            {
                ["place"] = Place, ["drone"] = Drone, ["assist"] = "position", ["view"] = "fpv",
                ["end"] = new Dictionary<string, object> { ["landing"] = true, ["crash"] = true, ["steps"] = false },
                ["objects"] = objects,
            };
            if (Night) setup["night"] = true;
            if (Wind > 0) setup["weather"] = new Dictionary<string, object> { ["wind"] = R1(Wind) };
            if (Drone == "edu-delivery" && pads.Count > 1) setup["payloads"] = (double)Math.Min(12, pads.Count);
            return new Dictionary<string, object>
            {
                ["format"] = (double)ActivityDefinition.Format,
                ["id"] = Id.Length > 0 ? Id : MakeId(Title),
                ["type"] = "scenario",
                ["title"] = Title.Trim(),
                ["briefing"] = (Briefing ?? "").Trim(),
                ["pass"] = 60.0,
                ["time_limit"] = Math.Round(TimeLimit),
                ["draft"] = new Dictionary<string, object> { ["height"] = R1(Height) },
                ["rubric"] = rubric,
                ["setup"] = setup,
            };
        }

        /// <summary>Reads a scenario back into the editor from its activity (a `.grscenario` file, or a ready scenario laid out on a place).</summary>
        public static ScenarioDraft FromActivity(ActivityDefinition a)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            var d = new ScenarioDraft
            {
                Id = a.Id, Title = a.Title, Briefing = a.Briefing, Place = a.Setup.Place, Drone = Array.IndexOf(Drones, a.Setup.Drone) >= 0 ? a.Setup.Drone : Drones[0], Night = a.Setup.Night,
                TimeLimit = a.TimeLimit > 0 ? a.TimeLimit : 300,
            };
            if (a.Setup.Weather.TryGetValue("wind", out double wind)) d.Wind = wind;
            Dictionary<string, object> draft = Json.Obj(a.Raw, "draft") ?? Json.Obj(a.Raw, "scenario");
            if (draft != null) d.Height = Json.Num(draft, "height", 18);
            foreach (ActivityObject o in a.Setup.Objects)
            {
                string tool = o.Type == "zone" ? "zone:" + o.Kind : o.Type;
                if (Array.IndexOf(Tools, tool) < 0) continue; // boxes, gates, flags: not things of this editor
                var x = new DraftObject { Tool = tool, X = o.X, Z = o.Z, Size = o.Size, Height = o.Height, HeadingDeg = o.HeadingDeg };
                if (o.Type == "person")
                {
                    x.Size = 1;
                    x.Pose = Array.IndexOf(Poses, o.Kind) >= 0 ? o.Kind : "";
                }
                if (o.Type == "defect") x.Height = o.Y;
                if (o.Type == "zone" && o.Kind == "survey") x.Height = o.Depth > 0 ? o.Depth : o.Size;
                if (o.Path.Count > 1)
                {
                    x.Moves = true;
                    x.ToX = o.Path[o.Path.Count - 1][0];
                    x.ToZ = o.Path[o.Path.Count - 1][2];
                    x.Speed = o.Speed;
                }
                d.Objects.Add(x);
            }
            return d;
        }

        /// <summary>What is wrong with where things stand, in the place's own terms; empty when all is well.</summary>
        public List<string> Problems(LocationProfile place)
        {
            var problems = new List<string>();
            if (place == null) return problems;
            int n = 0;
            foreach (DraftObject d in Objects)
            {
                n++;
                if (d.Tool.StartsWith("zone") || d.Tool == "water" || d.Tool == "defect") continue;
                if (!place.Open(d.X, d.Z)) problems.Add(n.ToString(CultureInfo.InvariantCulture));
                else if (d.Moves && !place.Open(d.ToX, d.ToZ)) problems.Add(n.ToString(CultureInfo.InvariantCulture));
            }
            return problems;
        }
    }
}
