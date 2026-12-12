using System;
using Shuihu.Core.Sim;
using Shuihu.Game.Feel;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Draws missiles in flight (燕青's 川弩 bolts): a wooden shaft with an iron head and red
    /// fletching, trailing a streak of light. Where each bolt is comes from the simulation; this only
    /// draws it, from a small pool of line renderers.
    /// </summary>
    public sealed class ProjectileView
    {
        private const int PoolSize = 6;
        private const float ShaftLength = 0.46f;
        private const float HeadLength = 0.09f;
        private const float FletchLength = 0.11f;
        private const float ShaftWidth = 0.022f;
        private const float HeadWidth = 0.05f;
        private const float FletchWidth = 0.06f;
        private const float TrailWidth = 0.09f;
        /// <summary>The streak covers this many frames of flight behind the bolt.</summary>
        private const float TrailFrames = 7f;
        /// <summary>Slightly in front of the fighters' plane so the bolt never hides inside a body.</summary>
        private const float Depth = -0.08f;
        /// <summary>A new bolt leaves from the crossbow's tip and joins its simulated path over these frames.</summary>
        private const float JoinFrames = 5f;

        private static readonly Color Wood = new Color(0.42f, 0.26f, 0.13f, 1f);
        private static readonly Color Iron = new Color(0.62f, 0.64f, 0.68f, 1f);
        private static readonly Color Feather = new Color(0.85f, 0.12f, 0.1f, 1f);
        private static readonly Color Streak = new Color(1f, 0.86f, 0.55f, 0.85f);

        private sealed class Bolt
        {
            public LineRenderer Shaft;
            public LineRenderer Head;
            public LineRenderer Fletch;
            public LineRenderer Trail;
        }

        private readonly Bolt[] _pool = new Bolt[PoolSize];

        private ProjectileView(Transform root)
        {
            var shaft = Solid(Wood);
            var head = Solid(Iron);
            var fletch = Solid(Feather);
            var trail = FxAssets.Additive(FxAssets.Spike);
            trail.SetColor("_Color", Streak);
            for (int i = 0; i < PoolSize; i++)
            {
                _pool[i] = new Bolt
                {
                    Trail = MakeLine(root, $"Bolt {i} trail", trail, TrailWidth, TrailWidth * 0.2f),
                    Shaft = MakeLine(root, $"Bolt {i} shaft", shaft, ShaftWidth, ShaftWidth),
                    Fletch = MakeLine(root, $"Bolt {i} fletching", fletch, FletchWidth, FletchWidth * 0.4f),
                    Head = MakeLine(root, $"Bolt {i} head", head, HeadWidth, 0.004f),
                };
            }
        }

        public static ProjectileView Create(Transform parent)
        {
            var root = new GameObject("Projectiles").transform;
            root.SetParent(parent, false);
            return new ProjectileView(root);
        }

        /// <param name="muzzle">World position of player 0/1's crossbow tip while it is drawn, else null.</param>
        public void Render(MatchState s, Func<int, Vector3?> muzzle)
        {
            int used = 0;
            if (s != null)
            {
                foreach (var b in s.Projectiles)
                {
                    if (used == PoolSize) break;
                    Draw(_pool[used++], b, b.Age < JoinFrames ? muzzle?.Invoke(b.Owner) : null);
                }
            }
            for (int i = used; i < PoolSize; i++) Show(_pool[i], false);
        }

        private static void Draw(Bolt view, ProjectileState b, Vector3? muzzle)
        {
            Show(view, true);
            var dir = new Vector3(b.Facing, 0f, 0f);
            var center = ViewUtil.World(b.X, b.Y, Depth);
            if (muzzle.HasValue)
            {
                // Start with the tip at the crossbow, then ease onto the simulated path.
                var launch = ViewUtil.World(b.X - b.Vx * b.Age, b.Y, Depth) + dir * (ShaftLength * 0.5f);
                var offset = muzzle.Value - launch;
                offset.z = 0f;
                center += offset * (1f - b.Age / JoinFrames);
            }
            var tip = center + dir * (ShaftLength * 0.5f);
            var tail = center - dir * (ShaftLength * 0.5f);
            var neck = tip - dir * HeadLength;
            float streak = ViewUtil.Meters(Math.Abs(b.Vx)) * TrailFrames * Mathf.Min(1f, (b.Age + 1) / TrailFrames);

            Set(view.Shaft, tail, neck);
            Set(view.Head, neck, tip);
            Set(view.Fletch, tail, tail + dir * FletchLength);
            Set(view.Trail, tail, tail - dir * streak);
        }

        private static void Set(LineRenderer line, Vector3 from, Vector3 to)
        {
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }

        private static void Show(Bolt view, bool on)
        {
            view.Shaft.enabled = view.Head.enabled = view.Fletch.enabled = view.Trail.enabled = on;
        }

        private static Material Solid(Color color)
        {
            var m = FxAssets.AlphaBlend(Texture2D.whiteTexture);
            m.SetColor("_Color", color);
            return m;
        }

        private static LineRenderer MakeLine(Transform root, string name, Material material, float startWidth, float endWidth)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.textureMode = LineTextureMode.Stretch;
            line.startWidth = startWidth;
            line.endWidth = endWidth;
            line.numCapVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
