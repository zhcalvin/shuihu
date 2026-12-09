using Shuihu.Core.Input;

namespace Shuihu.Game.Input
{
    /// <summary>
    /// Merges keyboard, gamepad and touch into one Buttons value per simulation tick.
    /// Attack presses are latched between ticks so a tap shorter than 1/60 s is never lost
    /// (render frames and sim ticks don't line up 1:1 on 120 Hz ProMotion iPhones).
    /// </summary>
    public sealed class PlayerInputReader
    {
        private Buttons _latched;
        private Buttons _previousHeld;

        public TouchControls Touch { get; } = new TouchControls();

        /// <summary>Call once per rendered frame, before stepping the simulation.</summary>
        public void Poll()
        {
            Touch.Poll();
            var held = ReadHeld();
            _latched |= held & ~_previousHeld & Buttons.Attacks;
            _previousHeld = held;
        }

        /// <summary>Call once per simulation tick.</summary>
        public Buttons Consume()
        {
            var result = _previousHeld | _latched;
            _latched = Buttons.None;
            return result;
        }

        private Buttons ReadHeld()
        {
            var b = Buttons.None;
            if (PlatformInput.IsHeld(GameKey.Up)) b |= Buttons.Up;
            if (PlatformInput.IsHeld(GameKey.Down)) b |= Buttons.Down;
            if (PlatformInput.IsHeld(GameKey.Left)) b |= Buttons.Left;
            if (PlatformInput.IsHeld(GameKey.Right)) b |= Buttons.Right;
            if (PlatformInput.IsHeld(GameKey.Light)) b |= Buttons.Light;
            if (PlatformInput.IsHeld(GameKey.Heavy)) b |= Buttons.Heavy;
            if (PlatformInput.IsHeld(GameKey.Special)) b |= Buttons.Special;
            if (PlatformInput.IsHeld(GameKey.SuperShortcut)) b |= Buttons.Special | Buttons.Heavy;
            return b | PlatformInput.ReadGamepad() | Touch.Current;
        }
    }
}
