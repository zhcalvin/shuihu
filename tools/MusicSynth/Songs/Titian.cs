using MusicSynth.Score;
using static MusicSynth.Score.Pattern;
using static MusicSynth.Songs.Write;

namespace MusicSynth.Songs;

/// <summary>
/// 替天行道 (水泊梁山 fights): 152 BPM, 1 = C, 羽 mode. Opens with 急急风 锣鼓; a driving 琵琶 riff
/// in sixteenths under a 唢呐 hook, a 唢呐 / 笛子 call and answer, then a build of long 唢呐 tones
/// over 轮指 tremolo and a 锣鼓 crescendo back to the top.
/// </summary>
internal static class Titian
{
    // 琵琶 riffs, one bar each, on the bar's root.
    private const string RiffA = "6,__ 6,__ 3__ 6,__ 5__ 6,__ 3__ 6,__ 6,__ 6,__ 1'__ 6,__ 2'__ 1'__ 6__ 5__";
    private const string RiffC = "1__ 1__ 5__ 1__ 6__ 1__ 5__ 1__ 1__ 1__ 2__ 1__ 3__ 2__ 1__ 6,__";
    private const string RiffD = "2,__ 2,__ 6,__ 2,__ 1__ 2,__ 6,__ 2,__ 2,__ 2,__ 3__ 2,__ 5__ 3__ 2__ 1__";
    private const string RiffE = "3,__ 3,__ 6,__ 3,__ 2__ 3,__ 6,__ 3,__ 3,__ 3,__ 5,__ 3,__ 1__ 6,__ 5,__ 3,__";
    private const string RiffG = "5,__ 5,__ 2__ 5,__ 3__ 5,__ 2__ 5,__ 5,__ 5,__ 6,__ 5,__ 1__ 6,__ 5,__ 3,__";

    // Bass in driving eighths with an octave kick.
    private const string BassA = "6,,_ 6,,_ 6,_ 6,,_ 6,,_ 6,,_ 6,_ 6,,_";
    private const string BassC = "1,_ 1,_ 1_ 1,_ 1,_ 1,_ 1_ 1,_";
    private const string BassD = "2,_ 2,_ 2_ 2,_ 2,_ 2,_ 2_ 2,_";
    private const string BassE = "3,_ 3,_ 3_ 3,_ 3,_ 3,_ 3_ 3,_";
    private const string BassG = "5,,_ 5,,_ 5,_ 5,,_ 5,,_ 5,,_ 5,_ 5,,_";

    private const string HookA = "| /6' - 5'_ 6'_ 1''_ 6'_ | 5'_ 3'_ 5'_ 6'_ 3' - | 2'_ 3'_ 5'_ 3'_ 2'_ 1'_ 6_ 1'_ | 2' - 3' - " +
                                 @"| 6'! - 5'_ 6'_ 1''_ 2''_ | 3'' - 2''_ 1''_ 6'_ 5'_ | 6'_ 5'_ 3'_ 5'_ 6'. 1''_ | 6'\ - - 0 |";

    internal static readonly Section Intro = new("急急风", 2,
        Parts(
            (Voice.Bass, Bars("6,, - - -", "6,, - - -")),
            (Voice.Pipa, Bars("0 0 0 0", "6,% - - -"))),
        Drums(
            (Drum.Daluo, "X...X...X...X...|X...X...X.X.X..."),
            (Drum.Nao, "X...X...X...X...|X...X...X.X.X..."),
            (Drum.Tanggu, "xxxxxxxxxxxxxxxx|xxxxxxxxXXXXX..."),
            (Drum.Bangu, "x.x.x.x.x.x.x.x.|x.x.x.x.xxxxx...")));

    internal static Section A(string name, bool withDizi)
    {
        var parts = Parts(
            (Voice.Suona, HookA),
            (Voice.Pipa, Bars(RiffA, RiffA, RiffD, RiffE, RiffA, RiffC, RiffG, RiffA)),
            (Voice.Bass, Bars(BassA, BassA, BassD, BassE, BassA, BassC, BassG, BassA)));
        if (withDizi) parts[Voice.Dizi] = HookA.Replace("/", "").Replace("!", "");
        return new Section(name, 8, parts, Drums(
            (Drum.Tanggu, Bars(7, "X.x.X.x.X.x.X.xx") + "X.x.X.x.XxXxXXXX"),
            (Drum.Nao, "..x...x...x...x."),
            (Drum.Xiaoluo, "....X.......X..."),
            (Drum.Bangzi, "o.o.o.o.o.o.o.o."),
            (Drum.Daluo, "X..............." + Rest(3) + "X..............." + Rest(3))));
    }

    internal static readonly Section B = new("B", 8,
        Parts(
            (Voice.Suona, Bars("3' - 3'_ 5'_ 6'", "0 0 0 0", "2' - 2'_ 3'_ 5'", "0 0 0 0",
                "6' - 6'_ 1''_ 2''", "3''_ 2''_ 1''_ 6'_ 5' 6'", "3'_ 5'_ 6'_ 1''_ 6'_ 5'_ 3'_ 2'_", @"3'\ - - 0")),
            (Voice.Dizi, Bars("0 0 0 0", "6'_ 5'_ 3'_ 5'_ 6'_ 1''_ 6'_ 5'_", "0 0 0 0", "5'_ 3'_ 2'_ 3'_ 5'_ 6'_ 5'_ 3'_",
                "6' - 6'_ 1''_ 2''", "3''_ 2''_ 1''_ 6'_ 5' 6'", "3'_ 5'_ 6'_ 1''_ 6'_ 5'_ 3'_ 2'_", "3' - - 0")),
            (Voice.Pipa, Bars("3* 0_ 3*_ 3* 3*", "6,* 0_ 6,*_ 6,* 6,*", "2* 0_ 2*_ 2* 2*", "5,* 0_ 5,*_ 5,* 5,*",
                "6,* 0_ 6,*_ 6,* 6,*", "1* 0_ 1*_ 1* 1*", "6,* 0_ 6,*_ 6,* 6,*", "3* 0_ 3*_ 3* 0")),
            (Voice.Bass, Bars("3, - 3, -", "6,, - 6,, -", "2, - 2, -", "5,, - 5,, -",
                "6,, - 6,, -", "1, - 1, -", "6,, - 6,, -", "3, - 3, -"))),
        Drums(
            (Drum.Tanggu, "X...X...X...X.x."),
            (Drum.Nao, "..X...X...X...X."),
            (Drum.Bangu, Rest(1) + "x.x.x.x.xxxxxxxx" + Rest(1) + "x.x.x.x.xxxxxxxx" + Rest(4)),
            (Drum.Daluo, "X..............." + Rest(3) + "X..............." + Rest(3))));

    internal static readonly Section Build = new("C", 8,
        Parts(
            (Voice.Suona, Bars("6 - - -", "1' - - -", "2' - - -", "3' - 5' -", "6' - - -", "5' - - -", "3' - 2' -", "3' - - 0")),
            (Voice.Pipa, Bars("6,% - - -", "1% - - -", "2% - - -", "3% - 5% -", "6% - - -", "5% - - -", "3% - 2% -", "3* 3* 3* 0")),
            (Voice.Bass, Bars(BassA, BassC, BassD, BassE, BassA, BassG, BassE, "3,_ 3,_ 3_ 3,_ 3,_ 3,_ 0"))),
        Drums(
            (Drum.Tanggu, Bars(4, "X.x.X.x.X.x.X.x.") + Bars(2, "XxXxXxXxXxXxXxXx") + "X...X...X...X..." + "X...X...X......."),
            (Drum.Daluo, "X..............." + "X..............." + "X.......X......." + "X.......X......." +
                Bars(2, "X...X...X...X...") + "X...X...X...X..." + "X...X...X......."),
            (Drum.Nao, "X..............." + "X..............." + "X.......X......." + "X.......X......." +
                Bars(2, "X...X...X...X...") + "X...X...X...X..." + "X...X...X......."),
            (Drum.Bangu, Rest(6) + "x.x.x.x.x.x.x.x." + "x.x.x.x.x.......")));

    public static readonly Song Song = new("titian", "替天行道", 152, Pitch.Key("C4"),
        new[] { Intro, A("A", withDizi: false), B, A("A2", withDizi: true), Build }, Loop: true);
}
