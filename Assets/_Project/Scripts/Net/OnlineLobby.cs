using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#if USHQYR_CLOUD
using Unity.Services.Multiplayer;
#endif
using UnityEngine;

namespace Ushqyr.Net
{
    /// <summary>An open race in the list.</summary>
    public struct OpenRace
    {
        public string Id;
        public string Name;
        public string TrackName;
        public int Pilots;
        public int MaxPilots;
    }

    /// <summary>
    /// Finding and hosting online races (up to <see cref="OnlineRules.MaxPilots"/> pilots). The host's PC runs the race
    /// and Unity brokers the connection, so it works behind home routers. Races are listed while in the lobby and
    /// locked while racing. Joining also starts the race network (<see cref="NetRace"/>).
    /// <para>
    /// A direct (LAN) race needs none of Unity's services. In a build without the services packages (the school
    /// build) it is the only kind: everything that would go through the internet answers "not in this build".
    /// </para>
    /// </summary>
    public static class OnlineLobby
    {
        /// <summary>Game tag on every race; bump when the protocol changes so old builds don't meet new ones.</summary>
        public const string GameTag = "ushqyr-1";
        private const string KeyGame = "game", KeyState = "state", KeyTrack = "track", KeyTrackName = "trackName";
        private const string StateLobby = "lobby", StateRacing = "racing";

#if USHQYR_CLOUD
        private static ISession Current { get; set; }
#else
        /// <summary>No internet race can exist in this build; the name is kept so the code below reads the same.</summary>
        private sealed class NoSession
        {
            public bool IsHost => false;
            public string Code => "";
            public string Name => "";
            public int PlayerCount => 0;
            public int MaxPlayers => OnlineRules.MaxPilots;
        }

        private static NoSession Current => null;
#endif
        /// <summary>In a direct / LAN race (P6): no Unity session, the race network connects by address.</summary>
        public static bool Direct { get; private set; }
        public static string DirectAddress { get; private set; } = "";
        private static string _directTrack = "", _directTrackName = "";
        public static bool InSession => Current != null || Direct;
        public static bool IsHost => Direct ? NetRace.Instance != null && NetRace.Instance.IsHost : Current != null && Current.IsHost;
        public static string Code => Direct ? DirectAddress : Current?.Code ?? "";
        public static string Name => Direct ? Core.L.T("LAN race") : Current?.Name ?? "";
        public static int PlayerCount => Direct ? (NetRace.Instance != null ? NetRace.Instance.Pilots.Count : 0) : Current?.PlayerCount ?? 0;
        public static int MaxPlayers => Direct ? OnlineRules.MaxSeats : Current?.MaxPlayers ?? OnlineRules.MaxPilots;
        public static string LastError { get; private set; } = "";

        /// <summary>The session changed (players, track) — refresh the lobby page.</summary>
        public static event Action Changed;
        /// <summary>We are no longer in the session; the argument says why.</summary>
        public static event Action<string> Ended;

        public static string TrackId => Direct ? _directTrack : Prop(KeyTrack);
        public static string TrackName => Direct ? _directTrackName : Prop(KeyTrackName);

        /// <summary>Hosts a LAN race on <paramref name="port"/>; the others join with this PC's address.</summary>
        public static bool HostDirect(string trackId, string trackName, ushort port = NetRace.DefaultPort)
        {
            return StartDirect(true, "", port, trackId, trackName);
        }

        /// <summary>Joins a LAN race at "address" or "address:port".</summary>
        public static bool JoinDirect(string address)
        {
            string host = (address ?? "").Trim();
            ushort port = NetRace.DefaultPort;
            int colon = host.LastIndexOf(':');
            if (colon > 0 && ushort.TryParse(host.Substring(colon + 1), out ushort p))
            {
                port = p;
                host = host.Substring(0, colon);
            }
            return StartDirect(false, host, port, "", "");
        }

        private static bool StartDirect(bool host, string address, ushort port, string trackId, string trackName)
        {
            LastError = "";
            if (Current != null) _ = LeaveAsync();
            var net = NetRace.Ensure();
            if (!net.StartDirect(host, address, port))
            {
                LastError = Core.L.T("Could not open the LAN race (is the port in use?).");
                return false;
            }
            Direct = true;
            _directTrack = trackId ?? "";
            _directTrackName = trackName ?? "";
            DirectAddress = host ? string.Join(" / ", NetRace.LocalAddresses()) + (port != NetRace.DefaultPort ? ":" + port : "") : address + (port != NetRace.DefaultPort ? ":" + port : "");
            net.RosterChanged -= RaiseChanged;
            net.RosterChanged += RaiseChanged;
            Changed?.Invoke();
            return true;
        }

        private static void RaiseChanged() => Changed?.Invoke();

#if !USHQYR_CLOUD
        private static Task<bool> NotInThisBuild()
        {
            LastError = Core.L.T("This build has no internet features; LAN races work.");
            return Task.FromResult(false);
        }

        public static Task<bool> CreateAsync(string trackId, string trackName, bool isPrivate) => NotInThisBuild();
        public static Task<bool> QuickRaceAsync(string trackId, string trackName) => NotInThisBuild();
        public static Task<bool> JoinByCodeAsync(string code) => NotInThisBuild();
        public static Task<bool> JoinAsync(string sessionId) => NotInThisBuild();
        public static Task<List<OpenRace>> ListAsync() => Task.FromResult(new List<OpenRace>());
        private static string Prop(string key) => "";
#else
        public static async Task<bool> CreateAsync(string trackId, string trackName, bool isPrivate)
        {
            return await Run(async () =>
            {
                var options = SessionOptions(trackId, trackName);
                options.IsPrivate = isPrivate;
                return await MultiplayerService.Instance.CreateSessionAsync(options);
            });
        }

        /// <summary>Joins any open race; hosts a public one on <paramref name="trackId"/> when there is none.</summary>
        public static async Task<bool> QuickRaceAsync(string trackId, string trackName)
        {
            return await Run(async () =>
            {
                var quick = new QuickJoinOptions { Filters = OpenFilters(), CreateSession = true };
                return await MultiplayerService.Instance.MatchmakeSessionAsync(quick, SessionOptions(trackId, trackName));
            });
        }

        public static async Task<bool> JoinByCodeAsync(string code)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            if (code.Length == 0)
            {
                LastError = Core.L.T("Type the race code first.");
                return false;
            }
            return await Run(async () => await MultiplayerService.Instance.JoinSessionByCodeAsync(code, JoinOptions()));
        }

        public static async Task<bool> JoinAsync(string sessionId)
        {
            return await Run(async () => await MultiplayerService.Instance.JoinSessionByIdAsync(sessionId, JoinOptions()));
        }

        /// <summary>Public races waiting in their lobby with a free slot, newest first.</summary>
        public static async Task<List<OpenRace>> ListAsync()
        {
            var list = new List<OpenRace>();
            if (!await OnlineServices.EnsureSignedInAsync())
            {
                LastError = OnlineServices.LastError;
                return list;
            }
            try
            {
                var query = new QuerySessionsOptions
                {
                    Count = 30,
                    FilterOptions = OpenFilters(),
                    SortOptions = new List<SortOption> { new SortOption(SortOrder.Descending, SortField.CreationTime) },
                };
                var results = await MultiplayerService.Instance.QuerySessionsAsync(query);
                foreach (var s in results.Sessions)
                {
                    s.Properties.TryGetValue(KeyTrackName, out var track);
                    list.Add(new OpenRace
                    {
                        Id = s.Id,
                        Name = s.Name,
                        TrackName = track?.Value ?? "",
                        Pilots = s.MaxPlayers - s.AvailableSlots,
                        MaxPilots = s.MaxPlayers,
                    });
                }
                LastError = "";
            }
            catch (Exception e)
            {
                LastError = OnlineServices.Describe(e);
            }
            return list;
        }
#endif

        /// <summary>Host: changes the track shown in the lobby and the list.</summary>
        public static async Task SetTrackAsync(string trackId, string trackName)
        {
            if (Direct)
            {
                _directTrack = trackId ?? "";
                _directTrackName = trackName ?? "";
                Changed?.Invoke();
                return;
            }
#if USHQYR_CLOUD
            if (!IsHost) return;
            var host = Current.AsHost();
            host.SetProperties(new Dictionary<string, SessionProperty>
            {
                [KeyTrack] = new SessionProperty(trackId, VisibilityPropertyOptions.Public, PropertyIndex.String3),
                [KeyTrackName] = new SessionProperty(trackName ?? trackId),
            });
            await Save(host);
#else
            await Task.CompletedTask;
#endif
        }

        /// <summary>Host: hides the race from the list and stops new pilots joining while racing.</summary>
        public static async Task SetRacingAsync(bool racing)
        {
            if (Direct) return;
#if USHQYR_CLOUD
            if (!IsHost) return;
            var host = Current.AsHost();
            host.IsLocked = racing;
            host.SetProperties(new Dictionary<string, SessionProperty>
            {
                [KeyState] = new SessionProperty(racing ? StateRacing : StateLobby, VisibilityPropertyOptions.Public, PropertyIndex.String2),
            });
            await Save(host);
#else
            await Task.CompletedTask;
#endif
        }

        public static async Task LeaveAsync()
        {
            if (Direct)
            {
                Direct = false;
                if (NetRace.Instance != null)
                {
                    NetRace.Instance.RosterChanged -= RaiseChanged;
                    NetRace.Instance.StopDirect();
                }
                return;
            }
#if USHQYR_CLOUD
            var s = Current;
            if (s == null) return;
            Detach(s);
            Current = null;
            try
            {
                await s.LeaveAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ushqyr] Leaving the race: " + e.Message);
            }
            if (NetRace.Instance != null) NetRace.Instance.ResetState();
#else
            await Task.CompletedTask;
#endif
        }

        /// <summary>Pilots in the session (names from the services, before the race network knows them).</summary>
        public static List<string> PlayerNames()
        {
            var names = new List<string>();
            if (Direct && NetRace.Instance != null)
            {
                foreach (var p in NetRace.Instance.Pilots.Values) names.Add(p.Name);
                return names;
            }
#if USHQYR_CLOUD
            if (Current == null) return names;
            foreach (var p in Current.Players)
            {
                string n = OnlineServices.DisplayName(p.GetPlayerName());
                names.Add(string.IsNullOrEmpty(n) ? "Pilot" : n);
            }
#endif
            return names;
        }

        // ---------- internals ----------

#if USHQYR_CLOUD
        private static async Task<bool> Run(Func<Task<ISession>> join)
        {
            LastError = "";
            if (Current != null) await LeaveAsync();
            if (!await OnlineServices.EnsureSignedInAsync())
            {
                LastError = OnlineServices.LastError;
                return false;
            }
            NetRace.Ensure();
            try
            {
                var s = await join();
                Attach(s);
                return true;
            }
            catch (Exception e)
            {
                LastError = e is SessionException se ? Friendly(se) : OnlineServices.Describe(e);
                Debug.LogWarning("[Ushqyr] Online race: " + e);
                return false;
            }
        }

        private static string Friendly(SessionException e)
        {
            string m = e.Error.ToString();
            if (m.Contains("NotFound")) return Core.L.T("No race with that code (it may have started or closed).");
            if (m.Contains("Full")) return Core.L.T("That race is full.");
            if (m.Contains("Locked")) return Core.L.T("That race has already started.");
            return Core.L.F("Could not join the race ({0}).", m);
        }

        private static SessionOptions SessionOptions(string trackId, string trackName)
        {
            string pilot = OnlineServices.DisplayName(OnlineServices.PlayerName(Core.SaveSystem.Settings.PilotName));
            return new SessionOptions
            {
                Name = Core.L.F("{0}'s race", pilot),
                MaxPlayers = OnlineRules.MaxPilots,
                SessionProperties = new Dictionary<string, SessionProperty>
                {
                    [KeyGame] = new SessionProperty(GameTag, VisibilityPropertyOptions.Public, PropertyIndex.String1),
                    [KeyState] = new SessionProperty(StateLobby, VisibilityPropertyOptions.Public, PropertyIndex.String2),
                    [KeyTrack] = new SessionProperty(trackId ?? "", VisibilityPropertyOptions.Public, PropertyIndex.String3),
                    [KeyTrackName] = new SessionProperty(trackName ?? trackId ?? ""),
                },
            }.WithPlayerName().WithRelayNetwork();
        }

        private static JoinSessionOptions JoinOptions() => new JoinSessionOptions().WithPlayerName();

        private static List<FilterOption> OpenFilters() => new List<FilterOption>
        {
            new FilterOption(FilterField.StringIndex1, GameTag, FilterOperation.Equal),
            new FilterOption(FilterField.StringIndex2, StateLobby, FilterOperation.Equal),
            new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater),
        };

        private static string Prop(string key) =>
            Current != null && Current.Properties.TryGetValue(key, out var p) ? p.Value : "";

        private static async Task Save(IHostSession host)
        {
            try
            {
                await host.SavePropertiesAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ushqyr] Saving the race settings: " + e.Message);
            }
        }

        private static void Attach(ISession s)
        {
            Current = s;
            s.Changed += OnChanged;
            s.PlayerJoined += OnPlayer;
            s.PlayerHasLeft += OnPlayer;
            s.RemovedFromSession += OnRemoved;
            s.Deleted += OnDeleted;
        }

        private static void Detach(ISession s)
        {
            s.Changed -= OnChanged;
            s.PlayerJoined -= OnPlayer;
            s.PlayerHasLeft -= OnPlayer;
            s.RemovedFromSession -= OnRemoved;
            s.Deleted -= OnDeleted;
        }

        private static void OnChanged() => Changed?.Invoke();
        private static void OnPlayer(string _) => Changed?.Invoke();
        private static void OnRemoved() => End(Core.L.T("You left the race."));
        private static void OnDeleted() => End(Core.L.T("The host closed the race."));

        private static void End(string reason)
        {
            if (Current == null) return;
            Detach(Current);
            Current = null;
            if (NetRace.Instance != null) NetRace.Instance.ResetState();
            Ended?.Invoke(reason);
        }
#else
        // "Ended" is raised only by an internet race; referenced here so a build without one has no unused-event warning.
        private static void NeverEnded() => Ended?.Invoke("");
#endif
    }
}
