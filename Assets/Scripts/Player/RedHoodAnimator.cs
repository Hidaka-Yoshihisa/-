using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Procedural character motion for Red Hood: gait bob, opposite limb swing,
    /// lean into acceleration, secondary delayed hood/cape sway, and idle breathing.
    /// </summary>
    public class RedHoodAnimator : MonoBehaviour
    {
        [Header("Motion Tuning (Live-Tunable)")]
        public float BobAmp = 0.085f;
        public float StepFreq = 2.6f;
        public float LeanAngle = 10f;
        public float BankAngle = 6f;

        public Transform BodyTransform => _rig != null ? _rig.VisualBody : null;
        public Transform SampleLimb => _rig != null ? _rig.LeftLeg : null;

        private RedHoodRig _rig;
        private RedHoodController _controller;
        private float _gaitTime;
        private float _idleTime;
        private float _speedBlend;
        private Vector3 _prevVel;
        private float _smoothedPitch;
        private float _smoothedBank;
        private float _hoodDelayPitch;
        private float _capeDelayPitch;
        private float _popScale = 1f;
        private float _popTimer;
        private float _popDuration = 0.15f;
        private float _popPeak = 1.25f;
        private float _baseBodyY;

        public void BindRig(RedHoodRig rig)
        {
            _rig = rig;
            if (_rig != null && _rig.VisualBody != null)
            {
                _baseBodyY = _rig.VisualBody.localPosition.y;
            }
        }

        void Awake()
        {
            _controller = GetComponent<RedHoodController>();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
            BindRig(RedHoodBuilder.BuildVisual(transform));
        }

        public void TriggerPop(float peakScale = 1.25f, float duration = 0.15f)
        {
            _popPeak = peakScale;
            _popDuration = Mathf.Max(0.05f, duration);
            _popTimer = _popDuration;
        }

        void Update()
        {
            if (_rig == null || _rig.VisualBody == null) return;

            float dt = Time.deltaTime;
            Vector3 vel = _controller != null ? _controller.Velocity : Vector3.zero;
            float maxSpd = _controller != null ? Mathf.Max(0.1f, _controller.BaseMoveSpeed) : 7.4f;
            float speedN = Mathf.Clamp01(vel.magnitude / maxSpd);

            // Smooth blend-out over ~0.3 s when stopping so pose settles into idle breathe
            float targetBlend = speedN > 0.05f ? speedN : 0f;
            _speedBlend = Mathf.MoveTowards(_speedBlend, targetBlend, dt / 0.30f);

            _gaitTime += dt * StepFreq * (0.4f + 0.6f * _speedBlend);
            _idleTime += dt;

            float gaitPhase = _gaitTime * Mathf.PI * 2f;
            float gaitBob = Mathf.Abs(Mathf.Sin(gaitPhase)) * BobAmp * _speedBlend;
            float idleBreathe = Mathf.Sin(_idleTime * Mathf.PI * 1.2f) * 0.018f * (1f - _speedBlend * 0.7f);

            Vector3 bodyPos = _rig.VisualBody.localPosition;
            bodyPos.y = _baseBodyY + gaitBob + idleBreathe;
            _rig.VisualBody.localPosition = bodyPos;

            // Lean into acceleration & bank on turns
            Vector3 accel = dt > 0.0001f ? (vel - _prevVel) / dt : Vector3.zero;
            _prevVel = vel;
            Vector3 localVel = transform.InverseTransformDirection(vel);
            Vector3 localAccel = transform.InverseTransformDirection(accel);

            float targetPitch = Mathf.Clamp((localVel.z / maxSpd) * LeanAngle + localAccel.z * 0.25f, -15f, 16f) * _speedBlend;
            float targetBank = Mathf.Clamp(-localVel.x * 0.8f - localAccel.x * 0.2f, -12f, 12f) * _speedBlend;
            float halfRoll = Mathf.Sin(gaitPhase * 0.5f) * 2.5f * _speedBlend;

            _smoothedPitch = Mathf.Lerp(_smoothedPitch, targetPitch, 1f - Mathf.Exp(-10f * dt));
            _smoothedBank = Mathf.Lerp(_smoothedBank, targetBank + halfRoll, 1f - Mathf.Exp(-10f * dt));
            _rig.VisualBody.localRotation = Quaternion.Euler(_smoothedPitch, 0f, _smoothedBank);

            // Pop scale tween
            if (_popTimer > 0f)
            {
                _popTimer -= dt;
                float u = 1f - Mathf.Clamp01(_popTimer / _popDuration);
                _popScale = Mathf.Lerp(_popPeak, 1f, Ease.OutBack(u));
            }
            else
            {
                _popScale = 1f;
            }
            float idleSquash = 1f + Mathf.Sin(_idleTime * Mathf.PI * 1.2f) * 0.015f;
            _rig.VisualBody.localScale = new Vector3(_popScale, _popScale * idleSquash, _popScale);

            // Limb swings (opposite limbs phase-shifted by pi)
            float legSwing = Mathf.Sin(gaitPhase) * 34f * _speedBlend;
            float armSwing = Mathf.Sin(gaitPhase) * 28f * _speedBlend;
            if (_rig.LeftLeg != null) _rig.LeftLeg.localRotation = Quaternion.Euler(legSwing, 0f, 4f);
            if (_rig.RightLeg != null) _rig.RightLeg.localRotation = Quaternion.Euler(-legSwing, 0f, -4f);
            if (_rig.LeftArm != null) _rig.LeftArm.localRotation = Quaternion.Euler(-armSwing, 0f, 16f);
            if (_rig.RightArm != null) _rig.RightArm.localRotation = Quaternion.Euler(armSwing, 0f, -16f);

            // Secondary motion: hood tail and cape lag behind movement
            float targetHoodLag = _speedBlend * 22f + Mathf.Sin(_idleTime * 2.1f) * 4f;
            _hoodDelayPitch = Mathf.Lerp(_hoodDelayPitch, targetHoodLag, 1f - Mathf.Exp(-8f * dt));
            if (_rig.HoodTail != null)
            {
                bool awakened = GameLoop.Instance != null && GameLoop.Instance.IsAwakened;
                float awakeLift = awakened ? 26f : 0f;
                _rig.HoodTail.localRotation = Quaternion.Euler(_hoodDelayPitch + awakeLift, Mathf.Sin(_idleTime * 2.7f) * 5f, 0f);
            }

            float targetCapeLag = _speedBlend * 28f + Mathf.Sin(_idleTime * 1.8f) * 3f;
            _capeDelayPitch = Mathf.Lerp(_capeDelayPitch, targetCapeLag, 1f - Mathf.Exp(-7f * dt));
            if (_rig.Cape != null)
            {
                _rig.Cape.localRotation = Quaternion.Euler(_capeDelayPitch, 0f, Mathf.Sin(gaitPhase) * 4f * _speedBlend);
            }

            // Head subtle bob
            if (_rig.Head != null)
            {
                _rig.Head.localRotation = Quaternion.Euler(-_smoothedPitch * 0.35f + Mathf.Sin(_idleTime * 1.5f) * 1.5f, 0f, 0f);
            }

            // Awakening aura visual
            if (_rig.AuraRing != null)
            {
                bool active = GameLoop.Instance != null && GameLoop.Instance.IsAwakened;
                if (_rig.AuraRing.gameObject.activeSelf != active)
                {
                    _rig.AuraRing.gameObject.SetActive(active);
                }
                if (active)
                {
                    float pulse = 1.25f + Mathf.Sin(Time.time * 10f) * 0.14f;
                    _rig.AuraRing.localScale = new Vector3(pulse, 0.03f, pulse);
                    _rig.AuraRing.Rotate(Vector3.up, 180f * dt);
                }
            }
        }
    }
}
