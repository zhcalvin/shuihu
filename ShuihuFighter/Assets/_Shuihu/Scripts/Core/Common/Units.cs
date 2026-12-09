namespace Shuihu.Core
{
    /// <summary>
    /// Integer world units. The simulation never uses floating point, so it is bit-for-bit
    /// deterministic on every device (a hard requirement for rollback netcode and replays).
    /// 1 cm = 100 units; one sim tick = 1/60 s.
    /// </summary>
    public static class Units
    {
        public const int PerCm = 100;
        public const int PerMeter = PerCm * 100;
        public const int FramesPerSecond = 60;

        public static int Cm(int centimeters) => centimeters * PerCm;
    }
}
