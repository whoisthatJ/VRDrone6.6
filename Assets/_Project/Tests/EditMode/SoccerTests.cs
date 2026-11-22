using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Ushqyr.Edu;

namespace Ushqyr.Tests
{
    /// <summary>Drone soccer (EDU_PLAN §6): the rules file against the FAI's values, the goal decision, the match.</summary>
    public class SoccerTests
    {
        private const string RulesFile = "Assets/StreamingAssets/Edu/Rules/soccer_f9a.json";

        private static SoccerRules Rules() => SoccerRules.Parse(File.ReadAllText(RulesFile));

        [Test]
        public void TheRulesFile_HoldsTheFaiValues_AndNamesItsEdition()
        {
            SoccerRules r = Rules();
            StringAssert.Contains("2026 Edition, Version 2", r.Edition);
            StringAssert.Contains("1 June 2026", r.Edition);
            Assert.IsTrue(r.Provisional, "F9A is a provisional class");
            Assert.AreEqual(3, r.Sets);
            Assert.AreEqual(180, r.SetSeconds);
            Assert.That(r.BreakSeconds, Is.InRange(120, 180));
            Assert.AreEqual(3, r.ArmToSignalMin);
            Assert.AreEqual(5, r.ArmToSignalMax);
            Assert.AreEqual(10, r.PenaltySeconds);
            Assert.AreEqual(3, r.MinPlayers);
            Assert.AreEqual(5, r.MaxPlayers);
            Assert.AreEqual(2, r.ExtraOnList);
            Assert.AreEqual(5, r.ShootoutShots);
            Assert.AreEqual(3, r.PointsWin);
            Assert.AreEqual(1, r.PointsTie);
            Assert.AreEqual(0, r.PointsLoss);

            SoccerClass a = r.Class("f9a-a"), b = r.Class("f9a-b");
            // F9A.1.1 to F9A.1.5
            Assert.AreEqual(0.40, a.Ball); Assert.AreEqual(0.20, b.Ball);
            Assert.AreEqual(0.02, a.BallTolerance); Assert.AreEqual(0.02, b.BallTolerance);
            Assert.AreEqual(1.2, a.Weight); Assert.AreEqual(0.3, b.Weight);
            Assert.AreEqual(6, a.Cells); Assert.AreEqual(4, b.Cells);
            Assert.AreEqual(6, a.PropellerInches); Assert.AreEqual(3, b.PropellerInches);
            Assert.AreEqual(40, a.StripLights); Assert.AreEqual(16, b.StripLights);
            // F9A.2.2
            Assert.AreEqual(14, a.Length); Assert.AreEqual(7, a.Width); Assert.AreEqual(5, a.Cage);
            Assert.AreEqual(6, b.Length); Assert.AreEqual(3, b.Width); Assert.AreEqual(3, b.Cage);
            Assert.AreEqual(1.5, a.StartWidth); Assert.AreEqual(1.0, b.StartWidth);
            // F9A.3.1, F9A.3.2
            Assert.AreEqual(1.0, a.RingOuter); Assert.AreEqual(0.6, a.RingInner); Assert.AreEqual(0.2, a.RingThickness);
            Assert.AreEqual(0.7, b.RingOuter); Assert.AreEqual(0.4, b.RingInner); Assert.AreEqual(0.1, b.RingThickness);
            Assert.AreEqual(1.5, a.RingInset); Assert.AreEqual(1.0, b.RingInset);
            Assert.AreEqual(2.0, a.RingBottom); Assert.AreEqual(2.0, b.RingBottom);
            Assert.AreEqual(2.3, a.RingHeight, 1e-9); Assert.AreEqual(2.2, b.RingHeight, 1e-9);
            Assert.AreEqual(5.5, a.RingZ, 1e-9); Assert.AreEqual(2.0, b.RingZ, 1e-9);

            Assert.Throws<ArgumentException>(() => r.Class("f9a-c"));
            string text = File.ReadAllText(RulesFile);
            Assert.Throws<FormatException>(() => SoccerRules.Parse(text.Replace("[14, 7]", "[14, 8]")), "the long side is twice the short one");
            Assert.Throws<FormatException>(() => SoccerRules.Parse(text.Replace("\"ring_inner\": 0.4", "\"ring_inner\": 0.2")), "the ball must fit");
            Assert.Throws<FormatException>(() => SoccerRules.Parse(text.Replace("\"format\": 1", "\"format\": 7")));
        }

        [Test]
        public void TheDroneBalls_AreWithinTheFaiLimits_AndCanFly()
        {
            SoccerRules r = Rules();
            // The propellers the balls are taken to have (inches): within the class' limit, and inside the sphere.
            var balls = new[] { (r.Class("f9a-a"), Ushqyr.Flight.EduDrones.Ball40, "edu-ball40", 5.0), (r.Class("f9a-b"), Ushqyr.Flight.EduDrones.Ball20, "edu-ball20", 2.5) };
            foreach (var (k, ball, id, inches) in balls)
            {
                Assert.That(inches, Is.LessThanOrEqualTo(k.PropellerInches), id);
                Assert.That(ball.Mass, Is.LessThanOrEqualTo(k.Weight), id + ": too heavy for its class");
                Assert.That(ball.Mass, Is.GreaterThan(k.Weight * 0.7), id + ": a typical ball is near the limit");
                Assert.That(ball.Battery.Cells, Is.LessThanOrEqualTo(k.Cells), id);
                double propeller = inches * 0.0254 / 2;
                Assert.That(Math.Sqrt(ball.ArmX * ball.ArmX + ball.ArmZ * ball.ArmZ) + propeller, Is.LessThan(k.BallRadius), id + ": the propellers reach outside the sphere");
                float lift = Ushqyr.Flight.EduDrones.ThrustToWeight(ball);
                Assert.That(lift, Is.InRange(2.5f, 5f), id + ": thrust over weight");
                Assert.IsTrue(Ushqyr.Garage.EduDroneModel.TryKind(id, out Ushqyr.Garage.EduDroneKind kind) && Ushqyr.Garage.EduDroneModel.IsBall(kind));
            }
            Assert.IsFalse(Ushqyr.Garage.EduDroneModel.IsBall(Ushqyr.Garage.EduDroneKind.Delivery));
        }

        // ------------------------------------------------------------ the goal decision

        /// <summary>Flies a ball along a line of points at a speed, read so many times a second; returns how many passes the watch counted.</summary>
        private static int Fly(SoccerGoalWatch watch, double speed, double rate, params double[][] points)
        {
            int goals = 0;
            if (watch.Feed(points[0][0], points[0][1], points[0][2])) goals++;
            for (int i = 1; i < points.Length; i++)
            {
                double[] a = points[i - 1], b = points[i];
                double length = Math.Sqrt((b[0] - a[0]) * (b[0] - a[0]) + (b[1] - a[1]) * (b[1] - a[1]) + (b[2] - a[2]) * (b[2] - a[2]));
                int steps = Math.Max(1, (int)Math.Ceiling(length / speed * rate));
                for (int k = 1; k <= steps; k++)
                {
                    double t = (double)k / steps;
                    if (watch.Feed(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t)) goals++;
                }
            }
            return goals;
        }

        private static double[] P(double x, double y, double z) => new[] { x, y, z };

        [Test]
        public void TheGoalDecision_IsRightInThirtyCases()
        {
            SoccerRules rules = Rules();
            int cases = 0;
            foreach (string id in new[] { "f9a-a", "f9a-b" })
            {
                SoccerClass k = rules.Class(id);
                double r = k.BallRadius, h = k.RingHeight, z = k.RingZ, clear = k.RingInner / 2 - r, deep = k.RingThickness / 2 + r + 0.5;
                Func<SoccerGoalWatch> far = () => new SoccerGoalWatch(k, r, true);
                void Expect(int goals, int counted, string what)
                {
                    cases++;
                    Assert.AreEqual(goals, counted, id + ": " + what);
                }

                Expect(1, Fly(far(), 6, 120, P(0, h, z - 2), P(0, h, z + 2)), "straight through the middle");
                Expect(1, Fly(far(), 6, 120, P(clear - 0.01, h, z - 2), P(clear - 0.01, h, z + 2)), "whole ball just inside the opening");
                Expect(0, Fly(far(), 6, 120, P(clear + 0.02, h, z - 2), P(clear + 0.02, h, z + 2)), "part of the ball over the ring's edge");
                Expect(0, Fly(far(), 6, 120, P(0, h, z + 2), P(0, h, z - 2)), "through from behind, towards the field");
                Expect(0, Fly(far(), 6, 120, P(k.RingOuter / 2 + r + 0.1, h, z - 2), P(k.RingOuter / 2 + r + 0.1, h, z + 2)), "past the ring's side");
                Expect(0, Fly(far(), 6, 120, P(0, h + k.RingOuter / 2 + r + 0.1, z - 2), P(0, h + k.RingOuter / 2 + r + 0.1, z + 2)), "over the ring");
                Expect(0, Fly(far(), 3, 120, P(0, h, z - 2), P(0, h, z), P(0, h, z - 2)), "in to the middle of the ring and back out");
                Expect(1, Fly(far(), 3, 120, P(0, h, z - 2), P(0, h, z), P(0, h, z - 2), P(0, h, z + 2)), "in, back out, then through");
                Expect(0, Fly(far(), 3, 120, P(0, h, z - 2), P(0, h, z - 0.02), P(clear + 0.05, h, z + 0.02), P(clear + 0.05, h, z + 2)), "clean in, then into the ring's edge on the way out");
                Expect(1, Fly(far(), 25, 30, P(0, h, z - 3), P(0, h, z + 3)), "a fast ball read thirty times a second");
                Expect(0, Fly(far(), 25, 30, P(k.RingOuter / 2 + r + 0.05, h, z - 3), P(k.RingOuter / 2 + r + 0.05, h, z + 3)), "a fast ball past the side");
                double slant = clear * 0.8;
                Expect(1, Fly(far(), 6, 120, P(-slant, h, z - deep), P(slant, h, z + deep)), "through on a slant, inside the opening all the way");
                Expect(1, Fly(far(), 6, 120, P(0, h, z + 2), P(0, h, z - 2), P(2, h, z - 2), P(0, h, z - 2), P(0, h, z + 2)), "from behind first, then round and through properly");
                Expect(0, Fly(new SoccerGoalWatch(k, r, false), 6, 120, P(0, h, z - 2), P(0, h, z + 2)), "the watch of the other ring sees nothing");
                Expect(2, Fly(far(), 6, 120, P(0, h, z - 2), P(0, h, z + 2), P(2, h, z + 2), P(2, h, z - 2), P(0, h, z - 2), P(0, h, z + 2)), "through, round the outside, through again");
            }
            Assert.AreEqual(30, cases);

            // The ring at the other end is entered flying the other way.
            SoccerClass big = rules.Class("f9a-a");
            Assert.AreEqual(1, Fly(new SoccerGoalWatch(big, big.BallRadius, false), 6, 120, P(0, big.RingHeight, -big.RingZ + 2), P(0, big.RingHeight, -big.RingZ - 2)));
            Assert.AreEqual(0, Fly(new SoccerGoalWatch(big, big.BallRadius, false), 6, 120, P(0, big.RingHeight, -big.RingZ - 2), P(0, big.RingHeight, -big.RingZ + 2)));
            // A ball at the tolerance's limit (42 cm) has less room.
            double fat = big.BallRadius + big.BallTolerance / 2, room = big.RingInner / 2 - big.BallRadius - 0.005;
            Assert.AreEqual(0, Fly(new SoccerGoalWatch(big, fat, true), 6, 120, P(room, big.RingHeight, big.RingZ - 2), P(room, big.RingHeight, big.RingZ + 2)));
        }

        [Test]
        public void ASoccerMatch_IsAnActivity_WithItsTextsInTheSheets()
        {
            var have = new HashSet<string>();
            foreach (string file in Directory.GetFiles("Assets/_Project/Localization/Text", "*.tsv"))
                foreach (string line in File.ReadAllLines(file))
                    if (!line.StartsWith("#") && line.Contains("\t")) have.Add(line.Split('\t')[0]);
            var missing = new HashSet<string>();
            foreach (string id in SoccerActivities.Classes)
                for (int players = 1; players <= 5; players++)
                {
                    ActivityDefinition a = ActivityDefinition.Parse(Json.Write(SoccerActivities.Build(id, players)));
                    Assert.AreEqual(SoccerActivities.Type, a.Type);
                    Assert.AreEqual(SoccerActivities.IdOf(id, players), a.Id);
                    Assert.IsTrue(SoccerActivities.TryParseId(a.Id, out string k, out int n) && k == id && n == players);
                    // The rules forbid automatic holding of place and height (F9A.1).
                    Assert.AreEqual("off", a.Setup.Assist);
                    Assert.AreEqual(id == "f9a-a" ? "edu-ball40" : "edu-ball20", a.Setup.Drone);
                    if (!have.Contains(a.Title)) missing.Add(a.Title);
                    if (!have.Contains(a.Briefing)) missing.Add(a.Briefing);
                    foreach (Criterion c in a.Criteria)
                    {
                        if (!have.Contains(c.Label)) missing.Add(c.Label);
                        if (!string.IsNullOrEmpty(c.Tip) && !have.Contains(c.Tip)) missing.Add(c.Tip);
                    }
                }
            Assert.AreEqual(0, missing.Count, string.Join("\n", missing));
            Assert.IsFalse(SoccerActivities.TryParseId("soccer.f9a-c.3", out _, out _));
            Assert.IsFalse(SoccerActivities.TryParseId("soccer.f9a-a.6", out _, out _));
            Assert.IsFalse(SoccerActivities.TryParseId("p05.3", out _, out _));
            Assert.Throws<ArgumentException>(() => SoccerActivities.Build("f9a-a", 0));
        }

        // ------------------------------------------------------------ the match

        private static SoccerMatch Match(int perTeam = 3, string tieBreak = "none", SoccerReferee referee = SoccerReferee.Auto)
        {
            var m = new SoccerMatch(Rules(), "f9a-a", perTeam, tieBreak, referee);
            for (int i = 0; i < perTeam; i++)
            {
                m.AddPlayer(0, "R" + i);
                m.AddPlayer(1, "B" + i);
            }
            return m;
        }

        private static void Run(SoccerMatch m, double seconds)
        {
            for (int i = 0; i < (int)Math.Round(seconds * 50); i++) m.Tick(0.02);
        }

        private static void Start(SoccerMatch m)
        {
            Assert.IsTrue(m.ArmQuads(4), "arming in phase " + m.Phase);
            Run(m, 4.02);
            Assert.AreEqual(SoccerPhase.Playing, m.Phase);
        }

        private static int Striker(SoccerMatch m, int team) => m.StrikerOf(team).Id;

        private static void Home(SoccerMatch m, int team)
        {
            foreach (SoccerPlayer p in m.Players) if (p.Team == team) m.InOwnHalf(p.Id);
        }

        private static void PlaySet(SoccerMatch m, int red, int blue)
        {
            Start(m);
            for (int i = 0; i < red; i++) { m.WentThrough(Striker(m, 0), 1); Home(m, 0); }
            for (int i = 0; i < blue; i++) { m.WentThrough(Striker(m, 1), 0); Home(m, 1); }
            Run(m, 181);
        }

        [Test]
        public void AMatch_IsThreeSets_AndGoesToTheTeamWithMoreSets()
        {
            SoccerMatch m = Match();
            Assert.AreEqual("", m.WhyNotReady());
            Assert.AreEqual(180, m.Clock);
            // The signal sounds 3 to 5 seconds after "Arm your quads", whatever is asked for.
            Assert.IsTrue(m.ArmQuads(0.5));
            Run(m, 2.9);
            Assert.AreEqual(SoccerPhase.Arming, m.Phase);
            Run(m, 0.2);
            Assert.AreEqual(SoccerPhase.Playing, m.Phase);
            m.WentThrough(Striker(m, 0), 1);
            Assert.AreEqual(1, m.Goals(1, 0));
            Run(m, 179);
            Assert.AreEqual(SoccerPhase.Playing, m.Phase);
            Run(m, 1.5);
            Assert.AreEqual(SoccerPhase.Break, m.Phase);
            Assert.AreEqual(0, m.SetWinner(1));
            Assert.AreEqual(2, m.Set);
            Assert.AreEqual(180, m.Clock);

            PlaySet(m, 0, 2);     // blue takes the second
            Assert.AreEqual(1, m.SetWinner(2));
            Assert.AreEqual(SoccerPhase.Break, m.Phase);
            PlaySet(m, 1, 1);     // a tied third: one set each, a tied match
            Assert.AreEqual(-1, m.SetWinner(3));
            Assert.AreEqual(SoccerPhase.Over, m.Phase);
            Assert.IsTrue(m.Tied);
            Assert.AreEqual(-1, m.Winner);
            Assert.AreEqual(1, m.Points(0));
            Assert.AreEqual(1, m.Points(1));
            Assert.AreEqual(2, m.TotalGoals(0));
            Assert.AreEqual(3, m.TotalGoals(1));

            // Two sets won end the match; the third is not played.
            m = Match();
            PlaySet(m, 1, 0);
            PlaySet(m, 2, 1);
            Assert.AreEqual(SoccerPhase.Over, m.Phase);
            Assert.AreEqual(0, m.Winner);
            Assert.AreEqual(2, m.SetsPlayed);
            Assert.AreEqual(3, m.Points(0));
            Assert.AreEqual(0, m.Points(1));

            // One set won and two tied is enough after three sets.
            m = Match();
            PlaySet(m, 0, 0);
            PlaySet(m, 0, 1);
            PlaySet(m, 2, 2);
            Assert.AreEqual(1, m.Winner);

            Assert.AreNotEqual("", new SoccerMatch(Rules(), "f9a-b", 3).WhyNotReady());
            SoccerMatch two = Match(2);
            Assert.AreNotEqual("", two.WhyNotReady(), "a match by the rules has three a side at least");
            Assert.AreEqual("", two.WhyNotReady(true), "practice can be smaller");
        }

        [Test]
        public void OnlyTheStrikerScores_AndTheTeamGoesHomeBeforeItScoresAgain()
        {
            SoccerMatch m = Match();
            Start(m);
            int striker = Striker(m, 0), other = m.Players.Find(p => p.Team == 0 && !p.Striker).Id;
            m.WentThrough(other, 1);
            Assert.AreEqual(0, m.Goals(1, 0), "another player's ball through the ring is no goal");
            Assert.AreEqual(0, m.Owed.Count, "and no penalty");
            Assert.AreEqual(SoccerMatch.NoGoal, m.Events[m.Events.Count - 1].Type);

            m.WentThrough(striker, 1);
            Assert.AreEqual(1, m.Goals(1, 0));
            Assert.IsTrue(m.MustReturn(0));
            Assert.IsFalse(m.MustReturn(1));
            // Two of the three are home; the third is not.
            m.InOwnHalf(striker);
            m.InOwnHalf(other);
            Assert.IsTrue(m.MustReturn(0));
            m.WentThrough(striker, 1);
            Assert.AreEqual(1, m.Goals(1, 0), "a goal before everyone is home does not count");
            Assert.AreEqual(1, m.Owed.Count);
            Assert.AreEqual(1, m.Owed[0].Team, "the penalty shot is for the other team");
            Assert.AreEqual(SoccerMatch.NotReturned, m.Owed[0].Reason);
            Home(m, 0);
            Assert.IsFalse(m.MustReturn(0));
            m.Owed.Clear();
            m.WentThrough(striker, 1);
            Assert.AreEqual(2, m.Goals(1, 0));

            // Its own ring: the Striker may; another player may pass; another player defending in it is a penalty.
            Home(m, 0);
            m.WentThrough(Striker(m, 1), 1, true);
            m.WentThrough(m.Players.Find(p => p.Team == 1 && !p.Striker).Id, 1, false);
            Assert.AreEqual(0, m.Owed.Count);
            m.WentThrough(m.Players.Find(p => p.Team == 1 && !p.Striker).Id, 1, true);
            Assert.AreEqual(1, m.Owed.Count);
            Assert.AreEqual(0, m.Owed[0].Team);
            Assert.AreEqual(SoccerMatch.DefendingInRing, m.Owed[0].Reason);
            Assert.AreEqual(0, m.Goals(1, 1), "a ball through its own ring scores for nobody");
        }

        [Test]
        public void AnEarlyStart_RepeatsTheStart_AndGivesAPenaltyShot()
        {
            SoccerMatch m = Match();
            m.ArmQuads(4);
            Run(m, 1);
            int blue = m.Players.Find(p => p.Team == 1 && !p.Striker).Id;
            m.MovedOnGround(blue);
            Assert.AreEqual(SoccerPhase.Arming, m.Phase, "a ball that only moves gets a warning");
            Assert.AreEqual(1, m.Player(blue).Warnings[SoccerMatch.MovedEarly]);
            m.LiftedOff(blue);
            Assert.AreEqual(SoccerPhase.Idle, m.Phase, "the start is repeated");
            Assert.AreEqual(1, m.Owed.Count);
            Assert.AreEqual(0, m.Owed[0].Team);
            Assert.AreEqual(180, m.Clock, "nothing was played");

            // The shot: ten seconds, the set's clock stands still, a goal ends it.
            Assert.IsTrue(m.StartPenalty());
            Assert.AreEqual(SoccerPhase.Penalty, m.Phase);
            Assert.AreEqual(0, m.PenaltyTeam);
            Run(m, 4);
            Assert.AreEqual(180, m.Clock);
            m.WentThrough(Striker(m, 1), 0);
            Assert.AreEqual(0, m.Goals(1, 1), "the defending team cannot score during the shot");
            m.WentThrough(Striker(m, 0), 1);
            Assert.AreEqual(1, m.Goals(1, 0));
            Assert.AreEqual(SoccerPhase.Idle, m.Phase);

            // A second warning for the same thing is a yellow card: out for the set, back for the next.
            Start(m);
            Assert.IsTrue(m.Player(blue).Active);
            m.Warn(blue, SoccerMatch.MovedEarly);
            Assert.IsFalse(m.Player(blue).Active);
            Assert.AreEqual(1, m.Player(blue).Yellows);
            m.WentThrough(blue, 0);
            Run(m, 181);
            Assert.AreEqual(SoccerPhase.Break, m.Phase);
            Assert.IsTrue(m.Player(blue).Active);
            // A second yellow card is a red one: out for the match.
            m.GiveYellow(blue, "misconduct");
            Assert.IsTrue(m.Player(blue).OutForMatch);
            Start(m);
            Run(m, 181);
            Assert.IsFalse(m.Player(blue).Active);

            // A shot that is not scored ends after ten seconds; one given late is taken before the set closes.
            m = Match();
            Start(m);
            Run(m, 179);
            m.GivePenalty(1, SoccerMatch.ByReferee);
            Run(m, 2);
            Assert.AreEqual(SoccerPhase.Idle, m.Phase);
            Assert.IsTrue(m.SetClosing);
            Assert.AreEqual(0, m.SetsPlayed);
            Assert.IsFalse(m.ArmQuads(4), "the set's time is up: only the shot remains");
            Assert.IsTrue(m.StartPenalty());
            Run(m, 9.9);
            Assert.AreEqual(SoccerPhase.Penalty, m.Phase);
            Run(m, 0.2);
            Assert.AreEqual(SoccerPhase.Break, m.Phase);
            Assert.AreEqual(1, m.SetsPlayed);
        }

        [Test]
        public void ABallThatIsDown_IsOutForTheSet_AndOnlyThenTheStrikerChanges()
        {
            SoccerMatch m = Match();
            int striker = Striker(m, 0), second = m.Players.Find(p => p.Team == 0 && !p.Striker).Id, third = m.Players.FindLast(p => p.Team == 0 && !p.Striker).Id;
            // Before the match the Striker is the team's free choice.
            Assert.IsTrue(m.SetStriker(second));
            Assert.AreEqual(second, Striker(m, 0));
            Assert.IsTrue(m.SetStriker(striker));
            Start(m);
            Assert.IsFalse(m.SetStriker(second), "not while the Striker's ball flies");
            m.IsDown(striker);
            Assert.IsFalse(m.Player(striker).Active);
            m.WentThrough(striker, 1);
            Assert.AreEqual(0, m.Goals(1, 0));
            double clock = m.Clock;
            Assert.IsTrue(m.SetStriker(second));
            Assert.AreEqual(SoccerPhase.Idle, m.Phase, "a time-out: the clock stops and everyone starts again");
            Run(m, 3);
            Assert.AreEqual(clock, m.Clock);
            Start(m);
            m.IsDown(second);
            Assert.IsFalse(m.SetStriker(third), "once a set");
            Run(m, 181);
            Assert.IsTrue(m.Player(striker).Active, "a new ball in the break");
            Assert.IsTrue(m.SetStriker(third), "free between sets");
        }

        [Test]
        public void TheReferee_ConfirmsOrOverrules_OrDecidesAlone()
        {
            SoccerMatch m = Match(3, "none", SoccerReferee.Assisted);
            Start(m);
            m.WentThrough(Striker(m, 0), 1);
            Assert.AreEqual(0, m.Goals(1, 0));
            Assert.AreEqual(1, m.Pending.Count);
            Assert.AreEqual(SoccerMatch.Goal, m.Pending[0].Kind);
            m.Confirm(0);
            Assert.AreEqual(1, m.Goals(1, 0));
            Home(m, 0);
            m.WentThrough(Striker(m, 0), 1);
            m.Overrule(0);
            Assert.AreEqual(1, m.Goals(1, 0));
            Assert.AreEqual(0, m.Pending.Count);

            m = Match(3, "none", SoccerReferee.Manual);
            m.ArmQuads(4);
            m.LiftedOff(0);
            Assert.AreEqual(SoccerPhase.Arming, m.Phase, "the referee alone decides");
            Run(m, 5);
            m.WentThrough(Striker(m, 1), 0);
            Assert.AreEqual(0, m.Goals(1, 1));
            Assert.AreEqual(0, m.Pending.Count);
            m.AwardGoal(1, Striker(m, 1));
            Assert.AreEqual(1, m.Goals(1, 1));
            Assert.IsTrue(m.CancelGoal(1));
            Assert.AreEqual(0, m.Goals(1, 1));
            Assert.IsFalse(m.CancelGoal(1));
            m.Pause();
            double clock = m.Clock;
            Run(m, 5);
            Assert.AreEqual(clock, m.Clock);
            m.Resume();
            m.EndSetNow();
            Assert.AreEqual(SoccerPhase.Break, m.Phase);

            // A replay is the referee's tool in class, not in a match by the rules.
            Assert.IsTrue(m.ReplayAllowed);
            m.StrictFai = true;
            Assert.IsFalse(m.ReplayAllowed);
        }

        [Test]
        public void TheMatch_IsTheSameOnAPcThatFollowsTheHost()
        {
            SoccerMatch host = Match(3, "shootout"), seat = Match(3, "shootout");
            int sent = 0;
            void Tell()
            {
                seat.Apply(host.Snapshot(sent));
                sent = host.Events.Count;
            }
            void Same(string when)
            {
                Assert.AreEqual(host.Phase, seat.Phase, when);
                Assert.AreEqual(host.Set, seat.Set, when);
                Assert.AreEqual(host.Clock, seat.Clock, 1e-3, when);
                Assert.AreEqual(host.PenaltyTeam, seat.PenaltyTeam, when);
                Assert.AreEqual(host.Paused, seat.Paused, when);
                Assert.AreEqual(host.Winner, seat.Winner, when);
                Assert.AreEqual(host.Shootout, seat.Shootout, when);
                Assert.AreEqual(host.Owed.Count, seat.OwedSeen, when);
                Assert.AreEqual(host.Events.Count, seat.Events.Count, when);
                for (int set = 1; set <= host.Set; set++)
                    for (int team = 0; team < 2; team++) Assert.AreEqual(host.Goals(set, team), seat.Goals(set, team), when);
                for (int team = 0; team < 2; team++)
                {
                    Assert.AreEqual(host.SetsWon(team), seat.SetsWon(team), when);
                    Assert.AreEqual(host.MustReturn(team), seat.MustReturn(team), when);
                    Assert.AreEqual(host.StrikerOf(team).Id, seat.StrikerOf(team).Id, when);
                    Assert.AreEqual(host.ShootoutGoals(team), seat.ShootoutGoals(team), when);
                }
                for (int i = 0; i < host.Players.Count; i++)
                {
                    Assert.AreEqual(host.Players[i].Active, seat.Players[i].Active, when);
                    Assert.AreEqual(host.MustReturn(host.Players[i]), seat.MustReturn(seat.Players[i]), when);
                }
                for (int i = 0; i < host.Events.Count; i++)
                {
                    Assert.AreEqual(host.Events[i].Type, seat.Events[i].Type, when);
                    Assert.AreEqual(host.Events[i].Note, seat.Events[i].Note, when);
                    Assert.AreEqual(host.Events[i].Player, seat.Events[i].Player, when);
                }
            }
            Tell(); Same("before the start");
            host.ArmQuads(4); Tell(); Same("armed");
            host.LiftedOff(1); Tell(); Same("an early start");
            host.StartPenalty(); Run(host, 3); Tell(); Same("a penalty shot");
            host.WentThrough(Striker(host, 0), 1); Tell(); Same("a goal from it");
            Start(host); Tell();
            host.WentThrough(Striker(host, 1), 0); host.IsDown(2); host.GiveYellow(4, "misconduct"); Run(host, 20); Tell(); Same("play");
            // A message that comes twice changes nothing, and the clocks run on between two messages.
            seat.Apply(host.Snapshot(sent - 2));
            Same("the same news again");
            seat.TickFollowing(1.5);
            Assert.AreEqual(host.Clock - 1.5, seat.Clock, 1e-3);
            Assert.AreEqual(SoccerPhase.Playing, seat.Phase);
            host.Pause(); Tell(); Same("paused");
            host.Resume(); Run(host, 200); Tell(); Same("the set is over");
            host.SetStriker(host.Players.Find(p => p.Team == 1 && !p.Striker).Id); Tell(); Same("a new Striker in the break");
            PlaySet(host, 2, 2); Tell(); Same("a tied second");
            PlaySet(host, 1, 1); Tell(); Same("a tied third: a shoot-out");
            Assert.IsTrue(seat.Shootout);
            host.StartPenalty(); host.WentThrough(Striker(host, 0), 1); Tell(); Same("the first shot");
            // A seat that runs its clocks down never ends a set by itself.
            SoccerMatch late = Match();
            late.Apply(Playing().Snapshot(0));
            late.TickFollowing(500);
            Assert.AreEqual(SoccerPhase.Playing, late.Phase);
            Assert.AreEqual(0, late.Clock);
        }

        private static SoccerMatch Playing()
        {
            SoccerMatch m = Match();
            Start(m);
            return m;
        }

        [Test]
        public void TheProtocol_IsAPdf_InThreeLanguages()
        {
            var sheets = new Dictionary<string, string[]>();
            foreach (string file in Directory.GetFiles("Assets/_Project/Localization/Text", "*.tsv"))
                foreach (string line in File.ReadAllLines(file))
                {
                    string[] cells = line.Split('\t');
                    if (!line.StartsWith("#") && cells.Length >= 3) sheets[cells[0]] = cells;
                }
            foreach (string key in SoccerReports.Texts) Assert.IsTrue(sheets.ContainsKey(key), "not in the language sheets: " + key);

            // A match with a bit of everything: goals, an early start, a penalty shot, cards, a ball down, a shoot-out.
            SoccerMatch m = Match(3, "shootout");
            m.ArmQuads(4);
            m.LiftedOff(3);
            m.StartPenalty();
            m.WentThrough(Striker(m, 0), 1);
            Start(m);
            m.WentThrough(Striker(m, 1), 0);
            m.WentThrough(Striker(m, 1), 0);
            m.Warn(4, SoccerMatch.MovedEarly);
            m.GiveYellow(5, "misconduct");
            m.IsDown(2);
            Run(m, 181);
            // Blue's second pass came before the team was home: no goal, and a shot for red that is taken before the set closes.
            Assert.IsTrue(m.SetClosing);
            Assert.IsTrue(m.StartPenalty());
            Run(m, 10.1);
            Assert.AreEqual(-1, m.SetWinner(1));
            PlaySet(m, 1, 1);
            PlaySet(m, 0, 0);
            Assert.IsTrue(m.Shootout);
            while (m.Phase != SoccerPhase.Over)
            {
                Assert.IsTrue(m.StartPenalty());
                if (m.PenaltyTeam == 0) m.WentThrough(Striker(m, 0), 1);
                else Run(m, 10.1);
            }
            Assert.AreEqual(0, m.Winner);
            List<SoccerEvent> lines = SoccerReports.Lines(m);
            Assert.That(lines.Count, Is.GreaterThan(25));
            Assert.IsFalse(lines.Exists(e => e.Type == SoccerMatch.Arm));

            byte[] font = File.ReadAllBytes("Assets/StreamingAssets/Edu/LiberationSans-Regular.ttf");
            for (int language = 0; language < 3; language++)
            {
                int column = language;
                Func<string, string> text = key => sheets.TryGetValue(key, out string[] cells) ? cells[column] : key;
                PdfWriter pdf = SoccerReports.Pdf(m, font, text, "№ 12 мектеп", new DateTime(2026, 11, 23), null, id => id == 0 ? "Әлия Нұрланқызы" : null);
                Assert.That(pdf.PageCount, Is.InRange(1, 3));
                string every = "";
                foreach (string key in SoccerReports.Texts) every += text(key);
                Assert.AreEqual("", pdf.Missing(every + "Әлия Нұрланқызы…№"), "letters the report's font does not have");
                var bytes = new MemoryStream();
                pdf.Save(bytes);
                Assert.Greater(bytes.Length, 15000);
            }
        }

        private static void ThreeTiedSets(SoccerMatch m)
        {
            for (int i = 0; i < 3; i++) PlaySet(m, 1, 1);
        }

        [Test]
        public void ATiedMatch_IsSettledTheWayThatWasAnnounced()
        {
            SoccerMatch m = Match(3, "coin");
            ThreeTiedSets(m);
            Assert.IsTrue(m.NeedsCoin);
            Assert.AreNotEqual(SoccerPhase.Over, m.Phase);
            Assert.IsFalse(m.ArmQuads(4));
            Assert.IsTrue(m.CoinToss(1));
            Assert.AreEqual(1, m.Winner);

            // Overtime: the first goal wins.
            m = Match(3, "overtime");
            ThreeTiedSets(m);
            Assert.IsTrue(m.Overtime);
            Start(m);
            Run(m, 30);
            m.WentThrough(Striker(m, 1), 0);
            Assert.AreEqual(SoccerPhase.Over, m.Phase);
            Assert.AreEqual(1, m.Winner);
            // Overtime without a goal leaves the match tied.
            m = Match(3, "overtime");
            ThreeTiedSets(m);
            Start(m);
            Run(m, 181);
            Assert.AreEqual(SoccerPhase.Over, m.Phase);
            Assert.IsTrue(m.Tied);

            // A shoot-out: five shots each in turn; it ends as soon as one team cannot be caught.
            m = Match(3, "shootout");
            ThreeTiedSets(m);
            Assert.IsTrue(m.Shootout);
            void Shot(bool scores)
            {
                Assert.IsTrue(m.StartPenalty());
                int team = m.PenaltyTeam;
                if (scores) m.WentThrough(Striker(m, team), 1 - team);
                else Run(m, 10.1);
            }
            Shot(true); Shot(false);    // 1:0
            Shot(true); Shot(false);    // 2:0
            Shot(true);                 // 3:0, blue has three left after its own third
            Assert.AreNotEqual(SoccerPhase.Over, m.Phase);
            Shot(false);                // 3:0 with two shots each left
            Assert.AreEqual(SoccerPhase.Over, m.Phase);
            Assert.AreEqual(0, m.Winner);
            Assert.AreEqual(3, m.ShootoutGoals(0));
            Assert.AreEqual(3, m.ShootoutShots(1));

            // Level after five each: pairs go on until one team is ahead.
            m = Match(3, "shootout");
            ThreeTiedSets(m);
            for (int i = 0; i < 5; i++) { Shot(true); Shot(true); }
            Assert.AreNotEqual(SoccerPhase.Over, m.Phase);
            Shot(false); Shot(false);
            Assert.AreNotEqual(SoccerPhase.Over, m.Phase);
            Shot(false); Shot(true);
            Assert.AreEqual(SoccerPhase.Over, m.Phase);
            Assert.AreEqual(1, m.Winner);
        }
    }
}
