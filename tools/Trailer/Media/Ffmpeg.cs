using System.Diagnostics;
using System.Globalization;

namespace Trailer.Media;

/// <summary>ffmpeg / ffprobe from Homebrew or PATH.</summary>
public static class Ffmpeg
{
    public static string Bin(string name)
    {
        string brew = "/opt/homebrew/bin/" + name;
        return File.Exists(brew) ? brew : name;
    }

    public static string F(double x) => x.ToString("F6", CultureInfo.InvariantCulture);

    /// <summary>Runs ffmpeg and throws with its error output on failure.</summary>
    public static void Run(IReadOnlyList<string> args)
    {
        var psi = new ProcessStartInfo(Bin("ffmpeg")) { RedirectStandardError = true, UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("could not start ffmpeg");
        string err = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"ffmpeg failed ({p.ExitCode}): {err}");
    }

    /// <summary>Width and height of an image or video.</summary>
    public static (int W, int H) Size(string path)
    {
        string text = Output(Bin("ffprobe"), "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height", "-of", "csv=p=0", path);
        var parts = text.Trim().Split(',');
        return (int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture));
    }

    /// <summary>Decodes an image to packed RGB24.</summary>
    public static (byte[] Rgb, int W, int H) DecodeRgb(string path)
    {
        var (w, h) = Size(path);
        var bytes = OutputBytes(Bin("ffmpeg"), "-v", "error", "-i", path, "-frames:v", "1", "-f", "rawvideo", "-pix_fmt", "rgb24", "-");
        if (bytes.Length != w * h * 3) throw new InvalidDataException($"{path}: decoded {bytes.Length} bytes, expected {w * h * 3}");
        return (bytes, w, h);
    }

    /// <summary>Decodes audio to mono float samples at <paramref name="rate"/>.</summary>
    public static float[] DecodeMono(string path, int rate)
    {
        var bytes = OutputBytes(Bin("ffmpeg"), "-v", "error", "-i", path, "-ac", "1", "-ar", rate.ToString(CultureInfo.InvariantCulture), "-f", "f32le", "-");
        var samples = new float[bytes.Length / 4];
        Buffer.BlockCopy(bytes, 0, samples, 0, samples.Length * 4);
        return samples;
    }

    /// <summary>Starts an H.264 encoder reading raw RGB24 frames on stdin.</summary>
    public static Process StartEncoder(string output, int w, int h, double fps)
    {
        var psi = new ProcessStartInfo(Bin("ffmpeg")) { RedirectStandardInput = true, UseShellExecute = false };
        foreach (var a in new[] { "-y", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", $"{w}x{h}",
                     "-r", F(fps), "-i", "-", "-c:v", "libx264", "-preset", "medium", "-crf", "12", "-pix_fmt", "yuv420p", output })
            psi.ArgumentList.Add(a);
        return Process.Start(psi) ?? throw new InvalidOperationException("could not start ffmpeg");
    }

    private static string Output(string bin, params string[] args) => System.Text.Encoding.UTF8.GetString(OutputBytes(bin, args));

    private static byte[] OutputBytes(string bin, params string[] args)
    {
        var psi = new ProcessStartInfo(bin) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("could not start " + bin);
        var errTask = p.StandardError.ReadToEndAsync();
        using var ms = new MemoryStream();
        p.StandardOutput.BaseStream.CopyTo(ms);
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"{Path.GetFileName(bin)} failed on {args[^1]}: {errTask.Result}");
        return ms.ToArray();
    }
}
