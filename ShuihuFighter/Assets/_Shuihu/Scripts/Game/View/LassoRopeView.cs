using System;
using Shuihu.Anim;
using Shuihu.Core;
using Shuihu.Core.Sim;
using Shuihu.Game.Feel;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Draws 扈三娘's 红锦套索: a red silk rope from the throwing hand with a noose at the end, flying
    /// out, wrapped around a caught opponent, or winding back in. Where the rope is comes from
    /// <see cref="LassoRope"/>; this only draws it.
    /// </summary>
    public sealed class LassoRopeView
    {
        private const int RopePoints = 24;
        private const int NoosePoints = 14;
        private const float RopeWidth = 0.028f;
        private const float FlyingSag = 0.22f;
        private const float TautSag = 0.04f;
        private static readonly Vector2 NooseRadius = new Vector2(0.15f, 0.10f);
        private static readonly Vector2 CaughtNooseRadius = new Vector2(0.26f, 0.09f);
        private static readonly Color Silk = new Color(0.86f, 0.10f, 0.08f, 1f);
        /// <summary>Fallback anchor (no rigged model): roughly the throwing hand of a standing fighter.</summary>
        private static readonly int FallbackHandX = Units.Cm(30);
        private static readonly int FallbackHandY = Units.Cm(130);

        private readonly LineRenderer[] _ropes = new LineRenderer[2];
        private readonly LineRenderer[] _nooses = new LineRenderer[2];

        private LassoRopeView(Transform root)
        {
            var material = FxAssets.AlphaBlend(Texture2D.whiteTexture);
            material.SetColor("_Color", Silk);
            for (int p = 0; p < 2; p++)
            {
                _ropes[p] = MakeLine(root, $"Lasso rope P{p + 1}", material, RopePoints, loop: false);
                _nooses[p] = MakeLine(root, $"Lasso noose P{p + 1}", material, NoosePoints, loop: true);
            }
        }

        public static LassoRopeView Create(Transform parent)
        {
            var root = new GameObject("Lasso ropes").transform;
            root.SetParent(parent, false);
            return new LassoRopeView(root);
        }

        /// <param name="hand">World position of player 0/1's throwing hand, or null for no rigged model.</param>
        public void Render(MatchState s, Func<int, Vector3?> hand)
        {
            if (s == null) return;
            Draw(0, s.P1, LassoRope.For(s.P1, s.P2), hand?.Invoke(0));
            Draw(1, s.P2, LassoRope.For(s.P2, s.P1), hand?.Invoke(1));
        }

        private void Draw(int player, FighterState thrower, RopeState rope, Vector3? hand)
        {
            var line = _ropes[player];
            var noose = _nooses[player];
            line.enabled = noose.enabled = rope.Visible;
            if (!rope.Visible) return;

            var from = hand ?? ViewUtil.World(thrower.X + FallbackHandX * thrower.Facing, thrower.Y + FallbackHandY);
            var tip = ViewUtil.World(rope.TipX, rope.TipY, from.z);
            float ext = rope.Caught ? 1f : 1f - (1f - rope.Extension) * (1f - rope.Extension); // ease out
            var end = Vector3.Lerp(from, tip, ext);
            float sag = rope.Caught ? TautSag : Mathf.Lerp(FlyingSag, TautSag * 2f, ext);

            for (int i = 0; i < RopePoints; i++)
            {
                float t = i / (float)(RopePoints - 1);
                var p = Vector3.Lerp(from, end, t);
                p.y -= sag * 4f * t * (1f - t);
                line.SetPosition(i, p);
            }

            var radius = rope.Caught ? CaughtNooseRadius : NooseRadius * Mathf.Max(0.3f, ext);
            for (int i = 0; i < NoosePoints; i++)
            {
                float a = i / (float)NoosePoints * Mathf.PI * 2f;
                noose.SetPosition(i, end + new Vector3(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y, 0f));
            }
        }

        private static LineRenderer MakeLine(Transform root, string name, Material material, int points, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = points;
            line.loop = loop;
            line.useWorldSpace = true;
            line.widthMultiplier = RopeWidth;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
