using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled wolf entity supporting Chase, Telegraph Windup, and High-Speed Lunge (eligible for Mikiri graze).
    /// Uses lightweight XZ-plane math rather than heavy PhysX rigidbodies for 100+ crowd performance.
    /// </summary>
    public class WolfEntity : MonoBehaviour
    {
        public enum AiPhase { Chase, Windup, Lunge }

        public WolfKind Kind { get; private set; }
        public float MaxHp { get; private set; }
        public float CurrentHp { get; private set; }
        public float MoveSpeed { get; private set; }
        public float ContactDamage { get; private set; }
        public float HitRadius { get; private set; }
        public int XpReward { get; private set; }
        public AiPhase Phase { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsDangerActive => Phase == AiPhase.Windup || Phase == AiPhase.Lunge;

        private WolfRig _rig;
        private WolfKind _builtKind;
        private bool _hasVisual;
        private Vector3 _knockbackVel;
        private Vector3 _lungeDir;
        private float _phaseTimer;
        private float _lungeCooldown;
        private float _animTime;
        private float _hitFlashTimer;
        private System.Action<WolfEntity> _onKilled;

        public void Initialize(WolfKind kind, float hpScale, System.Action<WolfEntity> onKilled)
        {
            Kind = kind;
            _onKilled = onKilled;
            IsDead = false;
            Phase = AiPhase.Chase;
            _knockbackVel = Vector3.zero;
            _lungeCooldown = UnityEngine.Random.Range(2.2f, 4.0f);
            _hitFlashTimer = 0f;

            if (!_hasVisual || _builtKind != kind)
            {
                ClearVisualChildren();
                _rig = WolfVisualBuilder.BuildVisual(transform, kind);
                _builtKind = kind;
                _hasVisual = true;
            }
            if (_rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(false);

            switch (kind)
            {
                case WolfKind.Lunge:
                    MaxHp = 34f * hpScale;
                    MoveSpeed = 4.6f;
                    ContactDamage = 14f;
                    HitRadius = 0.72f;
                    XpReward = 4;
                    break;
                case WolfKind.GrannyMidBoss:
                    MaxHp = 360f * hpScale;
                    MoveSpeed = 4.1f;
                    ContactDamage = 22f;
                    HitRadius = 1.45f;
                    XpReward = 25;
                    break;
                case WolfKind.AlphaBoss:
                    MaxHp = 1100f * hpScale;
                    MoveSpeed = 4.8f;
                    ContactDamage = 28f;
                    HitRadius = 1.85f;
                    XpReward = 60;
                    break;
                default:
                    MaxHp = 22f * hpScale;
                    MoveSpeed = 3.8f;
                    ContactDamage = 10f;
                    HitRadius = 0.65f;
                    XpReward = 2;
                    break;
            }
            CurrentHp = MaxHp;
        }

        void ClearVisualChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        public void TickWolf(float dt, RedHoodController player)
        {
            if (IsDead || player == null) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.forward;

            // Update hit flash scale squash
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (_rig != null && _rig.BodyPivot != null)
                {
                    _rig.BodyPivot.localScale = Vector3.one * GetBaseScale() * (1f + 0.15f * Mathf.Clamp01(_hitFlashTimer / 0.1f));
                }
            }
            else if (_rig != null && _rig.BodyPivot != null)
            {
                _rig.BodyPivot.localScale = Vector3.one * GetBaseScale();
            }

            // Decay knockback
            if (_knockbackVel.sqrMagnitude > 0.01f)
            {
                transform.position += _knockbackVel * dt;
                _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 1f - Mathf.Exp(-10f * dt));
            }

            bool canTelegraph = Kind == WolfKind.Lunge || Kind == WolfKind.GrannyMidBoss || Kind == WolfKind.AlphaBoss;
            if (Phase == AiPhase.Chase)
            {
                _lungeCooldown -= dt;
                transform.position += dir * (MoveSpeed * dt);
                FaceDirection(dir, dt);

                if (canTelegraph && _lungeCooldown <= 0f && dist < 10.5f && dist > 2.2f)
                {
                    Phase = AiPhase.Windup;
                    _phaseTimer = Kind == WolfKind.AlphaBoss ? 0.65f : 0.85f;
                    _lungeDir = dir;
                    transform.rotation = Quaternion.LookRotation(_lungeDir, Vector3.up);
                    if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(true);
                }
            }
            else if (Phase == AiPhase.Windup)
            {
                _phaseTimer -= dt;
                if (_phaseTimer <= 0f)
                {
                    Phase = AiPhase.Lunge;
                    _phaseTimer = Kind == WolfKind.AlphaBoss ? 0.55f : 0.45f;
                    if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(false);
                }
            }
            else if (Phase == AiPhase.Lunge)
            {
                float lungeSpeed = Kind == WolfKind.AlphaBoss ? 19f : 16f;
                transform.position += _lungeDir * (lungeSpeed * dt);
                _phaseTimer -= dt;
                if (_phaseTimer <= 0f)
                {
                    Phase = AiPhase.Chase;
                    _lungeCooldown = Kind == WolfKind.AlphaBoss ? 2.4f : 3.4f;
                }
            }

            // Clamp Y
            Vector3 p = transform.position;
            p.y = 0f;
            transform.position = p;

            // Procedural gait animation
            AnimateGait(dt, Phase == AiPhase.Windup ? 0.2f : 1f);

            // Contact damage check
            float playerDistSq = (player.transform.position - transform.position).sqrMagnitude;
            float hitSum = HitRadius + 0.45f;
            if (playerDistSq <= hitSum * hitSum && player.CanTakeDamage)
            {
                player.TakeDamage(ContactDamage);
            }
        }

        float GetBaseScale()
        {
            return Kind switch
            {
                WolfKind.Lunge => 1.05f,
                WolfKind.GrannyMidBoss => 2.15f,
                WolfKind.AlphaBoss => 2.85f,
                _ => 0.92f
            };
        }

        void FaceDirection(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-12f * dt));
        }

        void AnimateGait(float dt, float factor)
        {
            if (_rig == null || _rig.BodyPivot == null) return;
            _animTime += dt * 11f * factor;
            float bob = Mathf.Abs(Mathf.Sin(_animTime)) * 0.09f * factor;
            Vector3 bp = _rig.BodyPivot.localPosition;
            bp.y = 0.45f * GetBaseScale() + bob;
            _rig.BodyPivot.localPosition = bp;

            if (_rig.Legs != null && _rig.Legs.Length == 4)
            {
                float swing = Mathf.Sin(_animTime) * 32f * factor;
                _rig.Legs[0].localRotation = Quaternion.Euler(swing, 0f, 4f);
                _rig.Legs[1].localRotation = Quaternion.Euler(-swing, 0f, -4f);
                _rig.Legs[2].localRotation = Quaternion.Euler(-swing, 0f, 4f);
                _rig.Legs[3].localRotation = Quaternion.Euler(swing, 0f, -4f);
            }
            if (_rig.Tail != null)
            {
                _rig.Tail.localRotation = Quaternion.Euler(55f, Mathf.Sin(_animTime * 0.6f) * 14f, 0f);
            }
        }

        public void ApplyDamage(float amount, Vector3 knockbackDir, float knockbackForce)
        {
            if (IsDead) return;
            CurrentHp -= amount;
            _hitFlashTimer = 0.1f;

            float resistance = (Kind == WolfKind.GrannyMidBoss || Kind == WolfKind.AlphaBoss) ? 0.25f : 1f;
            _knockbackVel += knockbackDir.normalized * (knockbackForce * resistance);

            if (CurrentHp <= 0f)
            {
                IsDead = true;
                if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(false);
                _onKilled?.Invoke(this);
            }
        }
    }
}
