using System.Security.Cryptography;
using System.Text;
using Trailer.Audio;
using Trailer.Edl;
using Trailer.Media;
using Trailer.Render;

namespace Trailer;

/// <summary>
/// Renders the promo video described by an edit file (default tools/Trailer/trailer.json): stills,
/// cards, the rebuilt game sound, then the final cut. Rendered stills and cards are cached by content.
/// </summary>
public static class Program
{
    private const int SfxRate = 48000;

    public static int Main(string[] args)
    {
        string edl = args.Length > 0 ? args[0] : "tools/Trailer/trailer.json";
        var cut = EdlFile.Load(edl);
        var problems = EdlValidator.Problems(cut);
        if (problems.Count > 0)
        {
            foreach (var p in problems) Console.Error.WriteLine(p);
            return 1;
        }
        string repo = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(edl))!, "..", ".."));
        string resources = Path.Combine(repo, "ShuihuFighter", "Assets", "_Shuihu", "Resources");
        string font = Path.Combine(resources, "Fonts", "SourceHanSansCN-Bold.otf");
        string logo = Path.Combine(resources, "Branding", "logo.png");
        foreach (var version in cut.Versions()) Render(version, resources, font, logo);
        return 0;
    }

    /// <summary>Renders one version of the edit into <see cref="Cut.Out"/>/<see cref="Cut.File"/>.</summary>
    private static void Render(Cut cut, string resources, string font, string logo)
    {
        string cards = Dir(cut.Out, "cards"), stills = Dir(cut.Out, "stills");
        var timeline = Timeline.Of(cut);
        timeline = timeline with { Captions = timeline.Captions.Concat(CalloutCaptions(cut, timeline)).ToList() };

        var shots = timeline.Shots.Select((s, i) => ShotMedia(cut, s, i, cards, stills, font, logo)).ToList();
        var labels = timeline.Labels.Select(span => CachedCard(cards, "label_" + span.Label, Cards.LabelHtml(span.Label, font))).ToList();
        var captions = timeline.Captions.Select(c =>
            CachedCard(cards, "cap", Cards.CaptionHtml(c.Caption.Style, c.Caption.Text, c.Caption.Sub, font, logo))).ToList();
        string sfx = Path.Combine(cut.Out, Path.GetFileNameWithoutExtension(cut.File) + ".sfx.wav");
        WriteSfx(cut, timeline, Path.Combine(resources, "Audio"), sfx);

        if (cut.Cover != null) RenderCover(cut, cut.Cover, font, logo);

        string output = Path.Combine(cut.Out, cut.File);
        var format = OutputFormat.Of(cut);
        Console.WriteLine($"cutting {timeline.Shots.Count} shots, {captions.Count} captions, {timeline.Length:F2}s, " +
                          $"{format.Width}x{format.Height}@{format.Fps} -> {output}");
        Ffmpeg.Run(FilterGraph.Arguments(timeline, new CutMedia(shots, captions, labels, cut.Music, sfx), output, format));
        Console.WriteLine("done");
    }

    /// <summary>Input callouts for shots that ask for them (needs moves.json beside the takes).</summary>
    private static IReadOnlyList<TimedCaption> CalloutCaptions(Cut cut, Timeline t)
    {
        var shots = t.Shots.Where(s => s.Shot.Callouts != null).ToList();
        if (shots.Count == 0) return Array.Empty<TimedCaption>();
        var book = MoveBook.Load(Path.Combine(cut.Raw, "moves.json"));
        var list = new List<TimedCaption>();
        foreach (var s in shots)
        {
            var log = TakeLog.Read(Path.Combine(cut.Raw, s.Shot.Take + ".jsonl"));
            list.AddRange(Callouts.For(log, book, s.Shot.In, s.Seconds, s.Start, cut.Fps, s.Shot.Callouts!));
        }
        Console.WriteLine($"input callouts: {list.Count}");
        return list;
    }

    private static string ShotMedia(Cut cut, TimedShot s, int index, string cards, string stills, string font, string logo)
    {
        var shot = s.Shot;
        if (shot.Take != null)
        {
            string path = Path.Combine(cut.Raw, shot.Take + ".mp4");
            int frames = File.ReadLines(Path.ChangeExtension(path, ".jsonl")).Count();
            int need = shot.In + (int)Math.Ceiling(s.SourceSeconds * cut.Fps);
            if (need > frames) throw new InvalidOperationException($"shot {index + 1}: {shot.Take} has {frames} frames, needs {need}");
            return path;
        }
        if (shot.Card != null)
        {
            if (shot.Card != "title") throw new InvalidOperationException($"shot {index + 1}: unknown card '{shot.Card}'");
            return CachedCard(cards, "title", Cards.TitleHtml(font, logo, "替天行道 · 以武会友", "国风 2.5D 格斗游戏"));
        }
        string image = cut.Images[shot.Still!];
        string key = Hash($"{image}|{string.Join(",", shot.Move!.From)}|{string.Join(",", shot.Move.To)}|{shot.Fx}|{s.SourceSeconds}|{index}");
        string clip = Path.Combine(stills, $"{shot.Still}_{key}.mp4");
        if (!File.Exists(clip))
        {
            Console.WriteLine($"still {shot.Still}: {s.SourceSeconds:F2}s {shot.Fx}");
            string tmp = clip + ".tmp.mp4";
            KenBurns.Render(image, shot.Move.From, shot.Move.To, shot.Fx, s.SourceSeconds, cut.Fps, index + 1, tmp);
            File.Move(tmp, clip);
        }
        return clip;
    }

    private static void RenderCover(Cut cut, Cover cover, string font, string logo)
    {
        string frame = Path.Combine(cut.Out, "cards", $"cover_frame_{cover.Take}_{cover.Frame}.png");
        Ffmpeg.Run(new[] { "-y", "-v", "error", "-i", Path.Combine(cut.Raw, cover.Take + ".mp4"),
            "-vf", $"select=eq(n\\,{cover.Frame})", "-frames:v", "1", frame });
        string png = CachedCard(Path.Combine(cut.Out, "cards"), "cover", Cards.CoverHtml(font, logo, frame, cover.Headline, cover.Url, cover.Note));
        File.Copy(png, Path.Combine(cut.Out, "cover.png"), overwrite: true);
        Console.WriteLine("cover -> " + Path.Combine(cut.Out, "cover.png"));
    }

    private static string CachedCard(string dir, string prefix, string html)
    {
        string png = Path.Combine(dir, $"{prefix}_{Hash(html)}.png");
        if (!File.Exists(png)) Cards.Render(html, png);
        return png;
    }

    private static void WriteSfx(Cut cut, Timeline t, string audioDir, string path)
    {
        var placements = new List<Placement>();
        foreach (var s in t.Shots.Where(s => s.Shot.Take != null))
        {
            var log = TakeLog.Read(Path.Combine(cut.Raw, s.Shot.Take + ".jsonl"));
            placements.AddRange(SfxTrack.Place(log, s.Shot.In, s.Seconds, s.Start, cut.Fps));
        }
        var track = SfxTrack.Mix(placements, LoadBank(cut, audioDir), t.Length, SfxRate, seed: 108);
        WriteWav(path, track, SfxRate);
        Console.WriteLine($"game sound: {placements.Count} sounds");
    }

    private static Dictionary<string, float[][]> LoadBank(Cut cut, string audioDir)
    {
        var bank = new Dictionary<string, float[][]>();
        foreach (var wav in Directory.GetFiles(Path.Combine(cut.Raw, "sfx"), "*.wav"))
            bank["synth:" + Path.GetFileNameWithoutExtension(wav)] = new[] { Ffmpeg.DecodeMono(wav, SfxRate) };
        foreach (var folder in Directory.GetDirectories(audioDir))
        {
            var clips = Directory.GetFiles(folder, "*.ogg").Order().Select(f => Ffmpeg.DecodeMono(f, SfxRate)).ToArray();
            bank["rec:" + Path.GetFileName(folder)] = clips;
        }
        return bank;
    }

    private static void WriteWav(string path, float[] mono, int rate)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = mono.Length * 4;
        w.Write(Encoding.ASCII.GetBytes("RIFF"));
        w.Write(36 + bytes);
        w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16);
        w.Write((short)1);
        w.Write((short)2);
        w.Write(rate);
        w.Write(rate * 4);
        w.Write((short)4);
        w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data"));
        w.Write(bytes);
        foreach (var x in mono)
        {
            short s = (short)Math.Clamp(Math.Round(x * 32767.0), -32768, 32767);
            w.Write(s);
            w.Write(s);
        }
    }

    private static string Dir(string root, string name)
    {
        string dir = Path.Combine(root, name);
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string Hash(string s) => Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(s)))[..10].ToLowerInvariant();
}
