using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    public enum ProjectileMode
    {
        KiOrb,
        KiBeam,
        RicochetBasket,
        LobbedWine
    }

    /// <summary>
    /// Pooled projectile entity for Ki Wave, Crimson Wolf Beam, Gift Basket ricochets,
    /// and lobbed Granny's Wine bottles.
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
        private bool _evolved;
        private float _zoneRadius;
        private float _zoneTickDmg;
        private float _zoneDuration;
        private readonly HashSet<WolfEntity> _hitWolves = new HashSet<WolfEntity>();
        private System.Action<ProjectileEntity> _onRelease;
        private System.Action<Vector3, float, float, float, bool> _onSpawnZone;

        private Renderer _renderer;
        private Material _kiMat;
        private Material _beamMat;
        private Material _basketMat;
        private Material _evoBasketMat;
        private Material _wineMat;

        void Awake()
        {
            _kiMat = ToonMaterialFactory.CreateToon(Palette.AccentMikiri, 1.2f, 0.45f, Palette.AccentMikiri * 1.2f);
            _beamMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.4f, 0.5f, Palette.AccentDanger * 1.5f);
            _basketMat = ToonMaterialFactory.CreateToon(Palette.RedHoodBasket, 1.8f, 0.25f);
            _evoBasketMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.8f, 0.4f, Palette.AccentEvoGold * 0.8f);
            _wineMat = ToonMaterialFactory.CreateToon(Palette.AccentWine, 1.6f, 0.35f, Palette.AccentWine * 0.7f);

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mesh.name = "ProjMesh";
            var c = mesh.GetComponent<Collider>();
            if (c != null) Destroy(c);
            mesh.transform.SetParent(transform, false);
            _renderer = mesh.GetComponent<Renderer>();
        }

        public void SetupLinear(ProjectileMode mode, Vector3 pos, Vector3 dir, float speed, float damage, float knockback, float hitRadius, float life, int bounces, bool evolved, System.Action<ProjectileEntity> onRelease)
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
            _evolved = evolved;
            _onRelease = onRelease;
            _onSpawnZone = null;
            _hitWolves.Clear();

            if (_renderer != null)
            {
                if (mode == ProjectileMode.KiBeam)
                {
                    _renderer.sharedMaterial = _beamMat;
                    _renderer.transform.localScale = new Vector3(hitRadius * 1.6f, hitRadius * 1.2f, hitRadius * 3.2f);
                }
                else if (mode == ProjectileMode.KiOrb)
                {
                    _renderer.sharedMaterial = _kiMat;
                    _renderer.transform.localScale = Vector3.one * (hitRadius * 1.6f);
                }
                else
                {
                    _renderer.sharedMaterial = evolved ? _evoBasketMat : _basketMat;
                    _renderer.transform.localScale = new Vector3(hitRadius * 1.4f, hitRadius * 1.0f, hitRadius * 1.4f);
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
            _onRelease = onRelease;
            _hitWolves.Clear();

            if (_renderer != null)
            {
                _renderer.sharedMaterial = _wineMat;
                _renderer.transform.localScale = new Vector3(0.32f, 0.48f, 0.32f);
            }
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;

            float dt = Time.deltaTime;
            _remainingLife -= dt;

            if (_mode == ProjectileMode.LobbedWine)
            {
                float u = 1f - Mathf.Clamp01(_remainingLife / _totalLife);
                Vector3 pos = Vector3.Lerp(_startPos, _targetPos, u);
                pos.y = Mathf.Lerp(0.8f, 0.1f, u) + Mathf.Sin(u * Mathf.PI) * 2.8f;
                transform.position = pos;
                if (_renderer != null) _renderer.transform.Rotate(Vector3.right, 380f * dt);

                if (_remainingLife <= 0f)
                {
                    _onSpawnZone?.Invoke(_targetPos, _zoneRadius, _zoneTickDmg, _zoneDuration, _evolved);
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.PlayBurst(_targetPos + Vector3.up * 0.25f, _evolved ? Palette.AccentHellfire : Palette.AccentWine, 10);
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
                    w.ApplyDamage(_damage, _dir, _knockback);

                    if (_mode == ProjectileMode.RicochetBasket)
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
