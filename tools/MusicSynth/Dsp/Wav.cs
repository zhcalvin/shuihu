using System.Text;

namespace MusicSynth.Dsp;

/// <summary>16-bit PCM stereo WAV writer.</summary>
public static class Wav
{
    public static void Write(string path, float[] left, float[] right, int sampleRate)
    {
        if (left.Length != right.Length) throw new ArgumentException("Channels differ in length");
        using var w = new BinaryWriter(File.Create(path));
        int dataBytes = left.Length * 4;
        w.Write(Encoding.ASCII.GetBytes("RIFF"));
        w.Write(36 + dataBytes);
        w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16);
        w.Write((short)1);
        w.Write((short)2);
        w.Write(sampleRate);
        w.Write(sampleRate * 4);
        w.Write((short)4);
        w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data"));
        w.Write(dataBytes);
        for (int i = 0; i < left.Length; i++)
        {
            w.Write(ToPcm(left[i]));
            w.Write(ToPcm(right[i]));
        }
    }

    private static short ToPcm(float x) => (short)Math.Round(Math.Clamp(x, -1f, 1f) * 32767f);
}
