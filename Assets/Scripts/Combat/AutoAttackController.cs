using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Full auto-attack weapon controller managing all 8 base weapons, 8 passives,
    /// and 8 weapon evolutions unlocked via Granny's Chests.
    /// </summary>
    public class AutoAttackController : MonoBehaviour
    {
        private readonly Dictionary<UpgradeKind, int> _levels = new Dictionary<UpgradeKind, int>();
        private readonly HashSet<UpgradeKind> _evolved = new HashSet<UpgradeKind>();

        public int PunchLevel => GetLevel(UpgradeKind.WeaponPunch);
        public int SpinKickLevel => GetLevel(UpgradeKind.WeaponSpinKick);
        public int KiWaveLevel => GetLevel(UpgradeKind.WeaponKiWave);
        public int AuraLevel => GetLevel(UpgradeKind.WeaponAura);
        public int BaguetteLevel => GetLevel(UpgradeKind.WeaponBaguette);
        public int WineLevel => GetLevel(UpgradeKind.WeaponWine);
        public int BasketLevel => GetLevel(UpgradeKind.WeaponBasket);
        public int HoodLevel => GetLevel(UpgradeKind.WeaponHoodSweep);

        public int MightLevel => GetLevel(UpgradeKind.PassiveMight);
        public int AgilityLevel => GetLevel(UpgradeKind.PassiveAgility);
        public int MikiriLevel => GetLevel(UpgradeKind.PassiveMikiri);
        public int SpiritLevel => GetLevel(UpgradeKind.PassiveSpirit);
        public int HasteLevel => GetLevel(UpgradeKind.PassiveHaste);
        public int AreaLevel => GetLevel(UpgradeKind.PassiveArea);
        public int ArmorLevel => GetLevel(UpgradeKind.PassiveArmor);
        public int MagnetLevel => GetLevel(UpgradeKind.PassiveMagnet);

        public float DamageMultiplier => (1f + MightLevel * 0.20f) * _meta.DamageMult;
        public float MoveSpeedMultiplier => 1f + AgilityLevel * 0.12f;
        public float GrazeRadiusBonus => (1f + MikiriLevel * 0.20f) * _meta.GrazeBandMult;
        public float MikiriDamageMultiplier => (1f + MikiriLevel * 0.35f) * _meta.MikiriDamageMult;
        public float SpiritGainMultiplier => (1f + SpiritLevel * 0.25f) * _meta.SpiritGainMult;
        public float AwakeningBonusSeconds => SpiritLevel * 2.0f + _meta.AwakeningBonusSec;
        public float CooldownMultiplier => Mathf.Max(0.40f, (1f - HasteLevel * 0.10f) * _meta.CooldownMult);
        public float AreaMultiplier => (1f + AreaLevel * 0.16f) * _meta.AreaMult;
        public float ArmorDamageScale => Mathf.Max(0.55f, 1f - ArmorLevel * 0.08f);
        public float MagnetMultiplier => (1f + MagnetLevel * 0.28f) * _meta.MagnetMult;
        public float KnockbackMultiplier => _meta.KnockbackMult;

        private MetaBonuses _meta = MetaBonuses.Default;

        private float _punchTimer;
        private float _spinKickTimer = 0.4f;
        private float _kiWaveTimer = 0.8f;
        private float _auraTickTimer = 0.2f;
        private float _baguetteTimer = 1.0f;
        private float _wineTimer = 1.3f;
        private float _basketTimer = 1.5f;
        private float _hoodTimer = 0.6f;

        private RedHoodController _player;
        private ObjectPool<Transform> _fxSlashPool;
        private ObjectPool<Transform> _fxRingPool;
        private ObjectPool<ProjectileEntity> _projPool;
        private ObjectPool<HazardZone> _zonePool;

        private Material _punchMat;
        private Material _meteorMat;
        private Material _hoodMat;
        private Material _danceMat;
        private Material _breadMat;
        private Material _excalMat;
        private Material _windMat;
        private Material _tempestMat;
        private Material _auraMat;
        private Material _infernoMat;

        private Transform _auraRingVisual;
        private Renderer _auraRingRenderer;

        void Awake()
        {
            _player = GetComponent<RedHoodController>();

            _levels[UpgradeKind.WeaponPunch] = 1;
            _levels[UpgradeKind.WeaponHoodSweep] = 1;

            _punchMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.5f, 0.4f, Palette.AccentAura * 1.1f);
            _meteorMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.5f, 0.5f, Palette.AccentAura * 1.5f);
            _hoodMat = ToonMaterialFactory.CreateToon(Palette.AccentDanger, 1.5f, 0.4f, Palette.RedHoodPrimary * 0.9f);
            _danceMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.6f, 0.5f, Palette.AccentDanger * 1.4f);
            _breadMat = ToonMaterialFactory.CreateToon(Palette.AccentBread, 1.8f, 0.3f, Palette.AccentXP * 0.35f);
            _excalMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.8f, 0.5f, Palette.AccentXP * 1.35f);
            _windMat = ToonMaterialFactory.CreateToon(Palette.AccentWind, 1.4f, 0.35f, Palette.AccentWind * 0.7f);
            _tempestMat = ToonMaterialFactory.CreateToon(Palette.AccentMikiri, 1.4f, 0.45f, Palette.AccentWind * 1.25f);
            _auraMat = ToonMaterialFactory.CreateToon(Palette.AccentAura, 1.2f, 0.35f, Palette.AccentAura * 0.65f);
            _infernoMat = ToonMaterialFactory.CreateToon(Palette.AccentDanger, 1.2f, 0.45f, Palette.AccentAura * 1.25f);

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
                defaultCapacity: 16,
                maxSize: 64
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
                defaultCapacity: 8,
                maxSize: 28
            );

            _projPool = new ObjectPool<ProjectileEntity>(
                createFunc: () =>
                {
                    var go = new GameObject("Projectile");
                    return go.AddComponent<ProjectileEntity>();
                },
                actionOnGet: p => p.gameObject.SetActive(true),
                actionOnRelease: p => p.gameObject.SetActive(false),
                actionOnDestroy: p => { if (p != null) Destroy(p.gameObject); },
                collectionCheck: false,
                defaultCapacity: 16,
                maxSize: 80
            );

            _zonePool = new ObjectPool<HazardZone>(
                createFunc: () =>
                {
                    var go = new GameObject("HazardZone");
                    return go.AddComponent<HazardZone>();
                },
                actionOnGet: z => z.gameObject.SetActive(true),
                actionOnRelease: z => z.gameObject.SetActive(false),
                actionOnDestroy: z => { if (z != null) Destroy(z.gameObject); },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 32
            );
        }

        void Start()
        {
            BuildAuraRingVisual();
        }

        void BuildAuraRingVisual()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "HakiAuraRing";
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            go.transform.localScale = new Vector3(5f, 0.015f, 5f);
            _auraRingRenderer = go.GetComponent<Renderer>();
            _auraRingRenderer.sharedMaterial = _auraMat;
            go.SetActive(false);
            _auraRingVisual = go.transform;
        }

        public int GetLevel(UpgradeKind kind)
        {
            return _levels.TryGetValue(kind, out int lv) ? lv : 0;
        }

        public bool IsEvolved(UpgradeKind kind)
        {
            return _evolved.Contains(kind);
        }

        public int GetOwnedWeaponCount()
        {
            int count = 0;
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                if (GetLevel(w) > 0) count++;
            }
            return count;
        }

        public int GetOwnedPassiveCount()
        {
            int count = 0;
            foreach (var p in WeaponDatabase.AllPassives)
            {
                if (GetLevel(p) > 0) count++;
            }
            return count;
        }

        public bool CanEvolve(UpgradeKind weapon)
        {
            var meta = WeaponDatabase.Get(weapon);
            if (!meta.IsWeapon || IsEvolved(weapon)) return false;
            return GetLevel(weapon) >= WeaponDatabase.MaxWeaponLevel && GetLevel(meta.SynergyPartner) >= 1;
        }

        public bool TryEvolveWeapon(out UpgradeKind evolvedWeapon)
        {
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                if (CanEvolve(w))
                {
                    _evolved.Add(w);
                    evolvedWeapon = w;
                    return true;
                }
            }
            evolvedWeapon = default;
            return false;
        }

        public void ApplyMetaLoadout(MetaBonuses bonuses)
        {
            _meta = bonuses;
            _levels.Clear();
            _evolved.Clear();
            _levels[bonuses.StartWeaponA] = 1;
            _levels[bonuses.StartWeaponB] = 1;
            _punchTimer = 0f;
            _spinKickTimer = 0.2f;
            _kiWaveTimer = 0.35f;
            _auraTickTimer = 0.15f;
            _baguetteTimer = 0.45f;
            _wineTimer = 0.6f;
            _basketTimer = 0.5f;
            _hoodTimer = 0.3f;
        }

        public void ApplyUpgrade(UpgradeKind kind)
        {
            var meta = WeaponDatabase.Get(kind);
            int max = meta.IsWeapon ? WeaponDatabase.MaxWeaponLevel : WeaponDatabase.MaxPassiveLevel;
            int next = Mathf.Min(max, GetLevel(kind) + 1);
            _levels[kind] = next;

            if (kind == UpgradeKind.PassiveArmor && _player != null)
            {
                _player.ApplyArmorUpgrade();
            }
        }

        public string GetBuildSummaryText()
        {
            var sb = new StringBuilder();
            sb.Append("WPN: ");
            bool first = true;
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                int lv = GetLevel(w);
                if (lv <= 0) continue;
                if (!first) sb.Append(" | ");
                first = false;
                var m = WeaponDatabase.Get(w);
                sb.Append(m.ShortTag).Append(' ').Append(IsEvolved(w) ? "[EVO]" : $"L{lv}");
            }
            return sb.ToString();
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (EnemyManager.Instance == null) return;

            bool awakened = GameLoop.Instance.IsAwakened;
            float cdScale = CooldownMultiplier * (awakened ? 0.55f : 1f);
            float dt = Time.deltaTime;

            if (PunchLevel > 0)
            {
                _punchTimer -= dt;
                if (_punchTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponPunch);
                    _punchTimer = (evo ? 0.28f : Mathf.Max(0.28f, 0.72f - (PunchLevel - 1) * 0.09f)) * cdScale;
                    FireHundredFists(awakened, evo);
                }
            }

            if (SpinKickLevel > 0)
            {
                _spinKickTimer -= dt;
                if (_spinKickTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponSpinKick);
                    _spinKickTimer = (evo ? 0.34f : Mathf.Max(0.70f, 1.55f - (SpinKickLevel - 1) * 0.16f)) * cdScale;
                    FireCycloneKick(awakened, evo);
                }
            }

            if (KiWaveLevel > 0)
            {
                _kiWaveTimer -= dt;
                if (_kiWaveTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponKiWave);
                    _kiWaveTimer = (evo ? 0.85f : Mathf.Max(0.80f, 1.65f - (KiWaveLevel - 1) * 0.16f)) * cdScale;
                    FireKiWave(awakened, evo);
                }
            }

            if (AuraLevel > 0)
            {
                UpdateAuraVisual(IsEvolved(UpgradeKind.WeaponAura));
                _auraTickTimer -= dt;
                if (_auraTickTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponAura);
                    _auraTickTimer = (evo ? 0.30f : 0.45f) * cdScale;
                    PulseHakiAura(awakened, evo);
                }
            }
            else if (_auraRingVisual != null && _auraRingVisual.gameObject.activeSelf)
            {
                _auraRingVisual.gameObject.SetActive(false);
            }

            if (BaguetteLevel > 0)
            {
                _baguetteTimer -= dt;
                if (_baguetteTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponBaguette);
                    _baguetteTimer = (evo ? 1.05f : Mathf.Max(1.05f, 2.2f - (BaguetteLevel - 1) * 0.20f)) * cdScale;
                    FireIronBaguette(awakened, evo);
                }
            }

            if (WineLevel > 0)
            {
                _wineTimer -= dt;
                if (_wineTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponWine);
                    _wineTimer = (evo ? 1.55f : Mathf.Max(1.35f, 2.5f - (WineLevel - 1) * 0.20f)) * cdScale;
                    FireGrannyWine(awakened, evo);
                }
            }

            if (BasketLevel > 0)
            {
                _basketTimer -= dt;
                if (_basketTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponBasket);
                    _basketTimer = (evo ? 0.95f : Mathf.Max(1.1f, 2.1f - (BasketLevel - 1) * 0.18f)) * cdScale;
                    FireGiftBasket(awakened, evo);
                }
            }

            if (HoodLevel > 0)
            {
                _hoodTimer -= dt;
                if (_hoodTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponHoodSweep);
                    _hoodTimer = (evo ? 0.72f : Mathf.Max(0.80f, 1.75f - (HoodLevel - 1) * 0.17f)) * cdScale;
                    FireHoodWhip(awakened, evo);
                }
            }
        }

        void UpdateAuraVisual(bool evo)
        {
            if (_auraRingVisual == null) return;
            if (!_auraRingVisual.gameObject.activeSelf) _auraRingVisual.gameObject.SetActive(true);
            float radius = GetAuraRadius(evo);
            float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.05f;
            _auraRingVisual.localScale = new Vector3(radius * 2f * pulse, 0.015f, radius * 2f * pulse);
            if (_auraRingRenderer != null)
            {
                _auraRingRenderer.sharedMaterial = evo ? _infernoMat : _auraMat;
            }
        }

        float GetAuraRadius(bool evo)
        {
            return (evo ? 5.6f : 3.2f + (AuraLevel - 1) * 0.42f) * AreaMultiplier;
        }

        void FireHundredFists(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            float range = (evo ? 6.2f : 4.2f + (PunchLevel - 1) * 0.45f) * AreaMultiplier;
            float dmg = (evo ? 32f : 15f + (PunchLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.35f : 1f);
            float kb = (evo ? 13f : 7.5f + PunchLevel * 0.8f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            int punches = evo ? 5 : (awakened ? 3 : 2);
            Material mat = evo ? _meteorMat : _punchMat;
            for (int p = 0; p < punches; p++)
            {
                float offset = p - (punches - 1) * 0.5f;
                Vector3 dir = Quaternion.Euler(0f, offset * (evo ? 10f : 5f), 0f) * aim;
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (offset * 0.42f);
                SpawnSlashFx(origin + Vector3.up * 0.7f + dir * (1.6f + Mathf.Abs(offset) * 0.25f) + side,
                    Quaternion.LookRotation(dir), new Vector3(evo ? 0.72f : 0.55f, 0.48f, evo ? 2.8f : 2.0f), mat, 0.14f);
            }

            bool hitAny = false;
            Vector3 chainCenter = origin + aim * 2.5f;
            var wolves = EnemyManager.Instance.ActiveWolves;
            float coneDot = evo ? 0.15f : 0.35f;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                float d = delta.magnitude;
                if (d <= range + w.HitRadius && (d < 0.9f || Vector3.Dot(delta.normalized, aim) > coneDot))
                {
                    if (!hitAny) chainCenter = w.transform.position;
                    w.ApplyDamage(dmg, aim, kb);
                    hitAny = true;
                }
            }

            if (hitAny)
            {
                if (evo)
                {
                    TriggerAreaBurst(chainCenter, 3.0f * AreaMultiplier, dmg * 0.55f, Palette.AccentEvoGold, 9f);
                }
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayPunchFeedback(origin + aim * 1.8f + Vector3.up * 0.6f);
                }
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayPunch();
        }

        void FireCycloneKick(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = (evo ? 5.2f : 3.1f + (SpinKickLevel - 1) * 0.38f) * AreaMultiplier * (awakened ? 1.2f : 1f);
            float dmg = (evo ? 26f : 19f + (SpinKickLevel - 1) * 6f) * DamageMultiplier;
            float kb = (evo ? 14f : 10f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            SpawnRingFx(origin + Vector3.up * 0.45f, radius * 2f, evo ? _tempestMat : _windMat, evo ? 0.28f : 0.22f);
            DamageInRadius(origin, radius, dmg, kb);

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireKiWave(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int count = evo ? 1 : (KiWaveLevel >= 4 ? 2 : 1);
            float speed = evo ? 24f : 15f;
            float dmg = (evo ? 62f : 24f + (KiWaveLevel - 1) * 8f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float hitR = (evo ? 1.45f : 0.68f) * AreaMultiplier;

            for (int c = 0; c < count; c++)
            {
                float ang = (c - (count - 1) * 0.5f) * 16f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * aim;
                var proj = _projPool.Get();
                proj.SetupLinear(evo ? ProjectileMode.KiBeam : ProjectileMode.KiOrb,
                    origin + dir * 0.8f, dir, speed, dmg, evo ? 11f : 5.5f, hitR, evo ? 1.4f : 1.8f, 0, evo, ReleaseProj);
            }

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void PulseHakiAura(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = GetAuraRadius(evo);
            float dmg = (evo ? 24f : 9f + (AuraLevel - 1) * 4f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float kb = evo ? 5.5f : 2.2f;
            DamageInRadius(origin, radius, dmg, kb);
        }

        void FireIronBaguette(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = (evo ? 6.8f : 4.6f + (BaguetteLevel - 1) * 0.55f) * AreaMultiplier * (awakened ? 1.25f : 1f);
            float dmg = (evo ? 78f : 34f + (BaguetteLevel - 1) * 11f) * DamageMultiplier;
            float kb = (evo ? 20f : 14f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            Vector3 aim = _player != null ? _player.FacingDirection : Vector3.forward;
            Material mat = evo ? _excalMat : _breadMat;
            SpawnSlashFx(origin + Vector3.up * 0.65f + aim * 1.6f, Quaternion.LookRotation(aim), new Vector3(radius * 1.55f, evo ? 0.50f : 0.35f, evo ? 1.25f : 0.9f), mat, 0.28f);
            if (evo)
            {
                SpawnSlashFx(origin + Vector3.up * 0.70f - aim * 1.2f, Quaternion.LookRotation(-aim), new Vector3(radius * 1.35f, 0.45f, 1.15f), mat, 0.28f);
            }

            DamageInRadius(origin, radius, dmg, kb);

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayBurst(origin + aim * 2f + Vector3.up * 0.5f, evo ? Palette.AccentEvoGold : Palette.AccentBread, evo ? 18 : 10);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayPunch();
        }

        void FireGrannyWine(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            int bottles = evo ? 3 : (WineLevel >= 4 ? 2 : 1);
            float zoneR = (evo ? 3.8f : 2.3f + (WineLevel - 1) * 0.28f) * AreaMultiplier;
            float tickDmg = (evo ? 22f : 11f + (WineLevel - 1) * 4f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float duration = evo ? 4.2f : 2.8f + WineLevel * 0.25f;

            for (int i = 0; i < bottles; i++)
            {
                Vector3 target = origin + Quaternion.Euler(0f, i * (360f / bottles) + Random.Range(-25f, 25f), 0f) * Vector3.forward * Random.Range(3.8f, 8.0f);
                var proj = _projPool.Get();
                proj.SetupLobbedWine(origin, target, 0.55f, zoneR, tickDmg, duration, evo, SpawnHazardZone, ReleaseProj);
            }
        }

        void FireGiftBasket(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int baskets = evo ? 2 : (BasketLevel >= 4 ? 2 : 1);
            int bounces = evo ? 6 : 2 + BasketLevel;
            float dmg = (evo ? 38f : 20f + (BasketLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.3f : 1f);

            for (int b = 0; b < baskets; b++)
            {
                Vector3 dir = Quaternion.Euler(0f, (b - (baskets - 1) * 0.5f) * 32f, 0f) * aim;
                var proj = _projPool.Get();
                proj.SetupLinear(ProjectileMode.RicochetBasket, origin + dir * 0.7f, dir, evo ? 17f : 13f, dmg, 7f, 0.85f * AreaMultiplier, 2.4f, bounces, evo, ReleaseProj);
            }

            if (evo && PickupManager.Instance != null)
            {
                PickupManager.Instance.AttractGemsInRadius(origin, 16f * AreaMultiplier);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireHoodWhip(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = (evo ? 5.6f : 3.4f + (HoodLevel - 1) * 0.45f) * AreaMultiplier * (awakened ? 1.25f : 1f);
            float dmg = (evo ? 44f : 18f + (HoodLevel - 1) * 7f) * DamageMultiplier;
            float kb = (evo ? 14f : 9f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            SpawnRingFx(origin + Vector3.up * 0.55f, radius * 2f, evo ? _danceMat : _hoodMat, 0.22f);
            if (evo)
            {
                for (int b = 0; b < 8; b++)
                {
                    Vector3 bladeDir = Quaternion.Euler(0f, b * 45f, 0f) * Vector3.forward;
                    SpawnSlashFx(origin + Vector3.up * 0.6f + bladeDir * (radius * 0.55f), Quaternion.LookRotation(bladeDir), new Vector3(0.32f, 0.24f, radius), _danceMat, 0.22f);
                }
            }

            DamageInRadius(origin, radius, dmg, kb);

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void TriggerAreaBurst(Vector3 center, float radius, float dmg, Color color, float kb)
        {
            DamageInRadius(center, radius, dmg, kb);
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayBurst(center + Vector3.up * 0.5f, color, 12, 1.3f, 1.15f);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion();
        }

        void DamageInRadius(Vector3 origin, float radius, float dmg, float kb)
        {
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
        }

        Vector3 GetAimDirection(Vector3 origin)
        {
            Vector3 aim = _player != null ? _player.FacingDirection : transform.forward;
            WolfEntity nearest = FindNearestWolf(origin, 12f);
            if (nearest != null)
            {
                Vector3 toWolf = nearest.transform.position - origin;
                toWolf.y = 0f;
                if (toWolf.sqrMagnitude > 0.01f) aim = toWolf.normalized;
            }
            return aim;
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

        void SpawnHazardZone(Vector3 pos, float radius, float tickDmg, float duration, bool hellfire)
        {
            var zone = _zonePool.Get();
            zone.Setup(pos, radius, tickDmg, 0.4f, duration, hellfire, z => _zonePool.Release(z));
        }

        void ReleaseProj(ProjectileEntity proj)
        {
            _projPool.Release(proj);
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
