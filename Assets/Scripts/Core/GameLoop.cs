using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RedHoodSurvivor
{
    public sealed class UpgradeOption
    {
        public UpgradeKind Kind;
        public string Title;
        public string Subtitle;
        public string SynergyHint;
        public bool IsSynergyMatch;
        public Color Accent;
        public int NextLevel;
    }

    public sealed class ChestRewardResult
    {
        public bool IsEvolution;
        public string Heading;
        public string Title;
        public string RecipeLine;
        public string Description;
        public Color Accent;
    }

    /// <summary>
    /// Single owner of the active run state, progression numbers, timers, and TimeScale.
    /// Other floors (UI shell, feel, audio, live services) subscribe to StateChanged.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Run Targets (Live-Tunable)")]
        public float TargetRunSeconds = 180f;
        public float MidBossSpawnSeconds = 45f;
        public float XpBaseRequirement = 24f;
        public float XpGrowthPerLevel = 12f;

        public RunState State { get; private set; } = RunState.Title;
        public float ElapsedSeconds { get; private set; }
        public int Level { get; private set; } = 1;
        public float CurrentXp { get; private set; }
        public float NextLevelXp { get; private set; }
        public int KillCount { get; private set; }
        public int MikiriCount { get; private set; }
        public float SpiritGauge { get; private set; } // 0..100
        public bool IsAwakened { get; private set; }
        public float AwakeningTimeRemaining { get; private set; }
        public float AwakeningDuration = 10f;
        public bool BossSpawned { get; private set; }
        public float BossHpRatio { get; private set; }
        public string ActiveBossName { get; private set; } = "";
        public ChestRewardResult LastChestReward { get; private set; }
        public int LastRunPeltsEarned { get; private set; }
        public MetaBonuses ActiveMetaBonuses { get; private set; } = MetaBonuses.Default;

        public float HitStopRemaining { get; private set; }

        private static bool _openHubOnLoad;
        private static bool _startPlayingOnLoad;

        public event Action<RunState> StateChanged;
        public event Action<int> LevelUpTriggered;
        public event Action<ChestRewardResult> ChestOpened;
        public event Action<float, float> XpChanged;
        public event Action<int, int> StatsChanged;
        public event Action<float, bool> SpiritChanged;
        public event Action<bool> AwakeningChanged;

        private readonly List<UpgradeOption> _currentChoices = new List<UpgradeOption>();
        public IReadOnlyList<UpgradeOption> CurrentChoices => _currentChoices;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResetCounters();
            Time.timeScale = 1f;
        }

        void Start()
        {
            if (_startPlayingOnLoad)
            {
                _startPlayingOnLoad = false;
                _openHubOnLoad = false;
                StartRun();
            }
            else if (_openHubOnLoad)
            {
                _openHubOnLoad = false;
                OpenHub();
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        void ResetCounters()
        {
            ElapsedSeconds = 0f;
            Level = 1;
            CurrentXp = 0f;
            NextLevelXp = XpBaseRequirement;
            KillCount = 0;
            MikiriCount = 0;
            SpiritGauge = 0f;
            IsAwakened = false;
            AwakeningTimeRemaining = 0f;
            BossSpawned = false;
            BossHpRatio = 0f;
            ActiveBossName = "";
            LastChestReward = null;
            HitStopRemaining = 0f;
        }

        void Update()
        {
            if (HitStopRemaining > 0f)
            {
                HitStopRemaining -= Time.unscaledDeltaTime;
                if (HitStopRemaining <= 0f)
                {
                    HitStopRemaining = 0f;
                    ApplyTimeScale();
                }
            }

            if (State != RunState.Playing) return;

            ElapsedSeconds += Time.deltaTime;

            if (IsAwakened)
            {
                AwakeningTimeRemaining -= Time.deltaTime;
                SpiritGauge = Mathf.Max(0f, (AwakeningTimeRemaining / AwakeningDuration) * 100f);
                SpiritChanged?.Invoke(SpiritGauge, true);
                if (AwakeningTimeRemaining <= 0f)
                {
                    IsAwakened = false;
                    AwakeningTimeRemaining = 0f;
                    SpiritGauge = 0f;
                    AwakeningChanged?.Invoke(false);
                    SpiritChanged?.Invoke(0f, false);
                }
            }
        }

        public void RequestHitStop(float unscaledDuration)
        {
            if (State != RunState.Playing) return;
            HitStopRemaining = Mathf.Max(HitStopRemaining, unscaledDuration);
            Time.timeScale = 0.05f;
        }

        public void OpenHub()
        {
            if (State != RunState.Title) return;
            SetState(RunState.Hub);
        }

        public void StartRun()
        {
            if (State != RunState.Title && State != RunState.Hub) return;

            ActiveMetaBonuses = LiveServicesBootstrap.Instance != null
                ? MetaProgressionDatabase.ComputeBonuses(LiveServicesBootstrap.Instance.Progress)
                : MetaBonuses.Default;

            ResetCounters();
            SpiritGauge = Mathf.Clamp(ActiveMetaBonuses.StartingSpirit, 0f, 95f);

            var player = FindAnyObjectByType<RedHoodController>();
            if (player != null)
            {
                player.ApplyMetaBonuses(ActiveMetaBonuses);
                player.transform.rotation = Quaternion.identity;
            }
            var combat = FindAnyObjectByType<AutoAttackController>();
            if (combat != null)
            {
                combat.ApplyMetaLoadout(ActiveMetaBonuses);
            }

            SetState(RunState.Playing);
            XpChanged?.Invoke(CurrentXp, NextLevelXp);
            StatsChanged?.Invoke(KillCount, MikiriCount);
            SpiritChanged?.Invoke(SpiritGauge, IsAwakened);
        }

        public void TogglePause()
        {
            if (State == RunState.Playing)
            {
                SetState(RunState.Paused);
            }
            else if (State == RunState.Paused)
            {
                SetState(RunState.Playing);
            }
        }

        public void AddXp(float amount)
        {
            if (State != RunState.Playing) return;
            CurrentXp += amount * ActiveMetaBonuses.XpGainMult;
            while (CurrentXp >= NextLevelXp)
            {
                CurrentXp -= NextLevelXp;
                Level++;
                NextLevelXp = XpBaseRequirement + (Level - 1) * XpGrowthPerLevel;
                BuildUpgradeChoices();
                if (_currentChoices.Count > 0)
                {
                    SetState(RunState.LevelUp);
                    LevelUpTriggered?.Invoke(Level);
                    break;
                }
                else
                {
                    // All equipped slots maxed: bonus heal & spirit
                    var player = FindAnyObjectByType<RedHoodController>();
                    if (player != null) player.Heal(15f);
                    AddSpirit(20f);
                }
            }
            XpChanged?.Invoke(CurrentXp, NextLevelXp);
        }

        public void ForceLevelUpForTest()
        {
            if (State != RunState.Playing) return;
            CurrentXp = 0f;
            Level++;
            NextLevelXp = XpBaseRequirement + (Level - 1) * XpGrowthPerLevel;
            BuildUpgradeChoices();
            SetState(RunState.LevelUp);
            LevelUpTriggered?.Invoke(Level);
            XpChanged?.Invoke(CurrentXp, NextLevelXp);
        }

        public void ApplyUpgradeChoice(int index)
        {
            if (State != RunState.LevelUp) return;
            if (index < 0 || index >= _currentChoices.Count) return;

            var choice = _currentChoices[index];
            var combat = FindAnyObjectByType<AutoAttackController>();
            if (combat != null)
            {
                combat.ApplyUpgrade(choice.Kind);
            }

            SetState(RunState.Playing);
        }

        public void OpenGrannyChest()
        {
            if (State != RunState.Playing) return;

            var combat = FindAnyObjectByType<AutoAttackController>();
            var player = FindAnyObjectByType<RedHoodController>();

            if (combat != null && combat.TryEvolveWeapon(out UpgradeKind evolvedWeapon))
            {
                var meta = WeaponDatabase.Get(evolvedWeapon);
                var partner = WeaponDatabase.Get(meta.SynergyPartner);
                LastChestReward = new ChestRewardResult
                {
                    IsEvolution = true,
                    Heading = "WEAPON EVOLUTION!",
                    Title = meta.EvolvedName,
                    RecipeLine = $"{meta.Name} (LV {WeaponDatabase.MaxWeaponLevel})  +  {partner.Name}",
                    Description = meta.EvolvedDesc,
                    Accent = Palette.AccentEvoGold
                };
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayEvolutionFanfare();
            }
            else
            {
                UpgradeKind? bonus = FindBonusChestUpgrade(combat);
                if (bonus.HasValue && combat != null)
                {
                    combat.ApplyUpgrade(bonus.Value);
                    var meta = WeaponDatabase.Get(bonus.Value);
                    int lv = combat.GetLevel(bonus.Value);
                    LastChestReward = new ChestRewardResult
                    {
                        IsEvolution = false,
                        Heading = "GRANNY'S TREASURE!",
                        Title = $"{meta.Name} (LV {lv})",
                        RecipeLine = "BONUS UPGRADE  +  +30 HP & +30% KI",
                        Description = meta.Description,
                        Accent = Palette.AccentChest
                    };
                }
                else
                {
                    LastChestReward = new ChestRewardResult
                    {
                        IsEvolution = false,
                        Heading = "GRANNY'S TREASURE!",
                        Title = "BATTLE-TRIBE FEAST",
                        RecipeLine = "ALL GEAR MAXED  +  FULL HEAL & AWAKENING BOOST",
                        Description = "Granny's secret meal restores 50 HP and surges Battle Spirit!",
                        Accent = Palette.AccentHeal
                    };
                }

                if (player != null) player.Heal(30f);
                AddSpirit(30f);
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();
            }

            SetState(RunState.ChestReward);
            ChestOpened?.Invoke(LastChestReward);
        }

        public void CloseChestReward()
        {
            if (State != RunState.ChestReward) return;
            SetState(RunState.Playing);
        }

        UpgradeKind? FindBonusChestUpgrade(AutoAttackController combat)
        {
            if (combat == null) return null;
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                int lv = combat.GetLevel(w);
                if (lv > 0 && lv < WeaponDatabase.MaxWeaponLevel) return w;
            }
            foreach (var p in WeaponDatabase.AllPassives)
            {
                int lv = combat.GetLevel(p);
                if (lv > 0 && lv < WeaponDatabase.MaxPassiveLevel) return p;
            }
            return null;
        }

        public void RegisterKill(float spiritGain = 4f)
        {
            KillCount++;
            StatsChanged?.Invoke(KillCount, MikiriCount);
            AddSpirit(spiritGain);
        }

        public void RegisterMikiri(float spiritGain = 25f)
        {
            MikiriCount++;
            StatsChanged?.Invoke(KillCount, MikiriCount);
            AddSpirit(spiritGain);
        }

        public void AddSpirit(float amount)
        {
            if (State != RunState.Playing || IsAwakened) return;
            float spiritMult = 1f;
            var combat = FindAnyObjectByType<AutoAttackController>();
            if (combat != null) spiritMult = combat.SpiritGainMultiplier;

            SpiritGauge = Mathf.Clamp(SpiritGauge + amount * spiritMult, 0f, 100f);
            SpiritChanged?.Invoke(SpiritGauge, false);

            if (SpiritGauge >= 100f)
            {
                IsAwakened = true;
                AwakeningTimeRemaining = AwakeningDuration + (combat != null ? combat.AwakeningBonusSeconds : 0f);
                AwakeningChanged?.Invoke(true);
                SpiritChanged?.Invoke(100f, true);
            }
        }

        public void SetBossStatus(bool active, string bossName, float hpRatio)
        {
            BossSpawned = active;
            ActiveBossName = bossName ?? "";
            BossHpRatio = Mathf.Clamp01(hpRatio);
        }

        public void Win()
        {
            if (State == RunState.Playing || State == RunState.LevelUp || State == RunState.ChestReward || State == RunState.Paused)
            {
                LastRunPeltsEarned = MetaProgressionDatabase.CalculateRunPelts(KillCount, MikiriCount, Level, true, ActiveMetaBonuses.PeltGainMult);
                SetState(RunState.Won);
            }
        }

        public void Lose()
        {
            if (State == RunState.Playing || State == RunState.LevelUp || State == RunState.ChestReward || State == RunState.Paused)
            {
                LastRunPeltsEarned = MetaProgressionDatabase.CalculateRunPelts(KillCount, MikiriCount, Level, false, ActiveMetaBonuses.PeltGainMult);
                SetState(RunState.Lost);
            }
        }

        public void ReturnToHub()
        {
            _openHubOnLoad = true;
            _startPlayingOnLoad = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void PlayAgainImmediate()
        {
            _openHubOnLoad = false;
            _startPlayingOnLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void RestartRun()
        {
            PlayAgainImmediate();
        }

        void SetState(RunState next)
        {
            if (State == next) return;
            State = next;
            ApplyTimeScale();
            StateChanged?.Invoke(next);
        }

        void ApplyTimeScale()
        {
            if (State == RunState.Paused || State == RunState.LevelUp || State == RunState.ChestReward || State == RunState.Won || State == RunState.Lost)
            {
                Time.timeScale = 0f;
            }
            else if (HitStopRemaining > 0f)
            {
                Time.timeScale = 0.05f;
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        void BuildUpgradeChoices()
        {
            _currentChoices.Clear();
            var combat = FindAnyObjectByType<AutoAttackController>();
            int ownedWeapons = combat != null ? combat.GetOwnedWeaponCount() : 2;
            int ownedPassives = combat != null ? combat.GetOwnedPassiveCount() : 0;

            var pool = new List<UpgradeOption>();
            foreach (var meta in WeaponDatabase.AllMetas())
            {
                int lv = combat != null ? combat.GetLevel(meta.Kind) : 0;
                int max = meta.IsWeapon ? WeaponDatabase.MaxWeaponLevel : WeaponDatabase.MaxPassiveLevel;
                if (lv >= max) continue;
                if (lv == 0)
                {
                    if (meta.IsWeapon && ownedWeapons >= WeaponDatabase.MaxWeaponSlots) continue;
                    if (!meta.IsWeapon && ownedPassives >= WeaponDatabase.MaxPassiveSlots) continue;
                }

                var partner = WeaponDatabase.Get(meta.SynergyPartner);
                bool hasPartner = combat != null && combat.GetLevel(meta.SynergyPartner) > 0;
                string hint = hasPartner
                    ? $"SYNERGY! (+ {partner.Name})"
                    : $"EVO: + {partner.Name}";

                var opt = new UpgradeOption
                {
                    Kind = meta.Kind,
                    Title = meta.Name,
                    Subtitle = lv == 0 ? $"NEW! {meta.Description}" : meta.Description,
                    SynergyHint = hint,
                    IsSynergyMatch = hasPartner,
                    Accent = meta.Accent,
                    NextLevel = lv + 1
                };
                pool.Add(opt);
            }

            // Shuffle with slight bias toward synergy matches
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }
            pool.Sort((a, b) =>
            {
                int scoreA = a.IsSynergyMatch ? 1 : 0;
                int scoreB = b.IsSynergyMatch ? 1 : 0;
                return scoreB.CompareTo(scoreA);
            });

            // Re-mix top 5 so synergy items still vary
            int mixCap = Mathf.Min(5, pool.Count);
            for (int i = mixCap - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            for (int i = 0; i < 3 && i < pool.Count; i++)
            {
                _currentChoices.Add(pool[i]);
            }
        }
    }
}
