using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RedHoodSurvivor
{
    public enum UpgradeKind
    {
        WeaponPunch,
        WeaponHoodSweep,
        WeaponBaguette,
        PassiveMight,
        PassiveAgility,
        PassiveMikiri,
        PassiveSpirit
    }

    public sealed class UpgradeOption
    {
        public UpgradeKind Kind;
        public string Title;
        public string Subtitle;
        public Color Accent;
        public int NextLevel;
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
        public float MidBossSpawnSeconds = 75f;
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

        public float HitStopRemaining { get; private set; }

        public event Action<RunState> StateChanged;
        public event Action<int> LevelUpTriggered;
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

        public void StartRun()
        {
            if (State != RunState.Title) return;
            ResetCounters();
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
            CurrentXp += amount;
            while (CurrentXp >= NextLevelXp)
            {
                CurrentXp -= NextLevelXp;
                Level++;
                NextLevelXp = XpBaseRequirement + (Level - 1) * XpGrowthPerLevel;
                BuildUpgradeChoices();
                SetState(RunState.LevelUp);
                LevelUpTriggered?.Invoke(Level);
                break;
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
            if (State == RunState.Playing || State == RunState.LevelUp || State == RunState.Paused)
            {
                SetState(RunState.Won);
            }
        }

        public void Lose()
        {
            if (State == RunState.Playing || State == RunState.LevelUp || State == RunState.Paused)
            {
                SetState(RunState.Lost);
            }
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
            if (State == RunState.Paused || State == RunState.LevelUp || State == RunState.Won || State == RunState.Lost)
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

            var pool = new List<UpgradeOption>
            {
                new UpgradeOption
                {
                    Kind = UpgradeKind.WeaponPunch,
                    Title = "HUNDRED FISTS",
                    Subtitle = combat != null && combat.PunchLevel > 0 ? "Punch speed & impact UP" : "Unlock rapid punch rush",
                    Accent = Palette.RedHoodPrimary,
                    NextLevel = (combat != null ? combat.PunchLevel : 0) + 1
                },
                new UpgradeOption
                {
                    Kind = UpgradeKind.WeaponHoodSweep,
                    Title = "CRIMSON HOOD WHIP",
                    Subtitle = combat != null && combat.HoodLevel > 0 ? "Wider arc & knockback UP" : "Unlock 360 hood sweep",
                    Accent = Palette.AccentDanger,
                    NextLevel = (combat != null ? combat.HoodLevel : 0) + 1
                },
                new UpgradeOption
                {
                    Kind = UpgradeKind.WeaponBaguette,
                    Title = "IRON BAGUETTE",
                    Subtitle = combat != null && combat.BaguetteLevel > 0 ? "Heavier cleave & force UP" : "Unlock giant bread slash",
                    Accent = Palette.AccentBread,
                    NextLevel = (combat != null ? combat.BaguetteLevel : 0) + 1
                },
                new UpgradeOption
                {
                    Kind = UpgradeKind.PassiveMight,
                    Title = "WARRIOR MIGHT",
                    Subtitle = "All attack damage +20%",
                    Accent = Palette.AccentAura,
                    NextLevel = (combat != null ? combat.MightLevel : 0) + 1
                },
                new UpgradeOption
                {
                    Kind = UpgradeKind.PassiveAgility,
                    Title = "FOREST SPRINT",
                    Subtitle = "Move speed +12%",
                    Accent = Palette.AccentHeal,
                    NextLevel = (combat != null ? combat.AgilityLevel : 0) + 1
                },
                new UpgradeOption
                {
                    Kind = UpgradeKind.PassiveMikiri,
                    Title = "MIKIRI INSTINCT",
                    Subtitle = "Graze radius +20% & counter DMG +35%",
                    Accent = Palette.AccentMikiri,
                    NextLevel = (combat != null ? combat.MikiriLevel : 0) + 1
                },
                new UpgradeOption
                {
                    Kind = UpgradeKind.PassiveSpirit,
                    Title = "BATTLE SPIRIT",
                    Subtitle = "Spirit gain +25% & Awakening +2s",
                    Accent = Palette.AccentXP,
                    NextLevel = (combat != null ? combat.SpiritLevel : 0) + 1
                }
            };

            // Shuffle and take 3
            for (int i = pool.Count - 1; i > 0; i--)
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
