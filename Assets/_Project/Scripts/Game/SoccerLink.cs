using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Ushqyr.Edu;
using Ushqyr.Net;
using UnityEngine;

namespace Ushqyr.Game
{
    /// <summary>
    /// Drone soccer between PCs (EDU_PLAN §6), over the same session network as an online race: the host says which
    /// match is played and who flies which ball, every PC opens the match and flies its own ball, and the match's
    /// messages (<see cref="EduSoccer"/>) travel as the network's mode messages. Players are seated in the order of
    /// their places in the session: red, blue, red, blue…; balls nobody flies are the host's computer's.
    /// </summary>
    public sealed class SoccerLink : MonoBehaviour, EduSoccer.IWire
    {
        private const string MsgSetup = "soccer.setup", MsgBall = "soccer.ball", MsgBalls = "soccer.balls", MsgMatch = "soccer.match";

        private static SoccerLink _instance;
        private NetRace _net;
        private bool _start;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            NetRace.Created -= Hook;
            NetRace.Created += Hook;
        }

        private static void Hook(NetRace net)
        {
            if (_instance == null)
            {
                var go = new GameObject("Soccer Link");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SoccerLink>();
            }
            _instance._net = net;
            net.RegisterExtra(MsgSetup, _instance.OnSetup);
            net.RegisterExtra(MsgBall, (sender, data) => EduSoccer.Instance?.Receive(EduSoccer.MsgBall, data));
            net.RegisterExtra(MsgBalls, (sender, data) => EduSoccer.Instance?.Receive(EduSoccer.MsgBalls, data));
            net.RegisterExtra(MsgMatch, (sender, data) => EduSoccer.Instance?.Receive(EduSoccer.MsgMatch, data));
        }

        public bool Host => _net != null && _net.IsHost;
        public double Now => _net != null ? _net.ServerTime : 0;

        private static string Name(byte kind) => kind == EduSoccer.MsgBall ? MsgBall : kind == EduSoccer.MsgBalls ? MsgBalls : MsgMatch;

        public void ToHost(byte kind, byte[] data, bool reliable)
        {
            if (_net != null && NetRace.Active) _net.SendExtraToHost(Name(kind), data, reliable);
        }

        public void ToAll(byte kind, byte[] data, bool reliable)
        {
            if (_net != null && NetRace.Active) _net.SendExtraToAll(Name(kind), data, reliable);
        }

        /// <summary>Host: everyone in the session plays this match. False when there is no session to play it in.</summary>
        public static bool HostStart(string classId, int perTeam, SoccerReferee referee = SoccerReferee.Auto, bool hostOnlyReferees = false)
        {
            NetRace net = NetRace.Instance;
            if (_instance == null || net == null || !NetRace.Active || !net.IsHost) return false;
            var pilots = new List<NetPilot>(net.Pilots.Values);
            // A host that only referees takes no ball.
            if (hostOnlyReferees) pilots.RemoveAll(p => p.ClientId == net.LocalClientId);
            EduSoccer.RefereeLevel = referee;
            EduSoccer.RefereeOnly = hostOnlyReferees;
            pilots.Sort((a, b) => a.Slot != b.Slot ? a.Slot.CompareTo(b.Slot) : a.ClientId.CompareTo(b.ClientId));
            // As many a side as asked for, and never fewer than the people need.
            perTeam = Mathf.Clamp(Mathf.Max(perTeam, (pilots.Count + 1) / 2), 1, 5);
            var sb = new StringBuilder(SoccerActivities.IdOf(classId, perTeam));
            if (hostOnlyReferees) sb.Append("|referee=").Append(net.LocalClientId.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < pilots.Count && i < perTeam * 2; i++)
                sb.Append('|').Append(pilots[i].ClientId.ToString(CultureInfo.InvariantCulture)).Append('=').Append(i.ToString(CultureInfo.InvariantCulture));
            net.SendExtraToAll(MsgSetup, Encoding.UTF8.GetBytes(sb.ToString()));
            return true;
        }

        private void OnSetup(ulong sender, byte[] data)
        {
            if (_net == null || data == null) return;
            string[] parts = Encoding.UTF8.GetString(data).Split('|');
            if (!EduSession.Find(parts[0], out ActivityDefinition activity) || activity.Type != SoccerActivities.Type) return;
            var humans = new HashSet<int>();
            int mine = -1;
            bool refereeHere = false;
            for (int i = 1; i < parts.Length; i++)
            {
                string[] kv = parts[i].Split('=');
                if (kv.Length == 2 && kv[0] == "referee")
                {
                    refereeHere = ulong.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong who) && who == _net.LocalClientId;
                    continue;
                }
                if (kv.Length != 2 || !ulong.TryParse(kv[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong client)
                    || !int.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int player)) continue;
                humans.Add(player);
                if (client == _net.LocalClientId) mine = player;
            }
            if (mine < 0 && !refereeHere) return; // no ball for this PC in this match: it stays where it is
            if (!Host)
            {
                // A seat follows the host's referee, whoever that is.
                EduSoccer.RefereeLevel = SoccerReferee.Auto;
                EduSoccer.RefereeOnly = false;
            }
            EduSoccer.Wire = this;
            EduSoccer.MyPlayer = mine;
            EduSoccer.Humans = humans;
            EduActivityRunner.SetPending(activity);
            if (GameFlow.Catalog == null || !GameFlow.Activity(GameFlow.Catalog, activity.Setup.Place))
            {
                EduActivityRunner.SetPending(null);
                EduSoccer.Wire = null;
                return;
            }
            _start = true;
            Debug.Log("[Soccer] match " + activity.Id + ", this PC flies player " + mine + (Host ? " and decides" : ""));
        }

        private void Update()
        {
            // The match begins as soon as its place has loaded: nobody presses a key on every PC of a room.
            EduActivityRunner runner = EduActivityRunner.Current;
            if (_start && runner != null && runner.Activity.Type == SoccerActivities.Type && runner.State == EduActivityRunner.Phase.Briefing)
            {
                _start = false;
                runner.StartFlying();
            }
            // The host has gone in the middle of a match: nobody keeps the clock any more. The match ends here with what was played.
            if (EduSoccer.Wire == this && !_start && !NetRace.Active && runner != null && runner.Activity.Type == SoccerActivities.Type && runner.State == EduActivityRunner.Phase.Flying)
            {
                Debug.Log("[Soccer] the session has gone: the match ends");
                runner.Finish("connection");
            }
            // When the match is over, or the network has gone, the next match alone is played alone again.
            if (EduSoccer.Wire == this && !_start && (runner == null || runner.Activity.Type != SoccerActivities.Type || !NetRace.Active))
            {
                EduSoccer.Wire = null;
                EduSoccer.RefereeLevel = SoccerReferee.Auto;
                EduSoccer.RefereeOnly = false;
            }
        }
    }
}
