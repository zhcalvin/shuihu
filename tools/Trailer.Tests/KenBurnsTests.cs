using NUnit.Framework;
using Trailer.Media;

namespace Trailer.Tests;

public class KenBurnsTests
{
    private static readonly double[] From = { 0.5, 0.5, 1.0 };
    private static readonly double[] To = { 0.4, 0.6, 0.5 };

    [Test]
    public void Camera_EasesFromStartToEnd()
    {
        Assert.That(KenBurns.CameraAt(From, To, 0.0), Is.EqualTo(From));
        Assert.That(KenBurns.CameraAt(From, To, 1.0), Is.EqualTo(To));
        var mid = KenBurns.CameraAt(From, To, 0.5);
        Assert.That(mid[0], Is.EqualTo(0.45).Within(1e-9));
        Assert.That(KenBurns.CameraAt(From, To, 0.1)[2], Is.GreaterThan(0.95), "eases in slowly");
    }

    [Test]
    public void Window_IsCenteredAndKeepsTheOutputAspect()
    {
        var (x, y, w, h) = KenBurns.Window(new[] { 0.5, 0.5, 0.5 }, 3840, 2160, 1920, 1080);
        Assert.That((x, y, w, h), Is.EqualTo((960.0, 540.0, 1920.0, 1080.0)));
    }

    [Test]
    public void Window_StaysInsideTheImage()
    {
        var (x, y, w, h) = KenBurns.Window(new[] { 0.02, 0.98, 0.5 }, 3840, 2160, 1920, 1080);
        Assert.That(x, Is.EqualTo(0.0));
        Assert.That(y + h, Is.EqualTo(2160.0));
    }

    [Test]
    public void Sample_ResamplesAGradientLinearly()
    {
        // Source: red rises 0..255 left to right over 256 px; take the left half into 64 px.
        const int sw = 256, sh = 4;
        var src = new byte[sw * sh * 3];
        for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++) src[(y * sw + x) * 3] = (byte)x;
        var dst = new byte[64 * 2 * 3];
        KenBurns.Sample(src, sw, sh, dst, 64, 2, (0, 0, 128, 4));
        Assert.That(dst[0], Is.EqualTo(0).Within(2));
        Assert.That(dst[32 * 3], Is.EqualTo(64).Within(2));
        Assert.That(dst[63 * 3], Is.EqualTo(126).Within(2));
    }
}
