using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Signature Battle-Tribe mechanic: brushing past a telegraphing or lunging wolf
    /// without getting hit triggers an automatic Mikiri counter shockwave + Spirit boost.
    /// </summary>
    public class GrazeCounterSystem : MonoBehaviour
    {
        public float BaseGrazeRadius = 2.6f;
        public float CounterBlastRadius = 5.5f;
        public float CounterBaseDamage = 42f;
        public float CooldownSeconds = 0.85f;

        private float _cooldownTimer;
        private RedHoodController _player;
        private AutoAttackController _combat;
        private RedHoodAnimator _animator;

        void Awake()
        {
            _player = GetComponent<RedHoodController>();
            _combat = GetComponent<AutoAttackController>();
            _animator = GetComponent<RedHoodAnimator>();
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
                return;
            }
            if (EnemyManager.Instance == null) return;

            float radius = BaseGrazeRadius * (_combat != null ? _combat.GrazeRadiusBonus : 1f);
            Vector3 playerPos = transform.position;
            var wolves = EnemyManager.Instance.ActiveWolves;

            for (int i = 0; i < wolves.Count; i++)
            {
                var w = wolves[i];
                if (!w.IsDangerActive) continue;

                float distSq = (w.transform.position - playerPos).sqrMagnitude;
                float minHit = w.HitRadius + 0.45f;
                float maxGraze = w.HitRadius + radius;
                if (distSq > minHit * minHit && distSq <= maxGraze * maxGraze)
                {
                    TriggerMikiriCounter(playerPos);
                    break;
                }
            }
        }

        public void TriggerMikiriCounter(Vector3 origin)
        {
            _cooldownTimer = CooldownSeconds;
            float dmg = CounterBaseDamage * (_combat != null ? _combat.DamageMultiplier * _combat.MikiriDamageMultiplier : 1f);

            if (EnemyManager.Instance != null)
            {
                var wolves = EnemyManager.Instance.ActiveWolves;
                for (int i = wolves.Count - 1; i >= 0; i--)
                {
                    if (i >= wolves.Count) continue;
                    var w = wolves[i];
                    Vector3 delta = w.transform.position - origin;
                    delta.y = 0f;
                    if (delta.sqrMagnitude <= CounterBlastRadius * CounterBlastRadius)
                    {
                        Vector3 push = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
                        w.ApplyDamage(dmg, push, 16f);
                    }
                }
            }

            if (_animator != null) _animator.TriggerPop(1.32f, 0.18f);
            if (FeelAndVfxManager.Instance != null) FeelAndVfxManager.Instance.PlayMikiriFeedback(origin);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMikiri();
            if (GameLoop.Instance != null) GameLoop.Instance.RegisterMikiri(25f);
        }
    }
}
