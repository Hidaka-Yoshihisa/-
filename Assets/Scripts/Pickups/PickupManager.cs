using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Object-pooled manager for XP crystals, healing drops, and Granny's Chest spawns.
    /// </summary>
    public class PickupManager : MonoBehaviour
    {
        public static PickupManager Instance { get; private set; }

        public float MagnetRadius = 4.6f;

        private ObjectPool<XpGem> _pool;
        private readonly List<XpGem> _active = new List<XpGem>();
        private RedHoodController _player;
        private AutoAttackController _combat;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _pool = new ObjectPool<XpGem>(
                createFunc: () =>
                {
                    var go = new GameObject("PickupGem");
                    go.transform.SetParent(transform, false);
                    return go.AddComponent<XpGem>();
                },
                actionOnGet: g => g.gameObject.SetActive(true),
                actionOnRelease: g => g.gameObject.SetActive(false),
                actionOnDestroy: g => { if (g != null) Destroy(g.gameObject); },
                collectionCheck: false,
                defaultCapacity: 64,
                maxSize: 360
            );
        }

        void Start()
        {
            _player = FindAnyObjectByType<RedHoodController>();
            if (_player != null) _combat = _player.GetComponent<AutoAttackController>();
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (_player == null)
            {
                _player = FindAnyObjectByType<RedHoodController>();
                if (_player != null) _combat = _player.GetComponent<AutoAttackController>();
            }

            float effectiveRadius = MagnetRadius * (_combat != null ? _combat.MagnetMultiplier : 1f);
            float dt = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (i >= _active.Count) continue;
                _active[i].TickGem(dt, _player, effectiveRadius);
            }
        }

        Vector3 ClampToArena(Vector3 pos)
        {
            pos.y = 0f;
            float maxR = (_player != null ? _player.ArenaRadius : 28.0f) - 1.0f;
            if (pos.sqrMagnitude > maxR * maxR)
            {
                pos = pos.normalized * maxR;
            }
            return pos;
        }

        public XpGem SpawnXpGem(Vector3 pos, int xp)
        {
            var g = _pool.Get();
            pos = ClampToArena(pos);
            g.transform.position = pos;
            g.Setup(xp, false, ReleaseGem);
            _active.Add(g);
            return g;
        }

        public XpGem SpawnHealMeat(Vector3 pos)
        {
            var g = _pool.Get();
            pos = ClampToArena(pos);
            g.transform.position = pos;
            g.Setup(0, true, ReleaseGem);
            _active.Add(g);
            return g;
        }

        public GrannyChest SpawnGrannyChest(Vector3 pos)
        {
            pos = ClampToArena(pos);
            var go = new GameObject("GrannyChest");
            go.transform.position = pos;
            var chest = go.AddComponent<GrannyChest>();
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.SpawnFloatingText(pos + Vector3.up * 1.9f, "おばあちゃんの宝箱！", Palette.AccentEvoGold, 1.35f);
            }
            return chest;
        }

        public void AttractGemsInRadius(Vector3 center, float radius)
        {
            if (_player == null) return;
            float rSq = radius * radius;
            for (int i = 0; i < _active.Count; i++)
            {
                var g = _active[i];
                if (g.IsHeal) continue;
                Vector3 d = g.transform.position - center;
                d.y = 0f;
                if (d.sqrMagnitude <= rSq)
                {
                    g.ForceAttract(_player);
                }
            }
        }

        void ReleaseGem(XpGem g)
        {
            _active.Remove(g);
            _pool.Release(g);
        }
    }
}
