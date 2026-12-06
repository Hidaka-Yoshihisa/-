using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Signature Battle-Tribe mechanic: triggers an automatic Mikiri counter shockwave + Spirit boost
    /// ONLY when actually dodging an active wolf lunge attack (never merely from standing outside a telegraph).
    /// </summary>
    public class GrazeCounterSystem : MonoBehaviour
    {
        public float BaseGrazeBand = 1.10f;
        public float CounterBlastRadius = 5.8f;
        public float CounterBaseDamage = 48f;
        public float CooldownSeconds = 0.78f;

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

            float grazeBand = BaseGrazeBand * (_combat != null ? _combat.GrazeRadiusBonus : 1f);
            Vector3 playerPos = transform.position;
            playerPos.y = 0f;
            var wolves = EnemyManager.Instance.ActiveWolves;

            for (int i = 0; i < wolves.Count; i++)
            {
                var w = wolves[i];
                if (!w.IsLunging || w.HasBeenGrazedThisLunge || w.HitPlayerThisLunge) continue;

                Vector3 lungeDir = w.LungeDir;
                lungeDir.y = 0f;
                if (lungeDir.sqrMagnitude < 0.001f) continue;
                lungeDir.Normalize();

                Vector3 startPos = w.LungeStartPos;
                startPos.y = 0f;
                Vector3 fromStart = playerPos - startPos;

                float startAlong = Vector3.Dot(fromStart, lungeDir);
                if (startAlong < -0.2f || startAlong > w.LungeDistance + w.HitRadius + 0.5f) continue;

                Vector3 wolfPos = w.transform.position;
                wolfPos.y = 0f;
                float wolfProgress = Vector3.Dot(wolfPos - startPos, lungeDir);
                if (wolfProgress < startAlong - 0.15f) continue;

                Vector3 right = Vector3.Cross(Vector3.up, lungeDir);
                float perpDist = Mathf.Abs(Vector3.Dot(fromStart, right));
                float hitRadius = w.HitRadius + 0.45f;
                if (perpDist <= hitRadius) continue;

                bool dodgedTelegraph = w.PlayerWasInTelegraph && perpDist <= hitRadius + grazeBand * 2.2f;
                bool activeCloseGraze = _player != null && _player.Velocity.sqrMagnitude > 0.25f && perpDist <= hitRadius + grazeBand;

                if (dodgedTelegraph || activeCloseGraze)
                {
                    w.HasBeenGrazedThisLunge = true;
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
                        float finalDmg = _combat != null ? _combat.ComputeFinalHitDamage(w, dmg) : dmg;
                        w.ApplyDamage(finalDmg, push, 16f);
                    }
                }
            }

            if (_combat != null && _combat.HasRelic(RelicKind.RelicMikiriReset))
            {
                _combat.ResetAllWeaponCooldowns();
                if (_player != null) _player.Heal(10f);
            }

            if (_animator != null) _animator.TriggerPop(1.32f, 0.18f);
            if (FeelAndVfxManager.Instance != null) FeelAndVfxManager.Instance.PlayMikiriFeedback(origin);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMikiri();
            if (GameLoop.Instance != null) GameLoop.Instance.RegisterMikiri(25f);
        }
    }
}
