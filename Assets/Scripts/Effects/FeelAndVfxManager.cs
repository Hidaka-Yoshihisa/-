using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled VFX particle bursts, world-space floating text, ambient forest motes,
    /// and Cinemachine Impulse triggers. Strictly palette-tinted.
    /// </summary>
    public class FeelAndVfxManager : MonoBehaviour
    {
        public static FeelAndVfxManager Instance { get; private set; }

        [Header("Tunables")]
        public float ImpulseStrengthMikiri = 0.55f;
        public float ImpulseStrengthHit = 0.28f;
        public float ImpulseStrengthPunch = 0.07f;

        private ObjectPool<ParticleSystem> _burstPool;
        private ObjectPool<TextMeshPro> _floatingTextPool;
        private ObjectPool<VfxMeshEffect> _vfxMeshPool;
        private Material _particleMat;
        private Material _ringFxMat;
        private Material _vortexFxMat;
        private CinemachineImpulseSource _impulseSource;
        private ParticleSystem _ambientMotes;

        public int ActiveParticleSystemCount { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _impulseSource = GetComponent<CinemachineImpulseSource>();
            if (_impulseSource == null) _impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();

            Shader spriteShader = Shader.Find("Sprites/Default");
            _particleMat = new Material(spriteShader);
            _particleMat.mainTexture = ProceduralVfxMeshes.GetSparkSpriteTexture();

            _ringFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 1, 5f, 0.92f);
            _vortexFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.VfxCoreWhite, 2, 6f, 0.85f);

            _burstPool = new ObjectPool<ParticleSystem>(
                createFunc: CreatePooledBurst,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 24,
                maxSize: 64
            );

            _floatingTextPool = new ObjectPool<TextMeshPro>(
                createFunc: CreatePooledText,
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 24,
                maxSize: 64
            );

            _vfxMeshPool = new ObjectPool<VfxMeshEffect>(
                createFunc: () =>
                {
                    var go = new GameObject("FeelVfxMesh");
                    go.transform.SetParent(transform, false);
                    return go.AddComponent<VfxMeshEffect>();
                },
                actionOnGet: fx => fx.gameObject.SetActive(true),
                actionOnRelease: fx => fx.gameObject.SetActive(false),
                actionOnDestroy: fx => { if (fx != null) Destroy(fx.gameObject); },
                collectionCheck: false,
                defaultCapacity: 12,
                maxSize: 40
            );

            CreateAmbientMotes();
        }

        ParticleSystem CreatePooledBurst()
        {
            ActiveParticleSystemCount++;
            var go = new GameObject("PooledVfxBurst");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.gravityModifier = 0.45f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Palette.AccentXP;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMat;
            return ps;
        }

        TextMeshPro CreatePooledText()
        {
            var go = new GameObject("FloatingText");
            go.transform.SetParent(transform, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 4.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Palette.UiText;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = Palette.Outline;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return tmp;
        }

        void CreateAmbientMotes()
        {
            var go = new GameObject("AmbientForestMotes");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 3.2f, 0f);
            _ambientMotes = go.AddComponent<ParticleSystem>();
            _ambientMotes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ambientMotes.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0.35f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.18f);
            main.maxParticles = 24;
            main.startColor = new Color(Palette.SunDay.r, Palette.SunDay.g, Palette.SunDay.b, 0.42f);

            var emission = _ambientMotes.emission;
            emission.rateOverTime = 4f;

            var shape = _ambientMotes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 3f, 36f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMat;
            _ambientMotes.Play();
        }

        public void PlayBurst(Vector3 pos, Color color, int count = 10, float speedScale = 1f, float sizeScale = 1f)
        {
            var ps = _burstPool.Get();
            ps.transform.position = pos;
            var main = ps.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f * speedScale, 5.2f * speedScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f * sizeScale, 0.34f * sizeScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(count);
            StartCoroutine(ReleaseParticleAfter(ps, 0.7f));
        }

        public void SpawnFloatingText(Vector3 worldPos, string text, Color color, float scale = 1f)
        {
            var tmp = _floatingTextPool.Get();
            tmp.text = text;
            tmp.color = color;
            tmp.transform.position = worldPos;
            tmp.transform.localScale = Vector3.one * scale;
            if (Camera.main != null)
            {
                tmp.transform.rotation = Camera.main.transform.rotation;
            }
            StartCoroutine(AnimateFloatingText(tmp, worldPos, color));
        }

        IEnumerator ReleaseParticleAfter(ParticleSystem ps, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (ps != null) _burstPool.Release(ps);
        }

        IEnumerator AnimateFloatingText(TextMeshPro tmp, Vector3 startPos, Color baseColor)
        {
            float duration = 0.65f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = Ease.OutCubic(u);
                tmp.transform.position = startPos + Vector3.up * (1.1f * eased);
                if (Camera.main != null) tmp.transform.rotation = Camera.main.transform.rotation;
                Color c = baseColor;
                c.a = 1f - u * u;
                tmp.color = c;
                yield return null;
            }
            _floatingTextPool.Release(tmp);
        }

        public void PlayShockwaveRing(Vector3 pos, float startDiameter, float endDiameter, Color edgeColor, Color coreColor, float duration = 0.34f)
        {
            if (_vfxMeshPool == null) return;
            var fx = _vfxMeshPool.Get();
            if (_ringFxMat != null)
            {
                _ringFxMat.SetColor("_BaseColor", edgeColor);
                _ringFxMat.SetColor("_CoreColor", coreColor);
            }
            fx.Play(ProceduralVfxMeshes.GetHollowRing(), _ringFxMat,
                pos + Vector3.up * 0.14f, Quaternion.identity,
                new Vector3(startDiameter * 0.5f, 1f, startDiameter * 0.5f),
                new Vector3(endDiameter * 0.5f, 1f, endDiameter * 0.5f),
                240f, duration, ReleaseVfxMesh);
        }

        public void PlayVortexBurst(Vector3 pos, float diameter, Color edgeColor, Color coreColor, float duration = 0.45f)
        {
            if (_vfxMeshPool == null) return;
            var fx = _vfxMeshPool.Get();
            if (_vortexFxMat != null)
            {
                _vortexFxMat.SetColor("_BaseColor", edgeColor);
                _vortexFxMat.SetColor("_CoreColor", coreColor);
            }
            fx.Play(ProceduralVfxMeshes.GetTornadoCone(), _vortexFxMat,
                pos + Vector3.up * 0.05f, Quaternion.identity,
                new Vector3(diameter * 0.3f, 0.8f, diameter * 0.3f),
                new Vector3(diameter * 0.65f, 1.55f, diameter * 0.65f),
                560f, duration, ReleaseVfxMesh);
        }

        void ReleaseVfxMesh(VfxMeshEffect fx)
        {
            _vfxMeshPool.Release(fx);
        }

        public void PlayPickupFeedback(Vector3 pos, int xpAmount)
        {
            PlayBurst(pos + Vector3.up * 0.35f, Palette.AccentXP, 10, 0.9f, 0.9f);
            SpawnFloatingText(pos + Vector3.up * 0.85f, $"+{xpAmount} XP", Palette.AccentXP, 0.85f);
        }

        public void PlayPunchFeedback(Vector3 pos)
        {
            PlayBurst(pos, Palette.RedHoodPrimary, 8, 1.15f, 1.0f);
            PlayShockwaveRing(pos, 0.5f, 2.2f, Palette.RedHoodPrimary, Palette.VfxCoreWhite, 0.18f);
            FireImpulse(ImpulseStrengthPunch);
        }

        public void PlayMikiriFeedback(Vector3 pos)
        {
            PlayBurst(pos + Vector3.up * 0.5f, Palette.AccentMikiri, 18, 1.5f, 1.35f);
            PlayShockwaveRing(pos, 1.6f, 11.0f, Palette.AccentMikiri, Palette.VfxCoreWhite, 0.34f);
            SpawnFloatingText(pos + Vector3.up * 1.4f, "見切り！", Palette.AccentMikiri, 1.3f);
            FireImpulse(ImpulseStrengthMikiri);
            if (GameLoop.Instance != null) GameLoop.Instance.RequestHitStop(0.065f);
        }

        public void PlayLevelUpConfetti(Vector3 pos)
        {
            PlayBurst(pos + Vector3.up * 1.0f, Palette.AccentXP, 20, 1.6f, 1.35f);
            PlayBurst(pos + Vector3.up * 1.0f, Palette.RedHoodPrimary, 16, 1.4f, 1.25f);
            PlayBurst(pos + Vector3.up * 1.0f, Palette.AccentMikiri, 14, 1.5f, 1.25f);
        }

        public void PlayDamageFeedback(Vector3 pos, float dmg)
        {
            PlayBurst(pos, Palette.AccentDanger, 12, 1.1f, 1.1f);
            SpawnFloatingText(pos + Vector3.up * 0.8f, $"-{Mathf.RoundToInt(dmg)}", Palette.AccentDanger, 1.0f);
            FireImpulse(ImpulseStrengthHit);
        }

        public void FireImpulse(float strength)
        {
            if (_impulseSource != null)
            {
                _impulseSource.GenerateImpulse(strength);
            }
        }
    }
}
