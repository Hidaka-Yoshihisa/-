using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled animated 3D VFX mesh controller driving scale easing, spin, and shader progress/alpha.
    /// </summary>
    public class VfxMeshEffect : MonoBehaviour
    {
        private static readonly int ProgressProp = Shader.PropertyToID("_Progress");
        private static readonly int AlphaProp = Shader.PropertyToID("_Alpha");
        private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int CoreColorProp = Shader.PropertyToID("_CoreColor");

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _mpb;

        private Vector3 _startScale;
        private Vector3 _endScale;
        private float _spinSpeed;
        private float _duration;
        private float _elapsed;
        private float _baseAlpha;
        private bool _hasColorOverride;
        private Color _edgeColor;
        private Color _coreColor;
        private System.Action<VfxMeshEffect> _onRelease;

        void Awake()
        {
            _filter = gameObject.AddComponent<MeshFilter>();
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _mpb = new MaterialPropertyBlock();
        }

        public void Play(
            Mesh mesh,
            Material mat,
            Vector3 pos,
            Quaternion rot,
            Vector3 startScale,
            Vector3 endScale,
            float spinDegPerSec,
            float duration,
            System.Action<VfxMeshEffect> onRelease,
            Color? edgeColorOverride = null,
            Color? coreColorOverride = null)
        {
            _filter.sharedMesh = mesh;
            _renderer.sharedMaterial = mat;
            _baseAlpha = mat != null && mat.HasProperty(AlphaProp) ? mat.GetFloat(AlphaProp) : 0.92f;
            transform.SetPositionAndRotation(pos, rot);
            transform.localScale = startScale;

            _startScale = startScale;
            _endScale = endScale;
            _spinSpeed = spinDegPerSec;
            _duration = Mathf.Max(0.05f, duration);
            _elapsed = 0f;
            _onRelease = onRelease;
            _hasColorOverride = edgeColorOverride.HasValue || coreColorOverride.HasValue;
            _edgeColor = edgeColorOverride ?? (mat != null && mat.HasProperty(BaseColorProp) ? mat.GetColor(BaseColorProp) : Color.white);
            _coreColor = coreColorOverride ?? (mat != null && mat.HasProperty(CoreColorProp) ? mat.GetColor(CoreColorProp) : Color.white);

            if (_mpb != null) _mpb.Clear();
            ApplyProps(0f);
        }

        void Update()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Paused) return;

            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float u = Mathf.Clamp01(_elapsed / _duration);

            transform.localScale = Vector3.Lerp(_startScale, _endScale, Ease.OutCubic(u));
            if (Mathf.Abs(_spinSpeed) > 0.01f)
            {
                transform.Rotate(Vector3.up, _spinSpeed * dt, Space.Self);
            }

            ApplyProps(u);

            if (u >= 1f)
            {
                _onRelease?.Invoke(this);
            }
        }

        void ApplyProps(float u)
        {
            if (_renderer == null || _mpb == null) return;
            _mpb.SetFloat(ProgressProp, u);
            _mpb.SetFloat(AlphaProp, _baseAlpha * (1f - u * u));
            if (_hasColorOverride)
            {
                _mpb.SetColor(BaseColorProp, _edgeColor);
                _mpb.SetColor(CoreColorProp, _coreColor);
            }
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}
