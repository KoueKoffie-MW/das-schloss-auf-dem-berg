using System.Collections.Generic;
using UnityEngine;

namespace Schloss
{
    /// <summary>
    /// Audio manager: looping Lyria music with voice ducking, DE/AF/EN spoken TTS clips,
    /// and synthesized fairytale chime/marimba/bubble/bounce SFX.
    /// </summary>
    public class DioramaAudio : MonoBehaviour
    {
        private AudioSource _musicSource;
        private AudioSource _voiceSource;
        private AudioSource _sfxSource;
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, AudioClip> _sfxCache = new Dictionary<string, AudioClip>();

        public int CachedSfxCount => _sfxCache.Count;
        public string LastVoiceKey { get; private set; }

        public bool Muted { get; private set; }
        public VoiceLang Language { get; private set; } = VoiceLang.de;
        public HeroId Hero { get; private set; } = HeroId.Ansunet;
        private string _currentMusic = "";

        private void Awake()
        {
            EnsureSources();
        }

        public void EnsureSources()
        {
            if (_musicSource == null)
            {
                _musicSource = gameObject.AddComponent<AudioSource>();
                _musicSource.loop = true;
                _musicSource.playOnAwake = false;
                _musicSource.volume = 0.28f;
            }
            if (_voiceSource == null)
            {
                _voiceSource = gameObject.AddComponent<AudioSource>();
                _voiceSource.loop = false;
                _voiceSource.playOnAwake = false;
                _voiceSource.volume = 0.95f;
            }
            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.loop = false;
                _sfxSource.playOnAwake = false;
                _sfxSource.volume = 0.55f;
            }
        }

        private void Update()
        {
            float targetMusic = Muted ? 0f : (_voiceSource.isPlaying ? 0.11f : 0.28f);
            _musicSource.volume = Mathf.MoveTowards(_musicSource.volume, targetMusic, Time.unscaledDeltaTime * 1.4f);
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            if (muted && _voiceSource != null) _voiceSource.Stop();
            if (_musicSource != null) _musicSource.mute = muted;
            if (_sfxSource != null) _sfxSource.mute = muted;
            if (_voiceSource != null) _voiceSource.mute = muted;
        }

        public void SetLanguage(VoiceLang lang)
        {
            Language = lang;
        }

        public void SetHero(HeroId hero)
        {
            Hero = hero;
        }

        public void SetMusicForDiorama(DioramaId id)
        {
            if (_musicSource == null) return;
            string key = id == DioramaId.RoseFountain ? "music_meadow"
                       : id == DioramaId.RainbowElevator ? "music_cliffs"
                       : "music_castle";
            if (_currentMusic == key && _musicSource.isPlaying) return;
            _currentMusic = key;

            var clip = LoadCached("Audio/" + key);
            if (clip != null)
            {
                _musicSource.clip = clip;
                _musicSource.Play();
            }
        }

        public void PlayVoice(string key, bool interrupt = false)
        {
            if (Muted || _voiceSource == null || string.IsNullOrEmpty(key)) return;
            if (_voiceSource.isPlaying && !interrupt) return;

            string langStr = Language.ToString();
            AudioClip clip = null;
            if (Hero == HeroId.Mathilda)
                clip = LoadCached("Audio/" + langStr + "/" + key + "_mathilda");
            if (clip == null)
                clip = LoadCached("Audio/" + langStr + "/" + key);
            if (clip == null && Language != VoiceLang.de)
            {
                if (Hero == HeroId.Mathilda)
                    clip = LoadCached("Audio/de/" + key + "_mathilda");
                if (clip == null)
                    clip = LoadCached("Audio/de/" + key);
            }

            if (clip != null)
            {
                _voiceSource.Stop();
                _voiceSource.clip = clip;
                _voiceSource.Play();
                LastVoiceKey = key;
            }
        }

        public void PlayRandomVoice(string[] keys, bool interrupt = false)
        {
            if (keys == null || keys.Length == 0) return;
            PlayVoice(keys[Random.Range(0, keys.Length)], interrupt);
        }

        private AudioClip LoadCached(string resourcePath)
        {
            if (_clipCache.TryGetValue(resourcePath, out var existing))
                return existing;
            var loaded = Resources.Load<AudioClip>(resourcePath);
            _clipCache[resourcePath] = loaded;
            return loaded;
        }

        public void PlayChime(string kind)
        {
            if (Muted) return;
            float[] notes;
            float step = 0.075f;
            float dur = 0.35f;

            switch (kind)
            {
                case "rose":    notes = new[] { 587.33f, 880.00f }; break;
                case "dress":   notes = new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.50f }; break;
                case "bridge":  notes = new[] { 523.25f, 587.33f, 659.25f, 783.99f, 1046.50f, 1174.66f }; dur = 0.42f; break;
                case "hop":     notes = new[] { 440.00f, 554.37f }; step = 0.05f; dur = 0.14f; break;
                case "fanfare": notes = new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.50f, 1567.98f }; step = 0.085f; dur = 0.55f; break;
                default:        notes = new[] { 660.00f }; dur = 0.10f; break;
            }
            string cacheKey = "chime_" + (string.IsNullOrEmpty(kind) ? "default" : kind);
            PlaySequence(cacheKey, notes, step, dur, 0.24f);
        }

        public void PlayMarimba(int idx)
        {
            if (Muted) return;
            float[] scale = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f, 1046.50f, 1174.66f, 1318.50f };
            int noteIdx = Mathf.Abs(idx) % scale.Length;
            float f = scale[noteIdx];
            PlaySequence("marimba_" + noteIdx, new[] { f }, 0.02f, 0.28f, 0.28f);
        }

        public void PlayBubblePop(int streak)
        {
            if (Muted) return;
            float[] scale = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f, 1046.50f, 1174.66f, 1318.50f };
            int noteIdx = Mathf.Clamp(streak, 0, scale.Length - 1);
            float f = scale[noteIdx];
            PlaySequence("bubble_" + noteIdx, new[] { f * 0.78f, f * 1.18f }, 0.04f, 0.16f, 0.25f);
        }

        public void PlayBounce()
        {
            if (Muted) return;
            PlaySequence("bounce", new[] { 260f, 440f, 660f, 880f }, 0.04f, 0.22f, 0.24f);
        }

        public void PlayBirdChirp()
        {
            if (Muted) return;
            PlaySequence("bird", new[] { 1320f, 1760f, 1568f }, 0.055f, 0.12f, 0.16f);
        }

        public void PlayRibbit()
        {
            if (Muted) return;
            PlaySequence("ribbit", new[] { 196f, 246f }, 0.08f, 0.16f, 0.25f);
        }

        public void PlayOwlHoot()
        {
            if (Muted) return;
            PlaySequence("owl", new[] { 440f, 392f }, 0.14f, 0.28f, 0.24f);
        }

        private void PlaySequence(string cacheKey, float[] freqs, float stepSec, float noteDur, float volume)
        {
            if (_sfxSource == null) return;
            if (!_sfxCache.TryGetValue(cacheKey, out var clip) || clip == null)
            {
                const int sr = 22050;
                float totalSec = (freqs.Length - 1) * stepSec + noteDur + 0.02f;
                int samples = Mathf.Max(64, Mathf.CeilToInt(totalSec * sr));
                var data = new float[samples];

                for (int n = 0; n < freqs.Length; n++)
                {
                    int startSample = Mathf.FloorToInt(n * stepSec * sr);
                    int len = Mathf.FloorToInt(noteDur * sr);
                    float freq = freqs[n];
                    for (int i = 0; i < len && startSample + i < samples; i++)
                    {
                        float t = i / (float)sr;
                        float env = Mathf.Min(1f, t / 0.015f) * Mathf.Exp(-t * 6.5f / Mathf.Max(0.12f, noteDur));
                        float s = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.72f +
                                   Mathf.Sin(4f * Mathf.PI * freq * t) * 0.20f) * env * volume;
                        data[startSample + i] = Mathf.Clamp(data[startSample + i] + s, -1f, 1f);
                    }
                }

                clip = AudioClip.Create("sfx_" + cacheKey, samples, 1, sr, false);
                clip.SetData(data, 0);
                _sfxCache[cacheKey] = clip;
            }
            _sfxSource.PlayOneShot(clip, 1f);
        }

        private void OnDestroy()
        {
            foreach (var kv in _sfxCache)
            {
                if (kv.Value == null) continue;
                if (Application.isPlaying) Destroy(kv.Value);
                else DestroyImmediate(kv.Value);
            }
            _sfxCache.Clear();
        }
    }
}
