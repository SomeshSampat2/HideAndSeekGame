using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Room lifecycle: Unity Gaming Services sign-in, session create/join by code, lobby
    /// metadata, and the delayed Relay-backed network startup. The only place that talks
    /// to the Multiplayer Services API, so version drift is contained here.
    /// </summary>
    public class MultiplayerSessionManager : MonoBehaviour
    {
        public static MultiplayerSessionManager Instance;
        public static GameObject AvatarPrefab;
        public static GameObject RoundPrefab;

        public enum NetState { Offline, SigningIn, InLobby, Starting, Playing }

        private const string NameKey = "name";
        private const string WantKey = "want";
        private const string ReadyKey = "ready";
        private const string PlayerLevelKey = "level";
        private const string SessionLevelKey = "level";
        private const string HunterOverrideKey = "hunter_override";

        public NetState State = NetState.Offline;
        public string JoinCode = "";
        public string LocalName = "hider";
        public string PlayerId = "";
        public string StatusLine = "";
        public int LevelId;
        public int HostLevelId;
        public bool IsHost;

        public int PlayerCount => players.Count;
        public readonly List<LobbyPlayer> players = new List<LobbyPlayer>();

        public System.Action OnLobbyChanged;
        public System.Action OnSessionEnded;
        public System.Action<string> OnError;
        public System.Action OnNetworkStarted;

        private ISession session;
        private bool servicesReady;
        private string hunterPlayerId = "";
        private string autoRevertedPreferenceValue = "";
        private string rosterSignature = "";
        private float refreshTimer;
        private bool savingPlayerData;
        private int attemptId;
        private float transientTimer;
        private readonly Queue<KeyValuePair<string, string>> pendingPlayerProperties = new Queue<KeyValuePair<string, string>>();

        public class LobbyPlayer
        {
            public string Id;
            public string Name;
            public bool IsHost;
            public bool IsHunter;
            public bool WantsHunter;
            public bool Ready;
            public int Level;
        }

        private void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnsubscribeSession();
        }

        public bool IsHunterPlayer(string pid)
        {
            return !string.IsNullOrEmpty(pid) && pid == hunterPlayerId;
        }

        public string HunterId => hunterPlayerId;

        public bool HostMapMismatch => HostLevelId != LevelId;

        private async Task EnsureServices()
        {
            if (servicesReady) return;
            StatusLine = "connecting…";
            await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            PlayerId = AuthenticationService.Instance.PlayerId;
            servicesReady = true;
        }

        private static Dictionary<string, PlayerProperty> LocalPlayerProperties(string displayName, int levelId)
        {
            return new Dictionary<string, PlayerProperty>
            {
                { NameKey, new PlayerProperty(displayName, VisibilityPropertyOptions.Member) },
                { WantKey, new PlayerProperty("hider", VisibilityPropertyOptions.Member) },
                { ReadyKey, new PlayerProperty("0", VisibilityPropertyOptions.Member) },
                { HunterOverrideKey, new PlayerProperty("", VisibilityPropertyOptions.Member) },
                { PlayerLevelKey, new PlayerProperty(levelId.ToString(), VisibilityPropertyOptions.Member) }
            };
        }

        public async void CreateRoom(int levelId, string displayName)
        {
            if (State == NetState.SigningIn || State == NetState.Starting) return;
            int token = ++attemptId;
            transientTimer = 0f;
            try
            {
                State = NetState.SigningIn;
                LevelId = levelId;
                HostLevelId = levelId;
                LocalName = string.IsNullOrEmpty(displayName) ? "host" : displayName;
                await EnsureServices();
                if (token != attemptId) return;
                var options = new SessionOptions
                {
                    Type = "chroma-hide-room",
                    MaxPlayers = GameConfig.MpMaxPlayers,
                    IsPrivate = true,
                    PlayerProperties = LocalPlayerProperties(LocalName, levelId)
                };
                options.SessionProperties[SessionLevelKey] = new SessionProperty(levelId.ToString(), VisibilityPropertyOptions.Member);
                session = await MultiplayerService.Instance.CreateSessionAsync(options);
                if (token != attemptId) return;
                IsHost = true;
                EnterLobby();
            }
            catch (System.Exception e)
            {
                if (token == attemptId) Fail("create failed: " + e.Message);
            }
        }

        public async void JoinRoom(string code, string displayName)
        {
            if (State == NetState.SigningIn || State == NetState.Starting) return;
            int token = ++attemptId;
            transientTimer = 0f;
            try
            {
                State = NetState.SigningIn;
                LevelId = PlayerPrefs.GetInt(GameConfig.LevelKey, 0);
                LocalName = string.IsNullOrEmpty(displayName) ? "hider" : displayName;
                await EnsureServices();
                if (token != attemptId) return;
                var options = new JoinSessionOptions
                {
                    Type = "chroma-hide-room",
                    PlayerProperties = LocalPlayerProperties(LocalName, LevelId)
                };
                session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant(), options);
                if (token != attemptId) return;
                IsHost = false;
                EnterLobby();
            }
            catch (System.Exception e)
            {
                if (token == attemptId) Fail("join failed: " + e.Message);
            }
        }

        private void EnterLobby()
        {
            State = NetState.InLobby;
            JoinCode = session.Code;
            StatusLine = "share the code with your friends";
            rosterSignature = "";
            EnsureNetworkManager();
            SubscribeSession();
            RefreshRoster();
        }

        private void SubscribeSession()
        {
            if (session == null) return;
            session.Changed += HandleSessionChanged;
            session.PlayerJoined += HandlePlayerJoined;
            session.PlayerHasLeft += HandlePlayerLeft;
            session.PlayerPropertiesChanged += HandleSessionChanged;
            session.SessionPropertiesChanged += HandleSessionChanged;
            session.RemovedFromSession += HandleSessionRemoved;
            session.Deleted += HandleSessionRemoved;
            session.Network.StateChanged += HandleNetworkStateChanged;
        }

        private void UnsubscribeSession()
        {
            if (session == null) return;
            session.Changed -= HandleSessionChanged;
            session.PlayerJoined -= HandlePlayerJoined;
            session.PlayerHasLeft -= HandlePlayerLeft;
            session.PlayerPropertiesChanged -= HandleSessionChanged;
            session.SessionPropertiesChanged -= HandleSessionChanged;
            session.RemovedFromSession -= HandleSessionRemoved;
            session.Deleted -= HandleSessionRemoved;
            session.Network.StateChanged -= HandleNetworkStateChanged;
        }

        private void HandleSessionChanged()
        {
            RefreshRoster();
        }

        private void HandlePlayerJoined(string playerId)
        {
            RefreshRoster();
        }

        private void HandlePlayerLeft(string playerId)
        {
            RefreshRoster();
        }

        private void HandleSessionRemoved()
        {
            EndSessionLocally();
        }

        private void Update()
        {
            // A cloud call can stall on a flaky mobile connection. Without a deadline the
            // Create/Join/Start buttons would stay disabled on "Connecting…" forever.
            if (State == NetState.SigningIn || State == NetState.Starting)
            {
                transientTimer += Time.unscaledDeltaTime;
                if (transientTimer > 25f)
                {
                    attemptId++;
                    string what = State == NetState.SigningIn ? "Connection timed out. Try again." : "Starting the room timed out. Try again.";
                    Fail(what);
                }
                return;
            }
            transientTimer = 0f;
            if (session == null || State != NetState.InLobby) return;
            refreshTimer -= Time.deltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 1f;
                RefreshRoster();
            }
        }

        private static string GetPlayerProperty(IReadOnlyPlayer player, string key, string fallback)
        {
            if (player.Properties != null && player.Properties.TryGetValue(key, out PlayerProperty property) && property.Value != null)
                return property.Value;
            return fallback;
        }

        private string GetSessionProperty(string key)
        {
            if (session != null && session.Properties != null && session.Properties.TryGetValue(key, out SessionProperty property))
                return property.Value;
            return null;
        }

        private static bool IsHunterPreference(string value)
        {
            return value == "hunter" || (!string.IsNullOrEmpty(value) && value.StartsWith("hunter:", System.StringComparison.Ordinal));
        }

        private static long HunterPreferenceTime(string value)
        {
            if (value == "hunter") return 0L;
            if (!string.IsNullOrEmpty(value) && value.StartsWith("hunter:", System.StringComparison.Ordinal)
                && long.TryParse(value.Substring("hunter:".Length), out long claimTime))
                return claimTime;
            return long.MaxValue;
        }

        private static string EncodePreference(bool wantsHunter)
        {
            if (!wantsHunter) return "hider";
            return "hunter:" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private void RefreshRoster()
        {
            if (session == null) return;
            string levelValue = GetSessionProperty(SessionLevelKey);
            if (int.TryParse(levelValue, out int hostLevel)) HostLevelId = hostLevel;
            List<IReadOnlyPlayer> ordered = new List<IReadOnlyPlayer>(session.Players);
            ordered.Sort((a, b) => a.Joined.CompareTo(b.Joined));
            players.Clear();
            System.Text.StringBuilder signature = new System.Text.StringBuilder();
            for (int i = 0; i < ordered.Count; i++)
            {
                IReadOnlyPlayer p = ordered[i];
                string shortId = string.IsNullOrEmpty(p.Id) || p.Id.Length < 4 ? "player" : p.Id.Substring(0, 4);
                int playerLevel = 0;
                int.TryParse(GetPlayerProperty(p, PlayerLevelKey, "0"), out playerLevel);
                string preference = GetPlayerProperty(p, WantKey, "hider");
                LobbyPlayer lp = new LobbyPlayer
                {
                    Id = p.Id,
                    Name = GetPlayerProperty(p, NameKey, p.Id == PlayerId ? LocalName : "player " + shortId),
                    IsHost = p.Id == session.Host,
                    IsHunter = p.Id == hunterPlayerId,
                    WantsHunter = IsHunterPreference(preference),
                    Ready = GetPlayerProperty(p, ReadyKey, "0") == "1",
                    Level = playerLevel
                };
                players.Add(lp);
                signature.Append(lp.Id).Append('|').Append(lp.Name).Append('|').Append(lp.IsHost).Append('|')
                    .Append(lp.IsHunter).Append('|').Append(lp.WantsHunter).Append('|').Append(lp.Ready).Append('|').Append(lp.Level).Append(';');
            }
            // Resolve roles deterministically on every peer: the host's override player
            // property wins; otherwise the earliest volunteer becomes hunter.

            string overrideId = "";
            string firstVolunteer = "";
            long firstVolunteerTime = long.MaxValue;
            for (int i = 0; i < ordered.Count; i++)
            {
                IReadOnlyPlayer p = ordered[i];
                if (p.Id == session.Host) overrideId = GetPlayerProperty(p, HunterOverrideKey, "");
                string preference = GetPlayerProperty(p, WantKey, "hider");
                if (!IsHunterPreference(preference)) continue;
                long preferenceTime = HunterPreferenceTime(preference);
                if (preferenceTime < firstVolunteerTime)
                {
                    firstVolunteerTime = preferenceTime;
                    firstVolunteer = p.Id;
                }
            }
            bool overrideExists = false;
            if (!string.IsNullOrEmpty(overrideId))
            {
                for (int i = 0; i < players.Count; i++) overrideExists |= players[i].Id == overrideId;
            }
            hunterPlayerId = overrideExists ? overrideId : firstVolunteer;
            for (int i = 0; i < players.Count; i++) players[i].IsHunter = players[i].Id == hunterPlayerId;

            if (!overrideExists && !string.IsNullOrEmpty(firstVolunteer) && firstVolunteer != PlayerId)
            {
                for (int i = 0; i < ordered.Count; i++)
                {
                    if (ordered[i].Id != PlayerId) continue;
                    string localPreference = GetPlayerProperty(ordered[i], WantKey, "hider");
                    if (IsHunterPreference(localPreference) && autoRevertedPreferenceValue != localPreference)
                    {
                        autoRevertedPreferenceValue = localPreference;
                        SetPreference(false);
                    }
                    break;
                }
            }

            signature.Append(HostLevelId).Append('/').Append(hunterPlayerId);
            string sig = signature.ToString();
            if (sig != rosterSignature)
            {
                rosterSignature = sig;
                OnLobbyChanged?.Invoke();
            }
        }

        public async void OverrideHunter(string pid)
        {
            if (!IsHost) return;
            await SaveLocalProperty(HunterOverrideKey, pid ?? "");
        }

        public async void ClearHunterOverride()
        {
            if (!IsHost) return;
            await SaveLocalProperty(HunterOverrideKey, "");
        }

        public async void SetPreference(bool wantsHunter)
        {
            await SaveLocalProperty(WantKey, EncodePreference(wantsHunter));
        }

        public async void SetReady(bool ready)
        {
            await SaveLocalProperty(ReadyKey, ready ? "1" : "0");
        }

        private Task SaveLocalProperty(string key, string value)
        {
            pendingPlayerProperties.Enqueue(new KeyValuePair<string, string>(key, value));
            if (!savingPlayerData) _ = DrainPlayerProperties();
            return Task.CompletedTask;
        }

        private async Task DrainPlayerProperties()
        {
            savingPlayerData = true;
            try
            {
                while (pendingPlayerProperties.Count > 0)
                {
                    ISession active = session;
                    if (active == null)
                    {
                        pendingPlayerProperties.Clear();
                        break;
                    }
                    KeyValuePair<string, string> item = pendingPlayerProperties.Dequeue();
                    try
                    {
                        active.CurrentPlayer.SetProperty(item.Key, new PlayerProperty(item.Value, VisibilityPropertyOptions.Member));
                        await active.SaveCurrentPlayerDataAsync();
                        RefreshRoster();
                    }
                    catch (System.Exception e)
                    {
                        Fail("player update failed: " + e.Message);
                    }
                }
            }
            finally
            {
                savingPlayerData = false;
            }
        }

        /// <summary>Host locks the room and starts the Relay-backed network for everyone.</summary>
        public async void StartMatch()
        {
            if (!IsHost || session == null) return;
            RefreshRoster();
            if (PlayerCount < 2) { Fail("need at least 2 players"); return; }
            if (string.IsNullOrEmpty(hunterPlayerId)) { Fail("choose a hunter first"); return; }
            for (int i = 0; i < players.Count; i++)
            {
                if (!players[i].Ready)
                {
                    Fail("everyone needs to ready up");
                    return;
                }
                if (players[i].Level != HostLevelId)
                {
                    Fail("everyone needs the same map");
                    return;
                }
            }
            try
            {
                transientTimer = 0f;
                State = NetState.Starting;
                EnsureNetworkManager();
                IHostSession host = session.AsHost();
                host.IsLocked = true;
                await host.SavePropertiesAsync();
                // Delayed Relay startup: clients join automatically when the host-written
                // network metadata appears in the session properties.
                await host.Network.StartRelayNetworkAsync(RelayNetworkOptions.Default);
            }
            catch (System.Exception e)
            {
                Fail("start failed: " + e.Message);
            }
        }

        private void HandleNetworkStateChanged(NetworkState networkState)
        {
            if (networkState == NetworkState.Started)
            {
                State = NetState.Playing;
                StatusLine = "connected";
                EnsureNetworkManager();
                GameManager game = FindAnyObjectByType<GameManager>();
                if (game != null)
                {
                    MultiplayerGameMode mode = game.EnableMultiplayer();
                    if (session != null && session.IsHost)
                        mode.HostSpawnNetworkObjects(AvatarPrefab, RoundPrefab);
                }
                OnNetworkStarted?.Invoke();
            }
            else if (networkState == NetworkState.Stopped && State == NetState.Playing)
            {
                EndSessionLocally();
            }
        }

        private void EnsureNetworkManager()
        {
            if (NetworkManager.Singleton != null) return;
            EnsureNetworkPrefabs();
            var go = new GameObject("NetworkManager");
            DontDestroyOnLoad(go);
            NetworkManager manager = go.AddComponent<NetworkManager>();
            if (manager.NetworkConfig == null) manager.NetworkConfig = new NetworkConfig();
            Unity.Netcode.Transports.UTP.UnityTransport transport = go.AddComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
            manager.NetworkConfig.NetworkTransport = transport;
            RegisterPrefabs(manager);
        }

        public static void EnsureNetworkPrefabs()
        {
            if (AvatarPrefab == null)
                AvatarPrefab = Resources.Load<GameObject>("NetworkPrefabs/PlayerAvatar");
            if (RoundPrefab == null)
                RoundPrefab = Resources.Load<GameObject>("NetworkPrefabs/RoundState");
        }

        private void RegisterPrefabs(NetworkManager nm)
        {
            if (AvatarPrefab != null) nm.AddNetworkPrefab(AvatarPrefab);
            if (RoundPrefab != null) nm.AddNetworkPrefab(RoundPrefab);
        }

        public async void Leave()
        {
            try
            {
                if (session != null)
                {
                    if (session.IsHost) await session.AsHost().DeleteAsync();
                    else await session.LeaveAsync();
                }
            }
            catch (System.Exception) { }
            EndSessionLocally();
        }

        private void EndSessionLocally()
        {
            if (session == null && State == NetState.Offline && pendingPlayerProperties.Count == 0)
            {
                // Already torn down (for example Deleted fired while Leave was awaiting the host call).
                return;
            }
            UnsubscribeSession();
            session = null;
            pendingPlayerProperties.Clear();
            State = NetState.Offline;
            players.Clear();
            rosterSignature = "";
            autoRevertedPreferenceValue = "";
            hunterPlayerId = "";
            JoinCode = "";
            GameManager game = FindAnyObjectByType<GameManager>();
            if (game != null) game.DisableMultiplayer();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
                NetworkManager.Singleton.Shutdown();
            OnSessionEnded?.Invoke();
        }

        private void Fail(string message)
        {
            StatusLine = message;
            State = session != null ? NetState.InLobby : NetState.Offline;
            OnError?.Invoke(message);
        }
    }
}
