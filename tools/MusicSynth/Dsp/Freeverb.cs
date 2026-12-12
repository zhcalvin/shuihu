namespace MusicSynth.Dsp;

/// <summary>Jezar's Freeverb (8 combs + 4 allpasses per channel), mono in, stereo out.</summary>
public sealed class Freeverb
{
    private static readonly int[] CombTunings = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
    private static readonly int[] AllpassTunings = { 556, 441, 341, 225 };
    private const int StereoSpread = 23;
    private const double FixedGain = 0.015;

    private readonly Comb[] _combsL, _combsR;
    private readonly Allpass[] _allL, _allR;
    private readonly int _preDelay;

    public Freeverb(int sr, double room, double damp, double preDelaySeconds = 0.02)
    {
        double scale = sr / 44100.0;
        double feedback = 0.28 + 0.7 * room;
        _combsL = CombTunings.Select(t => new Comb((int)(t * scale), feedback, damp)).ToArray();
        _combsR = CombTunings.Select(t => new Comb((int)((t + StereoSpread) * scale), feedback, damp)).ToArray();
        _allL = AllpassTunings.Select(t => new Allpass((int)(t * scale))).ToArray();
        _allR = AllpassTunings.Select(t => new Allpass((int)((t + StereoSpread) * scale))).ToArray();
        _preDelay = (int)(preDelaySeconds * sr);
    }

    public (float[] Left, float[] Right) Process(float[] input)
    {
        var left = new float[input.Length];
        var right = new float[input.Length];
        for (int i = 0; i < input.Length; i++)
        {
            double x = (i >= _preDelay ? input[i - _preDelay] : 0) * FixedGain;
            double l = 0, r = 0;
            foreach (var c in _combsL) l += c.Process(x);
            foreach (var c in _combsR) r += c.Process(x);
            foreach (var a in _allL) l = a.Process(l);
            foreach (var a in _allR) r = a.Process(r);
            left[i] = (float)l;
            right[i] = (float)r;
        }
        return (left, right);
    }

    private sealed class Comb
    {
        private readonly double[] _buf;
        private readonly double _feedback, _damp;
        private double _store;
        private int _i;

        public Comb(int size, double feedback, double damp)
        {
            _buf = new double[size];
            _feedback = feedback;
            _damp = damp;
        }

        public double Process(double x)
        {
            double y = _buf[_i];
            _store = y * (1 - _damp) + _store * _damp;
            _buf[_i] = x + _store * _feedback;
            if (++_i >= _buf.Length) _i = 0;
            return y;
        }
    }

    private sealed class Allpass
    {
        private readonly double[] _buf;
        private int _i;

        public Allpass(int size) => _buf = new double[size];

        public double Process(double x)
        {
            double b = _buf[_i];
            _buf[_i] = x + b * 0.5;
            if (++_i >= _buf.Length) _i = 0;
            return b - x;
        }
    }
}
