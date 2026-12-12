using MusicSynth.Instruments;
using MusicSynth.Score;

namespace MusicSynth.Render;

public sealed record RenderedAudio(float[] Left, float[] Right)
{
    public double Peak => Math.Max(Left.Max(Math.Abs), Right.Max(Math.Abs));

    public double RmsDb
    {
        get
        {
            double s = 0;
            for (int i = 0; i < Left.Length; i++) s += Left[i] * (double)Left[i] + Right[i] * (double)Right[i];
            return 10 * Math.Log10(s / Math.Max(1, 2 * Left.Length));
        }
    }
}

/// <summary>
/// Turns a <see cref="Song"/> into stereo audio. A loop is played twice and the second pass kept,
/// so the reverb and ringing gongs of the end carry over into the start and the seam is seamless.
/// </summary>
public static class Renderer
{
    private const double OneShotFadeSeconds = 0.6;

    private static readonly Dictionary<Voice, StemSpec> VoiceMix = new()
    {
        [Voice.Suona] = new(-18, 0.0, 0.22, Array.Empty<(double, double, double)>()),
        [Voice.Dizi] = new(-20, 0.2, 0.30, Array.Empty<(double, double, double)>()),
        [Voice.Erhu] = new(-19, -0.2, 0.25, Array.Empty<(double, double, double)>()),
        [Voice.Pipa] = new(-22, -0.35, 0.16, Plucked.Pipa.Body),
        [Voice.Bass] = new(-18, 0.0, 0.04, Plucked.Bass.Body),
    };

    private static readonly Dictionary<Drum, StemSpec> DrumMix = new()
    {
        [Drum.Tanggu] = new(-19, 0.05, 0.12, Array.Empty<(double, double, double)>()),
        [Drum.TangguLow] = new(-18, 0.0, 0.10, Array.Empty<(double, double, double)>()),
        [Drum.Bangu] = new(-27, 0.2, 0.08, Array.Empty<(double, double, double)>()),
        [Drum.Daluo] = new(-23, -0.2, 0.20, Array.Empty<(double, double, double)>()),
        [Drum.Xiaoluo] = new(-26, 0.3, 0.18, Array.Empty<(double, double, double)>()),
        [Drum.Nao] = new(-29, 0.25, 0.14, Array.Empty<(double, double, double)>()),
        [Drum.NaoMute] = new(-30, 0.25, 0.08, Array.Empty<(double, double, double)>()),
        [Drum.Bangzi] = new(-29, -0.3, 0.10, Array.Empty<(double, double, double)>()),
    };

    public static RenderedAudio Render(Song song, int sr)
    {
        int seed = StableHash(song.Id);
        int passes = song.Loop ? 2 : 1;
        int loopSamples = (int)Math.Round(song.LengthSeconds * sr);
        int keep = song.Loop ? loopSamples : (int)Math.Round((song.LengthSeconds + song.TailSeconds) * sr);
        int start = song.Loop ? loopSamples : 0;
        int length = start + keep + sr / 2;

        var (voices, drums) = Schedule(song, passes, seed);
        var stems = new List<Stem>();
        foreach (var (voice, notes) in voices)
        {
            var buffer = new float[length];
            if (voice == Voice.Pipa) Plucked.Render(buffer, sr, Plucked.Pipa, notes, seed + 1, song.KeyHz);
            else if (voice == Voice.Bass) Plucked.Render(buffer, sr, Plucked.Bass, notes, seed + 2, song.KeyHz);
            else Winds.Render(buffer, sr, voice == Voice.Suona ? Winds.Suona : voice == Voice.Dizi ? Winds.Dizi : Winds.Erhu, notes, seed + 3 + (int)voice);
            stems.Add(new Stem(voice.ToString(), buffer, VoiceMix[voice]));
        }
        var rng = new Random(seed + 100);
        foreach (var (drum, hits) in drums)
        {
            var buffer = new float[length];
            foreach (var (time, velocity) in hits) Percussion.Hit(buffer, sr, drum, time, velocity, rng);
            stems.Add(new Stem(drum.ToString(), buffer, DrumMix[drum]));
        }

        var (left, right) = Mixer.Mix(stems, sr, length);
        var outL = left.AsSpan(start, keep).ToArray();
        var outR = right.AsSpan(start, keep).ToArray();
        if (!song.Loop) FadeOut(outL, outR, (int)(OneShotFadeSeconds * sr));
        return new RenderedAudio(outL, outR);
    }

    /// <summary>Every voice's notes and every drum's hits in seconds, humanized a little.</summary>
    private static (Dictionary<Voice, List<VoiceNote>> Voices, Dictionary<Drum, List<(double, double)>> Drums) Schedule(Song song, int passes, int seed)
    {
        var rng = new Random(seed);
        var voices = new Dictionary<Voice, List<VoiceNote>>();
        var drums = new Dictionary<Drum, List<(double, double)>>();
        double beat = song.BeatSeconds;
        for (int pass = 0; pass < passes; pass++)
        {
            double sectionStart = pass * song.LengthSeconds;
            foreach (var section in song.Sections)
            {
                int beats = section.Bars * song.BeatsPerBar;
                foreach (var (voice, text) in section.Parts)
                {
                    var list = voices.TryGetValue(voice, out var l) ? l : voices[voice] = new List<VoiceNote>();
                    foreach (var n in Jianpu.Parse(text, song.BeatsPerBar).Notes)
                    {
                        if (n.Rest) continue;
                        double? grace = n.Grace.HasValue ? Pitch.Hz(song.KeyHz, n.Grace.Value) : null;
                        double velocity = 0.78 + 0.08 * rng.NextDouble();
                        list.Add(new VoiceNote(sectionStart + n.Beat * beat, n.Beats * beat, Pitch.Hz(song.KeyHz, n.Semitone), n.Marks, grace, velocity));
                    }
                }
                foreach (var (drum, grid) in section.Drums)
                {
                    var list = drums.TryGetValue(drum, out var l) ? l : drums[drum] = new List<(double, double)>();
                    foreach (var hit in Pattern.Parse(grid, beats))
                    {
                        // Only ever late: a loop's first downbeat must not start before the seam.
                        double jitter = rng.NextDouble() * 0.006;
                        list.Add((sectionStart + hit.Beat * beat + jitter, hit.Velocity * (0.92 + 0.08 * rng.NextDouble())));
                    }
                }
                sectionStart += beats * beat;
            }
        }
        return (voices, drums);
    }

    private static void FadeOut(float[] left, float[] right, int samples)
    {
        int n = Math.Min(samples, left.Length);
        for (int i = 0; i < n; i++)
        {
            float g = (float)i / n;
            left[left.Length - 1 - i] *= g;
            right[right.Length - 1 - i] *= g;
        }
    }

    /// <summary>FNV-1a: the same seed on every machine and run (string.GetHashCode is randomized).</summary>
    private static int StableHash(string s)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (char c in s) h = (h ^ c) * 16777619;
            return (int)(h & 0x7fffffff);
        }
    }
}
