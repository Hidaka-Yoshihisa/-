using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// High-density wolf crowd manager supporting 230-310+ active enemies, pack swarm waves,
    /// Golden Treasure Wolf spawns, Mid-Bosses, Alpha Boss, and Crimson Moon Hard scaling.
    /// </summary>
    public class EnemyManager : MonoBehaviour
    {
        public static EnemyManager Instance { get; private set; }

        [Header("Crowd Tuning")]
        public int BaseMaxActiveWolves = 230;
        public float SpawnRadiusMin = 15.5f;
        public float SpawnRadiusMax = 25.0f;

        private ObjectPool<WolfEntity> _wolfPool;
        private readonly List<WolfEntity> _activeWolves = new List<WolfEntity>(340);
        public IReadOnlyList<WolfEntity> ActiveWolves => _activeWolves;

        private RedHoodController _player;
        private Light _mainLight;
        private float _spawnTimer;
        private float _packWaveTimer = 14f;
        private int _midBossStage;
        private int _treasureStage;
        private bool _alphaBossSpawned;
        private WolfEntity _activeBoss;
        private static readonly System.Comparison<WolfEntity> CompareWolfX =
            (a, b) => a.transform.position.x.CompareTo(b.transform.position.x);

        private static readonly float[] MidBossTimes = { 45f, 90f, 135f };
        private static readonly float[] MidBossHpScales = { 0.85f, 1.35f, 1.90f };
        private static readonly float[] TreasureWolfTimes = { 28f, 68f, 112f, 154f };

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _wolfPool = new ObjectPool<WolfEntity>(
                createFunc: () =>
                {
                    var go = new GameObject("Wolf");
                    go.transform.SetParent(transform, false);
                    return go.AddComponent<WolfEntity>();
                },
                actionOnGet: w => w.gameObject.SetActive(true),
                actionOnRelease: w => w.gameObject.SetActive(false),
                actionOnDestroy: w => { if (w != null) Destroy(w.gameObject); },
                collectionCheck: false,
                defaultCapacity: 96,
                maxSize: 360
            );
        }

        void Start()
        {
            _player = FindAnyObjectByType<RedHoodController>();
            foreach (var l in FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional) { _mainLight = l; break; }
            }
        }

        void Update()
        {
            var loop = GameLoop.Instance;
            if (loop == null || loop.State != RunState.Playing) return;
            if (_player == null) _player = FindAnyObjectByType<RedHoodController>();
            if (_player == null) return;

            var diff = MetaProgressionDatabase.GetDifficulty(loop.ActiveDifficulty);
            float elapsed = loop.ElapsedSeconds;
            float progress = Mathf.Clamp01(elapsed / Mathf.Max(1f, loop.TargetRunSeconds));
            UpdateDayToFullMoonLighting(progress, loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard);

            int maxWolves = Mathf.RoundToInt(BaseMaxActiveWolves * diff.MaxCrowdMult);
            float hpScale = (1f + progress * 1.65f) * diff.EnemyHpMult;

            // Continuous wave spawning (scales up into dense swarms!)
            float baseInterval = Mathf.Lerp(0.55f, 0.14f, progress) / diff.SpawnRateMult;
            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f && _activeWolves.Count < maxWolves)
            {
                _spawnTimer = baseInterval;
                int batch = progress > 0.65f ? 3 : (progress > 0.25f ? 2 : 1);
                if (loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard) batch++;

                for (int i = 0; i < batch && _activeWolves.Count < maxWolves; i++)
                {
                    WolfKind kind = PickWaveWolfKind(progress);
                    SpawnWolf(kind, hpScale, diff.EnemySpeedMult, diff.EnemyDamageMult);
                }
            }

            // Periodic coordinated SwarmPup pack ambush (6-10 pups rushing together from one flank!)
            _packWaveTimer -= Time.deltaTime;
            if (_packWaveTimer <= 0f && _activeWolves.Count + 6 <= maxWolves)
            {
                _packWaveTimer = Mathf.Lerp(16f, 9.5f, progress) / diff.SpawnRateMult;
                SpawnSwarmPack(progress, hpScale, diff);
            }

            // Golden Treasure Wolf milestones (guaranteed Chest drop!)
            if (_treasureStage < TreasureWolfTimes.Length && elapsed >= TreasureWolfTimes[_treasureStage])
            {
                _treasureStage++;
                SpawnWolf(WolfKind.GoldenTreasureWolf, hpScale * 1.15f, diff.EnemySpeedMult, diff.EnemyDamageMult);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.0f, "黄金の宝箱オオカミ出現！", Palette.AccentEvoGold, 1.3f);
                }
            }

            // Mid-boss (3 waves) & Alpha boss milestones
            if (_midBossStage < MidBossTimes.Length && elapsed >= MidBossTimes[_midBossStage])
            {
                float bossHp = MidBossHpScales[_midBossStage] * diff.EnemyHpMult;
                _midBossStage++;
                _activeBoss = SpawnWolf(WolfKind.GrannyMidBoss, bossHp, diff.EnemySpeedMult, diff.EnemyDamageMult);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.2f, "おばあちゃん変装オオカミ出現！", Palette.AccentDanger, 1.35f);
                }
            }

            if (!_alphaBossSpawned && elapsed >= loop.TargetRunSeconds)
            {
                _alphaBossSpawned = true;
                _activeBoss = SpawnWolf(WolfKind.AlphaBoss, 1.25f * diff.EnemyHpMult, diff.EnemySpeedMult, diff.EnemyDamageMult);
                if (FeelAndVfxManager.Instance != null)
                {
                    string bossMsg = loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard ? "紅月の大魔王ウルフ出現！" : "満月の大ボス出現！";
                    FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.4f, bossMsg, Palette.AccentAura, 1.5f);
                }
            }

            if (_activeBoss == null || _activeBoss.IsDead || (_alphaBossSpawned && _activeBoss.Kind != WolfKind.AlphaBoss))
            {
                _activeBoss = FindBestActiveBoss();
            }

            if (_activeBoss != null && !_activeBoss.IsDead)
            {
                string title = _activeBoss.Kind == WolfKind.AlphaBoss
                    ? (loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard ? "紅月の覇王・ビッグバッドウルフ" : "暴風のビッグ・バッド・ウルフ")
                    : "おばあちゃん変装オオカミ";
                loop.SetBossStatus(true, title, _activeBoss.CurrentHp / _activeBoss.MaxHp);
            }
            else
            {
                loop.SetBossStatus(false, "", 0f);
            }

            float dt = Time.deltaTime;
            for (int i = _activeWolves.Count - 1; i >= 0; i--)
            {
                if (i >= _activeWolves.Count) continue;
                var w = _activeWolves[i];
                if (w == null || w.IsDead) continue;
                w.TickWolf(dt, _player);
            }

            // 1D X-axis Sweep-and-Prune crowd separation (zero-GC, handles 300+ wolves across waves)
            int total = _activeWolves.Count;
            if (total > 1)
            {
                _activeWolves.Sort(CompareWolfX);
                float maxArenaR = (_player != null ? _player.ArenaRadius : 28.0f) - 0.3f;
                float maxArenaRSq = maxArenaR * maxArenaR;
                for (int i = 0; i < total; i++)
                {
                    var a = _activeWolves[i];
                    Vector3 posA = a.transform.position;
                    float maxPairD = (a.HitRadius + 1.85f) * 0.72f;
                    for (int j = i + 1; j < total && j < i + 16; j++)
                    {
                        var b = _activeWolves[j];
                        Vector3 posB = b.transform.position;
                        float dx = posB.x - posA.x;
                        if (dx > maxPairD) break;
                        float minD = (a.HitRadius + b.HitRadius) * 0.72f;
                        if (dx > minD) continue;

                        float dz = posB.z - posA.z;
                        float sq = dx * dx + dz * dz;
                        if (sq > 0.0001f && sq < minD * minD)
                        {
                            float d = Mathf.Sqrt(sq);
                            Vector3 push = new Vector3(-dx / d, 0f, -dz / d) * ((minD - d) * 0.45f);
                            posA += push;
                            posB -= push;
                            if (posA.sqrMagnitude > maxArenaRSq) posA = posA.normalized * maxArenaR;
                            if (posB.sqrMagnitude > maxArenaRSq) posB = posB.normalized * maxArenaR;
                            a.transform.position = posA;
                            b.transform.position = posB;
                        }
                    }
                }
            }
        }

        WolfKind PickWaveWolfKind(float progress)
        {
            float r = UnityEngine.Random.value;
            if (progress < 0.22f)
            {
                if (r < 0.32f) return WolfKind.SwarmPup;
                if (r < 0.50f) return WolfKind.Lunge;
                return WolfKind.Hungry;
            }
            if (progress < 0.55f)
            {
                if (r < 0.24f) return WolfKind.SwarmPup;
                if (r < 0.46f) return WolfKind.Lunge;
                if (r < 0.62f) return WolfKind.ShadowStalker;
                if (r < 0.74f) return WolfKind.ArmoredBrute;
                return WolfKind.Hungry;
            }

            if (r < 0.22f) return WolfKind.SwarmPup;
            if (r < 0.40f) return WolfKind.Lunge;
            if (r < 0.58f) return WolfKind.ShadowStalker;
            if (r < 0.74f) return WolfKind.ArmoredBrute;
            if (r < 0.88f) return WolfKind.HowlerShaman;
            return WolfKind.Hungry;
        }

        void SpawnSwarmPack(float progress, float hpScale, DifficultyMeta diff)
        {
            Vector3 center = _player != null ? _player.transform.position : Vector3.zero;
            float baseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float baseRadius = UnityEngine.Random.Range(SpawnRadiusMin + 1f, SpawnRadiusMax - 1f);
            Vector3 packAnchor = center + new Vector3(Mathf.Cos(baseAngle) * baseRadius, 0f, Mathf.Sin(baseAngle) * baseRadius);

            int packSize = Mathf.RoundToInt(Mathf.Lerp(5f, 9f, progress));
            float limit = _player != null ? _player.ArenaRadius - 0.6f : 27f;

            for (int i = 0; i < packSize; i++)
            {
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * 2.2f;
                Vector3 pos = packAnchor + new Vector3(jitter.x, 0f, jitter.y);
                if (pos.sqrMagnitude > limit * limit) pos = pos.normalized * limit;
                pos.y = 0f;

                var wolf = _wolfPool.Get();
                wolf.transform.position = pos;
                wolf.Initialize(WolfKind.SwarmPup, hpScale, diff.EnemySpeedMult, diff.EnemyDamageMult, OnWolfKilled);
                _activeWolves.Add(wolf);
            }
        }

        public WolfEntity SpawnWolf(WolfKind kind, float hpScale, float speedMult = 1f, float dmgMult = 1f)
        {
            Vector3 center = _player != null ? _player.transform.position : Vector3.zero;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float radius = UnityEngine.Random.Range(SpawnRadiusMin, SpawnRadiusMax);
            Vector3 spawnPos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            float limit = _player != null ? _player.ArenaRadius - 0.5f : 27.5f;
            if (spawnPos.sqrMagnitude > limit * limit) spawnPos = spawnPos.normalized * limit;
            spawnPos.y = 0f;

            var wolf = _wolfPool.Get();
            wolf.transform.position = spawnPos;
            wolf.Initialize(kind, hpScale, speedMult, dmgMult, OnWolfKilled);
            _activeWolves.Add(wolf);
            return wolf;
        }

        void OnWolfKilled(WolfEntity wolf)
        {
            _activeWolves.Remove(wolf);
            Vector3 deathPos = wolf.transform.position;
            int xp = wolf.XpReward;
            WolfKind kind = wolf.Kind;
            bool wasAlpha = kind == WolfKind.AlphaBoss;
            bool dropsChest = kind == WolfKind.GrannyMidBoss || kind == WolfKind.GoldenTreasureWolf;

            if (_activeBoss == wolf) _activeBoss = FindBestActiveBoss();
            _wolfPool.Release(wolf);

            if (FeelAndVfxManager.Instance != null)
            {
                Color burstCol = kind == WolfKind.GoldenTreasureWolf ? Palette.AccentEvoGold : Palette.WolfSecondary;
                FeelAndVfxManager.Instance.PlayBurst(deathPos + Vector3.up * 0.5f, burstCol, wasAlpha ? 24 : 8, 1.2f, 1.0f);
            }
            if (PickupManager.Instance != null)
            {
                PickupManager.Instance.SpawnXpGem(deathPos, xp);
                if (dropsChest)
                {
                    PickupManager.Instance.SpawnGrannyChest(deathPos);
                    PickupManager.Instance.SpawnHealMeat(deathPos + new Vector3(1.1f, 0f, 0.4f));
                }
                else if (UnityEngine.Random.value < 0.032f)
                {
                    PickupManager.Instance.SpawnHealMeat(deathPos + new Vector3(0.5f, 0f, 0.3f));
                }
            }

            if (GameLoop.Instance != null)
            {
                float spirit = kind == WolfKind.GrannyMidBoss ? 24f : (kind == WolfKind.GoldenTreasureWolf ? 15f : (kind == WolfKind.SwarmPup ? 2.0f : 3.6f));
                GameLoop.Instance.RegisterKill(spirit);
                if (wasAlpha)
                {
                    GameLoop.Instance.Win();
                }
            }
        }

        WolfEntity FindBestActiveBoss()
        {
            WolfEntity fallbackMidBoss = null;
            for (int i = 0; i < _activeWolves.Count; i++)
            {
                var w = _activeWolves[i];
                if (w == null || w.IsDead || !w.IsBoss) continue;
                if (w.Kind == WolfKind.AlphaBoss) return w;
                if (fallbackMidBoss == null) fallbackMidBoss = w;
            }
            return fallbackMidBoss;
        }

        void UpdateDayToFullMoonLighting(float progress, bool crimsonHard)
        {
            if (_mainLight == null) return;
            Color nightCol = crimsonHard ? Color.Lerp(Palette.MoonNight, Palette.AccentDanger, 0.42f) : Palette.MoonNight;
            if (progress < 0.5f)
            {
                float t = progress * 2f;
                _mainLight.color = Color.Lerp(Palette.SunDay, Palette.SunDusk, t);
                _mainLight.intensity = Mathf.Lerp(1.2f, 1.05f, t);
                RenderSettings.fogColor = Color.Lerp(Palette.SkyBottom, Palette.Shadow, t * 0.5f);
            }
            else
            {
                float t = (progress - 0.5f) * 2f;
                _mainLight.color = Color.Lerp(Palette.SunDusk, nightCol, t);
                _mainLight.intensity = Mathf.Lerp(1.05f, 0.94f, t);
                RenderSettings.fogColor = Color.Lerp(Palette.Shadow * 0.8f, Palette.Shadow, t);
            }
        }
    }
}
