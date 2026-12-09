using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shuihu.Game.Feel
{
    public enum Sfx { HitLight, HitMedium, HitHeavy, HitSuper, Block, Whoosh, Gong, Drum, Thud, Ko }

    /// <summary>
    /// Placeholder sound effects synthesized at startup (no audio files needed). Each impact
    /// layers a low "thump" (body) with a noise "crack" (contact) — the same recipe real fighting-game
    /// hits use. Replace with recorded SFX (e.g. Sonniss GDC bundle) in Phase 2.
    /// </summary>
    public sealed class ProceduralSfx : MonoBehaviour
    {
        private const int Rate = 44100;
        private const int Voices = 8;

        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private int _nextVoice;

        public static ProceduralSfx Create(Transform parent)
        {
            var go = new GameObject("Sfx");
            go.transform.SetParent(parent, false);
            var sfx = go.AddComponent<ProceduralSfx>();
            for (int i = 0; i < Voices; i++)
            {
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                sfx._voices.Add(src);
            }
            sfx.Synthesize();
            return sfx;
        }

        public void Play(Sfx id, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (!_clips.TryGetValue(id, out var clip)) return;
            var voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Count;
            voice.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            voice.PlayOneShot(clip, volume);
        }

        private void Synthesize()
        {
            var rng = new System.Random(1108); // 108 好汉
            _clips[Sfx.HitLight] = Make("hit_l", 0.09f, t => Thump(t, 170f, 40f) * 0.7f + Crack(rng, t, 70f) * 0.6f);
            _clips[Sfx.HitMedium] = Make("hit_m", 0.13f, t => Thump(t, 120f, 28f) * 0.85f + Crack(rng, t, 50f) * 0.6f);
            _clips[Sfx.HitHeavy] = Make("hit_h", 0.2f, t => Soft(Thump(t, 85f, 18f) * 1.2f + Crack(rng, t, 30f) * 0.7f));
            _clips[Sfx.HitSuper] = Make("hit_s", 0.35f, t => Soft(Thump(t, 60f, 10f) * 1.4f + Crack(rng, t, 18f) * 0.8f));
            _clips[Sfx.Block] = Make("block", 0.08f, t => Tone(t, 1250f, 60f) * 0.35f + Tone(t, 1870f, 70f) * 0.25f + Crack(rng, t, 90f) * 0.3f);
            _clips[Sfx.Whoosh] = Make("whoosh", 0.16f, t => Noise(rng) * Mathf.Sin(Mathf.PI * t / 0.16f) * 0.25f);
            _clips[Sfx.Gong] = Make("gong", 1.6f, t =>
                Tone(t, 196f, 2.2f) * 0.5f + Tone(t, 297f, 2.8f) * 0.3f + Tone(t, 466f, 3.5f) * 0.2f + Tone(t, 611f, 4.5f) * 0.12f);
            _clips[Sfx.Drum] = Make("drum", 0.45f, t => Soft(Mathf.Sin(2f * Mathf.PI * (95f - 40f * t) * t) * Mathf.Exp(-t * 9f) * 1.3f));
            _clips[Sfx.Thud] = Make("thud", 0.18f, t => Thump(t, 70f, 22f) * 0.9f + Crack(rng, t, 40f) * 0.15f);
            _clips[Sfx.Ko] = Make("ko", 0.9f, t => Soft(Thump(t, 50f, 4f) * 1.3f + Crack(rng, t, 6f) * 0.5f));
        }

        private static float Thump(float t, float freq, float decay) =>
            Mathf.Sin(2f * Mathf.PI * freq * t * (1f - 0.5f * t)) * Mathf.Exp(-t * decay);

        private static float Crack(System.Random rng, float t, float decay) => Noise(rng) * Mathf.Exp(-t * decay);

        private static float Tone(float t, float freq, float decay) => Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * decay);

        private static float Noise(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);

        /// <summary>Soft clipping adds weight without harsh distortion.</summary>
        private static float Soft(float x) => (float)Math.Tanh(x);

        private static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            int samples = Mathf.CeilToInt(seconds * Rate);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)Rate;
                float fadeOut = Mathf.Clamp01((samples - i) / (Rate * 0.01f));
                data[i] = Mathf.Clamp(wave(t) * fadeOut, -1f, 1f);
            }
            var clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
