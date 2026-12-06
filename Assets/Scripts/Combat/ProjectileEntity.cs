using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    public enum ProjectileMode
    {
        KiOrb,
        KiBeam,
        RicochetBasket,
        LobbedWine,
        SilverDagger,
        AppleBomb
    }

    /// <summary>
    /// Pooled projectile entity for Ki Wave, Crimson Beam, Ricochet Basket, Lobbed Wine,
    /// Silver Hunter Daggers, and Explosive Apple Bombs.
    /// </summary>
    public class ProjectileEntity : MonoBehaviour
    {
        private ProjectileMode _mode;
        private Vector3 _dir;
        private Vector3 _startPos;
        private Vector3 _targetPos;
        private float _speed;
        private float _damage;
        private float _knockback;
        private float _hitRadius;
        private float _remainingLife;
        private float _totalLife;
        private int _bouncesLeft;
        private int _pierceLeft;
        private bool _evolved;
        private float _zoneRadius;
        private float _zoneTickDmg;
        private float _zoneDuration;
        private readonly HashSet<WolfEntity> _hitWolves = new HashSet<WolfEntity>();
        private System.Action<ProjectileEntity> _onRelease;
        private System.Action<Vector3, float, float, float, bool> _onSpawnZone;
        private System.Action<Vector3, float, float, bool> _onAppleExplode;

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private TrailRenderer _trail;
        private Material _kiMat;
        private Material _beamMat;
        private Material _basketMat;
        private Material _evoBasketMat;
        private Material _wineMat;
        private Material _daggerMat;
        private Material _moonDaggerMat;
        private Material _appleMat;
        private Material _goldAppleMat;
        private Material _trailMat;

        void Awake()
        {
            _kiMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 3, 6f, 0.94f);
            _beamMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.VfxCoreWhite, 3, 8f, 0.96f);
            _basketMat = ToonMaterialFactory.CreateToon(Palette.RedHoodBasket, 1.8f, 0.25f);
            _evoBasketMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.8f, 0.4f, Palette.AccentEvoGold * 0.8f);
            _wineMat = ToonMaterialFactory.CreateToon(Palette.AccentWine, 1.6f, 0.35f, Palette.AccentWine * 0.7f);
            _daggerMat = ToonMaterialFactory.CreateVfx(Palette.WolfSecondary, Palette.VfxCoreWhite, 3, 7f, 0.95f);
            _moonDaggerMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.AccentEvoGold, 3, 9f, 0.98f);
            _appleMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.6f, 0.35f, Palette.RedHoodPrimary * 0.35f);
            _goldAppleMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.6f, 0.45f, Palette.AccentEvoGold * 0.6f);

            _trailMat = new Material(Shader.Find("Sprites/Default"));
            _trailMat.mainTexture = ProceduralVfxMeshes.GetSparkSpriteTexture();

            var meshGo = new GameObject("ProjMesh");
            meshGo.transform.SetParent(transform, false);
            _filter = meshGo.AddComponent<MeshFilter>();
            _renderer = meshGo.AddComponent<MeshRenderer>();

            _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = _trailMat;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.minVertexDistance = 0.15f;
        }

        public void SetupLinear(ProjectileMode mode, Vector3 pos, Vector3 dir, float speed, float damage, float knockback, float hitRadius, float life, int bounces, bool evolved, System.Action<ProjectileEntity> onRelease, int pierce = 999)
        {
            _mode = mode;
            pos.y = 0.75f;
            transform.position = pos;
            _dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            _dir.y = 0f;
            _dir.Normalize();
            transform.rotation = Quaternion.LookRotation(_dir, Vector3.up);
            _speed = speed;
            _damage = damage;
            _knockback = knockback;
            _hitRadius = hitRadius;
            _remainingLife = life;
            _totalLife = life;
            _bouncesLeft = bounces;
            _pierceLeft = pierce;
            _evolved = evolved;
            _onRelease = onRelease;
            _onSpawnZone = null;
            _onAppleExplode = null;
            _hitWolves.Clear();

            if (_renderer != null && _filter != null)
            {
                _renderer.transform.localRotation = Quaternion.identity;
                if (mode == ProjectileMode.KiBeam)
                {
                    _filter.sharedMesh = ProceduralVfxMeshes.GetEnergyLance();
                    _renderer.sharedMaterial = _beamMat;
                    _renderer.transform.localScale = new Vector3(hitRadius * 1.4f, hitRadius * 1.2f, hitRadius * 2.3f);
                    ConfigureTrail(0.22f, 0.42f, Palette.RedHoodPrimary, Palette.AccentEvoGold);
                }
                else if (mode == ProjectileMode.KiOrb)
                {
                    _filter.sharedMesh = ProceduralVfxMeshes.GetEnergyLance();
                    _renderer.sharedMaterial = _kiMat;
                    _renderer.transform.localScale = new Vector3(hitRadius * 1.0f, hitRadius * 1.0f, hitRadius * 1.25f);
                    ConfigureTrail(0.20f, 0.24f, Palette.AccentMikiri, Palette.VfxCoreWhite);
                }
                else if (mode == ProjectileMode.SilverDagger)
                {
                    _filter.sharedMesh = ProceduralVfxMeshes.GetEnergyLance();
                    _renderer.sharedMaterial = evolved ? _moonDaggerMat : _daggerMat;
                    _renderer.transform.localScale = new Vector3(hitRadius * 0.55f, hitRadius * 0.35f, hitRadius * 1.65f);
                    ConfigureTrail(0.14f, 0.16f, evolved ? Palette.AccentMikiri : Palette.WolfSecondary, Palette.VfxCoreWhite);
                }
                else
                {
                    _filter.sharedMesh = ProceduralCharMeshes.GetWickerBasketMesh();
                    _renderer.sharedMaterial = evolved ? _evoBasketMat : _basketMat;
                    _renderer.transform.localScale = Vector3.one * (hitRadius * 2.2f);
                    ConfigureTrail(0.24f, 0.26f, evolved ? Palette.AccentEvoGold : Palette.RedHoodBasket, Palette.VfxCoreWhite);
                }
            }
        }

        public void SetupLobbedWine(Vector3 startPos, Vector3 targetPos, float flightDuration, float zoneRadius, float tickDmg, float zoneDuration, bool evolved, System.Action<Vector3, float, float, float, bool> onSpawnZone, System.Action<ProjectileEntity> onRelease)
        {
            _mode = ProjectileMode.LobbedWine;
            startPos.y = 0.8f;
            targetPos.y = 0f;
            _startPos = startPos;
            _targetPos = targetPos;
            transform.position = startPos;
            _totalLife = Mathf.Max(0.15f, flightDuration);
            _remainingLife = _totalLife;
            _evolved = evolved;
            _zoneRadius = zoneRadius;
            _zoneTickDmg = tickDmg;
            _zoneDuration = zoneDuration;
            _onSpawnZone = onSpawnZone;
            _onAppleExplode = null;
            _onRelease = onRelease;
            _hitWolves.Clear();

            if (_renderer != null && _filter != null)
            {
                _filter.sharedMesh = ProceduralCharMeshes.GetWineBottleMesh();
                _renderer.sharedMaterial = _wineMat;
                _renderer.transform.localRotation = Quaternion.identity;
                _renderer.transform.localScale = Vector3.one * 1.35f;
                ConfigureTrail(0.22f, 0.22f, evolved ? Palette.AccentHellfire : Palette.AccentWine, Palette.VfxCoreWhite);
            }
        }

        public void SetupLobbedApple(Vector3 startPos, Vector3 targetPos, float flightDuration, float blastRadius, float blastDamage, bool evolved, System.Action<Vector3, float, float, bool> onExplode, System.Action<ProjectileEntity> onRelease)
        {
            _mode = ProjectileMode.AppleBomb;
            startPos.y = 0.8f;
            targetPos.y = 0f;
            _startPos = startPos;
            _targetPos = targetPos;
            transform.position = startPos;
            _totalLife = Mathf.Max(0.18f, flightDuration);
            _remainingLife = _totalLife;
            _evolved = evolved;
            _zoneRadius = blastRadius;
            _damage = blastDamage;
            _onAppleExplode = onExplode;
            _onSpawnZone = null;
            _onRelease = onRelease;
            _hitWolves.Clear();

            if (_renderer != null && _filter != null)
            {
                _filter.sharedMesh = ProceduralCharMeshes.GetChibiHeadMesh();
                _renderer.sharedMaterial = evolved ? _goldAppleMat : _appleMat;
                _renderer.transform.localRotation = Quaternion.identity;
                _renderer.transform.localScale = Vector3.one * (evolved ? 1.15f : 0.90f);
                ConfigureTrail(0.20f, 0.24f, evolved ? Palette.AccentEvoGold : Palette.RedHoodPrimary, Palette.VfxCoreWhite);
            }
        }

        void ConfigureTrail(float time, float width, Color startCol, Color endCol)
        {
            if (_trail == null) return;
            _trail.Clear();
            _trail.time = time;
            _trail.startWidth = width;
            _trail.endWidth = 0.02f;
            Color s = startCol;
            s.a = 0.85f;
            Color e = endCol;
            e.a = 0f;
            _trail.startColor = s;
            _trail.endColor = e;
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;

            float dt = Time.deltaTime;
            _remainingLife -= dt;

            if (_mode == ProjectileMode.LobbedWine || _mode == ProjectileMode.AppleBomb)
            {
                float u = 1f - Mathf.Clamp01(_remainingLife / _totalLife);
                Vector3 pos = Vector3.Lerp(_startPos, _targetPos, u);
                pos.y = Mathf.Lerp(0.8f, 0.1f, u) + Mathf.Sin(u * Mathf.PI) * 2.6f;
                transform.position = pos;
                if (_renderer != null) _renderer.transform.Rotate(Vector3.right, 380f * dt);

                if (_remainingLife <= 0f)
                {
                    if (_mode == ProjectileMode.LobbedWine)
                    {
                        _onSpawnZone?.Invoke(_targetPos, _zoneRadius, _zoneTickDmg, _zoneDuration, _evolved);
                        if (FeelAndVfxManager.Instance != null)
                        {
                            FeelAndVfxManager.Instance.PlayBurst(_targetPos + Vector3.up * 0.25f, _evolved ? Palette.AccentHellfire : Palette.AccentWine, 12);
                            FeelAndVfxManager.Instance.PlayShockwaveRing(_targetPos, 0.6f, _zoneRadius * 1.9f, _evolved ? Palette.AccentHellfire : Palette.AccentWine, Palette.VfxCoreWhite, 0.24f);
                        }
                    }
                    else
                    {
                        _onAppleExplode?.Invoke(_targetPos, _zoneRadius, _damage, _evolved);
                    }
                    _onRelease?.Invoke(this);
                }
                return;
            }

            if (_remainingLife <= 0f)
            {
                _onRelease?.Invoke(this);
                return;
            }

            transform.position += _dir * (_speed * dt);
            if (_mode == ProjectileMode.RicochetBasket && _renderer != null)
            {
                _renderer.transform.Rotate(Vector3.up, 420f * dt, Space.World);
            }

            CheckHits();
        }

        void CheckHits()
        {
            if (EnemyManager.Instance == null) return;
            var wolves = EnemyManager.Instance.ActiveWolves;
            Vector3 pos = transform.position;
            pos.y = 0f;
            var combat = AutoAttackController.ActiveInstance;

            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (_hitWolves.Contains(w)) continue;

                Vector3 wp = w.transform.position;
                wp.y = 0f;
                float r = _hitRadius + w.HitRadius;
                if ((wp - pos).sqrMagnitude <= r * r)
                {
                    _hitWolves.Add(w);
                    float finalDmg = combat != null ? combat.ComputeFinalHitDamage(w, _damage) : _damage;
                    w.ApplyDamage(finalDmg, _dir, _knockback);
                    combat?.TryProcChainLightning(w, finalDmg);

                    if (_mode == ProjectileMode.SilverDagger)
                    {
                        if (_pierceLeft > 0)
                        {
                            _pierceLeft--;
                        }
                        else
                        {
                            _onRelease?.Invoke(this);
                            return;
                        }
                    }
                    else if (_mode == ProjectileMode.RicochetBasket)
                    {
                        if (_evolved)
                        {
                            TriggerBasketSubExplosion(pos);
                        }
                        if (_bouncesLeft > 0)
                        {
                            _bouncesLeft--;
                            var next = FindNextTarget(pos, w);
                            if (next != null)
                            {
                                Vector3 d = next.transform.position - pos;
                                d.y = 0f;
                                if (d.sqrMagnitude > 0.001f) _dir = d.normalized;
                            }
                            else
                            {
                                _dir = Quaternion.Euler(0f, Random.Range(95f, 165f), 0f) * _dir;
                            }
                            transform.rotation = Quaternion.LookRotation(_dir, Vector3.up);
                        }
                        else
                        {
                            _onRelease?.Invoke(this);
                        }
                        return;
                    }
                }
            }
        }

        void TriggerBasketSubExplosion(Vector3 center)
        {
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayBurst(center + Vector3.up * 0.4f, Palette.AccentEvoGold, 10, 1.2f, 1.0f);
                FeelAndVfxManager.Instance.PlayShockwaveRing(center, 0.6f, 5.2f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 0.22f);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion();

            var wolves = EnemyManager.Instance.ActiveWolves;
            float blastR = 2.8f;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - center;
                delta.y = 0f;
                if (delta.sqrMagnitude <= blastR * blastR)
                {
                    w.ApplyDamage(_damage * 0.65f, delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward, _knockback * 0.6f);
                }
            }
        }

        WolfEntity FindNextTarget(Vector3 pos, WolfEntity exclude)
        {
            WolfEntity best = null;
            float bestSq = 12f * 12f;
            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = 0; i < wolves.Count; i++)
            {
                var w = wolves[i];
                if (w == exclude || _hitWolves.Contains(w)) continue;
                float sq = (w.transform.position - pos).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = w;
                }
            }
            return best;
        }
    }
}
