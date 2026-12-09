using System.Collections.Generic;
using Shuihu.Core.Input;
using Shuihu.Game.Hud;
using UnityEngine;

namespace Shuihu.Game.Input
{
    /// <summary>
    /// On-screen controls: floating 8-way stick on the left, 轻/重/绝/怒 buttons on the right.
    /// 怒 sends 绝+重 together (super). Laid out inside Screen.safeArea for notched iPhones.
    /// </summary>
    public sealed class TouchControls
    {
        private sealed class TouchButton
        {
            public readonly string LabelKey;
            public readonly Buttons Output;
            public readonly Vector2 Offset; // in button radii from the safe area's bottom-right
            public bool Held;

            public TouchButton(string labelKey, Buttons output, Vector2 offset)
            {
                LabelKey = labelKey;
                Output = output;
                Offset = offset;
            }
        }

        private const float StickZoneWidth = 0.45f;   // fraction of screen width
        private const float StickRadiusRatio = 0.13f; // of safe-area height
        private const float ButtonRadiusRatio = 0.075f;
        private const float DeadZone = 0.28f;          // of stick radius

        private readonly List<TouchPoint> _touches = new List<TouchPoint>(10);
        private readonly TouchButton[] _buttons =
        {
            new TouchButton("touch.light", Buttons.Light, new Vector2(-4.3f, 1.45f)),
            new TouchButton("touch.heavy", Buttons.Heavy, new Vector2(-2.0f, 2.0f)),
            new TouchButton("touch.special", Buttons.Special, new Vector2(-4.0f, 3.85f)),
            new TouchButton("touch.super", Buttons.Special | Buttons.Heavy, new Vector2(-1.55f, 4.4f)),
        };

        private int _stickFinger = -1;
        private Vector2 _stickOrigin;
        private Vector2 _stickPos;

        public bool Visible { get; set; } = Application.isMobilePlatform;
        public bool SuperReady { get; set; }
        public Buttons Current { get; private set; }

        public void Poll()
        {
            if (!Visible)
            {
                Current = Buttons.None;
                _stickFinger = -1;
                return;
            }

            PlatformInput.ReadTouches(_touches, mouseAsTouch: !Application.isMobilePlatform);
            var safe = Screen.safeArea;
            float buttonRadius = safe.height * ButtonRadiusRatio;
            float stickRadius = safe.height * StickRadiusRatio;

            UpdateStickFinger(safe);
            foreach (var b in _buttons) b.Held = false;

            var result = Buttons.None;
            foreach (var t in _touches)
            {
                if (t.Id == _stickFinger)
                {
                    _stickPos = t.Position;
                    result |= StickDirection(t.Position - _stickOrigin, stickRadius);
                    continue;
                }
                foreach (var b in _buttons)
                {
                    if (Vector2.Distance(t.Position, ButtonCenter(b, safe, buttonRadius)) <= buttonRadius * 1.15f)
                    {
                        b.Held = true;
                        result |= b.Output;
                    }
                }
            }
            Current = result;
        }

        private void UpdateStickFinger(Rect safe)
        {
            bool stillDown = false;
            foreach (var t in _touches)
            {
                if (t.Id == _stickFinger) stillDown = true;
            }
            if (!stillDown) _stickFinger = -1;
            if (_stickFinger >= 0) return;

            foreach (var t in _touches)
            {
                bool inZone = t.Position.x < Screen.width * StickZoneWidth && t.Position.y < safe.yMax * 0.8f;
                if (t.Began && inZone)
                {
                    _stickFinger = t.Id;
                    _stickOrigin = t.Position;
                    _stickPos = t.Position;
                    return;
                }
            }
        }

        private static Buttons StickDirection(Vector2 delta, float radius)
        {
            if (delta.magnitude < radius * DeadZone) return Buttons.None;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg; // 0 = right, 90 = up
            int sector = Mathf.RoundToInt(angle / 45f);
            switch ((sector + 8) % 8)
            {
                case 0: return Buttons.Right;
                case 1: return Buttons.Right | Buttons.Up;
                case 2: return Buttons.Up;
                case 3: return Buttons.Left | Buttons.Up;
                case 4: return Buttons.Left;
                case 5: return Buttons.Left | Buttons.Down;
                case 6: return Buttons.Down;
                default: return Buttons.Right | Buttons.Down;
            }
        }

        private static Vector2 ButtonCenter(TouchButton b, Rect safe, float radius) =>
            new Vector2(safe.xMax + b.Offset.x * radius, safe.yMin + b.Offset.y * radius);

        /// <summary>Call from OnGUI.</summary>
        public void Draw()
        {
            if (!Visible) return;
            var safe = Screen.safeArea;
            float buttonRadius = safe.height * ButtonRadiusRatio;
            float stickRadius = safe.height * StickRadiusRatio;

            if (_stickFinger >= 0)
            {
                var origin = ToGui(_stickOrigin);
                GuiKit.Draw(Circle(origin, stickRadius), GuiKit.Ring, new Color(1f, 1f, 1f, 0.35f));
                var knobOffset = Vector2.ClampMagnitude(_stickPos - _stickOrigin, stickRadius);
                GuiKit.Draw(Circle(ToGui(_stickOrigin + knobOffset), stickRadius * 0.45f), GuiKit.Disc, new Color(1f, 1f, 1f, 0.45f));
            }
            else
            {
                var hint = ToGui(new Vector2(safe.xMin + stickRadius * 1.6f, safe.yMin + stickRadius * 1.5f));
                GuiKit.Draw(Circle(hint, stickRadius), GuiKit.Ring, new Color(1f, 1f, 1f, 0.12f));
            }

            foreach (var b in _buttons)
            {
                var center = ToGui(ButtonCenter(b, safe, buttonRadius));
                bool isSuper = b.Output == (Buttons.Special | Buttons.Heavy);
                var baseColor = isSuper
                    ? (SuperReady ? new Color(0.95f, 0.35f, 0.15f, 0.75f) : new Color(0.4f, 0.4f, 0.4f, 0.35f))
                    : new Color(0.1f, 0.1f, 0.1f, 0.45f);
                if (b.Held) baseColor = new Color(1f, 0.85f, 0.4f, 0.85f);
                var rect = Circle(center, buttonRadius);
                GuiKit.Draw(rect, GuiKit.Disc, baseColor);
                GuiKit.Draw(rect, GuiKit.Ring, new Color(1f, 1f, 1f, 0.6f));
                var refRect = new Rect(rect.x / GuiKit.Scale, rect.y / GuiKit.Scale, rect.width / GuiKit.Scale, rect.height / GuiKit.Scale);
                GuiKit.Text(refRect, Loc.T(b.LabelKey), 44, TextAnchor.MiddleCenter, Color.white);
            }
        }

        private static Vector2 ToGui(Vector2 screen) => new Vector2(screen.x, Screen.height - screen.y);

        private static Rect Circle(Vector2 center, float radius) =>
            new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
    }
}
