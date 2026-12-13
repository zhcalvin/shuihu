using System.Text.Json;

namespace Trailer.Audio;

/// <summary>A sound on the video's timeline.</summary>
public sealed record Placement(double Seconds, Play Play);

/// <summary>Rebuilds the game's sound for the edit from the fight events logged with each take.</summary>
public static class SfxTrack
{
    /// <summary>The events inside a shot (take frames [inFrame, inFrame + seconds·fps)), placed from <paramref name="start"/>.</summary>
    public static IReadOnlyList<Placement> Place(IEnumerable<(int Frame, FightEvent Event)> events, int inFrame, double seconds, double start, double fps)
    {
        int end = inFrame + (int)Math.Round(seconds * fps);
        return events
            .Where(e => e.Frame >= inFrame && e.Frame < end)
            .SelectMany(e => SfxMap.For(e.Event).Select(p => new Placement(start + (e.Frame - inFrame) / fps, p)))
            .ToList();
    }

    /// <summary>
    /// Mixes the placements to a mono track. The bank holds "synth:&lt;Sfx&gt;" clips and "rec:&lt;folder&gt;"
    /// variations at <paramref name="rate"/>. Like the game, recordings are used only when every layer has some.
    /// </summary>
    public static float[] Mix(IReadOnlyList<Placement> placements, IReadOnlyDictionary<string, float[][]> bank,
        double lengthSeconds, int rate, int seed, double? pitchOverride = null)
    {
        var track = new float[(int)Math.Round(lengthSeconds * rate)];
        var rng = new Random(seed);
        foreach (var p in placements)
        {
            double pitch = pitchOverride ?? 1 + (rng.NextDouble() * 2 - 1) * p.Play.PitchJitter;
            int at = (int)Math.Round(p.Seconds * rate);
            var layers = SfxMap.Layers(p.Play.Sound);
            bool recorded = layers.Recorded.Count > 0 && layers.Recorded.All(l => bank.TryGetValue("rec:" + l.Folder, out var v) && v.Length > 0);
            double synth = recorded ? layers.Synth : 1;
            if (recorded)
            {
                foreach (var (folder, volume) in layers.Recorded)
                {
                    var set = bank["rec:" + folder];
                    Add(track, set[rng.Next(set.Length)], at, p.Play.Volume * volume, pitch);
                }
            }
            if (synth > 0 && bank.TryGetValue("synth:" + p.Play.Sound, out var clips) && clips.Length > 0)
                Add(track, clips[0], at, p.Play.Volume * synth, pitch);
        }
        return track;
    }

    private static void Add(float[] track, float[] clip, int at, double volume, double pitch)
    {
        int n = (int)(clip.Length / pitch);
        for (int k = 0; k < n && at + k < track.Length; k++)
        {
            if (at + k < 0) continue;
            double pos = k * pitch;
            int i = (int)pos;
            double frac = pos - i;
            double s = i + 1 < clip.Length ? clip[i] * (1 - frac) + clip[i + 1] * frac : clip[i];
            track[at + k] += (float)(s * volume);
        }
    }
}

/// <summary>Reads a take's JSONL log (one line per captured frame) into its fight events.</summary>
public static class TakeLog
{
    public static IReadOnlyList<(int Frame, FightEvent Event)> Parse(IEnumerable<string> lines)
    {
        var events = new List<(int, FightEvent)>();
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            int frame = root.GetProperty("f").GetInt32();
            if (!root.TryGetProperty("ev", out var ev)) continue;
            foreach (var e in ev.EnumerateArray())
            {
                events.Add((frame, new FightEvent(
                    e.GetProperty("t").GetString()!,
                    e.GetProperty("p").GetInt32(),
                    e.GetProperty("s").GetString()!,
                    e.GetProperty("c").GetBoolean(),
                    e.TryGetProperty("m", out var m) ? m.GetString() ?? "" : "")));
            }
        }
        return events;
    }

    public static IReadOnlyList<(int Frame, FightEvent Event)> Read(string path) => Parse(File.ReadLines(path));
}
