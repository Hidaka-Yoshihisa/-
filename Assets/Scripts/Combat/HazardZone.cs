using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled ground burning/hellfire hazard zone spawned by Granny's Wine and Vintage Hellfire.
    /// Uses StorybookVfx Mode 4 (FlameZone) bubbling toon disc + rising flame sparks.
    /// </summary>
    public class HazardZone : MonoBehaviour
    {
        private float _radius;
        private float _damagePerTick;
        private float _tickInterval;
        private float _tickTimer;
        private float _sparkTimer;
        private float _remainingLife;
        private float _totalLife;
        private bool _hellfire;
        private System.Action<HazardZone> _onRelease;
        private MeshRenderer _renderer;
        private Material _wineMat;
        private Material _hellfireMat;

        void Awake()
        {
            _wineMat = ToonMaterialFactory.CreateVfx(Palette.AccentWine, Palette.AccentHellfire, 4, 3.2f, 0.78f);
            _hellfireMat = ToonMaterialFactory.CreateVfx(Palette.AccentHellfire, Palette.VfxCoreWhite, 4, 4.4f, 0.86f);

            var disc = new GameObject("HazardDisc");
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            var mf = disc.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralVfxMeshes.GetSoftDisc();
            _renderer = disc.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
        }

        public void Setup(Vector3 pos, float radius, float damagePerTick, float tickInterval, float duration, bool hellfire, System.Action<HazardZone> onRelease)
        {
            pos.y = 0f;
            transform.position = pos;
            _radius = radius;
            _damagePerTick = damagePerTick;
            _tickInterval = Mathf.Max(0.12f, tickInterval);
            _tickTimer = 0.05f;
            _sparkTimer = 0.12f;
            _remainingLife = duration;
            _totalLife = Mathf.Max(0.1f, duration);
            _hellfire = hellfire;
            _onRelease = onRelease;

            if (_renderer != null)
            {
                _renderer.sharedMaterial = hellfire ? _hellfireMat : _wineMat;
                _renderer.transform.localScale = new Vector3(radius, 1f, radius);
            }
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;

            float dt = Time.deltaTime;
            _remainingLife -= dt;
            if (_remainingLife <= 0f)
            {
                _onRelease?.Invoke(this);
                return;
            }

            if (_renderer != null)
            {
                float fade = Mathf.Clamp01(_remainingLife / Mathf.Min(0.6f, _totalLife));
                float pulse = 1f + Mathf.Sin(Time.time * 9f) * 0.04f;
                float r = _radius * fade * pulse;
                _renderer.transform.localScale = new Vector3(r, 1f, r);
            }

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = _hellfire ? 0.22f : 0.35f;
                if (FeelAndVfxManager.Instance != null)
                {
                    Vector2 rnd = UnityEngine.Random.insideUnitCircle * (_radius * 0.65f);
                    FeelAndVfxManager.Instance.PlayBurst(transform.position + new Vector3(rnd.x, 0.25f, rnd.y),
                        _hellfire ? Palette.AccentHellfire : Palette.AccentWine, 4, 0.7f, 0.8f);
                }
            }

            _tickTimer -= dt;
            if (_tickTimer <= 0f)
            {
                _tickTimer = _tickInterval;
                ApplyZoneDamage();
            }
        }

        void ApplyZoneDamage()
        {
            if (EnemyManager.Instance == null) return;
            var wolves = EnemyManager.Instance.ActiveWolves;
            Vector3 center = transform.position;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - center;
                delta.y = 0f;
                float r = _radius + w.HitRadius;
                if (delta.sqrMagnitude <= r * r)
                {
                    Vector3 push = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
                    w.ApplyDamage(_damagePerTick, push, 1.5f);
                }
            }
        }
    }
}
