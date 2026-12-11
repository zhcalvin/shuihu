using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shuihu.Game.Feel
{
    public enum Sfx { HitLight, HitMedium, HitHeavy, HitSuper, Block, Whoosh, Gong, Drum, Thud, Ko, Step }

    /// <summary>
    /// Fight sound effects: recorded impacts (Kenney Impact Sounds, CC0, in Resources/Audio — a random
    /// variation per play) layered with sounds synthesized at startup. Heavy hits keep a synthesized
    /// low "thump" under the recording for weight; whooshes and the round drum are synthesized only.
    /// If the recordings are missing, every sound falls back to its synthesized version.
    /// </summary>
    public sealed class ProceduralSfx : MonoBehaviour
    {
        private const int Rate = 44100;
        private const int Voices = 16;

        /// <summary>A folder of variations under Resources/Audio and its volume.</summary>
        private readonly struct Layer
        {
            public readonly string Folder;
            public readonly float Volume;

            public Layer(string folder, float volume)
            {
                Folder = folder;
                Volume = volume;
            }
        }

        /// <summary>Recorded layers per sound, and how loud the synthesized version still plays under them.</summary>
        private static readonly Dictionary<Sfx, (Layer[] Layers, float SynthVolume)> Mix = new Dictionary<Sfx, (Layer[], float)>
        {
            [Sfx.HitLight] = (new[] { new Layer("hit_light", 0.8f) }, 0f),
            [Sfx.HitMedium] = (new[] { new Layer("hit_light", 1f), new Layer("hit_heavy", 0.45f) }, 0f),
            [Sfx.HitHeavy] = (new[] { new Layer("hit_heavy", 1f), new Layer("body_heavy", 0.6f) }, 0.5f),
            [Sfx.HitSuper] = (new[] { new Layer("hit_heavy", 1f), new Layer("body_heavy", 0.8f) }, 0.7f),
            [Sfx.Block] = (new[] { new Layer("block", 0.8f) }, 0.25f),
            [Sfx.Thud] = (new[] { new Layer("thud", 0.9f) }, 0.4f),
            [Sfx.Gong] = (new[] { new Layer("bell", 0.8f) }, 0.4f),
            [Sfx.Ko] = (new[] { new Layer("hit_heavy", 1f), new Layer("body_heavy", 1f) }, 0.8f),
            [Sfx.Step] = (new[] { new Layer("step", 0.7f) }, 0f),
        };

        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        private readonly Dictionary<string, AudioClip[]> _recorded = new Dictionary<string, AudioClip[]>();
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
            sfx.LoadRecordings();
            return sfx;
        }

        public void Play(Sfx id, float volume = 1f, float pitchJitter = 0.06f)
        {
            float pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            float synthVolume = 1f;
            if (Mix.TryGetValue(id, out var mix) && HasRecordings(mix.Layers))
            {
                foreach (var layer in mix.Layers) PlayClip(Pick(layer.Folder), volume * layer.Volume, pitch);
                synthVolume = mix.SynthVolume;
            }
            if (synthVolume > 0f && _clips.TryGetValue(id, out var clip)) PlayClip(clip, volume * synthVolume, pitch);
        }

        private void PlayClip(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            var voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Count;
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }

        private bool HasRecordings(Layer[] layers)
        {
            foreach (var layer in layers)
            {
                if (!_recorded.TryGetValue(layer.Folder, out var set) || set.Length == 0) return false;
            }
            return true;
        }

        private AudioClip Pick(string folder) =>
            _recorded.TryGetValue(folder, out var set) && set.Length > 0 ? set[UnityEngine.Random.Range(0, set.Length)] : null;

        private void LoadRecordings()
        {
            foreach (var mix in Mix.Values)
            {
                foreach (var layer in mix.Layers)
                {
                    if (_recorded.ContainsKey(layer.Folder)) continue;
                    _recorded[layer.Folder] = Resources.LoadAll<AudioClip>("Audio/" + layer.Folder);
                }
            }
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
