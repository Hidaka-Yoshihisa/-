using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled collectible XP crystal or healing meat drop.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class XpGem : MonoBehaviour
    {
        public int XpValue { get; private set; }
        public bool IsHeal { get; private set; }
        public bool Collected { get; private set; }

        private System.Action<XpGem> _releaseCallback;
        private Renderer _renderer;
        private RedHoodController _magnetTarget;
        private float _bobTime;

        private static Material _xpMat;
        private static Material _healMat;

        static void EnsureMaterials()
        {
            if (_xpMat != null) return;
            _xpMat = ToonMaterialFactory.CreateToon(Palette.AccentXP, 1.4f, 0.45f, Palette.AccentXP * 1.15f);
            _healMat = ToonMaterialFactory.CreateToon(Palette.AccentHeal, 1.4f, 0.45f, Palette.AccentHeal * 1.05f);
        }

        void Awake()
        {
            EnsureMaterials();
            var col = GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.65f;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "GemMesh";
            var vc = visual.GetComponent<Collider>();
            if (vc != null) Destroy(vc);
            visual.transform.SetParent(transform, false);
            visual.transform.localScale = new Vector3(0.30f, 0.42f, 0.30f);
            visual.transform.localRotation = Quaternion.Euler(25f, 45f, 20f);
            _renderer = visual.GetComponent<Renderer>();
        }

        public void Setup(int xp, bool isHeal, System.Action<XpGem> onRelease)
        {
            XpValue = xp;
            IsHeal = isHeal;
            Collected = false;
            _magnetTarget = null;
            _releaseCallback = onRelease;
            _bobTime = UnityEngine.Random.Range(0f, 6.28f);

            if (_renderer != null)
            {
                _renderer.sharedMaterial = isHeal ? _healMat : _xpMat;
                _renderer.transform.localScale = isHeal ? new Vector3(0.42f, 0.28f, 0.34f) : new Vector3(0.30f, 0.42f, 0.30f);
            }
        }

        public void TickGem(float dt, RedHoodController player, float magnetRadius)
        {
            if (Collected) return;
            _bobTime += dt;

            if (_renderer != null)
            {
                _renderer.transform.Rotate(Vector3.up, 110f * dt, Space.World);
                _renderer.transform.localPosition = new Vector3(0f, 0.38f + Mathf.Sin(_bobTime * 3.5f) * 0.08f, 0f);
            }

            if (player == null) return;
            Vector3 diff = player.transform.position - transform.position;
            diff.y = 0f;
            if (diff.sqrMagnitude <= magnetRadius * magnetRadius)
            {
                _magnetTarget = player;
            }

            if (_magnetTarget != null)
            {
                Vector3 step = (_magnetTarget.transform.position - transform.position);
                step.y = 0f;
                transform.position += step.normalized * (15f * dt);
            }
        }

        public void ForceAttract(RedHoodController player)
        {
            if (!Collected && player != null)
            {
                _magnetTarget = player;
            }
        }

        public void Collect(RedHoodController player)
        {
            if (Collected) return;
            Collected = true;

            if (IsHeal)
            {
                player.Heal(20f);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayBurst(transform.position + Vector3.up * 0.4f, Palette.AccentHeal, 10);
                    FeelAndVfxManager.Instance.SpawnFloatingText(transform.position + Vector3.up * 0.9f, "+20 HP", Palette.AccentHeal, 0.95f);
                }
            }
            else
            {
                if (GameLoop.Instance != null) GameLoop.Instance.AddXp(XpValue);
                if (FeelAndVfxManager.Instance != null) FeelAndVfxManager.Instance.PlayPickupFeedback(transform.position, XpValue);
            }

            var anim = player.GetComponent<RedHoodAnimator>();
            if (anim != null) anim.TriggerPop(1.22f, 0.14f);

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayPickup();
            _releaseCallback?.Invoke(this);
        }
    }
}
