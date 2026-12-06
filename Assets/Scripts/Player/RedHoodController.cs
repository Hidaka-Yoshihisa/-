using UnityEngine;
using UnityEngine.InputSystem;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Controls Little Red Hood's 360-degree movement, HP, invulnerability frames,
    /// and pickup trigger interaction. Includes DebugMoveInput for automated playtests.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class RedHoodController : MonoBehaviour
    {
        [Header("Movement & Survivability (Comfortable Baseline)")]
        public float BaseMoveSpeed = 8.3f;
        public float MaxHp = 130f;
        public float ArenaRadius = 28.0f;
        public float DamageIframeSeconds = 0.45f;

        public float CurrentHp { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 FacingDirection { get; private set; } = Vector3.forward;
        public float MoveSpeedMultiplier { get; set; } = 1f;

        /// <summary>
        /// Optional input override for deterministic headless verification drives.
        /// </summary>
        public Vector2 DebugMoveInput { get; set; }
        public bool UseDebugMoveInput { get; set; }

        public event System.Action<float, float> HpChanged;
        public event System.Action<int> PickupCollected;

        private float _iframeTimer;
        private float _regenAccum;
        private float _baseMaxHp;
        private RedHoodAnimator _animator;
        private AutoAttackController _combat;
        private int _pickupCount;

        void Awake()
        {
            _baseMaxHp = MaxHp;
            CurrentHp = MaxHp;
            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var col = GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.85f;
            col.center = new Vector3(0f, 0.6f, 0f);

            _animator = GetComponent<RedHoodAnimator>();
            _combat = GetComponent<AutoAttackController>();
        }

        public void ResetForRun()
        {
            MaxHp = _baseMaxHp;
            CurrentHp = MaxHp;
            MoveSpeedMultiplier = 1f;
            _iframeTimer = 0f;
            _regenAccum = 0f;
            HpChanged?.Invoke(CurrentHp, MaxHp);
        }

        void Start()
        {
            HpChanged?.Invoke(CurrentHp, MaxHp);
        }

        void Update()
        {
            if (GameLoop.Instance == null) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (GameLoop.Instance.State == RunState.Playing || GameLoop.Instance.State == RunState.Paused)
                {
                    GameLoop.Instance.TogglePause();
                }
            }

            if (GameLoop.Instance.State != RunState.Playing)
            {
                Velocity = Vector3.zero;
                if (GameLoop.Instance.State == RunState.Hub)
                {
                    transform.rotation = Quaternion.identity;
                }
                return;
            }

            if (_iframeTimer > 0f)
            {
                _iframeTimer -= Time.deltaTime;
            }

            if (_combat != null && _combat.RegenPerSecond > 0.01f && CurrentHp < MaxHp)
            {
                _regenAccum += _combat.RegenPerSecond * Time.deltaTime;
                if (_regenAccum >= 1f)
                {
                    float h = Mathf.Floor(_regenAccum);
                    _regenAccum -= h;
                    Heal(h);
                }
            }

            Vector2 moveInput = ReadMoveInput();
            Vector3 desiredDir = new Vector3(moveInput.x, 0f, moveInput.y);
            if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();

            float speed = BaseMoveSpeed * MoveSpeedMultiplier;
            if (_combat != null) speed *= _combat.MoveSpeedMultiplier;
            if (GameLoop.Instance.IsAwakened) speed *= 1.3f;

            Vector3 targetVel = desiredDir * speed;
            Velocity = Vector3.Lerp(Velocity, targetVel, 1f - Mathf.Exp(-14f * Time.deltaTime));

            Vector3 nextPos = transform.position + Velocity * Time.deltaTime;
            nextPos.y = 0f;
            float distSq = nextPos.x * nextPos.x + nextPos.z * nextPos.z;
            if (distSq > ArenaRadius * ArenaRadius)
            {
                nextPos = nextPos.normalized * ArenaRadius;
            }
            transform.position = nextPos;

            if (desiredDir.sqrMagnitude > 0.01f)
            {
                FacingDirection = desiredDir.normalized;
                Quaternion targetRot = Quaternion.LookRotation(FacingDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-16f * Time.deltaTime));
            }
        }

        Vector2 ReadMoveInput()
        {
            if (UseDebugMoveInput)
            {
                return DebugMoveInput;
            }

            Vector2 v = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                {
                    v += stick;
                }
            }
            return v;
        }

        public bool CanTakeDamage => _iframeTimer <= 0f;

        public void TakeDamage(float amount)
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (_iframeTimer > 0f) return;

            _iframeTimer = DamageIframeSeconds;
            float scaled = amount * (_combat != null ? _combat.ArmorDamageScale : 1f);
            CurrentHp = Mathf.Max(0f, CurrentHp - scaled);
            HpChanged?.Invoke(CurrentHp, MaxHp);

            if (_animator != null) _animator.TriggerPop(0.86f, 0.14f);
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayDamageFeedback(transform.position + Vector3.up * 0.8f, scaled);
            }
            if (SynthAudioManager.Instance != null)
            {
                SynthAudioManager.Instance.PlayHitPlayer();
            }

            if (CurrentHp <= 0f)
            {
                GameLoop.Instance.Lose();
            }
        }

        public void ApplyArmorUpgrade()
        {
            MaxHp += 22f;
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + 22f);
            HpChanged?.Invoke(CurrentHp, MaxHp);
        }

        public void Heal(float amount)
        {
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
            HpChanged?.Invoke(CurrentHp, MaxHp);
        }

        void OnTriggerEnter(Collider other)
        {
            var chest = other.GetComponent<GrannyChest>();
            if (chest != null && !chest.Collected)
            {
                chest.Collect(this);
                return;
            }

            var gem = other.GetComponent<XpGem>();
            if (gem != null && !gem.Collected)
            {
                gem.Collect(this);
                _pickupCount++;
                PickupCollected?.Invoke(_pickupCount);
            }
        }
    }
}
