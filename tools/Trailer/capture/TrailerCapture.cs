// Records trailer footage in the Unity Editor (not part of the game build; run with the Unity CLI):
// 1080p60 frames piped to ffmpeg, frame-locked through Time.captureDeltaTime (see FrameClock), and a
// per-frame JSONL log of the fight (state + events) used to pick highlights and rebuild the hit sounds.
// The game's synthesized sounds are dumped to <outDir>/sfx; the editor's speakers are muted meanwhile.
//   unity command script run --file ../tools/Trailer/capture/TrailerCapture.cs --entry TrailerCapture.SetResolution
//   unity command editor.playmode start
//   unity command script run --file ../tools/Trailer/capture/TrailerCapture.cs --entry TrailerCapture.Start --args '["<outDir>", "all"]'
// Plans: "probe" (3 s), "menus" (title + character select), "fights" (six CPU-vs-CPU matches), "all",
// "guide" (select + move list + two fights), "store" (App Store media: menus, move list, three fights).
// StartAt also sets the resolution and language, can skip the video, and saves chosen frames as PNGs:
//   ... --entry TrailerCapture.StartAt --args '["<outDir>", "store", 2752, 2064, "zh", false, "select:150;s1_wusong_likui_jy:2400"]'

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Shuihu.Core.Data;
using Shuihu.Core.Modes;
using Shuihu.Core.Sim;
using Shuihu.Game;
using Shuihu.Game.Flow;
using Shuihu.Game.Hud;
using UnityEngine;
using Object = UnityEngine.Object;

public static class TrailerCapture
{
    private const int Fps = 60;
    private static int W = 1920, H = 1080;
    /// <summary>Frames saved as PNG per take (StartAt); a take with stills and no video ends after its last still.</summary>
    private static Dictionary<string, SortedSet<int>> _stills = new();
    private static bool _video = true;
    private static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private sealed record Fight(string Name, string P1, string P2, string Stage, int Level, string Cam, int MaxSeconds);

    private static readonly Fight[] Fights =
    {
        new("f1_wusong_linchong_jy", CharacterIds.WuSong, CharacterIds.LinChong, StageIds.Jingyang, 7, "push", 80),
        new("f2_luzhishen_likui_ls", CharacterIds.LuZhishen, CharacterIds.LiKui, StageIds.Liangshan, 7, "orbit", 80),
        new("f3_husanniang_yanqing_jy", CharacterIds.HuSanniang, CharacterIds.YanQing, StageIds.Jingyang, 7, "orbitL", 80),
        new("f4_linchong_husanniang_ls", CharacterIds.LinChong, CharacterIds.HuSanniang, StageIds.Liangshan, 7, "push", 80),
        new("f5_likui_wusong_jy", CharacterIds.LiKui, CharacterIds.WuSong, StageIds.Jingyang, 7, "orbit", 80),
        new("f6_yanqing_luzhishen_ls", CharacterIds.YanQing, CharacterIds.LuZhishen, StageIds.Liangshan, 7, "orbitL", 80),
    };

    /// <summary>Fights recorded after the move guide was added (the HUD shows the super command when 1P has rage).</summary>
    private static readonly Fight[] GuideFights =
    {
        new("g1_wusong_luzhishen_jy", CharacterIds.WuSong, CharacterIds.LuZhishen, StageIds.Jingyang, 7, null, 70),
        new("g2_husanniang_likui_ls", CharacterIds.HuSanniang, CharacterIds.LiKui, StageIds.Liangshan, 7, null, 70),
    };

    /// <summary>App Store fights (one seed each, so a take replays identically at any resolution).</summary>
    private static readonly Fight[] StoreFights =
    {
        new("s1_wusong_likui_jy", CharacterIds.WuSong, CharacterIds.LiKui, StageIds.Jingyang, 7, null, 60),
        new("s2_linchong_husanniang_ls", CharacterIds.LinChong, CharacterIds.HuSanniang, StageIds.Liangshan, 7, null, 60),
        new("s3_luzhishen_yanqing_ls", CharacterIds.LuZhishen, CharacterIds.YanQing, StageIds.Liangshan, 7, null, 60),
    };

    public static string SetResolution()
    {
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)W, (uint)H, $"Capture {W}x{H}");
        UnityEditor.PlayModeWindow.GetRenderingResolution(out uint w, out uint h);
        return $"{w}x{h}";
    }

    /// <summary>plan: "probe" (3 s of the title), "menus" (title + select), "fights", or "all".</summary>
    public static string Start(string outDir, string plan)
    {
        var director = Object.FindAnyObjectByType<GameDirector>();
        if (director == null) return "no GameDirector (enter Play mode first)";
        Directory.CreateDirectory(outDir);
        Application.runInBackground = true;
        director.StartCoroutine(Run(director, outDir, plan));
        return "started " + plan;
    }

    /// <summary>
    /// Start at a given resolution and language ("zh" / "zht" / "en"). <paramref name="stills"/> lists the
    /// frames to save as PNG ("take:frame,frame;take:frame"); without <paramref name="video"/> only those are kept.
    /// </summary>
    public static string StartAt(string outDir, string plan, int w, int h, string lang, bool video, string stills)
    {
        W = w;
        H = h;
        _video = video;
        _stills = ParseStills(stills);
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, $"Capture {w}x{h}");
        var langProp = typeof(Loc).GetProperty(nameof(Loc.Current));
        langProp.SetValue(null, lang switch { "en" => Lang.En, "zht" => Lang.Hant, _ => Lang.Hans });
        return Start(outDir, plan);
    }

    private static Dictionary<string, SortedSet<int>> ParseStills(string spec)
    {
        var map = new Dictionary<string, SortedSet<int>>();
        foreach (var part in (spec ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split(':');
            if (kv.Length != 2) throw new ArgumentException($"bad still spec '{part}' (want take:frame,frame)");
            var set = map.TryGetValue(kv[0].Trim(), out var s) ? s : map[kv[0].Trim()] = new SortedSet<int>();
            foreach (var f in kv[1].Split(',', StringSplitOptions.RemoveEmptyEntries)) set.Add(int.Parse(f.Trim()));
        }
        return map;
    }

    private static IEnumerator Run(GameDirector director, string outDir, string plan)
    {
        var fight = director.GetComponent<FightController>();
        bool wasMuted = UnityEditor.EditorUtility.audioMasterMute;
        UnityEditor.EditorUtility.audioMasterMute = true; // the speakers stay quiet; sound is rebuilt from the event log
        DumpSynthClips(fight, outDir);
        Status(outDir, "running", plan);
        IEnumerator body = plan switch
        {
            "probe" => Take(outDir, "probe", fight, 180, null, null),
            "menus" => Menus(director, fight, outDir),
            "fights" => FightTakes(director, fight, outDir, Fights),
            "guide" => Guide(director, fight, outDir),
            "store" => Store(director, fight, outDir),
            _ => All(director, fight, outDir),
        };
        string result = "done";
        while (true)
        {
            object current;
            try
            {
                if (!body.MoveNext()) break;
                current = body.Current;
            }
            catch (Exception e)
            {
                result = "error: " + e;
                break;
            }
            yield return current;
        }
        Time.captureDeltaTime = 0f;
        UnityEditor.EditorUtility.audioMasterMute = wasMuted;
        Shuihu.Game.Input.TouchUi.Enabled = Shuihu.Game.Input.TouchUi.Default;
        Status(outDir, result, plan);
    }

    private static IEnumerator All(GameDirector d, FightController f, string outDir)
    {
        yield return Menus(d, f, outDir);
        yield return FightTakes(d, f, outDir, Fights);
    }

    // ---- Menus ---------------------------------------------------------------------------------

    private static IEnumerator Menus(GameDirector d, FightController f, string outDir)
    {
        Call(d, "ToTitle");
        yield return null;
        yield return Take(outDir, "title", f, 9 * Fps, null, null);

        var script = new Dictionary<int, Action>
        {
            [20] = () => Call(d, "ChooseTitle", Enum.Parse(d.GetType().GetNestedType("TitleItem", Any), "Versus")),
            [70] = () => Move(d, 1, 0),
            [100] = () => Move(d, 1, 0),
            [130] = () => Move(d, 1, 0),
            [165] = () => Move(d, -1, 0),
            [195] = () => Move(d, -1, 0),
            [225] = () => Move(d, -1, 0),
            [265] = () => Confirm(d),
            [305] = () => Move(d, 1, 0),
            [335] = () => Move(d, 1, 0),
            [365] = () => Move(d, -1, 0),
            [395] = () => Move(d, -1, 0),
            [435] = () => Confirm(d),
            [500] = () => Call(d, "NudgeStage", 1),
            [580] = () => Confirm(d),
        };
        yield return Take(outDir, "select", f, 640, script, null);
    }

    /// <summary>The move guide: select screen (re-recorded), the move list with combos, and two fights.</summary>
    private static IEnumerator Guide(GameDirector d, FightController f, string outDir)
    {
        yield return Menus(d, f, outDir);
        Call(d, "StartFight", FightSetup.Training(CharacterIds.WuSong, CharacterIds.LiKui, StageIds.Jingyang));
        yield return null;
        f.P1IsCpu = true;
        Call(f, "Apply", Enum.Parse(typeof(Shuihu.Game.Hud.HudAction), "MoveList"));
        yield return Take(outDir, "guide_movelist", f, 6 * Fps, null, null);
        Call(f, "Apply", Enum.Parse(typeof(Shuihu.Game.Hud.HudAction), "MoveList"));
        yield return FightTakes(d, f, outDir, GuideFights);
    }

    /// <summary>App Store media: title, select (with the move guide), the move list, three fights.</summary>
    private static IEnumerator Store(GameDirector d, FightController f, string outDir)
    {
        yield return null; // let a new rendering resolution take effect
        yield return null;
        // Look like the iOS game: on-screen controls, no keyboard hints.
        Shuihu.Game.Input.TouchUi.Enabled = true;
        ((Shuihu.Game.Input.PlayerInputReader)Get(f, "_input")).Touch.Visible = true;
        Set(d, "_attractRound", 0);
        Set(f, "_seed", 1u);
        yield return Menus(d, f, outDir);
        Set(f, "_seed", 50u);
        Call(d, "StartFight", FightSetup.Training(CharacterIds.WuSong, CharacterIds.LiKui, StageIds.Jingyang));
        yield return null;
        f.P1IsCpu = true;
        Call(f, "Apply", Enum.Parse(typeof(HudAction), "MoveList"));
        yield return Take(outDir, "movelist", f, 4 * Fps, null, null);
        Call(f, "Apply", Enum.Parse(typeof(HudAction), "MoveList"));
        uint seed = 100;
        foreach (var fi in StoreFights)
        {
            Set(f, "_seed", seed);
            seed += 10;
            yield return FightTakes(d, f, outDir, new[] { fi });
        }
    }

    private static void Move(GameDirector d, int dx, int dy)
    {
        var select = (CharacterSelect)Get(d, "_select");
        Call(d, "ApplySelect", (select.Move(dx, dy), SelectOutcome.None));
    }

    private static void Confirm(GameDirector d) => Call(d, "ApplySelect", ((CharacterSelect)Get(d, "_select")).Confirm());

    // ---- Fights --------------------------------------------------------------------------------

    private static IEnumerator FightTakes(GameDirector d, FightController f, string outDir, IEnumerable<Fight> fights)
    {
        foreach (var fi in fights)
        {
            var setup = new FightSetup(GameMode.Versus, fi.P1, fi.P2, fi.Level,
                MatchConfig.Default with { IntroFrames = 150 }, P1IsCpu: true, Stage: fi.Stage);
            Call(d, "StartFight", setup);
            yield return null;
            yield return Take(outDir, fi.Name, f, fi.MaxSeconds * Fps, null, fi.Cam);
        }
    }

    // ---- One take ------------------------------------------------------------------------------

    private static IEnumerator Take(string outDir, string name, FightController fight, int maxFrames,
        Dictionary<int, Action> script, string cam)
    {
        Time.captureDeltaTime = 1f / Fps;
        yield return new WaitForEndOfFrame();
        Process ff = null;
        Stream stdin = null;
        var log = new StreamWriter(Path.Combine(outDir, name + ".jsonl"));
        int overFrames = 0, lastSimFrame = -1;
        _stills.TryGetValue(name, out var stills);
        if (!_video && stills == null) maxFrames = 0; // nothing wanted from this take
        else if (!_video) maxFrames = Math.Min(maxFrames, stills.Max + 1);
        try
        {
            for (int frame = 0; frame < maxFrames; frame++)
            {
                if (script != null && script.TryGetValue(frame, out var act)) act();
                yield return null; // after Update: the rig has placed the camera
                if (cam != null) Cinematic(fight, cam, frame);
                yield return new WaitForEndOfFrame();
                bool still = stills != null && stills.Contains(frame);
                if (_video || still)
                {
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    if (tex.width != W || tex.height != H)
                        throw new InvalidOperationException($"game view is {tex.width}x{tex.height}, want {W}x{H}");
                    if (still) SaveStill(outDir, name, frame, tex);
                    if (_video)
                    {
                        if (ff == null)
                        {
                            ff = StartFfmpeg(Path.Combine(outDir, name + ".mp4"), tex.format == TextureFormat.RGB24 ? "rgb24" : "rgba");
                            stdin = ff.StandardInput.BaseStream;
                        }
                        var px = tex.GetRawTextureData<byte>();
                        stdin.Write(px.ToArray(), 0, px.Length);
                    }
                    Object.Destroy(tex);
                }
                var s = fight.State;
                log.WriteLine(Line(frame, s, s.Frame != lastSimFrame));
                lastSimFrame = s.Frame;
                if (script == null && s.Phase == MatchPhase.MatchOver && ++overFrames > 85) break;
                if (frame % 300 == 0) Status(outDir, $"{name} frame {frame}", "running");
            }
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            stdin?.Close();
            ff?.WaitForExit();
            log.Dispose();
        }
    }

    /// <summary>Saves an opaque PNG (App Store screenshots must not have an alpha channel).</summary>
    private static void SaveStill(string outDir, string take, int frame, Texture2D tex)
    {
        var dir = Path.Combine(outDir, "stills");
        Directory.CreateDirectory(dir);
        var rgb = new Texture2D(tex.width, tex.height, TextureFormat.RGB24, false);
        rgb.SetPixels32(tex.GetPixels32());
        rgb.Apply();
        File.WriteAllBytes(Path.Combine(dir, $"{take}_{frame:D5}.png"), rgb.EncodeToPNG());
        Object.Destroy(rgb);
    }

    /// <summary>Writes the game's synthesized sound effects (built at startup) as 44.1 kHz mono WAVs.</summary>
    private static void DumpSynthClips(FightController fight, string outDir)
    {
        var dir = Path.Combine(outDir, "sfx");
        Directory.CreateDirectory(dir);
        var sfx = Get(fight, "_sfx");
        var clips = (System.Collections.IDictionary)Get(sfx, "_clips");
        foreach (System.Collections.DictionaryEntry e in clips)
        {
            var clip = (AudioClip)e.Value;
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            WriteWav(Path.Combine(dir, e.Key + ".wav"), data, clip.frequency, clip.channels);
        }
    }

    private static void WriteWav(string path, float[] data, int rate, int channels)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = data.Length * 2;
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2);
        w.Write((short)(channels * 2)); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (var x in data) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(x * 32767f), -32768, 32767));
    }

    /// <summary>Intro camera moves: eases from a custom pose into the fight rig's pose over the intro.</summary>
    private static void Cinematic(FightController fight, string cam, int frame)
    {
        const int Frames = 170;
        if (frame >= Frames) return;
        var t = Camera.main.transform;
        float k = Mathf.SmoothStep(0f, 1f, frame / (float)Frames);
        var pivot = new Vector3(t.position.x, 1.12f, 0f);
        Vector3 rigPos = t.position;
        Vector3 from;
        if (cam == "push")
            from = pivot + (rigPos - pivot) * 2.1f + Vector3.up * 1.6f;
        else
        {
            float yaw = cam == "orbitL" ? -42f : 42f;
            from = pivot + Quaternion.Euler(0f, yaw, 0f) * (rigPos - pivot) * 0.62f + Vector3.down * 0.55f;
        }
        var pos = Vector3.Lerp(from, rigPos, k);
        t.position = pos;
        t.LookAt(pivot);
    }

    private static string Line(int frame, MatchState s, bool newTick)
    {
        var sb = new StringBuilder();
        sb.Append("{\"f\":").Append(frame).Append(",\"sim\":").Append(s.Frame)
          .Append(",\"phase\":\"").Append(s.Phase).Append("\",\"pf\":").Append(s.PhaseFrame)
          .Append(",\"round\":").Append(s.Round).Append(",\"hitstop\":").Append(s.Hitstop)
          .Append(",\"freeze\":").Append(s.SuperFreeze).Append(",\"winner\":").Append(s.Winner);
        Fighter(sb, "p1", s.P1);
        Fighter(sb, "p2", s.P2);
        sb.Append(",\"ev\":[");
        if (newTick)
        {
            for (int i = 0; i < s.Events.Count; i++)
            {
                var e = s.Events[i];
                if (i > 0) sb.Append(',');
                sb.Append("{\"t\":\"").Append(e.Type).Append("\",\"p\":").Append(e.Player)
                  .Append(",\"s\":\"").Append(e.Strength).Append("\",\"c\":").Append(e.Counter ? "true" : "false")
                  .Append(",\"d\":").Append(e.Damage).Append(",\"n\":").Append(e.Combo)
                  .Append(",\"m\":\"").Append(e.MoveId ?? "").Append("\"}");
            }
        }
        return sb.Append("]}").ToString();
    }

    private static void Fighter(StringBuilder sb, string key, FighterState p)
    {
        sb.Append(",\"").Append(key).Append("\":{\"id\":\"").Append(p.CharacterId)
          .Append("\",\"hp\":").Append(p.Health).Append(",\"meter\":").Append(p.Meter)
          .Append(",\"act\":\"").Append(p.Action).Append("\",\"move\":\"").Append(p.MoveId ?? "")
          .Append("\",\"combo\":").Append(p.ComboHits).Append(",\"x\":").Append(p.X)
          .Append(",\"air\":").Append(p.Airborne ? "true" : "false").Append('}');
    }

    private static Process StartFfmpeg(string path, string pixFmt)
    {
        var psi = new ProcessStartInfo("/opt/homebrew/bin/ffmpeg",
            $"-y -nostats -loglevel error -f rawvideo -pix_fmt {pixFmt} -s {W}x{H} -r {Fps} -i - " +
            $"-vf vflip -c:v libx264 -preset veryfast -crf 12 -pix_fmt yuv420p \"{path}\"")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
        };
        return Process.Start(psi);
    }

    private static void Status(string outDir, string state, string plan) =>
        File.WriteAllText(Path.Combine(outDir, "status.txt"), $"{DateTime.Now:HH:mm:ss} {plan}: {state}\n");

    private static object Get(object o, string field) => o.GetType().GetField(field, Any).GetValue(o);

    private static void Set(object o, string field, object value) =>
        (o.GetType().GetField(field, Any) ?? throw new MissingFieldException(o.GetType().Name, field)).SetValue(o, value);

    private static object Call(object o, string method, params object[] args)
    {
        var m = o.GetType().GetMethod(method, Any) ?? throw new MissingMethodException(o.GetType().Name, method);
        return m.Invoke(o, args);
    }
}

namespace System.Runtime.CompilerServices { internal static class IsExternalInit { } }
