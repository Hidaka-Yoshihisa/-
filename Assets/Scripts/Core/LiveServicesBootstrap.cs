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

        public int wolfPelts;
        public int trainMight;
        public int trainVitality;
        public int trainAgility;
        public int trainMikiri;
        public int trainSpirit;
        public int trainGreed;

        public int selectedStyle;
        public int selectedOutfit;
        public int selectedHoodColor;
        public int selectedAccessory;

        public int unlockedStyleMask = 1;
        public int unlockedOutfitMask = (1 << 0) | (1 << 3);
        public int unlockedAccessoryMask = (1 << 0) | (1 << 1);

        public void EnsureDefaults()
        {
            if (bestLevel < 1) bestLevel = 1;
            unlockedStyleMask |= (1 << (int)StyleId.Apprentice);
            unlockedOutfitMask |= (1 << (int)OutfitId.ClassicRed) | (1 << (int)OutfitId.BattleMaid);
            unlockedAccessoryMask |= (1 << (int)AccessoryId.WickerBasket) | (1 << (int)AccessoryId.TwinRibbons);

            if (!IsStyleUnlocked((StyleId)selectedStyle)) selectedStyle = (int)StyleId.Apprentice;
            if (!IsOutfitUnlocked((OutfitId)selectedOutfit)) selectedOutfit = (int)OutfitId.ClassicRed;
            if (!IsAccessoryUnlocked((AccessoryId)selectedAccessory)) selectedAccessory = (int)AccessoryId.WickerBasket;
            if (selectedHoodColor < 0 || selectedHoodColor >= MetaProgressionDatabase.AllHoodColors.Length)
            {
                selectedHoodColor = (int)HoodColorId.Crimson;
            }
        }

        public int GetTrainingLevel(TrainingKind kind)
        {
            switch (kind)
            {
                case TrainingKind.IronFist: return Mathf.Clamp(trainMight, 0, MetaProgressionDatabase.MaxTrainingLevel);
                case TrainingKind.GrannysStew: return Mathf.Clamp(trainVitality, 0, MetaProgressionDatabase.MaxTrainingLevel);
                case TrainingKind.WolfStep: return Mathf.Clamp(trainAgility, 0, MetaProgressionDatabase.MaxTrainingLevel);
                case TrainingKind.TribeInstinct: return Mathf.Clamp(trainMikiri, 0, MetaProgressionDatabase.MaxTrainingLevel);
                case TrainingKind.AwakenedBlood: return Mathf.Clamp(trainSpirit, 0, MetaProgressionDatabase.MaxTrainingLevel);
                case TrainingKind.HarvestBasket: return Mathf.Clamp(trainGreed, 0, MetaProgressionDatabase.MaxTrainingLevel);
                default: return 0;
            }
        }

        public void SetTrainingLevel(TrainingKind kind, int value)
        {
            int v = Mathf.Clamp(value, 0, MetaProgressionDatabase.MaxTrainingLevel);
            switch (kind)
            {
                case TrainingKind.IronFist: trainMight = v; break;
                case TrainingKind.GrannysStew: trainVitality = v; break;
                case TrainingKind.WolfStep: trainAgility = v; break;
                case TrainingKind.TribeInstinct: trainMikiri = v; break;
                case TrainingKind.AwakenedBlood: trainSpirit = v; break;
                case TrainingKind.HarvestBasket: trainGreed = v; break;
            }
        }

        public bool IsStyleUnlocked(StyleId id) => (unlockedStyleMask & (1 << (int)id)) != 0;
        public void UnlockStyle(StyleId id) => unlockedStyleMask |= (1 << (int)id);

        public bool IsOutfitUnlocked(OutfitId id) => (unlockedOutfitMask & (1 << (int)id)) != 0;
        public void UnlockOutfit(OutfitId id) => unlockedOutfitMask |= (1 << (int)id);

        public bool IsAccessoryUnlocked(AccessoryId id) => (unlockedAccessoryMask & (1 << (int)id)) != 0;
        public void UnlockAccessory(AccessoryId id) => unlockedAccessoryMask |= (1 << (int)id);

        public CosmeticLoadout GetLoadout()
        {
            return new CosmeticLoadout
            {
                Outfit = (OutfitId)Mathf.Clamp(selectedOutfit, 0, MetaProgressionDatabase.AllOutfits.Length - 1),
                HoodColor = (HoodColorId)Mathf.Clamp(selectedHoodColor, 0, MetaProgressionDatabase.AllHoodColors.Length - 1),
                Accessory = (AccessoryId)Mathf.Clamp(selectedAccessory, 0, MetaProgressionDatabase.AllAccessories.Length - 1)
            };
        }

        public void MergeFrom(RedHoodProgressData other)
        {
            if (other == null) return;
            bestKills = Mathf.Max(bestKills, other.bestKills);
            bestLevel = Mathf.Max(bestLevel, other.bestLevel);
            bestMikiri = Mathf.Max(bestMikiri, other.bestMikiri);
            totalClears = Mathf.Max(totalClears, other.totalClears);
            wolfPelts = Mathf.Max(wolfPelts, other.wolfPelts);
            trainMight = Mathf.Max(trainMight, other.trainMight);
            trainVitality = Mathf.Max(trainVitality, other.trainVitality);
            trainAgility = Mathf.Max(trainAgility, other.trainAgility);
            trainMikiri = Mathf.Max(trainMikiri, other.trainMikiri);
            trainSpirit = Mathf.Max(trainSpirit, other.trainSpirit);
            trainGreed = Mathf.Max(trainGreed, other.trainGreed);
            unlockedStyleMask |= other.unlockedStyleMask;
            unlockedOutfitMask |= other.unlockedOutfitMask;
            unlockedAccessoryMask |= other.unlockedAccessoryMask;
            EnsureDefaults();
        }
    }

    /// <summary>
    /// Integrates the project's pre-wired PlayerAuthentication, PlayerSave, and LiveOps
    /// with Leaderboards and local fallback. Degrades gracefully when offline or unprovisioned.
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
        public string LastRankText { get; private set; } = "Rank: unavailable";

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

        public bool TryPurchaseTraining(TrainingKind kind)
        {
            Progress.EnsureDefaults();
            int curLv = Progress.GetTrainingLevel(kind);
            if (curLv >= MetaProgressionDatabase.MaxTrainingLevel) return false;
            int cost = MetaProgressionDatabase.GetTrainingCost(curLv);
            if (Progress.wolfPelts < cost) return false;

            Progress.wolfPelts -= cost;
            Progress.SetTrainingLevel(kind, curLv + 1);
            CommitProgressChange();
            return true;
        }

        public bool TrySelectOrUnlockStyle(StyleId style)
        {
            Progress.EnsureDefaults();
            if (!Progress.IsStyleUnlocked(style))
            {
                int cost = MetaProgressionDatabase.GetStyle(style).UnlockCost;
                if (Progress.wolfPelts < cost) return false;
                Progress.wolfPelts -= cost;
                Progress.UnlockStyle(style);
            }

            Progress.selectedStyle = (int)style;
            CommitProgressChange();
            return true;
        }

        public bool TrySelectOrUnlockOutfit(OutfitId outfit)
        {
            Progress.EnsureDefaults();
            if (!Progress.IsOutfitUnlocked(outfit))
            {
                int cost = MetaProgressionDatabase.GetOutfit(outfit).UnlockCost;
                if (Progress.wolfPelts < cost) return false;
                Progress.wolfPelts -= cost;
                Progress.UnlockOutfit(outfit);
            }

            Progress.selectedOutfit = (int)outfit;
            CommitProgressChange();
            return true;
        }

        public void SelectHoodColor(HoodColorId color)
        {
            Progress.EnsureDefaults();
            Progress.selectedHoodColor = (int)color;
            CommitProgressChange();
        }

        public bool TrySelectOrUnlockAccessory(AccessoryId accessory)
        {
            Progress.EnsureDefaults();
            if (!Progress.IsAccessoryUnlocked(accessory))
            {
                int cost = MetaProgressionDatabase.GetAccessory(accessory).UnlockCost;
                if (Progress.wolfPelts < cost) return false;
                Progress.wolfPelts -= cost;
                Progress.UnlockAccessory(accessory);
            }

            Progress.selectedAccessory = (int)accessory;
            CommitProgressChange();
            return true;
        }

        public void GrantPelts(int amount)
        {
            if (amount <= 0) return;
            Progress.wolfPelts += amount;
            CommitProgressChange();
        }

        void CommitProgressChange()
        {
            SaveLocalFallback();
            ProgressChanged?.Invoke();
            if (IdentityReady && LiveOpsEnabled)
            {
                _ = PlayerSave.SaveAsync(Progress);
            }
        }

        public async Task RecordRunEndAsync(int kills, int level, int mikiri, bool won, int peltsEarned)
        {
            Progress.EnsureDefaults();
            bool dirty = false;
            if (kills > Progress.bestKills) { Progress.bestKills = kills; dirty = true; }
            if (level > Progress.bestLevel) { Progress.bestLevel = level; dirty = true; }
            if (mikiri > Progress.bestMikiri) { Progress.bestMikiri = mikiri; dirty = true; }
            if (won) { Progress.totalClears++; dirty = true; }
            if (peltsEarned > 0) { Progress.wolfPelts += peltsEarned; dirty = true; }

            SaveLocalFallback();
            ProgressChanged?.Invoke();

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
