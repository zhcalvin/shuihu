using MusicSynth.Render;
using MusicSynth.Songs;

namespace MusicSynth;

public static class Program
{
    public const int SampleRate = 44100;

    public static int Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : "music-out";
        Directory.CreateDirectory(outDir);
        foreach (var song in Soundtrack.All)
        {
            var problems = Score.SongValidator.Problems(song);
            if (problems.Count > 0)
            {
                foreach (var p in problems) Console.Error.WriteLine(p);
                return 1;
            }
            var audio = Renderer.Render(song, SampleRate);
            string path = Path.Combine(outDir, song.Id + ".wav");
            Dsp.Wav.Write(path, audio.Left, audio.Right, SampleRate);
            Console.WriteLine($"{song.Id}: {audio.Left.Length / (double)SampleRate:F2}s, peak {audio.Peak:F3}, rms {audio.RmsDb:F1} dB -> {path}");
        }
        return 0;
    }
}
