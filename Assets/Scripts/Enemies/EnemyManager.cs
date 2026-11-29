using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Manages wolf crowd spawning via ObjectPool, wave escalation, Mid-Boss & Alpha Boss spawns,
    /// and real-time Day -> Dusk -> Full Moon URP lighting progression.
    /// </summary>
    public class EnemyManager : MonoBehaviour
    {
        public static EnemyManager Instance { get; private set; }

        [Header("Crowd Tuning")]
        public int MaxActiveWolves = 110;
        public float SpawnRadiusMin = 15f;
        public float SpawnRadiusMax = 24f;

        private ObjectPool<WolfEntity> _wolfPool;
        private readonly List<WolfEntity> _activeWolves = new List<WolfEntity>();
        public IReadOnlyList<WolfEntity> ActiveWolves => _activeWolves;

        private RedHoodController _player;
        private Light _mainLight;
        private float _spawnTimer;
        private int _midBossStage;
        private bool _alphaBossSpawned;
        private WolfEntity _activeBoss;
        private static readonly float[] MidBossTimes = { 45f, 90f, 135f };
        private static readonly float[] MidBossHpScales = { 0.75f, 1.15f, 1.60f };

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
                defaultCapacity: 40,
                maxSize: 150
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
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (_player == null) _player = FindAnyObjectByType<RedHoodController>();
            if (_player == null) return;

            float elapsed = GameLoop.Instance.ElapsedSeconds;
            float progress = Mathf.Clamp01(elapsed / Mathf.Max(1f, GameLoop.Instance.TargetRunSeconds));
            UpdateDayToFullMoonLighting(progress);

            // Spawn wave cadence
            float spawnInterval = Mathf.Lerp(0.85f, 0.24f, progress);
            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f && _activeWolves.Count < MaxActiveWolves)
            {
                _spawnTimer = spawnInterval;
                int batch = progress > 0.5f ? 2 : 1;
                for (int i = 0; i < batch && _activeWolves.Count < MaxActiveWolves; i++)
                {
                    WolfKind kind = UnityEngine.Random.value < Mathf.Lerp(0.18f, 0.42f, progress)
                        ? WolfKind.Lunge
                        : WolfKind.Hungry;
                    SpawnWolf(kind, 1f + progress * 1.4f);
                }
            }

            // Mid-boss (3 waves) & Alpha boss milestones
            if (_midBossStage < MidBossTimes.Length && elapsed >= MidBossTimes[_midBossStage])
            {
                float hpScale = MidBossHpScales[_midBossStage];
                _midBossStage++;
                _activeBoss = SpawnWolf(WolfKind.GrannyMidBoss, hpScale);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.2f, "GRANNY WOLF APPROACHES!", Palette.AccentDanger, 1.35f);
                }
            }

            if (!_alphaBossSpawned && elapsed >= GameLoop.Instance.TargetRunSeconds)
            {
                _alphaBossSpawned = true;
                _activeBoss = SpawnWolf(WolfKind.AlphaBoss, 1.0f);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.4f, "FULL MOON ALPHA WOLF!", Palette.AccentAura, 1.5f);
                }
            }

            // Update active boss HUD status
            if (_activeBoss != null && !_activeBoss.IsDead)
            {
                string title = _activeBoss.Kind == WolfKind.AlphaBoss ? "BIG BAD ALPHA WOLF" : "DISGUISED GRANNY WOLF";
                GameLoop.Instance.SetBossStatus(true, title, _activeBoss.CurrentHp / _activeBoss.MaxHp);
            }
            else
            {
                GameLoop.Instance.SetBossStatus(false, "", 0f);
            }

            // Tick all active wolves and apply soft crowd separation
            float dt = Time.deltaTime;
            int count = _activeWolves.Count;
            for (int i = count - 1; i >= 0; i--)
            {
                if (i >= _activeWolves.Count) continue;
                var w = _activeWolves[i];
                if (w == null || w.IsDead) continue;
                w.TickWolf(dt, _player);
            }

            // Lightweight crowd separation (fast pair pass capped locally)
            for (int i = 0; i < _activeWolves.Count; i++)
            {
                var a = _activeWolves[i];
                for (int j = i + 1; j < _activeWolves.Count && j < i + 10; j++)
                {
                    var b = _activeWolves[j];
                    Vector3 diff = a.transform.position - b.transform.position;
                    diff.y = 0f;
                    float minD = (a.HitRadius + b.HitRadius) * 0.72f;
                    float sq = diff.sqrMagnitude;
                    if (sq > 0.0001f && sq < minD * minD)
                    {
                        float d = Mathf.Sqrt(sq);
                        Vector3 push = (diff / d) * ((minD - d) * 0.45f);
                        a.transform.position += push;
                        b.transform.position -= push;
                    }
                }
            }
        }

        public WolfEntity SpawnWolf(WolfKind kind, float hpScale)
        {
            Vector3 center = _player != null ? _player.transform.position : Vector3.zero;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float radius = UnityEngine.Random.Range(SpawnRadiusMin, SpawnRadiusMax);
            Vector3 spawnPos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            float limit = _player != null ? _player.ArenaRadius - 0.5f : 30f;
            if (spawnPos.sqrMagnitude > limit * limit) spawnPos = spawnPos.normalized * limit;
            spawnPos.y = 0f;

            var wolf = _wolfPool.Get();
            wolf.transform.position = spawnPos;
            wolf.Initialize(kind, hpScale, OnWolfKilled);
            _activeWolves.Add(wolf);
            return wolf;
        }

        void OnWolfKilled(WolfEntity wolf)
        {
            _activeWolves.Remove(wolf);
            Vector3 deathPos = wolf.transform.position;
            int xp = wolf.XpReward;
            bool wasAlpha = wolf.Kind == WolfKind.AlphaBoss;
            bool wasMid = wolf.Kind == WolfKind.GrannyMidBoss;

            if (_activeBoss == wolf) _activeBoss = null;
            _wolfPool.Release(wolf);

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayBurst(deathPos + Vector3.up * 0.5f, Palette.WolfSecondary, wasAlpha ? 24 : 9, 1.2f, 1.0f);
            }
            if (PickupManager.Instance != null)
            {
                PickupManager.Instance.SpawnXpGem(deathPos, xp);
                if (wasMid)
                {
                    PickupManager.Instance.SpawnGrannyChest(deathPos);
                    PickupManager.Instance.SpawnHealMeat(deathPos + new Vector3(1.1f, 0f, 0.4f));
                }
                else if (UnityEngine.Random.value < 0.045f)
                {
                    PickupManager.Instance.SpawnHealMeat(deathPos + new Vector3(0.5f, 0f, 0.3f));
                }
            }

            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.RegisterKill(wasMid ? 25f : 4.5f);
                if (wasAlpha)
                {
                    GameLoop.Instance.Win();
                }
            }
        }

        void UpdateDayToFullMoonLighting(float progress)
        {
            if (_mainLight == null) return;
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
                _mainLight.color = Color.Lerp(Palette.SunDusk, Palette.MoonNight, t);
                _mainLight.intensity = Mathf.Lerp(1.05f, 0.92f, t);
                RenderSettings.fogColor = Color.Lerp(Palette.Shadow * 0.8f, Palette.Shadow, t);
            }
        }
    }
}
