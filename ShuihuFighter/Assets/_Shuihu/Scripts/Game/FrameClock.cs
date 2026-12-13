using UnityEngine;

namespace Shuihu.Game
{
    /// <summary>
    /// Presentation time for the game (blends, flashes, sparks, HUD, camera, the simulation's pacing).
    /// Normally it is unscaled real time. While frames are being captured (Time.captureDeltaTime &gt; 0,
    /// e.g. recording a trailer) it advances exactly that much per rendered frame, so the footage plays
    /// at true speed however long each frame takes to write.
    /// </summary>
    public static class FrameClock
    {
        private static int _frame = -1;
        private static float _delta;
        /// <summary>How far capture time has drifted from real time (0 until frames are captured).</summary>
        private static float _offset;

        /// <summary>Seconds since the previous frame.</summary>
        public static float Delta
        {
            get
            {
                Advance();
                return _delta;
            }
        }

        /// <summary>A timestamp in seconds (real time, shifted while capturing); use differences only.</summary>
        public static float Now
        {
            get
            {
                Advance();
                return Time.unscaledTime + _offset;
            }
        }

        private static void Advance()
        {
            if (Time.frameCount == _frame) return;
            _frame = Time.frameCount;
            bool capturing = Time.captureDeltaTime > 0f;
            _delta = capturing ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            if (capturing) _offset += Time.captureDeltaTime - Time.unscaledDeltaTime;
        }
    }
}
