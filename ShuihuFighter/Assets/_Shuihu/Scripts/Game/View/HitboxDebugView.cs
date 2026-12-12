using System.Collections.Generic;
using Shuihu.Core;
using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Draws hurtboxes (green), pushboxes (yellow) and active hitboxes (red, missiles included) for tuning frame data.
    /// Toggle with F1 or the pause menu.
    /// </summary>
    public sealed class HitboxDebugView : MonoBehaviour
    {
        private static readonly Color HurtColor = new Color(0.2f, 1f, 0.3f, 0.9f);
        private static readonly Color PushColor = new Color(1f, 0.9f, 0.2f, 0.7f);
        private static readonly Color HitColor = new Color(1f, 0.15f, 0.1f, 1f);
        private const float Z = -0.7f;

        private readonly List<LineRenderer> _pool = new List<LineRenderer>();
        private Material _material;
        private int _used;

        public bool Visible { get; set; }

        public static HitboxDebugView Create(Transform parent)
        {
            var go = new GameObject("Hitbox Debug");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<HitboxDebugView>();
            view._material = MaterialFactory.Unlit(Color.white);
            return view;
        }

        public void Render(MatchState s)
        {
            _used = 0;
            if (Visible)
            {
                DrawFighter(s.P1);
                DrawFighter(s.P2);
                foreach (var b in s.Projectiles)
                {
                    DrawBox(ProjectileFlight.Hitbox(b, ProjectileFlight.SpecOf(b, s.P1, s.P2)), HitColor);
                }
            }
            for (int i = _used; i < _pool.Count; i++) _pool[i].enabled = false;
        }

        private void DrawFighter(FighterState f)
        {
            foreach (var b in FighterRules.Hurtboxes(f)) DrawBox(b, HurtColor);
            DrawBox(FighterRules.Pushbox(f), PushColor);
            foreach (var b in FighterRules.ActiveHitboxes(f)) DrawBox(b, HitColor);
        }

        private void DrawBox(Box b, Color c)
        {
            var lr = Next();
            lr.startColor = c;
            lr.endColor = c;
            float l = ViewUtil.Meters(b.Left), r = ViewUtil.Meters(b.Right);
            float bt = ViewUtil.Meters(b.Bottom), t = ViewUtil.Meters(b.Top);
            lr.SetPosition(0, new Vector3(l, bt, Z));
            lr.SetPosition(1, new Vector3(r, bt, Z));
            lr.SetPosition(2, new Vector3(r, t, Z));
            lr.SetPosition(3, new Vector3(l, t, Z));
        }

        private LineRenderer Next()
        {
            if (_used < _pool.Count)
            {
                var existing = _pool[_used++];
                existing.enabled = true;
                return existing;
            }
            var go = new GameObject("Box");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _material;
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = 4;
            lr.widthMultiplier = 0.018f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            _pool.Add(lr);
            _used++;
            return lr;
        }
    }
}
