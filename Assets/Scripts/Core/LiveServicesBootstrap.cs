using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using UnityEngine;

namespace RedHoodSurvivor
{
    [Serializable]
    public class RedHoodProgressData
    {
        public int bestKills;
        public int bestLevel = 1;
        public int bestMikiri;
        public int totalClears;
    }

    /// <summary>
    /// Integrates the project's pre-wired PlayerAuthentication, PlayerSave, and LiveOps
    /// with Leaderboards and local fallback. Degrades gracefully when offline or unprovisioned.
    /// </summary>
    public class LiveServicesBootstrap : MonoBehaviour
    {
        public const string LeaderboardId = "redhood_kills";
        public static LiveServicesBootstrap Instance { get; private set; }

        public bool LiveOpsEnabled { get; private set; } = true;
        public bool IdentityReady { get; private set; }
        public string PlayerId { get; private set; } = "";
        public RedHoodProgressData Progress { get; private set; } = new RedHoodProgressData();
        public string LastRankText { get; private set; } = "Rank: unavailable";

        private float _refetchTimer;
        private const float RefetchIntervalSeconds = 45f;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        async void Start()
        {
            await RefreshStatusAndLoadAsync();
        }

        void Update()
        {
            _refetchTimer += Time.unscaledDeltaTime;
            if (_refetchTimer >= RefetchIntervalSeconds)
            {
                _refetchTimer = 0f;
                _ = RefreshKillSwitchAsync();
            }
        }

        async void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                await RefreshKillSwitchAsync();
            }
        }

        public async Task RefreshKillSwitchAsync()
        {
            LiveOpsEnabled = await LiveOps.IsEnabledAsync();
        }

        public async Task RefreshStatusAndLoadAsync()
        {
            bool signedIn = await PlayerAuthentication.SignedIn;
            IdentityReady = signedIn &&
                            UnityServices.State == ServicesInitializationState.Initialized &&
                            AuthenticationService.Instance.IsSignedIn &&
                            !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerId);

            PlayerId = IdentityReady ? AuthenticationService.Instance.PlayerId : "";
            await RefreshKillSwitchAsync();

            if (IdentityReady && LiveOpsEnabled)
            {
                Progress = await PlayerSave.LoadAsync(new RedHoodProgressData()) ?? new RedHoodProgressData();
            }
            else
            {
                LoadLocalFallback();
            }
        }

        public async Task RecordRunEndAsync(int kills, int level, int mikiri, bool won)
        {
            bool dirty = false;
            if (kills > Progress.bestKills) { Progress.bestKills = kills; dirty = true; }
            if (level > Progress.bestLevel) { Progress.bestLevel = level; dirty = true; }
            if (mikiri > Progress.bestMikiri) { Progress.bestMikiri = mikiri; dirty = true; }
            if (won) { Progress.totalClears++; dirty = true; }

            SaveLocalFallback();

            // Always check kill switch before Cloud Save & Leaderboards
            await RefreshKillSwitchAsync();
            if (!IdentityReady || !LiveOpsEnabled)
            {
                LastRankText = "Rank: offline";
                return;
            }

            if (dirty)
            {
                await PlayerSave.SaveAsync(Progress);
            }

            try
            {
                var entry = await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, kills);
                LastRankText = entry != null ? $"Rank: #{entry.Rank + 1}" : "Rank: unavailable";
            }
            catch (Exception)
            {
                // Expected if leaderboard resource is not yet deployed in UGS Deployment window
                LastRankText = "Rank: unavailable";
            }
        }

        void LoadLocalFallback()
        {
            Progress = new RedHoodProgressData
            {
                bestKills = PlayerPrefs.GetInt("rh_bestKills", 0),
                bestLevel = PlayerPrefs.GetInt("rh_bestLevel", 1),
                bestMikiri = PlayerPrefs.GetInt("rh_bestMikiri", 0),
                totalClears = PlayerPrefs.GetInt("rh_totalClears", 0)
            };
        }

        void SaveLocalFallback()
        {
            PlayerPrefs.SetInt("rh_bestKills", Progress.bestKills);
            PlayerPrefs.SetInt("rh_bestLevel", Progress.bestLevel);
            PlayerPrefs.SetInt("rh_bestMikiri", Progress.bestMikiri);
            PlayerPrefs.SetInt("rh_totalClears", Progress.totalClears);
            PlayerPrefs.Save();
        }
    }
}
