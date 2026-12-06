using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Procedural character motion for Red Hood: supports both the rigged Blender model
    /// (coordinate-frame-invariant bone delta rotation) and the legacy procedural fallback.
    /// </summary>
    public class RedHoodAnimator : MonoBehaviour
    {
        [Header("Motion Tuning (Live-Tunable)")]
        public float BobAmp = 0.065f;
        public float StepFreq = 2.6f;
        public float LeanAngle = 9f;
        public float BankAngle = 6f;

        public Transform BodyTransform => _rig != null ? _rig.VisualBody : null;
        public Transform SampleLimb => _rig != null ? (_rig.ThighL != null ? _rig.ThighL : _rig.LeftLeg) : null;

        private struct BoneBind
        {
            public Transform Transform;
            public Quaternion RestLocalRot;
            public Vector3 LocalRight;
            public Vector3 LocalUp;
            public Vector3 LocalFwd;
        }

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
        private float _hubPreviewYaw = 14f;
        private bool _faceAwakened;

        // Cached skinned bone binds (axis-invariant relative to RigRoot!)
        private BoneBind _hips, _spine, _chest, _neck, _head, _hoodBack, _hairL, _hairR;
        private BoneBind _shL, _shR, _uaL, _uaR, _faL, _faR, _haL, _haR;
        private BoneBind _thL, _thR, _snL, _snR, _ftL, _ftR;
        private BoneBind _cb1, _cb2, _cb3, _cs1L, _cs1R, _skF, _skFL, _skFR, _skB, _katana;

        public void BindRig(RedHoodRig rig)
        {
            _rig = rig;
            if (_rig == null || _rig.VisualBody == null) return;

            _baseBodyY = _rig.VisualBody.localPosition.y;
            if (_rig.UsesSkinnedModel && _rig.RigRoot != null)
            {
                Transform refFrame = _rig.RigRoot;
                _hips = CaptureBind(_rig.Hips, refFrame);
                _spine = CaptureBind(_rig.Spine, refFrame);
                _chest = CaptureBind(_rig.Chest, refFrame);
                _neck = CaptureBind(_rig.Neck, refFrame);
                _head = CaptureBind(_rig.Head, refFrame);
                _hoodBack = CaptureBind(_rig.HoodBack, refFrame);
                _hairL = CaptureBind(_rig.HairSideL, refFrame);
                _hairR = CaptureBind(_rig.HairSideR, refFrame);

                _shL = CaptureBind(_rig.ShoulderL, refFrame);
                _shR = CaptureBind(_rig.ShoulderR, refFrame);
                _uaL = CaptureBind(_rig.UpperArmL, refFrame);
                _uaR = CaptureBind(_rig.UpperArmR, refFrame);
                _faL = CaptureBind(_rig.ForearmL, refFrame);
                _faR = CaptureBind(_rig.ForearmR, refFrame);
                _haL = CaptureBind(_rig.HandL, refFrame);
                _haR = CaptureBind(_rig.HandR, refFrame);

                _thL = CaptureBind(_rig.ThighL, refFrame);
                _thR = CaptureBind(_rig.ThighR, refFrame);
                _snL = CaptureBind(_rig.ShinL, refFrame);
                _snR = CaptureBind(_rig.ShinR, refFrame);
                _ftL = CaptureBind(_rig.FootL, refFrame);
                _ftR = CaptureBind(_rig.FootR, refFrame);

                _cb1 = CaptureBind(_rig.CapeBack01, refFrame);
                _cb2 = CaptureBind(_rig.CapeBack02, refFrame);
                _cb3 = CaptureBind(_rig.CapeBack03, refFrame);
                _cs1L = CaptureBind(_rig.CapeSide01L, refFrame);
                _cs1R = CaptureBind(_rig.CapeSide01R, refFrame);
                _skF = CaptureBind(_rig.SkirtF, refFrame);
                _skFL = CaptureBind(_rig.SkirtFL, refFrame);
                _skFR = CaptureBind(_rig.SkirtFR, refFrame);
                _skB = CaptureBind(_rig.SkirtB, refFrame);
                _katana = CaptureBind(_rig.Katana, refFrame);
            }
        }

        static BoneBind CaptureBind(Transform t, Transform refFrame)
        {
            if (t == null) return default;
            return new BoneBind
            {
                Transform = t,
                RestLocalRot = t.localRotation,
                LocalRight = t.InverseTransformDirection(refFrame.right).normalized,
                LocalUp = t.InverseTransformDirection(refFrame.up).normalized,
                LocalFwd = t.InverseTransformDirection(refFrame.forward).normalized,
            };
        }

        static void ApplyDelta(in BoneBind b, float pitchRightDeg, float yawUpDeg, float rollFwdDeg)
        {
            if (b.Transform == null) return;
            Quaternion q = Quaternion.AngleAxis(pitchRightDeg, b.LocalRight)
                         * Quaternion.AngleAxis(yawUpDeg, b.LocalUp)
                         * Quaternion.AngleAxis(rollFwdDeg, b.LocalFwd);
            b.Transform.localRotation = b.RestLocalRot * q;
        }

        public void RotateHubPreview(float deltaDegrees)
        {
            _hubPreviewYaw += deltaDegrees;
        }

        void ClearVisualChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (child.name == "RigVisualRoot" || child.name == "VisualBody" || child.name == "AuraRing")
                {
                    Destroy(child);
                }
            }
        }

        void Awake()
        {
            _controller = GetComponent<RedHoodController>();
            ClearVisualChildren();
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

            bool isHub = GameLoop.Instance != null && GameLoop.Instance.State == RunState.Hub;
            float dt = isHub ? Time.unscaledDeltaTime : Time.deltaTime;

            if (_rig.RigRoot != null)
            {
                Quaternion targetRigRot = isHub ? Quaternion.Euler(0f, 180f + _hubPreviewYaw, 0f) : Quaternion.identity;
                _rig.RigRoot.localRotation = Quaternion.Slerp(_rig.RigRoot.localRotation, targetRigRot, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            }

            Vector3 vel = _controller != null ? _controller.Velocity : Vector3.zero;
            float maxSpd = _controller != null ? Mathf.Max(0.1f, _controller.BaseMoveSpeed) : 7.4f;
            float speedN = isHub ? 0f : Mathf.Clamp01(vel.magnitude / maxSpd);

            float targetBlend = speedN > 0.05f ? speedN : 0f;
            _speedBlend = Mathf.MoveTowards(_speedBlend, targetBlend, dt / 0.28f);

            _gaitTime += dt * StepFreq * (0.4f + 0.6f * _speedBlend);
            _idleTime += dt;

            float gaitPhase = _gaitTime * Mathf.PI * 2f;
            float gaitBob = Mathf.Abs(Mathf.Sin(gaitPhase)) * BobAmp * _speedBlend;
            float idleBreathe = _rig.UsesSkinnedModel ? 0f : Mathf.Sin(_idleTime * Mathf.PI * 1.2f) * 0.012f * (1f - _speedBlend * 0.7f);

            Vector3 bodyPos = _rig.VisualBody.localPosition;
            bodyPos.y = _baseBodyY + gaitBob + idleBreathe;
            _rig.VisualBody.localPosition = bodyPos;

            Vector3 accel = dt > 0.0001f ? (vel - _prevVel) / dt : Vector3.zero;
            _prevVel = vel;
            Vector3 localVel = transform.InverseTransformDirection(vel);
            Vector3 localAccel = transform.InverseTransformDirection(accel);

            float targetPitch = Mathf.Clamp((localVel.z / maxSpd) * LeanAngle + localAccel.z * 0.25f, -14f, 15f) * _speedBlend;
            float targetBank = Mathf.Clamp(-localVel.x * 0.8f - localAccel.x * 0.2f, -11f, 11f) * _speedBlend;
            float halfRoll = Mathf.Sin(gaitPhase * 0.5f) * 2.0f * _speedBlend;

            _smoothedPitch = Mathf.Lerp(_smoothedPitch, targetPitch, 1f - Mathf.Exp(-10f * dt));
            _smoothedBank = Mathf.Lerp(_smoothedBank, targetBank + halfRoll, 1f - Mathf.Exp(-10f * dt));
            _rig.VisualBody.localRotation = Quaternion.Euler(_smoothedPitch, 0f, _smoothedBank);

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
            float idleSquash = 1f + Mathf.Sin(_idleTime * Mathf.PI * 1.2f) * 0.010f;
            _rig.VisualBody.localScale = new Vector3(_popScale, _popScale * idleSquash, _popScale);

            bool activeAwakened = GameLoop.Instance != null && GameLoop.Instance.IsAwakened;

            if (_rig.UsesSkinnedModel)
            {
                AnimateSkinnedModel(gaitPhase, dt, isHub, activeAwakened);
                AnimateFacialBlendShapes(isHub, activeAwakened);
            }
            else
            {
                AnimateLegacyProcedural(gaitPhase, dt, activeAwakened);
            }

            // Awakening eye iris / face texture & ground aura ring
            if (activeAwakened != _faceAwakened)
            {
                _faceAwakened = activeAwakened;
                if (_rig.EyeIrisMaterial != null)
                {
                    if (_rig.NormalEyeIrisTex != null && _rig.AwakenedEyeIrisTex != null)
                    {
                        _rig.EyeIrisMaterial.SetTexture("_BaseMap", _faceAwakened ? _rig.AwakenedEyeIrisTex : _rig.NormalEyeIrisTex);
                    }
                    _rig.EyeIrisMaterial.SetColor("_EmissionColor", _faceAwakened ? new Color(0.50f, 0.32f, 0.04f, 1f) : Color.black);
                }
                if (_rig.FaceMaterial != null)
                {
                    _rig.FaceMaterial.SetTexture("_BaseMap", _faceAwakened ? _rig.AwakenedFaceTex : _rig.NormalFaceTex);
                }
                else if (!_rig.UsesSkinnedModel && _rig.FaceRenderer != null && _rig.FaceRenderer.sharedMaterial != null)
                {
                    _rig.FaceRenderer.sharedMaterial.SetTexture("_BaseMap", ProceduralCharMeshes.GetRedHoodFaceTexture(_faceAwakened));
                }
            }

            if (_rig.AuraRing != null)
            {
                if (_rig.AuraRing.gameObject.activeSelf != activeAwakened)
                {
                    _rig.AuraRing.gameObject.SetActive(activeAwakened);
                }
                if (activeAwakened)
                {
                    float pulse = 1.15f + Mathf.Sin(Time.time * 10f) * 0.14f;
                    _rig.AuraRing.localScale = new Vector3(pulse, 1f, pulse);
                    _rig.AuraRing.Rotate(Vector3.up, 180f * dt);
                }
            }
        }

        void AnimateSkinnedModel(float gaitPhase, float dt, bool isHub, bool activeAwakened)
        {
            // Positive pitchRight rotates top-forward / limb-backward in +Z forward space (+X = character right or left check:
            // with RigRoot +Z forward, +X right: Quaternion.AngleAxis(+deg, right) pitches +Y -> +Z (forward), and -Y leg -> -Z (backward)!
            // So leg forward swing uses NEGATIVE pitchRight, backward swing POSITIVE pitchRight!)
            float legPhase = Mathf.Sin(gaitPhase);
            float legSwing = legPhase * 34f * _speedBlend;
            float kneeBendL = Mathf.Max(0f, Mathf.Sin(gaitPhase + 0.65f)) * 56f * _speedBlend + 6f * _speedBlend;
            float kneeBendR = Mathf.Max(0f, Mathf.Sin(gaitPhase + Mathf.PI + 0.65f)) * 56f * _speedBlend + 6f * _speedBlend;

            // Slight relaxed knee soften in idle/hub
            float idleKnee = (1f - _speedBlend) * 4f;
            ApplyDelta(_thL, -legSwing - idleKnee * 0.5f, 0f, -2f);
            ApplyDelta(_thR,  legSwing - idleKnee * 0.5f, 0f,  2f);
            ApplyDelta(_snL, kneeBendL + idleKnee, 0f, 0f);
            ApplyDelta(_snR, kneeBendR + idleKnee, 0f, 0f);
            ApplyDelta(_ftL, -kneeBendL * 0.35f, 0f, 0f);
            ApplyDelta(_ftR, -kneeBendR * 0.35f, 0f, 0f);

            // Arms lowered naturally from A-pose toward sides (Roll around +Z Fwd: Left arm (-X) lowers with +roll, Right (+X) with -roll)
            float armRelax = Mathf.Lerp(18f, 14f, _speedBlend);
            float armSwing = legPhase * 30f * _speedBlend;
            float elbowFlex = Mathf.Lerp(12f, 48f, _speedBlend);
            float breatheArm = Mathf.Sin(_idleTime * 2.1f) * 1.8f * (1f - _speedBlend);

            ApplyDelta(_shL, 0f, 0f,  3f);
            ApplyDelta(_shR, 0f, 0f, -3f);
            ApplyDelta(_uaL,  armSwing + 2f, 0f,  (armRelax + breatheArm));
            ApplyDelta(_uaR, -armSwing + 2f, 0f, -(armRelax + breatheArm));
            // Forearms bend forward (-pitch) and slightly inward
            ApplyDelta(_faL, -elbowFlex - Mathf.Max(0f, -armSwing) * 0.4f, 0f,  5f);
            ApplyDelta(_faR, -elbowFlex - Mathf.Max(0f,  armSwing) * 0.4f, 0f, -5f);
            ApplyDelta(_haL, 0f, 0f, 0f);
            ApplyDelta(_haR, 0f, 0f, 0f);

            // Spine twist & subtle chest breathing
            float torsoTwist = -legPhase * 7f * _speedBlend;
            float breatheChest = Mathf.Sin(_idleTime * Mathf.PI * 1.2f) * 2.0f * (1f - _speedBlend * 0.6f);
            ApplyDelta(_hips, 0f, torsoTwist * 0.4f, 0f);
            ApplyDelta(_spine, 2f * _speedBlend, torsoTwist * 0.5f, 0f);
            ApplyDelta(_chest, 2f * _speedBlend + breatheChest, torsoTwist * 0.6f, 0f);
            ApplyDelta(_neck, -_smoothedPitch * 0.25f, -torsoTwist * 0.4f, 0f);
            ApplyDelta(_head, -_smoothedPitch * 0.35f + Mathf.Sin(_idleTime * 1.5f) * 1.8f * (1f - _speedBlend * 0.5f),
                              -torsoTwist * 0.5f + (isHub ? Mathf.Sin(_idleTime * 0.9f) * 3.5f : 0f), 0f);

            // Hair sway
            float hairLift = _speedBlend * 10f + Mathf.Sin(_idleTime * 2.4f) * 2.2f;
            ApplyDelta(_hairL, hairLift, 0f, 4f * _speedBlend);
            ApplyDelta(_hairR, hairLift, 0f, -4f * _speedBlend);

            // Secondary motion: Cape trailing chain + skirt leg clearance + katana bounce
            float targetCape = _speedBlend * 28f + (activeAwakened ? 16f : 0f) + Mathf.Sin(_idleTime * 2.0f) * 3.2f;
            _capeDelayPitch = Mathf.Lerp(_capeDelayPitch, targetCape, 1f - Mathf.Exp(-8f * dt));
            float capeWave1 = Mathf.Sin(_idleTime * 4.5f + gaitPhase) * (1.8f + 5f * _speedBlend);
            float capeWave2 = Mathf.Sin(_idleTime * 4.5f + gaitPhase - 1.1f) * (2.2f + 7f * _speedBlend);

            // Negative pitch lifts the back cape tail UP & backward (-Z)
            ApplyDelta(_cb1, -_capeDelayPitch * 0.55f, capeWave1 * 0.5f, 0f);
            ApplyDelta(_cb2, -_capeDelayPitch * 0.50f + capeWave1, capeWave2 * 0.6f, 0f);
            ApplyDelta(_cb3, -_capeDelayPitch * 0.35f + capeWave2, capeWave2, 0f);
            ApplyDelta(_cs1L, -_capeDelayPitch * 0.25f, 0f,  5f * _speedBlend + (activeAwakened ? 8f : 0f));
            ApplyDelta(_cs1R, -_capeDelayPitch * 0.25f, 0f, -5f * _speedBlend - (activeAwakened ? 8f : 0f));

            // Hood subtle bounce
            float targetHood = _speedBlend * 12f + (activeAwakened ? 10f : 0f) + Mathf.Sin(_idleTime * 2.3f) * 2.0f;
            _hoodDelayPitch = Mathf.Lerp(_hoodDelayPitch, targetHood, 1f - Mathf.Exp(-8f * dt));
            ApplyDelta(_hoodBack, -_hoodDelayPitch * 0.5f, 0f, 0f);

            // Dynamic Skirt clearance synchronized with thigh stride
            float skirtPushL = Mathf.Max(0f, legSwing) * 0.55f + 4f * _speedBlend;
            float skirtPushR = Mathf.Max(0f, -legSwing) * 0.55f + 4f * _speedBlend;
            ApplyDelta(_skF,  -Mathf.Max(skirtPushL, skirtPushR) * 0.45f, 0f, 0f);
            ApplyDelta(_skFL, -skirtPushL, 0f, 0f);
            ApplyDelta(_skFR, -skirtPushR, 0f, 0f);
            ApplyDelta(_skB,   Mathf.Max(0f, -legSwing) * 0.3f + _speedBlend * 8f, 0f, 0f);

            // Katana subtle hip bounce
            ApplyDelta(_katana, Mathf.Sin(gaitPhase * 2f) * 3.0f * _speedBlend, 0f, 0f);
        }

        void AnimateFacialBlendShapes(bool isHub, bool activeAwakened)
        {
            if (_rig.BodySmr == null) return;

            // Periodic natural eye blink (~3.4s cycle, 0.14s smooth blink)
            float blinkCycle = _idleTime % 3.4f;
            float blinkWeight = 0f;
            if (!activeAwakened && blinkCycle < 0.14f)
            {
                blinkWeight = Mathf.Sin((blinkCycle / 0.14f) * Mathf.PI) * 100f;
            }

            if (_rig.BlinkShapeIdx >= 0)
            {
                _rig.BodySmr.SetBlendShapeWeight(_rig.BlinkShapeIdx, blinkWeight);
            }
            if (_rig.SmileShapeIdx >= 0)
            {
                _rig.BodySmr.SetBlendShapeWeight(_rig.SmileShapeIdx, (!activeAwakened && isHub) ? 30f : 0f);
            }
            if (_rig.AngryShapeIdx >= 0)
            {
                _rig.BodySmr.SetBlendShapeWeight(_rig.AngryShapeIdx, activeAwakened ? 85f : 0f);
            }
            if (_rig.SadShapeIdx >= 0)
            {
                _rig.BodySmr.SetBlendShapeWeight(_rig.SadShapeIdx, 0f);
            }
        }

        void AnimateLegacyProcedural(float gaitPhase, float dt, bool activeAwakened)
        {
            float legSwing = Mathf.Sin(gaitPhase) * 34f * _speedBlend;
            float armSwing = Mathf.Sin(gaitPhase) * 28f * _speedBlend;
            if (_rig.LeftLeg != null) _rig.LeftLeg.localRotation = Quaternion.Euler(legSwing, 0f, 4f);
            if (_rig.RightLeg != null) _rig.RightLeg.localRotation = Quaternion.Euler(-legSwing, 0f, -4f);
            if (_rig.LeftArm != null) _rig.LeftArm.localRotation = Quaternion.Euler(-armSwing, 0f, 16f);
            if (_rig.RightArm != null) _rig.RightArm.localRotation = Quaternion.Euler(armSwing, 0f, -16f);

            float targetHoodLag = _speedBlend * 22f + Mathf.Sin(_idleTime * 2.1f) * 4f;
            _hoodDelayPitch = Mathf.Lerp(_hoodDelayPitch, targetHoodLag, 1f - Mathf.Exp(-8f * dt));
            if (_rig.HoodTail != null)
            {
                float awakeLift = activeAwakened ? 26f : 0f;
                _rig.HoodTail.localRotation = Quaternion.Euler(_hoodDelayPitch + awakeLift, Mathf.Sin(_idleTime * 2.7f) * 5f, 0f);
            }

            float targetCapeLag = _speedBlend * 28f + Mathf.Sin(_idleTime * 1.8f) * 3f;
            _capeDelayPitch = Mathf.Lerp(_capeDelayPitch, targetCapeLag, 1f - Mathf.Exp(-7f * dt));
            if (_rig.Cape != null)
            {
                _rig.Cape.localRotation = Quaternion.Euler(_capeDelayPitch, 0f, Mathf.Sin(gaitPhase) * 4f * _speedBlend);
            }

            if (_rig.Head != null)
            {
                _rig.Head.localRotation = Quaternion.Euler(-_smoothedPitch * 0.35f + Mathf.Sin(_idleTime * 1.5f) * 1.5f, 0f, 0f);
            }
        }
    }
}
