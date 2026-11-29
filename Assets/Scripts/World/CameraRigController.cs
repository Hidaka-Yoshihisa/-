using Unity.Cinemachine;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Handles Title idle camera orbit, Hub close-up dress-up framing (left-shifted),
    /// and gameplay top-down follow rig without hard-parenting.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        public Transform Target;
        public CinemachineCamera VCam;
        public CinemachineFollow FollowComponent;

        private CinemachineRotationComposer _composer;
        private readonly Vector3 _gameplayOffset = new Vector3(0f, 13.5f, -10.5f);
        private readonly Vector3 _titleOffset = new Vector3(0f, 3.6f, -5.8f);
        private readonly Vector3 _hubOffset = new Vector3(1.50f, 1.48f, -3.45f);
        private readonly Vector3 _defaultTargetOffset = new Vector3(0f, 0.7f, 0f);
        private readonly Vector3 _hubTargetOffset = new Vector3(1.50f, 0.80f, 0f);
        private float _orbitAngle = 155f;

        void Awake()
        {
            _composer = GetComponent<CinemachineRotationComposer>();
        }

        void Update()
        {
            if (VCam == null || FollowComponent == null) return;

            RunState state = GameLoop.Instance != null ? GameLoop.Instance.State : RunState.Title;
            float lerpFactor = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);

            if (state == RunState.Title)
            {
                _orbitAngle += 5.0f * Time.unscaledDeltaTime;
                Quaternion rot = Quaternion.Euler(0f, _orbitAngle, 0f);
                FollowComponent.FollowOffset = Vector3.Lerp(FollowComponent.FollowOffset, rot * _titleOffset, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                if (_composer != null) _composer.TargetOffset = Vector3.Lerp(_composer.TargetOffset, _defaultTargetOffset, lerpFactor);
            }
            else if (state == RunState.Hub)
            {
                FollowComponent.FollowOffset = Vector3.Lerp(FollowComponent.FollowOffset, _hubOffset, lerpFactor);
                if (_composer != null) _composer.TargetOffset = Vector3.Lerp(_composer.TargetOffset, _hubTargetOffset, lerpFactor);
            }
            else
            {
                FollowComponent.FollowOffset = Vector3.Lerp(FollowComponent.FollowOffset, _gameplayOffset, lerpFactor);
                if (_composer != null) _composer.TargetOffset = Vector3.Lerp(_composer.TargetOffset, _defaultTargetOffset, lerpFactor);
            }
        }
    }
}
