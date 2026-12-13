using System.Diagnostics;

namespace Trailer.Media;

/// <summary>
/// Turns a still into a shot: a slow eased camera move across the image (sampled with sub-pixel
/// precision so the motion is smooth), particles for weather, and a vignette.
/// </summary>
public static class KenBurns
{
    /// <summary>The camera [x, y, width] at progress t (0..1), eased in and out.</summary>
    public static double[] CameraAt(double[] from, double[] to, double t)
    {
        double k = Math.Clamp(t, 0, 1);
        k = k * k * (3 - 2 * k);
        return new[] { Lerp(from[0], to[0], k), Lerp(from[1], to[1], k), Lerp(from[2], to[2], k) };
    }

    private static double Lerp(double a, double b, double k) => a + (b - a) * k;

    /// <summary>The image rectangle the camera sees, in pixels, with the output's aspect and inside the image.</summary>
    public static (double X, double Y, double W, double H) Window(double[] camera, int imageW, int imageH, int outW, int outH)
    {
        double w = camera[2] * imageW, h = w * outH / outW;
        if (h > imageH)
        {
            h = imageH;
            w = h * outW / outH;
        }
        double x = Math.Clamp(camera[0] * imageW - w / 2, 0, imageW - w);
        double y = Math.Clamp(camera[1] * imageH - h / 2, 0, imageH - h);
        return (x, y, w, h);
    }

    /// <summary>Resamples the window of an RGB24 image into the output (2×2 bilinear taps per pixel).</summary>
    public static void Sample(byte[] src, int sw, int sh, byte[] dst, int dw, int dh, (double X, double Y, double W, double H) win)
    {
        double sx = win.W / dw, sy = win.H / dh;
        Parallel.For(0, dh, j =>
        {
            Span<double> acc = stackalloc double[3];
            for (int i = 0; i < dw; i++)
            {
                acc.Clear();
                for (int a = 0; a < 2; a++)
                {
                    for (int b = 0; b < 2; b++)
                    {
                        double x = win.X + (i + (a + 0.5) / 2) * sx - 0.5;
                        double y = win.Y + (j + (b + 0.5) / 2) * sy - 0.5;
                        Bilinear(src, sw, sh, x, y, acc);
                    }
                }
                int o = (j * dw + i) * 3;
                dst[o] = (byte)Math.Clamp(acc[0] / 4 + 0.5, 0, 255);
                dst[o + 1] = (byte)Math.Clamp(acc[1] / 4 + 0.5, 0, 255);
                dst[o + 2] = (byte)Math.Clamp(acc[2] / 4 + 0.5, 0, 255);
            }
        });
    }

    private static void Bilinear(byte[] src, int sw, int sh, double x, double y, Span<double> acc)
    {
        x = Math.Clamp(x, 0, sw - 1);
        y = Math.Clamp(y, 0, sh - 1);
        int x0 = (int)x, y0 = (int)y, x1 = Math.Min(x0 + 1, sw - 1), y1 = Math.Min(y0 + 1, sh - 1);
        double fx = x - x0, fy = y - y0;
        for (int c = 0; c < 3; c++)
        {
            double top = src[(y0 * sw + x0) * 3 + c] * (1 - fx) + src[(y0 * sw + x1) * 3 + c] * fx;
            double bottom = src[(y1 * sw + x0) * 3 + c] * (1 - fx) + src[(y1 * sw + x1) * 3 + c] * fx;
            acc[c] += top * (1 - fy) + bottom * fy;
        }
    }

    /// <summary>Renders the shot to an H.264 file.</summary>
    public static void Render(string image, double[] from, double[] to, string? fx, double seconds, double fps, int seed, string output, int w = 1920, int h = 1080)
    {
        var (src, sw, sh) = Ffmpeg.DecodeRgb(image);
        int frames = (int)Math.Round(seconds * fps);
        var vignette = Vignette(w, h);
        var frame = new byte[w * h * 3];
        using Process encoder = Ffmpeg.StartEncoder(output, w, h, fps);
        var stdin = encoder.StandardInput.BaseStream;
        for (int n = 0; n < frames; n++)
        {
            var camera = CameraAt(from, to, frames == 1 ? 0 : n / (double)(frames - 1));
            Sample(src, sw, sh, frame, w, h, Window(camera, sw, sh, w, h));
            if (fx != null) Particles.Draw(frame, w, h, Particles.At(fx, seed, n / fps, w, h));
            for (int p = 0; p < vignette.Length; p++)
            {
                frame[p * 3] = (byte)(frame[p * 3] * vignette[p]);
                frame[p * 3 + 1] = (byte)(frame[p * 3 + 1] * vignette[p]);
                frame[p * 3 + 2] = (byte)(frame[p * 3 + 2] * vignette[p]);
            }
            stdin.Write(frame, 0, frame.Length);
        }
        stdin.Close();
        encoder.WaitForExit();
        if (encoder.ExitCode != 0) throw new InvalidOperationException($"encoding {output} failed");
    }

    private static float[] Vignette(int w, int h)
    {
        var v = new float[w * h];
        double cx = w / 2.0, cy = h / 2.0, max = cx * cx + cy * cy;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double d = ((x - cx) * (x - cx) + (y - cy) * (y - cy)) / max;
                v[y * w + x] = (float)(1 - 0.38 * Math.Pow(d, 1.4));
            }
        return v;
    }
}
