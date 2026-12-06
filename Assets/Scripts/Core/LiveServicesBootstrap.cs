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
        public int bestScore;
        public int bestKills;
        public int bestLevel = 1;
        public int bestMikiri;
        public float bestClearSeconds;
        public int totalClears;
        public int hardClears;
        public int selectedDifficulty;

        public void EnsureDefaults()
        {
            if (bestLevel < 1) bestLevel = 1;
            if (!IsDifficultyUnlocked((DifficultyMode)selectedDifficulty))
            {
                selectedDifficulty = (int)DifficultyMode.Normal;
            }
        }

        public bool IsDifficultyUnlocked(DifficultyMode mode)
        {
            if (mode == DifficultyMode.Normal) return true;
            return totalClears >= 1 || hardClears >= 1;
        }

        public DifficultyMode GetSelectedDifficulty()
        {
            EnsureDefaults();
            return (DifficultyMode)Mathf.Clamp(selectedDifficulty, 0, MetaProgressionDatabase.AllDifficulties.Length - 1);
        }

        public void MergeFrom(RedHoodProgressData other)
        {
            if (other == null) return;
            bestScore = Mathf.Max(bestScore, other.bestScore);
            bestKills = Mathf.Max(bestKills, other.bestKills);
            bestLevel = Mathf.Max(bestLevel, other.bestLevel);
            bestMikiri = Mathf.Max(bestMikiri, other.bestMikiri);
            totalClears = Mathf.Max(totalClears, other.totalClears);
            hardClears = Mathf.Max(hardClears, other.hardClears);
            if (other.bestClearSeconds > 0.1f && (bestClearSeconds <= 0.1f || other.bestClearSeconds < bestClearSeconds))
            {
                bestClearSeconds = other.bestClearSeconds;
            }
            EnsureDefaults();
        }
    }

    /// <summary>
    /// Persists arcade high scores, clear records, and difficulty unlocks locally and via Cloud Save + Leaderboards.
    /// </summary>
    public class LiveServicesBootstrap : MonoBehaviour
    {
        public const string LeaderboardId = "redhood_kills";
        private const string ProgressPrefsKey = "rh_progress_v2";
        public static LiveServicesBootstrap Instance { get; private set; }

        public bool LiveOpsEnabled { get; private set; } = true;
        public bool IdentityReady { get; private set; }
        public string PlayerId { get; private set; } = "";
        public RedHoodProgressData Progress { get; private set; } = new RedHoodProgressData();
        public string LastRankText { get; private set; } = "順位: 取得不可";

        public event Action ProgressChanged;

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
            LoadLocalFallback();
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
                var remote = await PlayerSave.LoadAsync(new RedHoodProgressData());
                if (remote != null)
                {
                    Progress.MergeFrom(remote);
                    SaveLocalFallback();
                }
            }
            else
            {
                LoadLocalFallback();
            }

            ProgressChanged?.Invoke();
        }

        public bool TrySelectDifficulty(DifficultyMode mode)
        {
            Progress.EnsureDefaults();
            if (!Progress.IsDifficultyUnlocked(mode)) return false;
            Progress.selectedDifficulty = (int)mode;
            SaveLocalFallback();
            ProgressChanged?.Invoke();
            if (IdentityReady && LiveOpsEnabled)
            {
                _ = PlayerSave.SaveAsync(Progress);
            }
            return true;
        }

        public async Task RecordRunEndAsync(int score, int kills, int level, int mikiri, float elapsedSeconds, bool won, DifficultyMode mode)
        {
            Progress.EnsureDefaults();
            bool dirty = false;
            if (score > Progress.bestScore) { Progress.bestScore = score; dirty = true; }
            if (kills > Progress.bestKills) { Progress.bestKills = kills; dirty = true; }
            if (level > Progress.bestLevel) { Progress.bestLevel = level; dirty = true; }
            if (mikiri > Progress.bestMikiri) { Progress.bestMikiri = mikiri; dirty = true; }
            if (won)
            {
                Progress.totalClears++;
                if (mode == DifficultyMode.CrimsonMoonHard) Progress.hardClears++;
                if (elapsedSeconds > 1f && (Progress.bestClearSeconds <= 0.1f || elapsedSeconds < Progress.bestClearSeconds))
                {
                    Progress.bestClearSeconds = elapsedSeconds;
                }
                dirty = true;
            }

            SaveLocalFallback();
            ProgressChanged?.Invoke();

            await RefreshKillSwitchAsync();
            if (!IdentityReady || !LiveOpsEnabled)
            {
                LastRankText = "オンライン順位: オフライン";
                return;
            }

            if (dirty)
            {
                await PlayerSave.SaveAsync(Progress);
            }

            try
            {
                var entry = await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, score);
                LastRankText = entry != null ? $"オンライン順位: #{entry.Rank + 1}" : "オンライン順位: 取得不可";
            }
            catch (Exception)
            {
                LastRankText = "オンライン順位: 取得不可";
            }
        }

        public void LoadLocalFallback()
        {
            string json = PlayerPrefs.GetString(ProgressPrefsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    Progress = JsonUtility.FromJson<RedHoodProgressData>(json) ?? new RedHoodProgressData();
                }
                catch (Exception)
                {
                    Progress = new RedHoodProgressData();
                }
            }
            else
            {
                Progress = new RedHoodProgressData
                {
                    bestKills = PlayerPrefs.GetInt("rh_bestKills", 0),
                    bestLevel = PlayerPrefs.GetInt("rh_bestLevel", 1),
                    bestMikiri = PlayerPrefs.GetInt("rh_bestMikiri", 0),
                    totalClears = PlayerPrefs.GetInt("rh_totalClears", 0)
                };
            }
            Progress.EnsureDefaults();
        }

        void SaveLocalFallback()
        {
            PlayerPrefs.SetString(ProgressPrefsKey, JsonUtility.ToJson(Progress));
            PlayerPrefs.SetInt("rh_bestKills", Progress.bestKills);
            PlayerPrefs.SetInt("rh_bestLevel", Progress.bestLevel);
            PlayerPrefs.SetInt("rh_bestMikiri", Progress.bestMikiri);
            PlayerPrefs.SetInt("rh_totalClears", Progress.totalClears);
            PlayerPrefs.Save();
        }
    }
}
