using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Full auto-attack weapon controller for Little Red Hood:
    /// 1) Hundred Fists (rapid forward shock-fists)
    /// 2) Crimson Hood Whip (360-degree ribbon sweep)
    /// 3) Iron Baguette (heavy cleave)
    /// Plus passive multipliers for Might, Agility, Mikiri, and Spirit.
    /// </summary>
    public class AutoAttackController : MonoBehaviour
    {
        public int PunchLevel { get; private set; } = 1;
        public int HoodLevel { get; private set; } = 1;
        public int BaguetteLevel { get; private set; } = 0;

        public int MightLevel { get; private set; }
        public int AgilityLevel { get; private set; }
        public int MikiriLevel { get; private set; }
        public int SpiritLevel { get; private set; }

        public float DamageMultiplier => 1f + MightLevel * 0.20f;
        public float MoveSpeedMultiplier => 1f + AgilityLevel * 0.12f;
        public float GrazeRadiusBonus => 1f + MikiriLevel * 0.20f;
        public float MikiriDamageMultiplier => 1f + MikiriLevel * 0.35f;
        public float SpiritGainMultiplier => 1f + SpiritLevel * 0.25f;
        public float AwakeningBonusSeconds => SpiritLevel * 2.0f;

        private float _punchTimer;
        private float _hoodTimer = 0.6f;
        private float _baguetteTimer = 1.1f;

        private RedHoodController _player;
        private ObjectPool<Transform> _fxSlashPool;
        private ObjectPool<Transform> _fxRingPool;
        private Material _punchMat;
        private Material _hoodMat;
        private Material _breadMat;

        void Awake()
        {
            _player = GetComponent<RedHoodController>();
            _punchMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.5f, 0.4f, Palette.AccentAura * 1.1f);
            _hoodMat = ToonMaterialFactory.CreateToon(Palette.AccentDanger, 1.5f, 0.4f, Palette.RedHoodPrimary * 0.9f);
            _breadMat = ToonMaterialFactory.CreateToon(Palette.AccentBread, 1.8f, 0.3f, Palette.AccentXP * 0.35f);

            _fxSlashPool = new ObjectPool<Transform>(
                createFunc: () =>
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "AttackFxMesh";
                    var c = go.GetComponent<Collider>();
                    if (c != null) Destroy(c);
                    return go.transform;
                },
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 12,
                maxSize: 40
            );

            _fxRingPool = new ObjectPool<Transform>(
                createFunc: () =>
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "AttackRingFxMesh";
                    var c = go.GetComponent<Collider>();
                    if (c != null) Destroy(c);
                    return go.transform;
                },
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 6,
                maxSize: 20
            );
        }

        public void ApplyUpgrade(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.WeaponPunch: PunchLevel++; break;
                case UpgradeKind.WeaponHoodSweep: HoodLevel++; break;
                case UpgradeKind.WeaponBaguette: BaguetteLevel++; break;
                case UpgradeKind.PassiveMight: MightLevel++; break;
                case UpgradeKind.PassiveAgility: AgilityLevel++; break;
                case UpgradeKind.PassiveMikiri: MikiriLevel++; break;
                case UpgradeKind.PassiveSpirit: SpiritLevel++; break;
            }
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (EnemyManager.Instance == null) return;

            bool awakened = GameLoop.Instance.IsAwakened;
            float cdScale = awakened ? 0.55f : 1f;
            float dt = Time.deltaTime;

            if (PunchLevel > 0)
            {
                _punchTimer -= dt;
                if (_punchTimer <= 0f)
                {
                    _punchTimer = Mathf.Max(0.24f, 0.72f - (PunchLevel - 1) * 0.09f) * cdScale;
                    FireHundredFists(awakened);
                }
            }

            if (HoodLevel > 0)
            {
                _hoodTimer -= dt;
                if (_hoodTimer <= 0f)
                {
                    _hoodTimer = Mathf.Max(0.75f, 1.75f - (HoodLevel - 1) * 0.16f) * cdScale;
                    FireHoodWhip(awakened);
                }
            }

            if (BaguetteLevel > 0)
            {
                _baguetteTimer -= dt;
                if (_baguetteTimer <= 0f)
                {
                    _baguetteTimer = Mathf.Max(0.95f, 2.2f - (BaguetteLevel - 1) * 0.18f) * cdScale;
                    FireIronBaguette(awakened);
                }
            }
        }

        void FireHundredFists(bool awakened)
        {
            Vector3 origin = transform.position;
            Vector3 aim = _player != null ? _player.FacingDirection : transform.forward;
            WolfEntity nearest = FindNearestWolf(origin, 10f);
            if (nearest != null)
            {
                Vector3 toWolf = nearest.transform.position - origin;
                toWolf.y = 0f;
                if (toWolf.sqrMagnitude > 0.01f) aim = toWolf.normalized;
            }

            float range = 4.2f + (PunchLevel - 1) * 0.45f;
            float dmg = (15f + (PunchLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.35f : 1f);
            float kb = (7.5f + PunchLevel * 0.8f) * (awakened ? 2f : 1f);

            int punches = awakened ? 3 : 2;
            for (int p = 0; p < punches; p++)
            {
                Vector3 side = Vector3.Cross(Vector3.up, aim) * ((p - (punches - 1) * 0.5f) * 0.55f);
                SpawnSlashFx(origin + Vector3.up * 0.7f + aim * (1.5f + p * 0.4f) + side, Quaternion.LookRotation(aim), new Vector3(0.55f, 0.45f, 2.0f), _punchMat, 0.14f);
            }

            bool hitAny = false;
            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                float d = delta.magnitude;
                if (d <= range + w.HitRadius && (d < 0.8f || Vector3.Dot(delta.normalized, aim) > 0.35f))
                {
                    w.ApplyDamage(dmg, aim, kb);
                    hitAny = true;
                }
            }

            if (hitAny && FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayPunchFeedback(origin + aim * 1.8f + Vector3.up * 0.6f);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayPunch();
        }

        void FireHoodWhip(bool awakened)
        {
            Vector3 origin = transform.position;
            float radius = (3.4f + (HoodLevel - 1) * 0.45f) * (awakened ? 1.25f : 1f);
            float dmg = (18f + (HoodLevel - 1) * 7f) * DamageMultiplier;
            float kb = 9f * (awakened ? 2f : 1f);

            SpawnRingFx(origin + Vector3.up * 0.55f, radius * 2f, _hoodMat, 0.22f);

            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                if (delta.sqrMagnitude <= (radius + w.HitRadius) * (radius + w.HitRadius))
                {
                    Vector3 pushDir = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
                    w.ApplyDamage(dmg, pushDir, kb);
                }
            }

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireIronBaguette(bool awakened)
        {
            Vector3 origin = transform.position;
            float radius = (4.6f + (BaguetteLevel - 1) * 0.55f) * (awakened ? 1.25f : 1f);
            float dmg = (34f + (BaguetteLevel - 1) * 11f) * DamageMultiplier;
            float kb = 14f * (awakened ? 2f : 1f);

            Vector3 aim = _player != null ? _player.FacingDirection : Vector3.forward;
            SpawnSlashFx(origin + Vector3.up * 0.65f + aim * 1.4f, Quaternion.LookRotation(aim), new Vector3(radius * 1.5f, 0.35f, 0.9f), _breadMat, 0.26f);

            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                if (delta.sqrMagnitude <= (radius + w.HitRadius) * (radius + w.HitRadius))
                {
                    Vector3 pushDir = delta.sqrMagnitude > 0.001f ? delta.normalized : aim;
                    w.ApplyDamage(dmg, pushDir, kb);
                }
            }

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayBurst(origin + aim * 2f + Vector3.up * 0.5f, Palette.AccentBread, 10);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayPunch();
        }

        WolfEntity FindNearestWolf(Vector3 origin, float maxRange)
        {
            WolfEntity best = null;
            float bestSq = maxRange * maxRange;
            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = 0; i < wolves.Count; i++)
            {
                float sq = (wolves[i].transform.position - origin).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = wolves[i];
                }
            }
            return best;
        }

        void SpawnSlashFx(Vector3 pos, Quaternion rot, Vector3 scale, Material mat, float life)
        {
            var t = _fxSlashPool.Get();
            t.position = pos;
            t.rotation = rot;
            t.localScale = scale;
            t.GetComponent<Renderer>().sharedMaterial = mat;
            StartCoroutine(AnimateFx(t, _fxSlashPool, scale, life));
        }

        void SpawnRingFx(Vector3 pos, float diameter, Material mat, float life)
        {
            var t = _fxRingPool.Get();
            t.position = pos;
            t.rotation = Quaternion.identity;
            Vector3 targetScale = new Vector3(diameter, 0.06f, diameter);
            t.localScale = targetScale * 0.35f;
            t.GetComponent<Renderer>().sharedMaterial = mat;
            StartCoroutine(AnimateFx(t, _fxRingPool, targetScale, life));
        }

        IEnumerator AnimateFx(Transform t, ObjectPool<Transform> pool, Vector3 targetScale, float life)
        {
            float elapsed = 0f;
            while (elapsed < life)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / life);
                t.localScale = Vector3.Lerp(targetScale * 0.6f, targetScale * 1.15f, Ease.OutCubic(u)) * (1f - u * 0.45f);
                yield return null;
            }
            pool.Release(t);
        }
    }
}
