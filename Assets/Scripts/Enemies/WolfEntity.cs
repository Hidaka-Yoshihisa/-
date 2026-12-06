using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled wolf entity supporting 9 distinct enemy archetypes (Swarm Pups, Lungers, Armored Brutes,
    /// weaving Shadow Stalkers, medium-range Howler Shamans, chest-dropping Golden Wolves, Mid-Boss & Alpha Boss).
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
        public bool IsEliteOrBoss => Kind == WolfKind.ArmoredBrute || Kind == WolfKind.HowlerShaman || Kind == WolfKind.GoldenTreasureWolf || Kind == WolfKind.GrannyMidBoss || Kind == WolfKind.AlphaBoss;
        public bool IsBoss => Kind == WolfKind.GrannyMidBoss || Kind == WolfKind.AlphaBoss;
        public bool IsDangerActive => Phase == AiPhase.Windup || Phase == AiPhase.Lunge;
        public bool IsLunging => Phase == AiPhase.Lunge && !IsDead;

        public float LungeSpeed => Kind switch
        {
            WolfKind.AlphaBoss => 20f,
            WolfKind.ShadowStalker => 18.8f,
            WolfKind.HowlerShaman => 17.5f,
            _ => 16.2f
        };

        public float LungeDuration => Kind switch
        {
            WolfKind.AlphaBoss => 0.56f,
            WolfKind.HowlerShaman => 0.52f,
            _ => 0.45f
        };

        public float LungeDistance => LungeSpeed * LungeDuration;
        public Vector3 LungeStartPos { get; private set; }
        public Vector3 LungeDir => _lungeDir;
        public Vector3 PrevPosition { get; private set; }
        public bool PlayerWasInTelegraph { get; private set; }
        public bool HitPlayerThisLunge { get; private set; }
        public bool HasBeenGrazedThisLunge { get; set; }

        private WolfRig _rig;
        private WolfKind _builtKind;
        private bool _hasVisual;
        private Vector3 _knockbackVel;
        private Vector3 _lungeDir;
        private float _phaseTimer;
        private float _lungeCooldown;
        private float _animTime;
        private float _weaveSeed;
        private float _hitFlashTimer;
        private System.Action<WolfEntity> _onKilled;

        public void Initialize(WolfKind kind, float hpScale, float speedMult, float dmgMult, System.Action<WolfEntity> onKilled)
        {
            Kind = kind;
            _onKilled = onKilled;
            IsDead = false;
            Phase = AiPhase.Chase;
            _knockbackVel = Vector3.zero;
            _lungeCooldown = UnityEngine.Random.Range(1.8f, 3.6f);
            _weaveSeed = UnityEngine.Random.Range(0f, 10f);
            _hitFlashTimer = 0f;
            PlayerWasInTelegraph = false;
            HitPlayerThisLunge = false;
            HasBeenGrazedThisLunge = false;
            LungeStartPos = transform.position;
            PrevPosition = transform.position;

            if (!_hasVisual || _builtKind != kind)
            {
                ClearVisualChildren();
                _rig = WolfVisualBuilder.BuildVisual(transform, kind);
                _builtKind = kind;
                _hasVisual = true;
            }

            switch (kind)
            {
                case WolfKind.SwarmPup:
                    MaxHp = 13f * hpScale;
                    MoveSpeed = 5.3f * speedMult;
                    ContactDamage = 7f * dmgMult;
                    HitRadius = 0.48f;
                    XpReward = 1;
                    break;

                case WolfKind.Lunge:
                    MaxHp = 34f * hpScale;
                    MoveSpeed = 4.6f * speedMult;
                    ContactDamage = 13f * dmgMult;
                    HitRadius = 0.72f;
                    XpReward = 3;
                    break;

                case WolfKind.ArmoredBrute:
                    MaxHp = 96f * hpScale;
                    MoveSpeed = 3.2f * speedMult;
                    ContactDamage = 18f * dmgMult;
                    HitRadius = 0.96f;
                    XpReward = 7;
                    break;

                case WolfKind.ShadowStalker:
                    MaxHp = 42f * hpScale;
                    MoveSpeed = 5.5f * speedMult;
                    ContactDamage = 15f * dmgMult;
                    HitRadius = 0.68f;
                    XpReward = 4;
                    break;

                case WolfKind.HowlerShaman:
                    MaxHp = 64f * hpScale;
                    MoveSpeed = 4.2f * speedMult;
                    ContactDamage = 16f * dmgMult;
                    HitRadius = 0.80f;
                    XpReward = 5;
                    break;

                case WolfKind.GoldenTreasureWolf:
                    MaxHp = 135f * hpScale;
                    MoveSpeed = 4.5f * speedMult;
                    ContactDamage = 12f * dmgMult;
                    HitRadius = 0.85f;
                    XpReward = 16;
                    break;

                case WolfKind.GrannyMidBoss:
                    MaxHp = 440f * hpScale;
                    MoveSpeed = 4.2f * speedMult;
                    ContactDamage = 22f * dmgMult;
                    HitRadius = 1.45f;
                    XpReward = 28;
                    break;

                case WolfKind.AlphaBoss:
                    MaxHp = 1450f * hpScale;
                    MoveSpeed = 4.9f * speedMult;
                    ContactDamage = 28f * dmgMult;
                    HitRadius = 1.85f;
                    XpReward = 80;
                    break;

                default:
                    MaxHp = 22f * hpScale;
                    MoveSpeed = 3.9f * speedMult;
                    ContactDamage = 10f * dmgMult;
                    HitRadius = 0.64f;
                    XpReward = 2;
                    break;
            }
            CurrentHp = MaxHp;

            if (_rig != null && _rig.TelegraphLine != null)
            {
                _rig.TelegraphLine.gameObject.SetActive(false);
                _rig.TelegraphLine.localPosition = new Vector3(0f, 0.03f, LungeDistance * 0.5f);
                _rig.TelegraphLine.localScale = new Vector3(HitRadius * 2f, 0.02f, LungeDistance);
            }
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

            float baseScale = WolfVisualBuilder.GetScaleForKind(Kind);
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (_rig != null && _rig.BodyPivot != null)
                {
                    _rig.BodyPivot.localScale = Vector3.one * baseScale * (1f + 0.15f * Mathf.Clamp01(_hitFlashTimer / 0.1f));
                }
            }
            else if (_rig != null && _rig.BodyPivot != null)
            {
                _rig.BodyPivot.localScale = Vector3.one * baseScale;
            }

            if (_knockbackVel.sqrMagnitude > 0.01f)
            {
                transform.position += _knockbackVel * dt;
                _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 1f - Mathf.Exp(-10f * dt));
            }

            bool canTelegraph = Kind == WolfKind.Lunge
                             || Kind == WolfKind.ShadowStalker
                             || Kind == WolfKind.HowlerShaman
                             || Kind == WolfKind.GrannyMidBoss
                             || Kind == WolfKind.AlphaBoss;

            if (Phase == AiPhase.Chase)
            {
                _lungeCooldown -= dt;
                Vector3 moveDir = dir;

                if (Kind == WolfKind.ShadowStalker && dist > 2.6f)
                {
                    Vector3 perp = Vector3.Cross(Vector3.up, dir);
                    float weave = Mathf.Sin((Time.time + _weaveSeed) * 4.8f) * 0.65f;
                    moveDir = (dir + perp * weave).normalized;
                }
                else if (Kind == WolfKind.HowlerShaman && dist < 7.8f && dist > 3.2f)
                {
                    Vector3 perp = Vector3.Cross(Vector3.up, dir) * ((_weaveSeed > 5f) ? 1f : -1f);
                    moveDir = (dir * 0.35f + perp * 0.85f).normalized;
                }

                transform.position += moveDir * (MoveSpeed * dt);
                FaceDirection(dir, dt);

                float triggerRange = Kind == WolfKind.HowlerShaman ? 12.0f : 10.5f;
                if (canTelegraph && _lungeCooldown <= 0f && dist < triggerRange && dist > 2.2f)
                {
                    Phase = AiPhase.Windup;
                    _phaseTimer = Kind switch
                    {
                        WolfKind.ShadowStalker => 0.58f,
                        WolfKind.AlphaBoss => 0.64f,
                        WolfKind.HowlerShaman => 0.76f,
                        _ => 0.82f
                    };
                    _lungeDir = dir;
                    transform.rotation = Quaternion.LookRotation(_lungeDir, Vector3.up);
                    LungeStartPos = transform.position;
                    PrevPosition = transform.position;
                    HitPlayerThisLunge = false;
                    HasBeenGrazedThisLunge = false;
                    PlayerWasInTelegraph = IsPointInTelegraph(player.transform.position);
                    if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(true);
                }
            }
            else if (Phase == AiPhase.Windup)
            {
                if (!PlayerWasInTelegraph && IsPointInTelegraph(player.transform.position))
                {
                    PlayerWasInTelegraph = true;
                }
                _phaseTimer -= dt;
                if (_phaseTimer <= 0f)
                {
                    Phase = AiPhase.Lunge;
                    _phaseTimer = LungeDuration;
                    LungeStartPos = transform.position;
                    PrevPosition = transform.position;
                    if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(false);
                }
            }
            else if (Phase == AiPhase.Lunge)
            {
                PrevPosition = transform.position;
                transform.position += _lungeDir * (LungeSpeed * dt);
                _phaseTimer -= dt;
                if (_phaseTimer <= 0f)
                {
                    Phase = AiPhase.Chase;
                    _lungeCooldown = Kind switch
                    {
                        WolfKind.ShadowStalker => 2.3f,
                        WolfKind.AlphaBoss => 2.3f,
                        WolfKind.HowlerShaman => 2.9f,
                        _ => 3.3f
                    };
                }
            }

            Vector3 p = transform.position;
            p.y = 0f;
            float maxR = Mathf.Max(4f, player.ArenaRadius - 0.3f);
            if (p.sqrMagnitude > maxR * maxR)
            {
                p = p.normalized * maxR;
            }
            transform.position = p;

            AnimateGait(dt, Phase == AiPhase.Windup ? 0.2f : 1f, baseScale);

            float hitSum = HitRadius + 0.45f;
            float playerDistSq = Phase == AiPhase.Lunge
                ? DistanceSqPointToSegmentXZ(player.transform.position, PrevPosition, transform.position)
                : (player.transform.position - transform.position).sqrMagnitude;

            if (playerDistSq <= hitSum * hitSum)
            {
                if (Phase == AiPhase.Lunge) HitPlayerThisLunge = true;
                if (player.CanTakeDamage)
                {
                    player.TakeDamage(ContactDamage);
                    var combat = player.GetComponent<AutoAttackController>();
                    if (combat != null && combat.ContactThornsDamage > 0.1f)
                    {
                        ApplyDamage(combat.ContactThornsDamage, -dir, 9f);
                    }
                }
            }
        }

        public bool IsPointInTelegraph(Vector3 point)
        {
            Vector3 rel = point - LungeStartPos;
            rel.y = 0f;
            Vector3 dir = _lungeDir.sqrMagnitude > 0.001f ? _lungeDir : transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return false;
            dir.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            float along = Vector3.Dot(rel, dir);
            float perp = Mathf.Abs(Vector3.Dot(rel, right));
            return along >= -HitRadius && along <= LungeDistance + HitRadius && perp <= HitRadius + 0.45f;
        }

        static float DistanceSqPointToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = 0f; a.y = 0f; b.y = 0f;
            Vector3 ab = b - a;
            float abSq = ab.sqrMagnitude;
            if (abSq < 0.000001f) return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / abSq);
            Vector3 proj = a + ab * t;
            return (p - proj).sqrMagnitude;
        }

        void FaceDirection(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-12f * dt));
        }

        void AnimateGait(float dt, float factor, float scale)
        {
            if (_rig == null || _rig.BodyPivot == null) return;
            _animTime += dt * 11f * factor;
            float bob = Mathf.Abs(Mathf.Sin(_animTime)) * 0.09f * factor;
            Vector3 bp = _rig.BodyPivot.localPosition;
            bp.y = 0.45f * scale + bob;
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

        public void ApplyDamage(float amount, Vector3 knockbackDir, float knockbackForce, bool allowExecute = true)
        {
            if (IsDead) return;
            CurrentHp -= amount;
            _hitFlashTimer = 0.1f;

            // RelicExecutioner check on non-boss enemies below 20% HP
            if (allowExecute && !IsBoss && CurrentHp > 0f && CurrentHp <= MaxHp * 0.20f)
            {
                var combat = AutoAttackController.ActiveInstance;
                if (combat != null && combat.HasExecutionerRelic)
                {
                    CurrentHp = 0f;
                    combat.NotifyRelicExecution(transform.position);
                }
            }

            float resistance = IsBoss ? 0.22f : (Kind == WolfKind.ArmoredBrute ? 0.30f : 1f);
            if (knockbackDir.sqrMagnitude > 0.0001f)
            {
                _knockbackVel += knockbackDir.normalized * (knockbackForce * resistance);
            }

            if (CurrentHp <= 0f)
            {
                IsDead = true;
                if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(false);
                _onKilled?.Invoke(this);
            }
        }
    }
}
