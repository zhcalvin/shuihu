using System.Globalization;
using System.Text;
using Trailer.Edl;
using static Trailer.Media.Ffmpeg;

namespace Trailer.Render;

/// <summary>Rendered media per layer: one file per shot (take, still clip or card PNG), caption and label span.</summary>
public sealed record CutMedia(IReadOnlyList<string> Shots, IReadOnlyList<string> Captions, IReadOnlyList<string> Labels, string Music, string Sfx);

/// <summary>Output frame size and rate; <see cref="AppStore"/> selects the app-preview encoding.</summary>
public sealed record OutputFormat(int Width, int Height, double Fps, bool AppStore)
{
    public static OutputFormat Of(Cut cut) => new(cut.Width, cut.Height, cut.OutputFps, cut.Encoding == "appstore");
}

/// <summary>
/// The final ffmpeg command: every shot, label and caption is overlaid at its time on a black canvas
/// (so dissolves and text fades are just alpha fades), the game sound is mixed under the music, and the
/// result is encoded for upload (H.264 High, 1080p60, AAC 320k).
/// </summary>
public static class FilterGraph
{
    private const double CaptionFade = 0.25;
    private const double LabelFade = 0.2;
    private const double CaptionRise = 14;
    private const double SfxGain = 0.6;
    /// <summary>Brings the mix to about -14 LUFS, where Bilibili and most players sit.</summary>
    private const double MasterGainDb = -3.5;

    private sealed record Layer(int Input, string Fades, double Start, double Seconds, bool Rise);

    public static IReadOnlyList<string> Arguments(Timeline t, CutMedia media, string output) =>
        Arguments(t, media, output, new OutputFormat(1920, 1080, t.Fps, AppStore: false));

    public static IReadOnlyList<string> Arguments(Timeline t, CutMedia media, string output, OutputFormat format)
    {
        var args = new List<string> { "-y", "-hide_banner", "-loglevel", "error" };
        var layers = new List<Layer>();
        string fps = Fps(format.Fps);

        for (int i = 0; i < t.Shots.Count; i++)
        {
            var s = t.Shots[i];
            string path = media.Shots[i];
            if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                args.AddRange(Still(fps, s.SourceSeconds, path));
            else if (s.Shot.Take != null)
                args.AddRange(new[] { "-ss", F(s.Shot.In / t.Fps), "-t", F(s.SourceSeconds), "-i", path });
            else
                args.AddRange(new[] { "-t", F(s.SourceSeconds), "-i", path });
            string fade = s.FadeIn > 0 ? $",fade=t=in:st=0:d={F(s.FadeIn)}:alpha=1" : "";
            layers.Add(new Layer(layers.Count, fade, s.Start, s.SourceSeconds, Rise: false));
        }
        for (int i = 0; i < t.Labels.Count; i++)
        {
            var span = t.Labels[i];
            double d = span.End - span.Start;
            args.AddRange(Still(fps, d, media.Labels[i]));
            layers.Add(new Layer(layers.Count, Fades(d, LabelFade), span.Start, d, Rise: false));
        }
        for (int i = 0; i < t.Captions.Count; i++)
        {
            var c = t.Captions[i];
            args.AddRange(Still(fps, c.Seconds, media.Captions[i]));
            layers.Add(new Layer(layers.Count, Fades(c.Seconds, CaptionFade), c.Start, c.Seconds, Rise: true));
        }
        int music = layers.Count, sfx = layers.Count + 1;
        args.AddRange(new[] { "-i", media.Music, "-i", media.Sfx });

        args.AddRange(new[] { "-filter_complex", Graph(t, layers, fps, music, sfx, format), "-map", "[v]", "-map", "[a]" });
        args.AddRange(Encoding(format, fps));
        args.AddRange(new[] { "-movflags", "+faststart", "-t", F(t.Length), output });
        return args;
    }

    /// <summary>Bilibili upload: CRF 16, AAC 320k. App preview: H.264 High 4.0 at 11 Mbps (Apple: 10–12), stereo AAC 256k.</summary>
    private static string[] Encoding(OutputFormat format, string fps) => format.AppStore
        ? new[] { "-c:v", "libx264", "-preset", "slow", "-profile:v", "high", "-level:v", "4.0", "-b:v", "11M", "-maxrate", "12M",
            "-bufsize", "22M", "-pix_fmt", "yuv420p", "-r", fps, "-c:a", "aac", "-b:a", "256k", "-ar", "48000", "-ac", "2" }
        : new[] { "-c:v", "libx264", "-preset", "slow", "-crf", "16", "-profile:v", "high", "-pix_fmt", "yuv420p", "-r", fps,
            "-c:a", "aac", "-b:a", "320k", "-ar", "48000" };

    private static string Graph(Timeline t, IReadOnlyList<Layer> layers, string fps, int music, int sfx, OutputFormat format)
    {
        var g = new StringBuilder();
        string size = $"{format.Width}x{format.Height}";
        g.Append($"color=c=black:s={size}:r={fps}:d={F(t.Length)}[b0];");
        foreach (var l in layers)
            g.Append($"[{l.Input}:v]fps={fps},scale={format.Width}:{format.Height},format=rgba{l.Fades},setpts=PTS-STARTPTS+{F(l.Start)}/TB[l{l.Input}];");
        foreach (var l in layers)
        {
            string y = l.Rise ? $"'{F(CaptionRise)}*max(0,1-(t-{F(l.Start)})/0.5)'" : "0";
            g.Append($"[b{l.Input}][l{l.Input}]overlay=x=0:y={y}:eof_action=pass:repeatlast=0:" +
                     $"enable='between(t,{F(l.Start)},{F(l.Start + l.Seconds)})'[b{l.Input + 1}];");
        }
        g.Append($"[b{layers.Count}]fade=t=out:st={F(t.Length - 1.2)}:d=1.2,format=yuv420p[v];");
        g.Append($"[{music}:a]aresample=48000[mus];[{sfx}:a]aresample=48000,volume={F(SfxGain)}[fx];");
        g.Append($"[mus][fx]amix=inputs=2:normalize=0:duration=first,afade=t=out:st={F(t.Length - 1.5)}:d=1.5,volume={F(MasterGainDb)}dB,alimiter=limit=0.9[a]");
        return g.ToString();
    }

    private static string Fps(double fps) =>
        fps == Math.Floor(fps) ? ((int)fps).ToString(CultureInfo.InvariantCulture) : F(fps);

    private static string[] Still(string fps, double seconds, string png) =>
        new[] { "-loop", "1", "-framerate", fps, "-t", F(seconds), "-i", png };

    private static string Fades(double seconds, double fade)
    {
        double f = Math.Min(fade, seconds / 3);
        return $",fade=t=in:st=0:d={F(f)}:alpha=1,fade=t=out:st={F(seconds - f)}:d={F(f)}:alpha=1";
    }
}
