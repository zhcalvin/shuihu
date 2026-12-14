using MusicSynth.Render;
using MusicSynth.Songs;

namespace MusicSynth;

public static class Program
{
    public const int SampleRate = 44100;

    /// <summary>
    /// Renders the game's soundtrack to WAVs in the given folder, or with <c>--trailer &lt;folder&gt;</c>
    /// the promo video's cue (trailer.wav), the App Store previews' cue (appstore-preview.wav) and their
    /// section timings (*.cues.json).
    /// </summary>
    public static int Main(string[] args)
    {
        bool trailer = args.Length > 0 && args[0] == "--trailer";
        string outDir = trailer ? (args.Length > 1 ? args[1] : "trailer-out") : args.Length > 0 ? args[0] : "music-out";
        Directory.CreateDirectory(outDir);
        var songs = trailer ? new[] { Trailer.Song, Trailer.Preview } : Soundtrack.All;
        if (trailer)
        {
            foreach (var cue in songs) File.WriteAllText(Path.Combine(outDir, cue.Id + ".cues.json"), Trailer.CuesJson(cue));
        }
        foreach (var song in songs)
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
