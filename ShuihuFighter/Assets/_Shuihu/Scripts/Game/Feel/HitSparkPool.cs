using System.Collections.Generic;
using Shuihu.Core.Data;
using UnityEngine;

namespace Shuihu.Game.Feel
{
    public enum SparkKind { Hit, Counter, Block, Super, Dust }

    /// <summary>
    /// Pooled impact effect: a bright core flash, radiating streaks and ink droplets that fly
    /// out and fall (水墨 splash). Animated on unscaled time so it keeps playing during hitstop.
    /// </summary>
    public sealed class HitSparkPool : MonoBehaviour
    {
        private const int PoolSize = 12;
        private const int Streaks = 6;
        private const int Droplets = 5;

        private sealed class Spark
        {
            public Transform Root;
            public Transform Core;
            public Transform[] Streaks;
            public Transform[] Drops;
            public Vector3[] DropVelocity;
            public Material CoreMat;
            public Material StreakMat;
            public float Start;
            public float Duration;
            public float Size;
            public bool Active;
        }

        private readonly List<Spark> _pool = new List<Spark>();
        private int _next;

        public static HitSparkPool Create(Transform parent)
        {
            var go = new GameObject("Hit Sparks");
            go.transform.SetParent(parent, false);
            var pool = go.AddComponent<HitSparkPool>();
            for (int i = 0; i < PoolSize; i++) pool._pool.Add(pool.BuildSpark(i));
            return pool;
        }

        private Spark BuildSpark(int index)
        {
            var root = new GameObject("Spark " + index).transform;
            root.SetParent(transform, false);
            var spark = new Spark
            {
                Root = root,
                CoreMat = View.MaterialFactory.Unlit(Color.white),
                StreakMat = View.MaterialFactory.Unlit(Color.white),
                Streaks = new Transform[Streaks],
                Drops = new Transform[Droplets],
                DropVelocity = new Vector3[Droplets],
            };
            var inkMat = View.MaterialFactory.Unlit(new Color(0.08f, 0.08f, 0.1f, 0.9f));
            spark.Core = Quad(root, "Core", spark.CoreMat);
            for (int i = 0; i < Streaks; i++) spark.Streaks[i] = Quad(root, "Streak", spark.StreakMat);
            for (int i = 0; i < Droplets; i++) spark.Drops[i] = Quad(root, "Ink", inkMat);
            root.gameObject.SetActive(false);
            return spark;
        }

        private static Transform Quad(Transform parent, string name, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        public void Spawn(Vector3 position, SparkKind kind, HitStrength strength)
        {
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Count;

            float size = SizeFor(kind, strength);
            s.Size = size;
            s.Duration = kind == SparkKind.Super ? 0.4f : kind == SparkKind.Dust ? 0.35f : 0.22f;
            s.Start = Time.unscaledTime;
            s.Active = true;
            s.Root.position = position + new Vector3(0f, 0f, -0.4f);
            s.Root.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            s.Root.gameObject.SetActive(true);
            s.CoreMat.color = CoreColor(kind);
            s.StreakMat.color = StreakColor(kind);

            bool ink = kind == SparkKind.Hit || kind == SparkKind.Counter || kind == SparkKind.Super;
            int dropCount = ink ? (strength >= HitStrength.Heavy ? Droplets : 2) : 0;
            for (int i = 0; i < Droplets; i++)
            {
                s.Drops[i].gameObject.SetActive(i < dropCount);
                s.Drops[i].localPosition = Vector3.zero;
                var dir = Random.insideUnitCircle.normalized;
                s.DropVelocity[i] = new Vector3(dir.x, Mathf.Abs(dir.y) + 0.4f, 0f) * Random.Range(2.5f, 5f) * size;
            }
            for (int i = 0; i < Streaks; i++)
            {
                s.Streaks[i].localRotation = Quaternion.Euler(0f, 0f, i * (360f / Streaks) + Random.Range(-12f, 12f));
            }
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

        private static void Animate(Spark s, float t, float dt)
        {
            // Core: instant pop, then shrink. Streaks: shoot out and thin. Ink: ballistic drops.
            float pop = t < 0.15f ? Mathf.Lerp(0.6f, 1.25f, t / 0.15f) : Mathf.Lerp(1.25f, 0f, (t - 0.15f) / 0.85f);
            s.Core.localScale = Vector3.one * s.Size * pop;
            s.Core.localRotation = Quaternion.Euler(0f, 0f, 45f);

            float reach = Mathf.Lerp(0.3f, 1.4f, Mathf.Sqrt(t)) * s.Size;
            float thickness = Mathf.Lerp(0.12f, 0.01f, t) * s.Size;
            foreach (var streak in s.Streaks)
            {
                streak.localScale = new Vector3(reach, thickness, 1f);
                streak.localPosition = streak.localRotation * new Vector3(reach * 0.5f, 0f, 0f);
            }

            for (int i = 0; i < s.Drops.Length; i++)
            {
                var d = s.Drops[i];
                if (!d.gameObject.activeSelf) continue;
                s.DropVelocity[i] += Vector3.down * 9f * dt;
                d.position += s.DropVelocity[i] * dt;
                d.localScale = Vector3.one * Mathf.Lerp(0.09f, 0.03f, t) * s.Size;
            }
        }

        private static float SizeFor(SparkKind kind, HitStrength strength)
        {
            if (kind == SparkKind.Dust) return 0.6f;
            if (kind == SparkKind.Block) return 0.45f;
            float s = strength == HitStrength.Light ? 0.5f : strength == HitStrength.Medium ? 0.7f : strength == HitStrength.Heavy ? 0.95f : 1.3f;
            return kind == SparkKind.Counter ? s * 1.3f : kind == SparkKind.Super ? s * 1.5f : s;
        }

        private static Color CoreColor(SparkKind kind)
        {
            switch (kind)
            {
                case SparkKind.Block: return new Color(0.75f, 0.95f, 1f);
                case SparkKind.Counter: return new Color(1f, 0.95f, 0.6f);
                case SparkKind.Dust: return new Color(0.75f, 0.7f, 0.6f, 0.8f);
                default: return Color.white;
            }
        }

        private static Color StreakColor(SparkKind kind)
        {
            switch (kind)
            {
                case SparkKind.Block: return new Color(0.3f, 0.75f, 1f);
                case SparkKind.Counter: return new Color(1f, 0.2f, 0.1f);
                case SparkKind.Super: return new Color(1f, 0.75f, 0.1f);
                case SparkKind.Dust: return new Color(0.6f, 0.55f, 0.45f, 0.6f);
                default: return new Color(1f, 0.6f, 0.15f);
            }
        }
    }
}
