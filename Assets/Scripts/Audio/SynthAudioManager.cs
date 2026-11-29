using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Procedural audio synthesizer and static gain layer (MusicVol / SFXVol) with pause ducking.
    /// Produces pickup blip, punch impact, hood whip, mikiri counter chime, milestone sting,
    /// awakening chord, UI click, and brown-noise forest wind ambient bed.
    /// </summary>
    public class SynthAudioManager : MonoBehaviour
    {
        public static SynthAudioManager Instance { get; private set; }

        [Range(0f, 1f)] public float MusicVol = 0.65f;
        [Range(0f, 1f)] public float SFXVol = 0.80f;

        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private AudioSource _milestoneSource;

        private AudioClip _pickupClip;
        private AudioClip _punchClip;
        private AudioClip _whipClip;
        private AudioClip _mikiriClip;
        private AudioClip _hitPlayerClip;
        private AudioClip _milestoneClip;
        private AudioClip _awakeningClip;
        private AudioClip _evolutionClip;
        private AudioClip _explosionClip;
        private AudioClip _uiClickClip;
        private AudioClip _ambientClip;

        public AudioClip PickupClip => _pickupClip;
        public AudioClip MilestoneClip => _milestoneClip;
        public AudioSource AmbientSource => _ambientSource;
        public AudioSource SfxSource => _sfxSource;

        private const int SampleRate = 44100;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _ambientSource = CreateSource("AmbientSource", true, 0f);
            _sfxSource = CreateSource("SFXSource", false, 0f);
            _milestoneSource = CreateSource("MilestoneSource", false, 0f);

            BuildAllClips();

            _ambientSource.clip = _ambientClip;
            _ambientSource.loop = true;
            _ambientSource.Play();
            ApplyVolumes();
        }

        void Update()
        {
            ApplyVolumes();
        }

        AudioSource CreateSource(string childName, bool loop, float spatialBlend)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = spatialBlend;
            return src;
        }

        public void SetMusicVolume(float v)
        {
            MusicVol = Mathf.Clamp01(v);
            ApplyVolumes();
        }

        public void SetSfxVolume(float v)
        {
            SFXVol = Mathf.Clamp01(v);
            ApplyVolumes();
        }

        void ApplyVolumes()
        {
            bool paused = GameLoop.Instance != null && (GameLoop.Instance.State == RunState.Paused || GameLoop.Instance.State == RunState.LevelUp || GameLoop.Instance.State == RunState.ChestReward);
            float duck = paused ? 0.5f : 1f; // -6 dB ducking
            if (_ambientSource != null) _ambientSource.volume = MusicVol * 0.45f * duck;
            if (_sfxSource != null) _sfxSource.volume = SFXVol;
            if (_milestoneSource != null) _milestoneSource.volume = SFXVol;
        }

        public void PlayPickup()
        {
            if (_sfxSource == null || _pickupClip == null) return;
            _sfxSource.pitch = Random.Range(0.92f, 1.08f);
            _sfxSource.PlayOneShot(_pickupClip, 0.55f);
        }

        public void PlayPunch()
        {
            if (_sfxSource == null || _punchClip == null) return;
            _sfxSource.pitch = Random.Range(0.90f, 1.12f);
            _sfxSource.PlayOneShot(_punchClip, 0.48f);
        }

        public void PlayWhip()
        {
            if (_sfxSource == null || _whipClip == null) return;
            _sfxSource.pitch = Random.Range(0.94f, 1.06f);
            _sfxSource.PlayOneShot(_whipClip, 0.50f);
        }

        public void PlayMikiri()
        {
            if (_milestoneSource == null || _mikiriClip == null) return;
            _milestoneSource.pitch = 1f;
            _milestoneSource.PlayOneShot(_mikiriClip, 0.85f);
        }

        public void PlayHitPlayer()
        {
            if (_sfxSource == null || _hitPlayerClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_hitPlayerClip, 0.70f);
        }

        public void PlayMilestone()
        {
            if (_milestoneSource == null || _milestoneClip == null) return;
            _milestoneSource.pitch = 1f;
            _milestoneSource.PlayOneShot(_milestoneClip, 0.80f);
        }

        public void PlayAwakening()
        {
            if (_milestoneSource == null || _awakeningClip == null) return;
            _milestoneSource.pitch = 1f;
            _milestoneSource.PlayOneShot(_awakeningClip, 0.85f);
        }

        public void PlayEvolutionFanfare()
        {
            if (_milestoneSource == null || _evolutionClip == null) return;
            _milestoneSource.pitch = 1f;
            _milestoneSource.PlayOneShot(_evolutionClip, 0.90f);
        }

        public void PlayExplosion()
        {
            if (_sfxSource == null || _explosionClip == null) return;
            _sfxSource.pitch = Random.Range(0.88f, 1.12f);
            _sfxSource.PlayOneShot(_explosionClip, 0.52f);
        }

        public void PlayUiClick()
        {
            if (_sfxSource == null || _uiClickClip == null) return;
            _sfxSource.pitch = Random.Range(0.97f, 1.03f);
            _sfxSource.PlayOneShot(_uiClickClip, 0.55f);
        }

        void BuildAllClips()
        {
            _pickupClip = BuildSweepClip("PickupBlip", 0.095f, 880f, 1320f, 0.35f);
            _punchClip = BuildPunchClip("PunchImpact", 0.11f);
            _whipClip = BuildFilteredNoiseClip("HoodWhip", 0.13f, 0.25f, 0.35f);
            _mikiriClip = BuildTriadClip("MikiriChime", new[] { 784f, 1046.5f, 1318.5f }, 0.085f, 0.38f);
            _hitPlayerClip = BuildSweepClip("PlayerHit", 0.14f, 240f, 95f, 0.45f);
            _milestoneClip = BuildTriadClip("MilestoneSting", new[] { 523.25f, 659.25f, 783.99f }, 0.12f, 0.36f);
            _awakeningClip = BuildTriadClip("AwakeningSting", new[] { 440f, 554.37f, 659.25f, 880f }, 0.11f, 0.40f);
            _evolutionClip = BuildTriadClip("EvolutionFanfare", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.11f, 0.42f);
            _explosionClip = BuildPunchClip("BlastImpact", 0.16f);
            _uiClickClip = BuildFilteredNoiseClip("UiClick", 0.025f, 0.55f, 0.28f);
            _ambientClip = BuildForestWindBed("ForestAmbient", 5.0f);
        }

        AudioClip BuildSweepClip(string clipName, float duration, float f0, float f1, float amp)
        {
            int len = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = FadeEnvelope(i, len, 0.005f) * (1f - t * 0.65f);
                data[i] = Mathf.Sin(phase) * amp * env;
            }
            var clip = AudioClip.Create(clipName, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip BuildPunchClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(190f, 55f, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float noise = (Random.value * 2f - 1f) * Mathf.Exp(-t * 14f) * 0.3f;
                float body = Mathf.Sin(phase) * Mathf.Exp(-t * 9f) * 0.55f;
                data[i] = (body + noise) * FadeEnvelope(i, len, 0.005f);
            }
            var clip = AudioClip.Create(clipName, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip BuildTriadClip(string clipName, float[] notes, float noteDur, float amp)
        {
            int noteSamples = Mathf.RoundToInt(noteDur * SampleRate);
            int total = noteSamples * notes.Length;
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                int offset = n * noteSamples;
                int span = Mathf.Min(total - offset, Mathf.RoundToInt(noteDur * 1.35f * SampleRate));
                for (int i = 0; i < span; i++)
                {
                    float t = (float)i / span;
                    float s = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate));
                    float softSquare = Mathf.Clamp(s * 1.4f, -0.8f, 0.8f);
                    float env = FadeEnvelope(i, span, 0.005f) * (1f - t * 0.55f);
                    data[offset + i] += softSquare * amp * env * 0.6f;
                }
            }
            var clip = AudioClip.Create(clipName, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip BuildFilteredNoiseClip(string clipName, float duration, float smooth, float amp)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float last = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = Random.value * 2f - 1f;
                last = Mathf.Lerp(last, white, smooth);
                float t = (float)i / len;
                data[i] = last * amp * (1f - t) * FadeEnvelope(i, len, 0.005f);
            }
            var clip = AudioClip.Create(clipName, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip BuildForestWindBed(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float brown = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = Random.value * 2f - 1f;
                brown = Mathf.Clamp((brown + white * 0.025f) * 0.996f, -0.7f, 0.7f);
                float t = (float)i / len;
                float swell = 0.75f + 0.25f * Mathf.Sin(t * Mathf.PI * 2f);
                float drone = Mathf.Sin(2f * Mathf.PI * 110f * (i / (float)SampleRate)) * 0.03f;
                data[i] = (brown * 0.22f * swell + drone) * LoopFadeEnvelope(i, len, 0.05f);
            }
            var clip = AudioClip.Create(clipName, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float FadeEnvelope(int i, int len, float fadeSec)
        {
            int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(fadeSec * SampleRate));
            float fi = i < fadeSamples ? (float)i / fadeSamples : 1f;
            float fo = (len - 1 - i) < fadeSamples ? (float)(len - 1 - i) / fadeSamples : 1f;
            return Mathf.Clamp01(Mathf.Min(fi, fo));
        }

        static float LoopFadeEnvelope(int i, int len, float fadeSec)
        {
            int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(fadeSec * SampleRate));
            if (i < fadeSamples) return (float)i / fadeSamples;
            if (len - 1 - i < fadeSamples) return (float)(len - 1 - i) / fadeSamples;
            return 1f;
        }
    }
}
