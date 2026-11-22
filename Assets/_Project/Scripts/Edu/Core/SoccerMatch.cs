using System;
using System.Collections.Generic;
using System.IO;

namespace Ushqyr.Edu
{
    /// <summary>Idle: the balls stand, waiting for "Arm your quads". Arming: armed, the signal has not sounded yet.</summary>
    public enum SoccerPhase { Idle, Arming, Playing, Penalty, Break, Over }

    /// <summary>Who decides: the simulator, the referee on the simulator's proposals, or the referee alone.</summary>
    public enum SoccerReferee { Auto, Assisted, Manual }

    public sealed class SoccerPlayer
    {
        public int Id, Team;
        public string Name = "";
        public bool Striker;
        /// <summary>The ball is on the ground and cannot fly: out for the rest of the set (F9A.8.4).</summary>
        public bool Down;
        public bool OutForSet, OutForMatch;
        public int Yellows;
        public readonly Dictionary<string, int> Warnings = new Dictionary<string, int>();
        public bool Active => !Down && !OutForSet && !OutForMatch;
    }

    /// <summary>One line of the match protocol.</summary>
    public sealed class SoccerEvent
    {
        public int Set;
        /// <summary>Seconds played in the set when it happened.</summary>
        public double At;
        public string Type = "", Note = "";
        public int Team = -1, Player = -1;
    }

    /// <summary>Something the simulator saw and what it would decide: applied at once, proposed to the referee, or only shown.</summary>
    public sealed class SoccerCall
    {
        public string Kind = "", Reason = "";
        public int Team = -1, Player = -1;
    }

    /// <summary>
    /// A match of drone soccer by the FAI's F9A rules (<c>Docs/reference/fai/f9a_values.md</c>): three sets, the goals
    /// of each, "back to your own half" after a goal, penalty shots, warnings and cards, the Striker, and how a tied
    /// match is settled. It knows nothing of balls and fields: what happens on the field is reported to it (a ball
    /// left the ground, a ball went through a ring, a ball is down) and it answers with the state of the match and a
    /// protocol. Teams are 0 (red) and 1 (blue).
    /// </summary>
    public sealed class SoccerMatch
    {
        public const string Goal = "goal", NoGoal = "no_goal", PenaltyGiven = "penalty", PenaltyStart = "penalty_start", PenaltyEnd = "penalty_end",
            Warning = "warning", Yellow = "yellow", Red = "red", EarlyStart = "early_start", BallDown = "down", Arm = "arm", Signal = "start",
            SetEnd = "set_end", MatchEnd = "match_end", NewStriker = "striker", GoalCancelled = "goal_cancelled", TimeOut = "time_out", Coin = "coin";
        public const string NotReturned = "not_returned", DefendingInRing = "defending_in_ring", LeftEarly = "early_start", MovedEarly = "moved_before_signal",
            NonStriker = "non_striker", ByReferee = "referee";

        public readonly SoccerRules Rules;
        public readonly SoccerClass Class;
        public readonly int PerTeam;
        public readonly string TieBreak;
        public SoccerReferee Referee;
        /// <summary>The referee decides without looking at a replay during the match (F9A.8.7).</summary>
        public bool StrictFai;

        public readonly List<SoccerPlayer> Players = new List<SoccerPlayer>();
        public readonly List<SoccerEvent> Events = new List<SoccerEvent>();
        /// <summary>What the simulator proposes and the referee has not answered yet (Assisted).</summary>
        public readonly List<SoccerCall> Pending = new List<SoccerCall>();
        /// <summary>Penalty shots given and not yet taken: the team that shoots, and why it was given.</summary>
        public readonly List<SoccerCall> Owed = new List<SoccerCall>();

        public SoccerPhase Phase { get; private set; } = SoccerPhase.Idle;
        public bool Paused { get; private set; }
        /// <summary>The set being played, from 1. In overtime and in a shoot-out it is one more than the rules' sets.</summary>
        public int Set { get; private set; } = 1;
        /// <summary>Seconds left in the set. It stands still during a penalty shot and before the signal.</summary>
        public double Clock { get; private set; }
        public double PenaltyClock { get; private set; }
        public double BreakLeft { get; private set; }
        public double SignalIn { get; private set; }
        /// <summary>The team taking the penalty shot that is on.</summary>
        public int PenaltyTeam { get; private set; } = -1;
        public bool Overtime { get; private set; }
        public bool Shootout { get; private set; }
        /// <summary>The set's time is up and only penalty shots that were given remain.</summary>
        public bool SetClosing { get; private set; }
        /// <summary>A tied match waits for the referee's coin.</summary>
        public bool NeedsCoin { get; private set; }
        /// <summary>-1 while the match is on or when it ended tied.</summary>
        public int Winner { get; private set; } = -1;
        public bool Tied { get; private set; }

        private readonly List<int[]> _goals = new List<int[]>();
        private readonly List<int> _setWinner = new List<int>();
        private readonly HashSet<int>[] _mustReturn = { new HashSet<int>(), new HashSet<int>() };
        private readonly bool[] _strikerChanged = new bool[2];
        private readonly int[] _shots = new int[2], _shotGoals = new int[2];
        private int _nextId;

        public SoccerMatch(SoccerRules rules, string classId, int perTeam, string tieBreak = "none", SoccerReferee referee = SoccerReferee.Auto, bool strictFai = false)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Class = rules.Class(classId);
            if (perTeam < 1 || perTeam > rules.MaxPlayers) throw new ArgumentException("a team has 1 to " + rules.MaxPlayers + " players");
            if (Array.IndexOf(SoccerRules.TieBreaks, tieBreak) < 0) throw new ArgumentException("a tied match is settled by one of: " + string.Join(", ", SoccerRules.TieBreaks));
            PerTeam = perTeam;
            TieBreak = tieBreak;
            Referee = referee;
            StrictFai = strictFai;
            Clock = rules.SetSeconds;
            _goals.Add(new int[2]);
        }

        // ------------------------------------------------------------ teams

        /// <summary>Adds a player to a team; the first of a team is its Striker until another is named.</summary>
        public SoccerPlayer AddPlayer(int team, string name)
        {
            if (team != 0 && team != 1) throw new ArgumentException("teams are 0 (red) and 1 (blue)");
            if (Count(team) >= PerTeam) throw new InvalidOperationException("the team is full");
            var p = new SoccerPlayer { Id = _nextId++, Team = team, Name = name ?? "", Striker = Count(team) == 0 };
            Players.Add(p);
            return p;
        }

        public int Count(int team)
        {
            int n = 0;
            foreach (SoccerPlayer p in Players) if (p.Team == team) n++;
            return n;
        }

        public SoccerPlayer Player(int id) => id >= 0 && id < Players.Count ? Players[id] : null;

        public SoccerPlayer StrikerOf(int team)
        {
            foreach (SoccerPlayer p in Players) if (p.Team == team && p.Striker) return p;
            return null;
        }

        /// <summary>Whether a match by the rules can begin: the same number on both sides, within the rules' limits. "" when it can.</summary>
        public string WhyNotReady(bool practice = false)
        {
            if (Count(0) != Count(1)) return "the teams are not the same size";
            if (!practice && Count(0) < Rules.MinPlayers) return "a team needs at least " + Rules.MinPlayers + " players";
            if (Count(0) == 0) return "there are no players";
            return "";
        }

        public int Goals(int set, int team) => set >= 1 && set <= _goals.Count ? _goals[set - 1][team] : 0;
        public int SetsPlayed => _setWinner.Count;
        /// <summary>Who took a finished set: 0, 1, or -1 for a tied set.</summary>
        public int SetWinner(int set) => set >= 1 && set <= _setWinner.Count ? _setWinner[set - 1] : -1;

        public int SetsWon(int team)
        {
            int n = 0;
            foreach (int w in _setWinner) if (w == team) n++;
            return n;
        }

        public int ShootoutGoals(int team) => _shotGoals[team];
        public int ShootoutShots(int team) => _shots[team];

        /// <summary>True while a player of the team has not been back in its own half since the team's last goal.</summary>
        public bool MustReturn(int team) => _mustReturn[team].Count > 0;
        public bool MustReturn(SoccerPlayer p) => p != null && _mustReturn[p.Team].Contains(p.Id);

        /// <summary>Whether the referee may look at a replay now.</summary>
        public bool ReplayAllowed => !StrictFai || Phase == SoccerPhase.Over;

        private double Played => Rules.SetSeconds - Clock;

        private SoccerEvent Log(string type, int team = -1, int player = -1, string note = "")
        {
            var e = new SoccerEvent { Set = Set, At = Math.Round(Math.Max(0, Played), 2), Type = type, Team = team, Player = player, Note = note ?? "" };
            Events.Add(e);
            return e;
        }

        // ------------------------------------------------------------ the clock

        /// <summary>"Arm your quads": the signal sounds after <paramref name="signalDelay"/> seconds, kept within the rules' 3 to 5.</summary>
        public bool ArmQuads(double signalDelay)
        {
            if (Paused || NeedsCoin) return false;
            if (Phase == SoccerPhase.Break) Phase = SoccerPhase.Idle;
            if (Phase != SoccerPhase.Idle || SetClosing || Shootout) return false;
            SignalIn = Math.Max(Rules.ArmToSignalMin, Math.Min(Rules.ArmToSignalMax, signalDelay));
            Phase = SoccerPhase.Arming;
            Log(Arm);
            return true;
        }

        public void Pause() => Paused = true;

        public void Resume()
        {
            Paused = false;
            Regroup = false;
        }

        /// <summary>
        /// With a pause: the balls go back to their start areas (a penalty shot is about to be taken). Without it a
        /// pause stops the balls where they are.
        /// </summary>
        public bool Regroup { get; set; }

        public void Tick(double dt)
        {
            if (Paused || dt <= 0) return;
            switch (Phase)
            {
                case SoccerPhase.Arming:
                    SignalIn -= dt;
                    if (SignalIn > 0) break;
                    SignalIn = 0;
                    Phase = SoccerPhase.Playing;
                    Log(Signal);
                    break;
                case SoccerPhase.Playing:
                    Clock -= dt;
                    if (Clock > 0) break;
                    Clock = 0;
                    CloseSet();
                    break;
                case SoccerPhase.Penalty:
                    PenaltyClock -= dt;
                    if (PenaltyClock <= 0) EndPenalty(false);
                    break;
                case SoccerPhase.Break:
                    BreakLeft = Math.Max(0, BreakLeft - dt);
                    break;
            }
        }

        // ------------------------------------------------------------ what the field reports

        private void Raise(SoccerCall call)
        {
            if (Referee == SoccerReferee.Auto) Apply(call);
            else if (Referee == SoccerReferee.Assisted) Pending.Add(call);
            // Manual: the referee decides alone; nothing is proposed.
        }

        /// <summary>A ball left the ground. Before the signal that is an early start (F9A.8.2).</summary>
        public void LiftedOff(int player)
        {
            SoccerPlayer p = Player(player);
            if (p == null || Phase != SoccerPhase.Arming) return;
            Raise(new SoccerCall { Kind = EarlyStart, Team = p.Team, Player = p.Id, Reason = LeftEarly });
        }

        /// <summary>A ball moved on the ground before the signal: a warning, not an early start (F9A.9.2).</summary>
        public void MovedOnGround(int player)
        {
            SoccerPlayer p = Player(player);
            if (p == null || Phase != SoccerPhase.Arming) return;
            Raise(new SoccerCall { Kind = Warning, Team = p.Team, Player = p.Id, Reason = MovedEarly });
        }

        /// <summary>
        /// A ball went whole through a ring from the field's side. <paramref name="ringOf"/> is the team that defends the
        /// ring; <paramref name="attacked"/> says the other team's Striker was coming at that ring just then.
        /// </summary>
        public void WentThrough(int player, int ringOf, bool attacked = false)
        {
            SoccerPlayer p = Player(player);
            if (p == null || !p.Active || (Phase != SoccerPhase.Playing && Phase != SoccerPhase.Penalty)) return;
            if (p.Team != ringOf)
            {
                if (!p.Striker)
                {
                    Log(NoGoal, p.Team, p.Id, NonStriker); // no goal, and no penalty either
                    return;
                }
                if (Phase == SoccerPhase.Penalty && p.Team != PenaltyTeam) return;
                if (MustReturn(p.Team))
                {
                    // The team scored and has not all been home since: no goal, and a penalty shot against it.
                    Log(NoGoal, p.Team, p.Id, NotReturned);
                    Raise(new SoccerCall { Kind = PenaltyGiven, Team = 1 - p.Team, Player = p.Id, Reason = NotReturned });
                    return;
                }
                Raise(new SoccerCall { Kind = Goal, Team = p.Team, Player = p.Id });
            }
            else if (!p.Striker && attacked && Phase == SoccerPhase.Playing)
            {
                Raise(new SoccerCall { Kind = PenaltyGiven, Team = 1 - p.Team, Player = p.Id, Reason = DefendingInRing });
            }
        }

        /// <summary>A player's ball is in its own half: it has returned after its team's goal.</summary>
        public void InOwnHalf(int player)
        {
            SoccerPlayer p = Player(player);
            if (p != null) _mustReturn[p.Team].Remove(p.Id);
        }

        /// <summary>A ball is on the ground and cannot fly: out for the rest of the set.</summary>
        public void IsDown(int player)
        {
            SoccerPlayer p = Player(player);
            if (p == null || p.Down || (Phase != SoccerPhase.Playing && Phase != SoccerPhase.Penalty)) return;
            p.Down = true;
            _mustReturn[p.Team].Remove(p.Id);
            Log(BallDown, p.Team, p.Id);
        }

        // ------------------------------------------------------------ decisions

        /// <summary>The referee agrees with a proposal: it is applied.</summary>
        public void Confirm(int index)
        {
            if (index < 0 || index >= Pending.Count) return;
            SoccerCall call = Pending[index];
            Pending.RemoveAt(index);
            Apply(call);
        }

        public void Overrule(int index)
        {
            if (index >= 0 && index < Pending.Count) Pending.RemoveAt(index);
        }

        private void Apply(SoccerCall call)
        {
            switch (call.Kind)
            {
                case Goal: Score(call.Team, call.Player, ""); break;
                case PenaltyGiven: GivePenalty(call.Team, call.Reason, call.Player); break;
                case Warning: Warn(call.Player, call.Reason); break;
                case EarlyStart:
                    // The start is repeated, and the other team gets a penalty shot.
                    if (Phase == SoccerPhase.Arming) Phase = SoccerPhase.Idle;
                    Log(EarlyStart, call.Team, call.Player);
                    GivePenalty(1 - call.Team, LeftEarly, call.Player);
                    break;
            }
        }

        private void Score(int team, int player, string note)
        {
            if (Shootout)
            {
                _shotGoals[team]++;
                Log(Goal, team, player, "shootout");
                EndPenalty(true);
                return;
            }
            _goals[Set - 1][team]++;
            Log(Goal, team, player, note);
            _mustReturn[team].Clear();
            foreach (SoccerPlayer p in Players)
                if (p.Team == team && p.Active) _mustReturn[team].Add(p.Id);
            if (Overtime) Finish(team); // the first goal wins
            else if (Phase == SoccerPhase.Penalty) EndPenalty(true);
        }

        /// <summary>The referee gives a goal the simulator did not, or one it only proposed.</summary>
        public void AwardGoal(int team, int player = -1)
        {
            if (Phase == SoccerPhase.Over) return;
            Score(team, player, ByReferee);
        }

        /// <summary>The referee takes back the team's last goal of this set.</summary>
        public bool CancelGoal(int team)
        {
            if (Phase == SoccerPhase.Over || Shootout || _goals[Set - 1][team] <= 0) return false;
            _goals[Set - 1][team]--;
            _mustReturn[team].Clear();
            Log(GoalCancelled, team);
            return true;
        }

        /// <summary>A penalty shot for <paramref name="shooter"/> (given against the other team).</summary>
        public void GivePenalty(int shooter, string reason, int offender = -1)
        {
            if (Phase == SoccerPhase.Over) return;
            Owed.Add(new SoccerCall { Kind = PenaltyGiven, Team = shooter, Player = offender, Reason = reason ?? "" });
            Log(PenaltyGiven, shooter, offender, reason);
        }

        /// <summary>The next penalty shot begins: its ten seconds run from now, and the set's clock stands still.</summary>
        public bool StartPenalty()
        {
            if (Paused || Owed.Count == 0 || (Phase != SoccerPhase.Idle && Phase != SoccerPhase.Playing)) return false;
            PenaltyTeam = Owed[0].Team;
            Owed.RemoveAt(0);
            PenaltyClock = Rules.PenaltySeconds;
            Phase = SoccerPhase.Penalty;
            if (Shootout) _shots[PenaltyTeam]++;
            Log(PenaltyStart, PenaltyTeam);
            return true;
        }

        private void EndPenalty(bool scored)
        {
            if (Phase != SoccerPhase.Penalty) return;
            Log(PenaltyEnd, PenaltyTeam, -1, scored ? Goal : "");
            PenaltyTeam = -1;
            PenaltyClock = 0;
            Phase = SoccerPhase.Idle; // the balls go back to their start areas; play goes on after "Arm your quads"
            if (Shootout) AfterShot();
            else if (SetClosing && Owed.Count == 0) CloseSet();
        }

        /// <summary>A warning. The second for the same reason is a yellow card (F9A.9.3).</summary>
        public void Warn(int player, string reason)
        {
            SoccerPlayer p = Player(player);
            if (p == null) return;
            reason = reason ?? "";
            p.Warnings.TryGetValue(reason, out int n);
            p.Warnings[reason] = n + 1;
            Log(Warning, p.Team, p.Id, reason);
            if (n + 1 >= 2)
            {
                p.Warnings[reason] = 0;
                GiveYellow(player, reason);
            }
        }

        /// <summary>A yellow card: out for the rest of the set. The second is a red card (F9A.9.4).</summary>
        public void GiveYellow(int player, string reason)
        {
            SoccerPlayer p = Player(player);
            if (p == null) return;
            p.Yellows++;
            p.OutForSet = true;
            _mustReturn[p.Team].Remove(p.Id);
            Log(Yellow, p.Team, p.Id, reason);
            if (p.Yellows >= 2) GiveRed(player, reason);
        }

        /// <summary>A red card: out for the rest of the match; the team plays one short.</summary>
        public void GiveRed(int player, string reason)
        {
            SoccerPlayer p = Player(player);
            if (p == null || p.OutForMatch) return;
            p.OutForMatch = true;
            _mustReturn[p.Team].Remove(p.Id);
            Log(Red, p.Team, p.Id, reason);
        }

        /// <summary>
        /// Another player becomes the team's Striker. Between sets and before the match that is free. During a set
        /// only when the Striker's ball can no longer fly, once a set: the clock stops and play goes on after
        /// "Arm your quads" (F9A.8.5).
        /// </summary>
        public bool SetStriker(int player)
        {
            SoccerPlayer p = Player(player);
            if (p == null || p.Striker || !p.Active || Phase == SoccerPhase.Over || Phase == SoccerPhase.Penalty) return false;
            SoccerPlayer old = StrikerOf(p.Team);
            bool between = Phase == SoccerPhase.Break || (Phase == SoccerPhase.Idle && Played <= 0 && Events.FindIndex(e => e.Set == Set && e.Type == Signal) < 0);
            if (!between)
            {
                if (old != null && old.Active) return false;
                if (_strikerChanged[p.Team]) return false;
                _strikerChanged[p.Team] = true;
                if (Phase == SoccerPhase.Playing || Phase == SoccerPhase.Arming) Phase = SoccerPhase.Idle;
                Log(TimeOut, p.Team);
            }
            if (old != null) old.Striker = false;
            p.Striker = true;
            Log(NewStriker, p.Team, p.Id);
            return true;
        }

        /// <summary>The referee ends the set now.</summary>
        public void EndSetNow()
        {
            if (Phase == SoccerPhase.Over || Phase == SoccerPhase.Break || Shootout) return;
            if (Phase == SoccerPhase.Penalty) EndPenalty(false);
            Clock = 0;
            Phase = SoccerPhase.Idle;
            CloseSet();
        }

        // ------------------------------------------------------------ sets and the result

        private void CloseSet()
        {
            if (Phase == SoccerPhase.Over) return;
            if (Overtime)
            {
                // Nobody scored in overtime: the match stays tied.
                Tied = true;
                Phase = SoccerPhase.Over;
                Log(MatchEnd);
                return;
            }
            // Penalty shots that were given are still taken; their time is not part of the set (F9A.9.1).
            if (Owed.Count > 0)
            {
                SetClosing = true;
                Phase = SoccerPhase.Idle;
                return;
            }
            SetClosing = false;
            int red = _goals[Set - 1][0], blue = _goals[Set - 1][1];
            int winner = red > blue ? 0 : blue > red ? 1 : -1;
            _setWinner.Add(winner);
            Log(SetEnd, winner, -1, red + ":" + blue);
            foreach (SoccerPlayer p in Players)
            {
                p.Down = false;      // balls and batteries are changed in the break
                p.OutForSet = false;
            }
            _mustReturn[0].Clear();
            _mustReturn[1].Clear();
            _strikerChanged[0] = _strikerChanged[1] = false;
            Pending.Clear();

            int need = Rules.Sets / 2 + 1;
            if (SetsWon(0) >= need || SetsWon(1) >= need)
            {
                Finish(SetsWon(0) >= need ? 0 : 1);
                return;
            }
            if (Set < Rules.Sets)
            {
                Set++;
                _goals.Add(new int[2]);
                Clock = Rules.SetSeconds;
                BreakLeft = Rules.BreakSeconds;
                Phase = SoccerPhase.Break;
                return;
            }
            // All the sets are played: the team with more sets has the match.
            if (SetsWon(0) != SetsWon(1))
            {
                Finish(SetsWon(0) > SetsWon(1) ? 0 : 1);
                return;
            }
            switch (TieBreak)
            {
                case "coin":
                    NeedsCoin = true;
                    Phase = SoccerPhase.Break;
                    break;
                case "overtime":
                    Overtime = true;
                    Set++;
                    _goals.Add(new int[2]);
                    Clock = Rules.SetSeconds;
                    BreakLeft = Rules.BreakSeconds;
                    Phase = SoccerPhase.Break;
                    break;
                case "shootout":
                    Shootout = true;
                    Set++;
                    _goals.Add(new int[2]);
                    Clock = 0;
                    Phase = SoccerPhase.Idle;
                    QueueShots();
                    break;
                default:
                    Tied = true;
                    Phase = SoccerPhase.Over;
                    Log(MatchEnd);
                    break;
            }
        }

        private void QueueShots()
        {
            Owed.Clear();
            Owed.Add(new SoccerCall { Kind = PenaltyGiven, Team = 0, Reason = "shootout" });
            Owed.Add(new SoccerCall { Kind = PenaltyGiven, Team = 1, Reason = "shootout" });
        }

        private void AfterShot()
        {
            if (Owed.Count > 0) return; // the other team's shot of this pair is still to come
            int n = Rules.ShootoutShots;
            if (_shots[0] >= n && _shots[1] >= n && _shotGoals[0] != _shotGoals[1])
            {
                Finish(_shotGoals[0] > _shotGoals[1] ? 0 : 1);
                return;
            }
            // Decided early: one team cannot catch up any more.
            if (_shots[0] == _shots[1] && _shots[0] < n)
            {
                int left = n - _shots[0];
                if (Math.Abs(_shotGoals[0] - _shotGoals[1]) > left)
                {
                    Finish(_shotGoals[0] > _shotGoals[1] ? 0 : 1);
                    return;
                }
            }
            QueueShots(); // the next pair; after the set number, pairs go on until one team is ahead
        }

        /// <summary>The referee's coin for a tied match.</summary>
        public bool CoinToss(int winner)
        {
            if (!NeedsCoin || (winner != 0 && winner != 1)) return false;
            NeedsCoin = false;
            Log(Coin, winner);
            Finish(winner);
            return true;
        }

        private void Finish(int winner)
        {
            Winner = winner;
            Tied = false;
            Phase = SoccerPhase.Over;
            Owed.Clear();
            Pending.Clear();
            Log(MatchEnd, winner);
        }

        // ------------------------------------------------------------ the match on another PC

        /// <summary>
        /// The state of the match for the other PCs of a game: everything a screen shows and a ball needs to know,
        /// with the protocol's lines from <paramref name="fromEvent"/> on. The host is the only one who decides; the
        /// others take what it sends (<see cref="Apply"/>).
        /// </summary>
        public byte[] Snapshot(int fromEvent)
        {
            using (var m = new MemoryStream())
            using (var w = new BinaryWriter(m))
            {
                w.Write((byte)Phase);
                w.Write((byte)((Paused ? 1 : 0) | (Overtime ? 2 : 0) | (Shootout ? 4 : 0) | (SetClosing ? 8 : 0) | (NeedsCoin ? 16 : 0) | (Tied ? 32 : 0) | (Regroup ? 64 : 0)));
                w.Write((byte)Set);
                w.Write((float)Clock);
                w.Write((float)PenaltyClock);
                w.Write((float)BreakLeft);
                w.Write((float)SignalIn);
                w.Write((sbyte)PenaltyTeam);
                w.Write((sbyte)Winner);
                w.Write((byte)_goals.Count);
                foreach (int[] g in _goals) { w.Write((byte)g[0]); w.Write((byte)g[1]); }
                w.Write((byte)_setWinner.Count);
                foreach (int s in _setWinner) w.Write((sbyte)s);
                for (int t = 0; t < 2; t++) { w.Write((byte)_shots[t]); w.Write((byte)_shotGoals[t]); }
                w.Write((byte)Owed.Count);
                w.Write((byte)Players.Count);
                foreach (SoccerPlayer p in Players)
                    w.Write((byte)((p.Striker ? 1 : 0) | (p.Down ? 2 : 0) | (p.OutForSet ? 4 : 0) | (p.OutForMatch ? 8 : 0) | (_mustReturn[p.Team].Contains(p.Id) ? 16 : 0) | (Math.Min(p.Yellows, 3) << 5)));
                fromEvent = Math.Max(0, Math.Min(fromEvent, Events.Count));
                w.Write((ushort)fromEvent);
                w.Write((ushort)(Events.Count - fromEvent));
                for (int i = fromEvent; i < Events.Count; i++)
                {
                    SoccerEvent e = Events[i];
                    w.Write((byte)e.Set);
                    w.Write((float)e.At);
                    w.Write(e.Type);
                    w.Write(e.Note);
                    w.Write((sbyte)e.Team);
                    w.Write((sbyte)e.Player);
                }
                return m.ToArray();
            }
        }

        /// <summary>How many penalty shots are given and not taken, as the host last said (on a PC that only follows).</summary>
        public int OwedSeen { get; private set; }

        /// <summary>Takes the host's state. The players must have been added in the same order as on the host.</summary>
        public void Apply(byte[] snapshot)
        {
            using (var r = new BinaryReader(new MemoryStream(snapshot)))
            {
                Phase = (SoccerPhase)r.ReadByte();
                int flags = r.ReadByte();
                Paused = (flags & 1) != 0; Overtime = (flags & 2) != 0; Shootout = (flags & 4) != 0; SetClosing = (flags & 8) != 0; NeedsCoin = (flags & 16) != 0; Tied = (flags & 32) != 0; Regroup = (flags & 64) != 0;
                Set = r.ReadByte();
                Clock = r.ReadSingle();
                PenaltyClock = r.ReadSingle();
                BreakLeft = r.ReadSingle();
                SignalIn = r.ReadSingle();
                PenaltyTeam = r.ReadSByte();
                Winner = r.ReadSByte();
                int sets = r.ReadByte();
                _goals.Clear();
                for (int i = 0; i < sets; i++) _goals.Add(new int[] { r.ReadByte(), r.ReadByte() });
                int won = r.ReadByte();
                _setWinner.Clear();
                for (int i = 0; i < won; i++) _setWinner.Add(r.ReadSByte());
                for (int t = 0; t < 2; t++) { _shots[t] = r.ReadByte(); _shotGoals[t] = r.ReadByte(); }
                OwedSeen = r.ReadByte();
                int players = r.ReadByte();
                _mustReturn[0].Clear();
                _mustReturn[1].Clear();
                for (int i = 0; i < players; i++)
                {
                    int f = r.ReadByte();
                    if (i >= Players.Count) continue;
                    SoccerPlayer p = Players[i];
                    p.Striker = (f & 1) != 0; p.Down = (f & 2) != 0; p.OutForSet = (f & 4) != 0; p.OutForMatch = (f & 8) != 0;
                    p.Yellows = f >> 5;
                    if ((f & 16) != 0) _mustReturn[p.Team].Add(p.Id);
                }
                int from = r.ReadUInt16(), count = r.ReadUInt16();
                for (int i = 0; i < count; i++)
                {
                    var e = new SoccerEvent { Set = r.ReadByte(), At = r.ReadSingle(), Type = r.ReadString(), Note = r.ReadString(), Team = r.ReadSByte(), Player = r.ReadSByte() };
                    // Lines already here (a snapshot that came twice) are not written again.
                    if (from + i == Events.Count) Events.Add(e);
                }
            }
        }

        /// <summary>The clocks run on between two messages of the host; nothing is decided here.</summary>
        public void TickFollowing(double dt)
        {
            if (Paused || dt <= 0) return;
            if (Phase == SoccerPhase.Playing) Clock = Math.Max(0, Clock - dt);
            else if (Phase == SoccerPhase.Penalty) PenaltyClock = Math.Max(0, PenaltyClock - dt);
            else if (Phase == SoccerPhase.Arming) SignalIn = Math.Max(0, SignalIn - dt);
            else if (Phase == SoccerPhase.Break) BreakLeft = Math.Max(0, BreakLeft - dt);
        }

        /// <summary>The points of a match in a group (F9A.7): for the team, by the rules' table.</summary>
        public int Points(int team) => Phase != SoccerPhase.Over ? 0 : Winner == team ? Rules.PointsWin : Winner < 0 ? Rules.PointsTie : Rules.PointsLoss;

        /// <summary>All goals of a team in the match's sets (a shoot-out's are counted apart).</summary>
        public int TotalGoals(int team)
        {
            int n = 0;
            foreach (int[] g in _goals) n += g[team];
            return n;
        }
    }
}
