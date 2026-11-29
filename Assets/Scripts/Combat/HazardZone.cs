using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled ground burning/hellfire hazard zone spawned by Granny's Wine and Vintage Hellfire.
    /// </summary>
    public class HazardZone : MonoBehaviour
    {
        private float _radius;
        private float _damagePerTick;
        private float _tickInterval;
        private float _tickTimer;
        private float _remainingLife;
        private float _totalLife;
        private System.Action<HazardZone> _onRelease;
        private Renderer _renderer;
        private Material _wineMat;
        private Material _hellfireMat;

        void Awake()
        {
            _wineMat = ToonMaterialFactory.CreateToon(Palette.AccentWine, 1.2f, 0.35f, Palette.AccentWine * 0.9f);
            _hellfireMat = ToonMaterialFactory.CreateToon(Palette.AccentHellfire, 1.2f, 0.45f, Palette.AccentHellfire * 1.25f);

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "HazardDisc";
            var c = disc.GetComponent<Collider>();
            if (c != null) Destroy(c);
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            disc.transform.localScale = new Vector3(2f, 0.02f, 2f);
            _renderer = disc.GetComponent<Renderer>();
        }

        public void Setup(Vector3 pos, float radius, float damagePerTick, float tickInterval, float duration, bool hellfire, System.Action<HazardZone> onRelease)
        {
            pos.y = 0f;
            transform.position = pos;
            _radius = radius;
            _damagePerTick = damagePerTick;
            _tickInterval = Mathf.Max(0.12f, tickInterval);
            _tickTimer = 0.05f;
            _remainingLife = duration;
            _totalLife = Mathf.Max(0.1f, duration);
            _onRelease = onRelease;

            if (_renderer != null)
            {
                _renderer.sharedMaterial = hellfire ? _hellfireMat : _wineMat;
                _renderer.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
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
                float d = _radius * 2f * fade * pulse;
                _renderer.transform.localScale = new Vector3(d, 0.02f, d);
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
