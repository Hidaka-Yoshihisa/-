using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Handles Battle-Tribe Awakening feedback when Spirit reaches 100%.
    /// </summary>
    public class AwakeningSystem : MonoBehaviour
    {
        void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.AwakeningChanged += OnAwakeningChanged;
            }
        }

        void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.AwakeningChanged -= OnAwakeningChanged;
            }
        }

        void OnAwakeningChanged(bool active)
        {
            if (!active) return;

            var player = FindAnyObjectByType<RedHoodController>();
            Vector3 pos = player != null ? player.transform.position : Vector3.zero;

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayBurst(pos + Vector3.up * 0.8f, Palette.AccentAura, 26, 1.8f, 1.4f);
                FeelAndVfxManager.Instance.PlayShockwaveRing(pos, 1.6f, 12.0f, Palette.AccentAura, Palette.VfxCoreWhite, 0.45f);
                FeelAndVfxManager.Instance.PlayVortexBurst(pos, 3.8f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 0.55f);
                FeelAndVfxManager.Instance.SpawnFloatingText(pos + Vector3.up * 1.9f, "戦闘民族覚醒！", Palette.AccentAura, 1.55f);
                FeelAndVfxManager.Instance.FireImpulse(0.65f);
            }
            if (SynthAudioManager.Instance != null)
            {
                SynthAudioManager.Instance.PlayAwakening();
            }
        }
    }
}
