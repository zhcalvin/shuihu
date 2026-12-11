namespace Shuihu.Core.Input
{
    /// <summary>
    /// Double-tap dashes (66 / 44): a fresh tap of pure forward/back, a neutral gap, and an
    /// earlier tap of the same direction within <see cref="Window"/> frames.
    /// </summary>
    public static class DashDetector
    {
        /// <summary>Max frames between the two taps.</summary>
        public const int Window = 12;

        /// <returns>+1 forward dash, -1 back dash, 0 none.</returns>
        public static int Detect(InputHistory history, int facing)
        {
            if (history == null) throw new System.ArgumentNullException(nameof(history));

            int now = Numpad.FromButtons(history.At(0), facing);
            if (now != 6 && now != 4) return 0;

            bool gap = false;
            for (int age = 1; age <= Window && age < history.Count; age++)
            {
                int dir = Numpad.FromButtons(history.At(age), facing);
                if (dir == 5)
                {
                    gap = true;
                    continue;
                }
                return dir == now && gap ? (now == 6 ? 1 : -1) : 0;
            }
            return 0;
        }
    }
}
