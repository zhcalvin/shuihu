using System.Collections.Generic;
using Shuihu.Core.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shuihu.Game.Feel
{
    public enum SparkKind { Hit, Counter, Block, Super, Dust }

    /// <summary>
    /// Pooled impact effect in the KOF/SF style: a big additive flash, a hot core, an expanding
    /// shockwave ring, tapered light spikes and glowing embers; heavy hits add 水墨 ink blots.
    /// Everything is soft-edged (procedural textures in <see cref="FxAssets"/>) and animated on
    /// unscaled time so it keeps playing through hitstop.
    /// </summary>
    public sealed class HitSparkPool : MonoBehaviour
    {
        private const int PoolSize = 12;
        private const int Spikes = 8;
        private const int Embers = 8;
        private const int Blots = 4;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private sealed class Part
        {
            public Transform T;
            public Renderer R;
            public Vector3 Velocity;
            public float Length;
        }

        private sealed class Spark
        {
            public Transform Root;
            public Part Flash, Core, Ring;
            public Part[] Spikes, Embers, Blots;
            public SparkKind Kind;
            public Color Main, Hot;
            public float Start, Duration, Size;
            public int SpikeCount, EmberCount, BlotCount;
            public bool Active;
        }

        private readonly List<Spark> _pool = new List<Spark>();
        private MaterialPropertyBlock _block;
        private Material _glow, _ring, _spike, _ink;
        private int _next;

        public static HitSparkPool Create(Transform parent)
        {
            var go = new GameObject("Hit Sparks");
            go.transform.SetParent(parent, false);
            var pool = go.AddComponent<HitSparkPool>();
            pool.Init();
            return pool;
        }

        private void Init()
        {
            _block = new MaterialPropertyBlock();
            _glow = FxAssets.Additive(FxAssets.Glow);
            _ring = FxAssets.Additive(FxAssets.Ring);
            _spike = FxAssets.Additive(FxAssets.Spike);
            _ink = FxAssets.AlphaBlend(FxAssets.Ink);
            for (int i = 0; i < PoolSize; i++) _pool.Add(BuildSpark(i));
        }

        private Spark BuildSpark(int index)
        {
            var root = new GameObject("Spark " + index).transform;
            root.SetParent(transform, false);
            var s = new Spark
            {
                Root = root,
                Flash = MakePart(root, "Flash", _glow),
                Ring = MakePart(root, "Ring", _ring),
                Spikes = new Part[Spikes],
                Embers = new Part[Embers],
                Blots = new Part[Blots],
            };
            for (int i = 0; i < Blots; i++) s.Blots[i] = MakePart(root, "Ink", _ink);
            for (int i = 0; i < Spikes; i++) s.Spikes[i] = MakePart(root, "Spike", _spike);
            for (int i = 0; i < Embers; i++) s.Embers[i] = MakePart(root, "Ember", _glow);
            s.Core = MakePart(root, "Core", _glow);
            root.gameObject.SetActive(false);
            return s;
        }

        private static Part MakePart(Transform parent, string name, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return new Part { T = go.transform, R = r };
        }

        public void Spawn(Vector3 position, SparkKind kind, HitStrength strength)
        {
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Count;

            s.Kind = kind;
            s.Size = SizeFor(kind, strength);
            s.Duration = kind == SparkKind.Super ? 0.45f : kind == SparkKind.Dust ? 0.5f : strength >= HitStrength.Heavy ? 0.32f : 0.24f;
            s.Start = Time.unscaledTime;
            s.Active = true;
            (s.Main, s.Hot) = Colors(kind);
            s.Root.position = position + new Vector3(0f, 0f, -0.6f);
            s.Root.rotation = Quaternion.identity;
            s.Root.gameObject.SetActive(true);

            bool impact = kind != SparkKind.Dust;
            s.SpikeCount = !impact ? 0 : kind == SparkKind.Block ? 5 : strength >= HitStrength.Heavy ? Spikes : 6;
            s.EmberCount = kind == SparkKind.Block ? 3 : impact ? (strength >= HitStrength.Heavy ? Embers : 5) : 0;
            s.BlotCount = kind == SparkKind.Dust ? Blots : (impact && kind != SparkKind.Block && strength >= HitStrength.Heavy ? 2 : 0);

            float spin = Random.Range(0f, 360f);
            for (int i = 0; i < Spikes; i++)
            {
                var p = s.Spikes[i];
                p.T.gameObject.SetActive(i < s.SpikeCount);
                float angle = spin + i * (360f / Mathf.Max(1, s.SpikeCount)) + Random.Range(-14f, 14f);
                p.T.localRotation = Quaternion.Euler(0f, 0f, angle);
                p.Length = Random.Range(0.75f, 1.25f) * (i % 2 == 0 ? 1f : 0.65f);
            }
            for (int i = 0; i < Embers; i++) Launch(s.Embers[i], i < s.EmberCount, Random.Range(3.5f, 7f) * s.Size, 0.35f);
            for (int i = 0; i < Blots; i++) Launch(s.Blots[i], i < s.BlotCount, Random.Range(1f, 2.6f) * s.Size, 0.6f);
            s.Flash.T.gameObject.SetActive(impact);
            s.Core.T.gameObject.SetActive(impact);
            s.Ring.T.gameObject.SetActive(true);
        }

        private static void Launch(Part p, bool on, float speed, float upBias)
        {
            p.T.gameObject.SetActive(on);
            p.T.localPosition = Vector3.zero;
            var dir = Random.insideUnitCircle.normalized;
            p.Velocity = new Vector3(dir.x, dir.y + upBias, 0f).normalized * speed;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;
            foreach (var s in _pool)
            {
                if (!s.Active) continue;
                float t = (now - s.Start) / s.Duration;
                if (t >= 1f)
                {
                    s.Active = false;
                    s.Root.gameObject.SetActive(false);
                    continue;
                }
                Animate(s, t, dt);
            }
        }

        private void Animate(Spark s, float t, float dt)
        {
            float size = s.Size;

            // Flash: a huge, very brief bloom on the first frames.
            float flashT = Mathf.Clamp01(t / 0.35f);
            Draw(s.Flash, Vector3.one * size * Mathf.Lerp(2.4f, 3.2f, flashT), s.Main, (1f - flashT) * 0.9f);
            // Core: pops past full size, then collapses.
            float pop = t < 0.12f ? Mathf.Lerp(0.5f, 1.3f, t / 0.12f) : Mathf.Lerp(1.3f, 0f, (t - 0.12f) / 0.6f);
            Draw(s.Core, Vector3.one * size * Mathf.Max(pop, 0f), s.Hot, 1f);
            // Shockwave ring.
            float ringScale = Mathf.Lerp(0.4f, s.Kind == SparkKind.Dust ? 2.2f : 2.6f, Mathf.Sqrt(t));
            Draw(s.Ring, Vector3.one * size * ringScale, s.Kind == SparkKind.Dust ? s.Main : s.Hot, (1f - t) * (s.Kind == SparkKind.Dust ? 0.5f : 0.85f));

            float reach = Mathf.Lerp(0.5f, 2.1f, Mathf.Sqrt(Mathf.Clamp01(t * 1.6f))) * size;
            float thick = Mathf.Lerp(0.22f, 0.02f, t) * size;
            for (int i = 0; i < s.SpikeCount; i++)
            {
                var p = s.Spikes[i];
                float len = reach * p.Length;
                p.T.localPosition = p.T.localRotation * new Vector3(len * 0.5f, 0f, 0f);
                Draw(p, new Vector3(len, thick, 1f), i % 2 == 0 ? s.Hot : s.Main, 1f - t * t);
            }
            for (int i = 0; i < s.EmberCount; i++)
            {
                var p = s.Embers[i];
                p.Velocity += Vector3.down * 14f * dt;
                p.Velocity *= 1f - 3f * dt;
                p.T.position += p.Velocity * dt;
                Draw(p, Vector3.one * Mathf.Lerp(0.16f, 0.05f, t) * size, s.Hot, 1f - t);
            }
            for (int i = 0; i < s.BlotCount; i++)
            {
                var p = s.Blots[i];
                p.Velocity += Vector3.down * (s.Kind == SparkKind.Dust ? 1f : 7f) * dt;
                p.T.position += p.Velocity * dt;
                var ink = s.Kind == SparkKind.Dust ? s.Main : new Color(0.06f, 0.05f, 0.07f);
                Draw(p, Vector3.one * Mathf.Lerp(0.25f, 0.5f, t) * size, ink, (1f - t) * 0.85f);
            }
        }

        private void Draw(Part p, Vector3 scale, Color color, float alpha)
        {
            p.T.localScale = scale;
            color.a *= Mathf.Clamp01(alpha);
            p.R.GetPropertyBlock(_block);
            _block.SetColor(ColorId, color);
            p.R.SetPropertyBlock(_block);
        }

        private static float SizeFor(SparkKind kind, HitStrength strength)
        {
            if (kind == SparkKind.Dust) return 0.7f;
            if (kind == SparkKind.Block) return 0.42f;
            float s = strength == HitStrength.Light ? 0.38f : strength == HitStrength.Medium ? 0.5f : strength == HitStrength.Heavy ? 0.66f : 0.85f;
            return kind == SparkKind.Counter ? s * 1.3f : kind == SparkKind.Super ? s * 1.35f : s;
        }

        /// <summary>(outer color, hot inner color). HDR-ish values bloom under additive blending.</summary>
        private static (Color, Color) Colors(SparkKind kind)
        {
            switch (kind)
            {
                case SparkKind.Block: return (new Color(0.25f, 0.6f, 1f), new Color(0.85f, 0.95f, 1f));
                case SparkKind.Counter: return (new Color(1f, 0.15f, 0.05f), new Color(1f, 0.9f, 0.4f));
                case SparkKind.Super: return (new Color(1f, 0.55f, 0.05f), new Color(1f, 0.95f, 0.7f));
                case SparkKind.Dust: return (new Color(0.55f, 0.48f, 0.38f, 0.7f), new Color(0.7f, 0.62f, 0.5f, 0.5f));
                default: return (new Color(1f, 0.45f, 0.08f), new Color(1f, 0.92f, 0.65f));
            }
        }
    }
}
