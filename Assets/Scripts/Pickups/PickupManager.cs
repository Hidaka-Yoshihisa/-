using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Object-pooled manager for XP crystals and healing drops.
    /// </summary>
    public class PickupManager : MonoBehaviour
    {
        public static PickupManager Instance { get; private set; }

        public float MagnetRadius = 3.4f;

        private ObjectPool<XpGem> _pool;
        private readonly List<XpGem> _active = new List<XpGem>();
        private RedHoodController _player;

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
                defaultCapacity: 32,
                maxSize: 160
            );
        }

        void Start()
        {
            _player = FindAnyObjectByType<RedHoodController>();
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (_player == null) _player = FindAnyObjectByType<RedHoodController>();

            float dt = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (i >= _active.Count) continue;
                _active[i].TickGem(dt, _player, MagnetRadius);
            }
        }

        public XpGem SpawnXpGem(Vector3 pos, int xp)
        {
            var g = _pool.Get();
            pos.y = 0f;
            g.transform.position = pos;
            g.Setup(xp, false, ReleaseGem);
            _active.Add(g);
            return g;
        }

        public XpGem SpawnHealMeat(Vector3 pos)
        {
            var g = _pool.Get();
            pos.y = 0f;
            g.transform.position = pos;
            g.Setup(0, true, ReleaseGem);
            _active.Add(g);
            return g;
        }

        void ReleaseGem(XpGem g)
        {
            _active.Remove(g);
            _pool.Release(g);
        }
    }
}
