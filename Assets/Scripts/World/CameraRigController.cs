using Unity.Cinemachine;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Handles Title idle camera orbit and gameplay top-down follow rig without
    /// hard-parenting or direct camera Transform shaking.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        public Transform Target;
        public CinemachineCamera VCam;
        public CinemachineFollow FollowComponent;

        private readonly Vector3 _gameplayOffset = new Vector3(0f, 13.5f, -10.5f);
        private readonly Vector3 _titleOffset = new Vector3(0f, 3.6f, -5.8f);
        private float _orbitAngle = 155f;

        void Update()
        {
            if (VCam == null || FollowComponent == null) return;

            bool isTitle = GameLoop.Instance == null || GameLoop.Instance.State == RunState.Title;
            if (isTitle)
            {
                _orbitAngle += 5.0f * Time.unscaledDeltaTime;
                Quaternion rot = Quaternion.Euler(0f, _orbitAngle, 0f);
                FollowComponent.FollowOffset = Vector3.Lerp(FollowComponent.FollowOffset, rot * _titleOffset, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            }
            else
            {
                FollowComponent.FollowOffset = Vector3.Lerp(FollowComponent.FollowOffset, _gameplayOffset, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            }
        }
    }
}
