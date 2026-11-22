using System;
using System.Collections.Generic;

namespace Ushqyr.Edu
{
    /// <summary>What the big screen shows.</summary>
    public enum BroadcastShot
    {
        /// <summary>The view over the start: before the race, and when nobody is flying.</summary>
        Overview = 0,
        /// <summary>From behind and above the pilot.</summary>
        Chase = 1,
        /// <summary>A camera standing by a gate the pilot is coming to.</summary>
        Trackside = 2,
        /// <summary>The pilot's own view.</summary>
        Onboard = 3,
    }

    /// <summary>
    /// The big screen's own director (EDU_PLAN §5): it decides which pilot the picture follows and from where, from
    /// nothing but how far along the race each pilot is. A close fight is shown before a lonely leader, the shot
    /// changes every few seconds, and the leader's run to the finish is always shown from the finish gate.
    /// Progress is counted in gates, as the race counts it: the whole part is the gates passed.
    /// </summary>
    public sealed class RaceBroadcast
    {
        /// <summary>A shot is held at least this long, seconds, and no longer than <see cref="MaxHold"/>.</summary>
        public const double MinHold = 4.0, MaxHold = 9.0;
        /// <summary>The picture stays with a pilot at least this long, seconds, before it goes to another fight.</summary>
        public const double PilotHold = 6.0;
        /// <summary>Two pilots this close, in gates, are a fight.</summary>
        public const double FightGap = 0.35;
        /// <summary>The leader this near the finish, in gates, is on the run to the finish.</summary>
        public const double FinishRun = 1.5;

        public BroadcastShot Shot { get; private set; }
        /// <summary>The pilot in the picture (the index in the lists given to <see cref="Tick"/>), or -1.</summary>
        public int Subject { get; private set; } = -1;
        /// <summary>For the trackside shot: the camera stands by the gate that is this many gates into the race.</summary>
        public int Gate { get; private set; }
        /// <summary>The picture is the leader's run to the finish.</summary>
        public bool Finish { get; private set; }
        /// <summary>How many times the picture has changed.</summary>
        public int Cuts { get; private set; }

        private double _since = double.NegativeInfinity;
        private int _next;
        private static readonly BroadcastShot[] Cycle = { BroadcastShot.Chase, BroadcastShot.Trackside, BroadcastShot.Onboard };

        /// <summary>
        /// One look at the race. <paramref name="flying"/> is false for a pilot who has finished, left or is out;
        /// <paramref name="finishAt"/> is the progress at which the race is flown.
        /// </summary>
        public void Tick(double time, IReadOnlyList<double> progress, IReadOnlyList<bool> flying, double finishAt)
        {
            int n = progress != null ? progress.Count : 0;
            var racing = new List<int>();
            for (int i = 0; i < n; i++)
                if (progress[i] > 0 && (flying == null || i >= flying.Count || flying[i])) racing.Add(i);
            if (racing.Count == 0)
            {
                if (Shot != BroadcastShot.Overview || Subject != -1) Cut(time, BroadcastShot.Overview, -1, 0, false);
                return;
            }
            racing.Sort((a, b) => progress[b] != progress[a] ? progress[b].CompareTo(progress[a]) : a.CompareTo(b));
            int leader = racing[0];

            // The run to the finish: the leader, from the finish gate, until the leader is home.
            if (progress[leader] >= finishAt - FinishRun)
            {
                if (!Finish || Subject != leader) Cut(time, BroadcastShot.Trackside, leader, (int)Math.Round(finishAt), true);
                return;
            }

            // The closest fight, the one nearest the front when two are as close; the picture follows the chaser, who
            // has the other pilot in front of the camera.
            int wanted = leader;
            double closest = FightGap;
            for (int k = 1; k < racing.Count; k++)
            {
                double gap = progress[racing[k - 1]] - progress[racing[k]];
                if (gap < closest)
                {
                    closest = gap;
                    wanted = racing[k];
                }
            }

            bool here = racing.Contains(Subject) && !Finish && Shot != BroadcastShot.Overview;
            double held = time - _since;
            bool change = !here
                          || (held >= MinHold && ((wanted != Subject && held >= PilotHold) || held >= MaxHold || (Shot == BroadcastShot.Trackside && progress[Subject] >= Gate + 0.15)));
            if (!change) return;
            BroadcastShot shot = Cycle[_next % Cycle.Length];
            if (shot == Shot && wanted == Subject) shot = Cycle[++_next % Cycle.Length];
            _next++;
            // The gate ahead; one that is almost reached is too close to set a camera by, the one after it is taken.
            Cut(time, shot, wanted, (int)Math.Floor(progress[wanted] + 0.5) + 1, false);
        }

        private void Cut(double time, BroadcastShot shot, int subject, int gate, bool finish)
        {
            Shot = shot;
            Subject = subject;
            Gate = gate;
            Finish = finish;
            _since = time;
            Cuts++;
        }

        /// <summary>Which gate of the course (0 is the start and finish) is <paramref name="gate"/> gates into the race.</summary>
        public static int GateIndex(int gate, int gatesInLap) => gatesInLap <= 0 ? 0 : ((gate - 1) % gatesInLap + gatesInLap) % gatesInLap;
    }
}
