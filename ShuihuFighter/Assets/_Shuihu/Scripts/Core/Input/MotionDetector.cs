namespace Shuihu.Core.Input
{
    /// <summary>The direction a command needs on the frame of its button press. One direction at most.</summary>
    public enum Motion
    {
        None,
        Forward,
        Back,
        Down,
    }

    /// <summary>
    /// Checks the direction held when a command's button was pressed. Diagonals count for both of
    /// their directions (↘ is forward and down), and None accepts any direction.
    /// </summary>
    public static class MotionDetector
    {
        public static bool Detect(InputHistory history, int facing, Motion motion, int pressAge)
        {
            int dirAtPress = Numpad.FromButtons(history.At(pressAge), facing);
            switch (motion)
            {
                case Motion.None: return true;
                case Motion.Forward: return Numpad.IsForward(dirAtPress);
                case Motion.Back: return Numpad.IsBack(dirAtPress);
                case Motion.Down: return Numpad.IsDown(dirAtPress);
                default: return false;
            }
        }
    }
}
