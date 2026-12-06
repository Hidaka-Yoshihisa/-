using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Full auto-attack weapon & relic controller managing 11 weapons, 11 passives,
    /// 11 weapon evolutions, and 8 chest-exclusive relics.
    /// </summary>
    public class AutoAttackController : MonoBehaviour
    {
        public static AutoAttackController ActiveInstance { get; private set; }

        private readonly Dictionary<UpgradeKind, int> _levels = new Dictionary<UpgradeKind, int>();
        private readonly HashSet<UpgradeKind> _evolved = new HashSet<UpgradeKind>();
        private readonly HashSet<RelicKind> _relics = new HashSet<RelicKind>();

        public int PunchLevel => GetLevel(UpgradeKind.WeaponPunch);
        public int SpinKickLevel => GetLevel(UpgradeKind.WeaponSpinKick);
        public int KiWaveLevel => GetLevel(UpgradeKind.WeaponKiWave);
        public int AuraLevel => GetLevel(UpgradeKind.WeaponAura);
        public int BaguetteLevel => GetLevel(UpgradeKind.WeaponBaguette);
        public int WineLevel => GetLevel(UpgradeKind.WeaponWine);
        public int BasketLevel => GetLevel(UpgradeKind.WeaponBasket);
        public int HoodLevel => GetLevel(UpgradeKind.WeaponHoodSweep);
        public int DaggerLevel => GetLevel(UpgradeKind.WeaponSilverDagger);
        public int AppleLevel => GetLevel(UpgradeKind.WeaponAppleBomb);
        public int RoseLevel => GetLevel(UpgradeKind.WeaponRoseThorns);

        public int MightLevel => GetLevel(UpgradeKind.PassiveMight);
        public int AgilityLevel => GetLevel(UpgradeKind.PassiveAgility);
        public int MikiriLevel => GetLevel(UpgradeKind.PassiveMikiri);
        public int SpiritLevel => GetLevel(UpgradeKind.PassiveSpirit);
        public int HasteLevel => GetLevel(UpgradeKind.PassiveHaste);
        public int AreaLevel => GetLevel(UpgradeKind.PassiveArea);
        public int ArmorLevel => GetLevel(UpgradeKind.PassiveArmor);
        public int MagnetLevel => GetLevel(UpgradeKind.PassiveMagnet);
        public int CritLevel => GetLevel(UpgradeKind.PassiveCrit);
        public int BlastLevel => GetLevel(UpgradeKind.PassiveBlast);
        public int ThornsLevel => GetLevel(UpgradeKind.PassiveThorns);

        public int OwnedRelicCount => _relics.Count;
        public bool HasExecutionerRelic => _relics.Contains(RelicKind.RelicExecutioner);

        public int BonusProjectiles =>
            (BlastLevel >= 3 ? 1 : 0) +
            (BlastLevel >= 5 ? 1 : 0) +
            (_relics.Contains(RelicKind.RelicTwinEcho) ? 1 : 0);

        public float CritChance =>
            0.05f + CritLevel * 0.12f + (_relics.Contains(RelicKind.RelicFateDice) ? 0.15f : 0f);

        public float DamageMultiplier => 1f + MightLevel * 0.20f;
        public float MoveSpeedMultiplier => (1f + AgilityLevel * 0.11f) * (_relics.Contains(RelicKind.RelicMoonCloak) ? 1.18f : 1f);
        public float GrazeRadiusBonus => (1f + MikiriLevel * 0.20f) * (_relics.Contains(RelicKind.RelicMoonCloak) ? 1.35f : 1f);
        public float MikiriDamageMultiplier => 1f + MikiriLevel * 0.35f;
        public float SpiritGainMultiplier => 1.20f * (1f + SpiritLevel * 0.25f);
        public float AwakeningBonusSeconds => SpiritLevel * 2.0f + (_relics.Contains(RelicKind.RelicCrimsonVamp) ? 4.0f : 0f);
        public float CooldownMultiplier => Mathf.Max(0.32f, (1f - HasteLevel * 0.10f) * (_relics.Contains(RelicKind.RelicMoonCloak) ? 0.84f : 1f));
        public float AreaMultiplier => 1f + AreaLevel * 0.16f;
        public float ArmorDamageScale => Mathf.Max(0.45f, (1f - ArmorLevel * 0.08f) * (_relics.Contains(RelicKind.RelicGiantSlayer) ? 0.88f : 1f));
        public float MagnetMultiplier => 1f + MagnetLevel * 0.28f;
        public float KnockbackMultiplier => 1f + BlastLevel * 0.16f;
        public float XpGainMultiplier => _relics.Contains(RelicKind.RelicFateDice) ? 1.25f : 1f;
        public float RegenPerSecond => ThornsLevel * 1.6f;
        public float ContactThornsDamage => ThornsLevel > 0 ? (28f + ThornsLevel * 18f) * DamageMultiplier : 0f;

        private float _punchTimer;
        private float _spinKickTimer = 0.2f;
        private float _kiWaveTimer = 0.3f;
        private float _auraTickTimer = 0.2f;
        private float _baguetteTimer = 0.4f;
        private float _wineTimer = 0.5f;
        private float _basketTimer = 0.5f;
        private float _hoodTimer = 0.3f;
        private float _daggerTimer = 0.2f;
        private float _appleTimer = 0.6f;
        private float _roseTickTimer = 0.2f;
        private float _roseAngle;
        private int _vampKillCounter;

        private RedHoodController _player;
        private ObjectPool<VfxMeshEffect> _vfxPool;
        private ObjectPool<ProjectileEntity> _projPool;
        private ObjectPool<HazardZone> _zonePool;

        private Material _punchVfxMat;
        private Material _meteorVfxMat;
        private Material _hoodVfxMat;
        private Material _danceVfxMat;
        private Material _breadVfxMat;
        private Material _excalVfxMat;
        private Material _windRingVfxMat;
        private Material _windConeVfxMat;
        private Material _tempestRingVfxMat;
        private Material _tempestConeVfxMat;
        private Material _auraVfxMat;
        private Material _infernoVfxMat;
        private Material _roseBladeMat;
        private Material _roseEvoBladeMat;

        private Transform _auraRingVisual;
        private Renderer _auraRingRenderer;
        private Transform _roseOrbitRoot;
        private readonly List<Transform> _roseBladeVisuals = new List<Transform>(12);

        void Awake()
        {
            ActiveInstance = this;
            _player = GetComponent<RedHoodController>();

            _punchVfxMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.VfxCoreWhite, 0, 5.5f, 0.94f);
            _meteorVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.VfxCoreWhite, 0, 6.5f, 0.96f);
            _hoodVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.VfxCoreWhite, 1, 5.0f, 0.90f);
            _danceVfxMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.AccentEvoGold, 0, 6.5f, 0.95f);
            _breadVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentBread, Palette.VfxCoreWhite, 0, 4.5f, 0.92f);
            _excalVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.VfxCoreWhite, 0, 5.8f, 0.96f);
            _windRingVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentWind, Palette.VfxCoreWhite, 1, 5.5f, 0.88f);
            _windConeVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentWind, Palette.VfxCoreWhite, 2, 7.0f, 0.85f);
            _tempestRingVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 1, 6.5f, 0.92f);
            _tempestConeVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 2, 8.5f, 0.90f);
            _auraVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.VfxCoreWhite, 1, 3.8f, 0.42f);
            _infernoVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.AccentAura, 1, 4.8f, 0.52f);
            _roseBladeMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.AccentHellfire, 0, 6.0f, 0.94f);
            _roseEvoBladeMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.RedHoodPrimary, 0, 8.0f, 0.96f);

            _vfxPool = new ObjectPool<VfxMeshEffect>(
                createFunc: () =>
                {
                    var go = new GameObject("AttackVfxMesh");
                    return go.AddComponent<VfxMeshEffect>();
                },
                actionOnGet: fx => fx.gameObject.SetActive(true),
                actionOnRelease: fx => fx.gameObject.SetActive(false),
                actionOnDestroy: fx => { if (fx != null) Destroy(fx.gameObject); },
                collectionCheck: false,
                defaultCapacity: 28,
                maxSize: 110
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
                defaultCapacity: 24,
                maxSize: 140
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
                maxSize: 40
            );
        }

        void OnDestroy()
        {
            if (ActiveInstance == this) ActiveInstance = null;
        }

        void Start()
        {
            BuildAuraRingVisual();
            BuildRoseOrbitVisuals();
        }

        void BuildAuraRingVisual()
        {
            var go = new GameObject("HakiAuraRing");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.transform.localScale = new Vector3(2.8f, 1f, 2.8f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralVfxMeshes.GetHollowRing();
            _auraRingRenderer = go.AddComponent<MeshRenderer>();
            _auraRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _auraRingRenderer.receiveShadows = false;
            _auraRingRenderer.sharedMaterial = _auraVfxMat;
            go.SetActive(false);
            _auraRingVisual = go.transform;
        }

        void BuildRoseOrbitVisuals()
        {
            var root = new GameObject("RoseOrbitRoot");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            _roseOrbitRoot = root.transform;

            for (int i = 0; i < 12; i++)
            {
                var blade = new GameObject($"RoseBlade_{i}");
                blade.transform.SetParent(_roseOrbitRoot, false);
                var mf = blade.AddComponent<MeshFilter>();
                mf.sharedMesh = ProceduralVfxMeshes.GetCrescentArc();
                var mr = blade.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sharedMaterial = _roseBladeMat;
                blade.SetActive(false);
                _roseBladeVisuals.Add(blade.transform);
            }
        }

        public int GetLevel(UpgradeKind kind) => _levels.TryGetValue(kind, out int lv) ? lv : 0;
        public bool IsEvolved(UpgradeKind kind) => _evolved.Contains(kind);
        public bool HasRelic(RelicKind kind) => _relics.Contains(kind);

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

        public RelicMeta TryGrantRandomChestRelic()
        {
            var candidates = new List<RelicMeta>();
            for (int i = 0; i < WeaponDatabase.AllRelics.Length; i++)
            {
                var r = WeaponDatabase.AllRelics[i];
                if (!_relics.Contains(r.Kind)) candidates.Add(r);
            }
            if (candidates.Count == 0) return null;

            var chosen = candidates[Random.Range(0, candidates.Count)];
            _relics.Add(chosen.Kind);
            if (chosen.Kind == RelicKind.RelicFateDice && GameLoop.Instance != null)
            {
                GameLoop.Instance.GrantBonusRerolls(3);
            }
            return chosen;
        }

        public void ResetForNewRun()
        {
            _levels.Clear();
            _evolved.Clear();
            _relics.Clear();
            _vampKillCounter = 0;
            ResetAllWeaponCooldowns();
        }

        public void ResetAllWeaponCooldowns()
        {
            _punchTimer = 0f;
            _spinKickTimer = 0.02f;
            _kiWaveTimer = 0.04f;
            _auraTickTimer = 0.02f;
            _baguetteTimer = 0.05f;
            _wineTimer = 0.06f;
            _basketTimer = 0.05f;
            _hoodTimer = 0.03f;
            _daggerTimer = 0.01f;
            _appleTimer = 0.07f;
            _roseTickTimer = 0.02f;
        }

        public void OnEnemyKilledForRelics()
        {
            if (!_relics.Contains(RelicKind.RelicCrimsonVamp) || _player == null) return;
            _vampKillCounter++;
            if (_vampKillCounter >= 10)
            {
                _vampKillCounter = 0;
                _player.Heal(6f);
            }
        }

        public float ComputeFinalHitDamage(WolfEntity target, float baseDamage)
        {
            float dmg = baseDamage;
            if (target != null && target.IsEliteOrBoss && _relics.Contains(RelicKind.RelicGiantSlayer))
            {
                dmg *= 1.45f;
            }
            if (Random.value < CritChance)
            {
                dmg *= 2.0f;
            }
            return dmg;
        }

        public void NotifyRelicExecution(Vector3 pos)
        {
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayShockwaveRing(pos, 0.4f, 3.6f, Palette.AccentDanger, Palette.VfxCoreWhite, 0.18f);
            }
            if (EnemyManager.Instance == null) return;
            var wolves = EnemyManager.Instance.ActiveWolves;
            float blastSq = 2.2f * 2.2f;
            float splashDmg = 28f * DamageMultiplier;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w.IsDead) continue;
                Vector3 d = w.transform.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f && d.sqrMagnitude <= blastSq)
                {
                    w.ApplyDamage(splashDmg, d.normalized, 6f, false);
                }
            }
        }

        public void TryProcChainLightning(WolfEntity primaryTarget, float hitDmg)
        {
            if (!_relics.Contains(RelicKind.RelicChainLightning) || primaryTarget == null) return;
            if (Random.value > 0.28f || EnemyManager.Instance == null) return;

            Vector3 center = primaryTarget.transform.position;
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayShockwaveRing(center, 0.5f, 5.2f, Palette.AccentHellfire, Palette.VfxCoreWhite, 0.16f);
            }

            var wolves = EnemyManager.Instance.ActiveWolves;
            int chained = 0;
            float chainDmg = hitDmg * 0.55f;
            float rSq = 5.4f * 5.4f;
            for (int i = wolves.Count - 1; i >= 0 && chained < 3; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w == null || w == primaryTarget || w.IsDead) continue;
                Vector3 d = w.transform.position - center;
                d.y = 0f;
                if (d.sqrMagnitude <= rSq)
                {
                    w.ApplyDamage(chainDmg, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 3f);
                    chained++;
                }
            }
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
            sb.Append("武器: ");
            bool first = true;
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                int lv = GetLevel(w);
                if (lv <= 0) continue;
                if (!first) sb.Append(" | ");
                first = false;
                var m = WeaponDatabase.Get(w);
                sb.Append(m.ShortTag).Append(IsEvolved(w) ? "★" : $"L{lv}");
            }
            if (first) sb.Append("選択中");

            if (_relics.Count > 0)
            {
                sb.Append("\n秘宝: ");
                bool rFirst = true;
                for (int i = 0; i < WeaponDatabase.AllRelics.Length; i++)
                {
                    var r = WeaponDatabase.AllRelics[i];
                    if (!_relics.Contains(r.Kind)) continue;
                    if (!rFirst) sb.Append('・');
                    rFirst = false;
                    sb.Append(r.ShortTag);
                }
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
                    _punchTimer = (evo ? 0.26f : Mathf.Max(0.28f, 0.62f - (PunchLevel - 1) * 0.08f)) * cdScale;
                    FireHundredFists(awakened, evo);
                }
            }

            if (SpinKickLevel > 0)
            {
                _spinKickTimer -= dt;
                if (_spinKickTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponSpinKick);
                    _spinKickTimer = (evo ? 0.34f : Mathf.Max(0.65f, 1.35f - (SpinKickLevel - 1) * 0.15f)) * cdScale;
                    FireCycloneKick(awakened, evo);
                }
            }

            if (KiWaveLevel > 0)
            {
                _kiWaveTimer -= dt;
                if (_kiWaveTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponKiWave);
                    _kiWaveTimer = (evo ? 0.80f : Mathf.Max(0.75f, 1.40f - (KiWaveLevel - 1) * 0.15f)) * cdScale;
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
                    _auraTickTimer = (evo ? 0.28f : 0.40f) * cdScale;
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
                    _baguetteTimer = (evo ? 0.95f : Mathf.Max(0.95f, 1.85f - (BaguetteLevel - 1) * 0.18f)) * cdScale;
                    FireIronBaguette(awakened, evo);
                }
            }

            if (WineLevel > 0)
            {
                _wineTimer -= dt;
                if (_wineTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponWine);
                    _wineTimer = (evo ? 1.40f : Mathf.Max(1.25f, 2.15f - (WineLevel - 1) * 0.18f)) * cdScale;
                    FireGrannyWine(awakened, evo);
                }
            }

            if (BasketLevel > 0)
            {
                _basketTimer -= dt;
                if (_basketTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponBasket);
                    _basketTimer = (evo ? 0.88f : Mathf.Max(1.0f, 1.80f - (BasketLevel - 1) * 0.16f)) * cdScale;
                    FireGiftBasket(awakened, evo);
                }
            }

            if (HoodLevel > 0)
            {
                _hoodTimer -= dt;
                if (_hoodTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponHoodSweep);
                    _hoodTimer = (evo ? 0.68f : Mathf.Max(0.75f, 1.48f - (HoodLevel - 1) * 0.16f)) * cdScale;
                    FireHoodWhip(awakened, evo);
                }
            }

            if (DaggerLevel > 0)
            {
                _daggerTimer -= dt;
                if (_daggerTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponSilverDagger);
                    _daggerTimer = (evo ? 0.28f : Mathf.Max(0.36f, 0.78f - (DaggerLevel - 1) * 0.09f)) * cdScale;
                    FireSilverDaggers(awakened, evo);
                }
            }

            if (AppleLevel > 0)
            {
                _appleTimer -= dt;
                if (_appleTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponAppleBomb);
                    _appleTimer = (evo ? 1.15f : Mathf.Max(1.15f, 2.05f - (AppleLevel - 1) * 0.18f)) * cdScale;
                    FireAppleBombs(awakened, evo);
                }
            }

            if (RoseLevel > 0)
            {
                bool evo = IsEvolved(UpgradeKind.WeaponRoseThorns);
                UpdateRoseOrbit(dt, awakened, evo);
            }
            else if (_roseOrbitRoot != null && _roseOrbitRoot.gameObject.activeSelf)
            {
                _roseOrbitRoot.gameObject.SetActive(false);
            }
        }

        void UpdateAuraVisual(bool evo)
        {
            if (_auraRingVisual == null) return;
            if (!_auraRingVisual.gameObject.activeSelf) _auraRingVisual.gameObject.SetActive(true);
            float radius = GetAuraRadius(evo);
            float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.04f;
            _auraRingVisual.localScale = new Vector3(radius * pulse, 1f, radius * pulse);
            if (_auraRingRenderer != null)
            {
                _auraRingRenderer.sharedMaterial = evo ? _infernoVfxMat : _auraVfxMat;
            }
        }

        float GetAuraRadius(bool evo) => (evo ? 5.8f : 3.4f + (AuraLevel - 1) * 0.42f) * AreaMultiplier;

        void FireHundredFists(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            float range = (evo ? 6.4f : 4.4f + (PunchLevel - 1) * 0.45f) * AreaMultiplier;
            float dmg = (evo ? 34f : 18f + (PunchLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.35f : 1f);
            float kb = (evo ? 13f : 7.5f + PunchLevel * 0.8f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            int punches = (evo ? 5 : (awakened ? 3 : 2)) + BonusProjectiles;
            Material mat = evo ? _meteorVfxMat : _punchVfxMat;
            for (int p = 0; p < punches; p++)
            {
                float offset = p - (punches - 1) * 0.5f;
                Vector3 dir = Quaternion.Euler(0f, offset * (evo ? 11f : 7f), 0f) * aim;
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (offset * 0.30f);
                Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, (p % 2 == 0 ? 18f : -18f));
                float scale = (evo ? 2.4f : 1.75f) * AreaMultiplier;
                SpawnVfx(ProceduralVfxMeshes.GetCrescentArc(), mat,
                    origin + Vector3.up * (0.68f + (p % 2) * 0.14f) + dir * (0.85f + Mathf.Abs(offset) * 0.2f) + side,
                    rot, new Vector3(scale * 0.55f, 1f, scale * 0.55f), new Vector3(scale * 1.15f, 1.2f, scale * 1.35f), 0f, 0.18f);
            }

            bool hitAny = false;
            Vector3 chainCenter = origin + aim * 2.5f;
            var wolves = EnemyManager.Instance.ActiveWolves;
            float coneDot = evo ? 0.12f : 0.32f;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                float d = delta.magnitude;
                if (d <= range + w.HitRadius && (d < 1.0f || Vector3.Dot(delta.normalized, aim) > coneDot))
                {
                    if (!hitAny) chainCenter = w.transform.position;
                    float finalDmg = ComputeFinalHitDamage(w, dmg);
                    w.ApplyDamage(finalDmg, aim, kb);
                    TryProcChainLightning(w, finalDmg);
                    hitAny = true;
                }
            }

            if (hitAny)
            {
                if (evo) TriggerAreaBurst(chainCenter, 3.2f * AreaMultiplier, dmg * 0.55f, Palette.AccentEvoGold, 9f);
                if (FeelAndVfxManager.Instance != null) FeelAndVfxManager.Instance.PlayPunchFeedback(origin + aim * 1.8f + Vector3.up * 0.6f);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayPunch();
        }

        void FireCycloneKick(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = (evo ? 5.4f : 3.3f + (SpinKickLevel - 1) * 0.40f) * AreaMultiplier * (awakened ? 1.2f : 1f);
            float dmg = (evo ? 30f : 22f + (SpinKickLevel - 1) * 6f) * DamageMultiplier;
            float kb = (evo ? 14f : 10f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            Material ringMat = evo ? _tempestRingVfxMat : _windRingVfxMat;
            Material coneMat = evo ? _tempestConeVfxMat : _windConeVfxMat;
            SpawnVfx(ProceduralVfxMeshes.GetHollowRing(), ringMat, origin + Vector3.up * 0.32f, Quaternion.identity,
                new Vector3(radius * 0.45f, 1f, radius * 0.45f), new Vector3(radius, 1f, radius), 480f, evo ? 0.30f : 0.24f);
            SpawnVfx(ProceduralVfxMeshes.GetTornadoCone(), coneMat, origin + Vector3.up * 0.08f, Quaternion.identity,
                new Vector3(radius * 0.35f, 0.7f, radius * 0.35f), new Vector3(radius * 0.78f, 1.35f, radius * 0.78f), 640f, evo ? 0.32f : 0.25f);
            DamageInRadius(origin, radius, dmg, kb);

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireKiWave(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int count = (evo ? 2 : (KiWaveLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            float speed = evo ? 24f : 16f;
            float dmg = (evo ? 62f : 28f + (KiWaveLevel - 1) * 8f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float hitR = (evo ? 1.45f : 0.72f) * AreaMultiplier;

            for (int c = 0; c < count; c++)
            {
                float ang = (c - (count - 1) * 0.5f) * 15f;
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
            float dmg = (evo ? 26f : 12f + (AuraLevel - 1) * 4.5f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float kb = (evo ? 5.5f : 2.5f) * KnockbackMultiplier;
            DamageInRadius(origin, radius, dmg, kb);
        }

        void FireIronBaguette(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = (evo ? 6.8f : 4.7f + (BaguetteLevel - 1) * 0.55f) * AreaMultiplier * (awakened ? 1.25f : 1f);
            float dmg = (evo ? 82f : 38f + (BaguetteLevel - 1) * 11f) * DamageMultiplier;
            float kb = (evo ? 20f : 14f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            Vector3 aim = _player != null ? _player.FacingDirection : Vector3.forward;
            Material mat = evo ? _excalVfxMat : _breadVfxMat;
            int swings = (evo ? 2 : 1) + Mathf.Min(1, BonusProjectiles);
            for (int s = 0; s < swings; s++)
            {
                Quaternion rot = Quaternion.LookRotation(Quaternion.Euler(0f, s * (360f / swings), 0f) * aim);
                SpawnVfx(ProceduralVfxMeshes.GetCrescentArc(), mat, origin + Vector3.up * (0.62f + s * 0.12f), rot,
                    new Vector3(radius * 0.6f, 1f, radius * 0.6f), new Vector3(radius * 1.12f, 1.2f, radius * 1.12f), s % 2 == 0 ? 260f : -260f, 0.28f);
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
            int bottles = (evo ? 3 : (WineLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            float zoneR = (evo ? 3.8f : 2.5f + (WineLevel - 1) * 0.28f) * AreaMultiplier;
            float tickDmg = (evo ? 24f : 13f + (WineLevel - 1) * 4f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float duration = evo ? 4.4f : 3.0f + WineLevel * 0.25f;

            for (int i = 0; i < bottles; i++)
            {
                Vector3 target = origin + Quaternion.Euler(0f, i * (360f / bottles) + Random.Range(-25f, 25f), 0f) * Vector3.forward * Random.Range(3.5f, 7.8f);
                var proj = _projPool.Get();
                proj.SetupLobbedWine(origin, target, 0.52f, zoneR, tickDmg, duration, evo, SpawnHazardZone, ReleaseProj);
            }
        }

        void FireGiftBasket(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int baskets = (evo ? 2 : (BasketLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            int bounces = evo ? 6 : 3 + BasketLevel;
            float dmg = (evo ? 40f : 24f + (BasketLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.3f : 1f);

            for (int b = 0; b < baskets; b++)
            {
                Vector3 dir = Quaternion.Euler(0f, (b - (baskets - 1) * 0.5f) * 28f, 0f) * aim;
                var proj = _projPool.Get();
                proj.SetupLinear(ProjectileMode.RicochetBasket, origin + dir * 0.7f, dir, evo ? 17.5f : 13.5f, dmg, 7f * KnockbackMultiplier, 0.88f * AreaMultiplier, 2.5f, bounces, evo, ReleaseProj);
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
            float radius = (evo ? 5.8f : 3.6f + (HoodLevel - 1) * 0.45f) * AreaMultiplier * (awakened ? 1.25f : 1f);
            float dmg = (evo ? 46f : 22f + (HoodLevel - 1) * 7f) * DamageMultiplier;
            float kb = (evo ? 14f : 9f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            SpawnVfx(ProceduralVfxMeshes.GetHollowRing(), evo ? _danceVfxMat : _hoodVfxMat, origin + Vector3.up * 0.48f, Quaternion.identity,
                new Vector3(radius * 0.45f, 1f, radius * 0.45f), new Vector3(radius, 1f, radius), 420f, 0.24f);
            if (evo)
            {
                for (int b = 0; b < 4; b++)
                {
                    Quaternion rot = Quaternion.Euler(0f, b * 90f + Random.Range(-15f, 15f), 0f);
                    SpawnVfx(ProceduralVfxMeshes.GetCrescentArc(), _danceVfxMat, origin + Vector3.up * 0.58f, rot,
                        new Vector3(radius * 0.55f, 1f, radius * 0.55f), new Vector3(radius, 1.15f, radius), 540f, 0.24f);
                }
            }

            DamageInRadius(origin, radius, dmg, kb);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireSilverDaggers(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int knives = (evo ? 8 : (1 + (DaggerLevel + 1) / 2)) + BonusProjectiles;
            float dmg = (evo ? 32f : 19f + (DaggerLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float speed = evo ? 23f : 19f;
            int pierce = evo ? 4 : (DaggerLevel >= 4 ? 2 : 1);

            for (int k = 0; k < knives; k++)
            {
                float ang = evo
                    ? (k * (360f / knives) + Time.time * 95f)
                    : (k - (knives - 1) * 0.5f) * 11f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * aim;
                var proj = _projPool.Get();
                proj.SetupLinear(ProjectileMode.SilverDagger, origin + dir * 0.65f, dir, speed, dmg, 4.5f * KnockbackMultiplier, 0.58f * AreaMultiplier, 1.5f, 0, evo, ReleaseProj, pierce);
            }

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireAppleBombs(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            int bombs = (evo ? 3 : (AppleLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            float blastR = (evo ? 4.4f : 2.9f + (AppleLevel - 1) * 0.32f) * AreaMultiplier;
            float dmg = (evo ? 68f : 34f + (AppleLevel - 1) * 10f) * DamageMultiplier * (awakened ? 1.3f : 1f);

            WolfEntity clusterTarget = FindNearestWolf(origin, 14f);
            Vector3 baseAim = clusterTarget != null ? (clusterTarget.transform.position - origin) : (_player != null ? _player.FacingDirection * 5f : Vector3.forward * 5f);
            baseAim.y = 0f;
            if (baseAim.sqrMagnitude < 1f) baseAim = Vector3.forward * 4.5f;

            for (int i = 0; i < bombs; i++)
            {
                Vector3 offset = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * (360f / bombs), 0f) * Vector3.forward * 3.2f;
                Vector3 target = origin + Vector3.ClampMagnitude(baseAim, 8.5f) + offset;
                var proj = _projPool.Get();
                proj.SetupLobbedApple(origin, target, 0.46f, blastR, dmg, evo, OnAppleDetonated, ReleaseProj);
            }
        }

        void OnAppleDetonated(Vector3 center, float radius, float dmg, bool evo)
        {
            TriggerAreaBurst(center, radius, dmg, evo ? Palette.AccentEvoGold : Palette.RedHoodPrimary, (evo ? 15f : 10f) * KnockbackMultiplier);
            if (evo)
            {
                for (int s = 0; s < 3; s++)
                {
                    Vector3 subPos = center + Quaternion.Euler(0f, s * 120f + Random.Range(0f, 40f), 0f) * Vector3.forward * (radius * 0.65f);
                    TriggerAreaBurst(subPos, radius * 0.58f, dmg * 0.45f, Palette.AccentDanger, 8f);
                }
            }
        }

        void UpdateRoseOrbit(float dt, bool awakened, bool evo)
        {
            if (_roseOrbitRoot == null) return;
            if (!_roseOrbitRoot.gameObject.activeSelf) _roseOrbitRoot.gameObject.SetActive(true);

            int bladeCount = Mathf.Min(_roseBladeVisuals.Count, (evo ? 8 : (2 + RoseLevel / 2)) + BonusProjectiles);
            float orbitRadius = (evo ? 4.2f : 2.6f + (RoseLevel - 1) * 0.25f) * AreaMultiplier;
            float spinSpeed = (evo ? 260f : 175f + RoseLevel * 12f) * (awakened ? 1.35f : 1f);
            _roseAngle = (_roseAngle + spinSpeed * dt) % 360f;

            for (int i = 0; i < _roseBladeVisuals.Count; i++)
            {
                var tr = _roseBladeVisuals[i];
                if (i >= bladeCount)
                {
                    if (tr.gameObject.activeSelf) tr.gameObject.SetActive(false);
                    continue;
                }
                if (!tr.gameObject.activeSelf) tr.gameObject.SetActive(true);

                bool innerCounterRing = evo && (i % 2 == 1);
                float r = innerCounterRing ? orbitRadius * 0.65f : orbitRadius;
                float dirSign = innerCounterRing ? -1.2f : 1.0f;
                float ang = (_roseAngle * dirSign) + i * (360f / bladeCount);
                Vector3 localPos = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * r;
                tr.localPosition = localPos;
                tr.localRotation = Quaternion.Euler(0f, ang + 90f, 0f);
                tr.localScale = Vector3.one * ((evo ? 1.35f : 1.05f) * AreaMultiplier);
                var rend = tr.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = evo ? _roseEvoBladeMat : _roseBladeMat;
            }

            _roseTickTimer -= dt;
            if (_roseTickTimer <= 0f)
            {
                _roseTickTimer = evo ? 0.22f : 0.30f;
                float dmg = (evo ? 26f : 14f + (RoseLevel - 1) * 4.5f) * DamageMultiplier * (awakened ? 1.3f : 1f);
                float hitR = 1.05f * AreaMultiplier;
                var wolves = EnemyManager.Instance.ActiveWolves;

                for (int b = 0; b < bladeCount; b++)
                {
                    Vector3 bPos = _roseBladeVisuals[b].position;
                    bPos.y = 0f;
                    for (int i = wolves.Count - 1; i >= 0; i--)
                    {
                        if (i >= wolves.Count) continue;
                        var w = wolves[i];
                        Vector3 d = w.transform.position - bPos;
                        d.y = 0f;
                        float lim = hitR + w.HitRadius;
                        if (d.sqrMagnitude <= lim * lim)
                        {
                            float finalDmg = ComputeFinalHitDamage(w, dmg);
                            Vector3 push = (w.transform.position - transform.position);
                            push.y = 0f;
                            w.ApplyDamage(finalDmg, push.sqrMagnitude > 0.01f ? push.normalized : Vector3.forward, 5.5f * KnockbackMultiplier);
                            TryProcChainLightning(w, finalDmg);
                        }
                    }
                }
            }
        }

        void TriggerAreaBurst(Vector3 center, float radius, float dmg, Color color, float kb)
        {
            DamageInRadius(center, radius, dmg, kb);
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayBurst(center + Vector3.up * 0.5f, color, 12, 1.3f, 1.15f);
                FeelAndVfxManager.Instance.PlayShockwaveRing(center, 0.8f, radius * 2f, color, Palette.VfxCoreWhite, 0.24f);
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
                    float finalDmg = ComputeFinalHitDamage(w, dmg);
                    w.ApplyDamage(finalDmg, pushDir, kb);
                    TryProcChainLightning(w, finalDmg);
                }
            }
        }

        Vector3 GetAimDirection(Vector3 origin)
        {
            Vector3 aim = _player != null ? _player.FacingDirection : transform.forward;
            WolfEntity nearest = FindNearestWolf(origin, 13f);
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

        void ReleaseProj(ProjectileEntity proj) => _projPool.Release(proj);

        void SpawnVfx(Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 startScale, Vector3 endScale, float spinDegPerSec, float life)
        {
            var fx = _vfxPool.Get();
            fx.Play(mesh, mat, pos, rot, startScale, endScale, spinDegPerSec, life, ReleaseVfx);
        }

        void ReleaseVfx(VfxMeshEffect fx) => _vfxPool.Release(fx);
    }
}
