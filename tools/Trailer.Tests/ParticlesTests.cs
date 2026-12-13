using NUnit.Framework;
using Trailer.Media;

namespace Trailer.Tests;

public class ParticlesTests
{
    [TestCase("snow")]
    [TestCase("mist")]
    [TestCase("embers")]
    [TestCase("leaves")]
    public void SameSeed_SameField(string fx) =>
        Assert.That(Particles.At(fx, 7, 1.0, 1920, 1080), Is.EqualTo(Particles.At(fx, 7, 1.0, 1920, 1080)));

    [Test]
    public void Snow_Falls_EmbersRise()
    {
        // y grows downwards; a few wrap around the frame edge in 0.1 s.
        double ShareMovingDown(string fx)
        {
            var a = Particles.At(fx, 1, 0.5, 1920, 1080);
            var b = Particles.At(fx, 1, 0.6, 1920, 1080);
            return a.Zip(b).Count(p => p.Second.Y > p.First.Y) / (double)a.Count;
        }
        Assert.That(ShareMovingDown("snow"), Is.GreaterThan(0.9));
        Assert.That(ShareMovingDown("embers"), Is.LessThan(0.1));
    }

    [Test]
    public void Particles_StayNearTheFrame()
    {
        foreach (var p in Particles.At("leaves", 3, 12.3, 1920, 1080))
        {
            Assert.That(p.X, Is.InRange(-200, 2120));
            Assert.That(p.Y, Is.InRange(-200, 1280));
            Assert.That(p.Alpha, Is.InRange(0, 1));
        }
    }

    [Test]
    public void UnknownEffect_Throws() =>
        Assert.Throws<ArgumentException>(() => Particles.At("rain", 1, 0, 100, 100));
}
