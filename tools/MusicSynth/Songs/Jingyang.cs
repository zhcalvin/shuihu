using MusicSynth.Score;
using static MusicSynth.Score.Pattern;
using static MusicSynth.Songs.Write;

namespace MusicSynth.Songs;

/// <summary>
/// 景阳冈 (the ridge where 武松 meets the tiger): 132 BPM, 1 = G, 羽 mode on E. Low "tiger" drums and
/// a 梆子 clatter under a lonely 笛子; an 二胡 answers; the 唢呐 joins for the climax; a 锣鼓
/// crescendo with rising tremolo leads back to the top.
/// </summary>
internal static class Jingyang
{
    // 琵琶 ostinati in sixteenths on the bar's root (E, G, A, D).
    private const string RiffE = "6,,__ 6,,__ 3,__ 6,,__ 5,__ 6,,__ 3,__ 6,,__ 6,,__ 6,,__ 1,__ 6,,__ 2,__ 1,__ 6,__ 5,__";
    private const string RiffG = "1,__ 1,__ 5,__ 1,__ 6,__ 1,__ 5,__ 1,__ 1,__ 1,__ 2,__ 1,__ 3,__ 2,__ 1,__ 6,,__";
    private const string RiffA = "2,__ 2,__ 6,__ 2,__ 1__ 2,__ 6,__ 2,__ 2,__ 2,__ 3,__ 2,__ 5,__ 3,__ 2,__ 1,__";
    private const string RiffD = "5,,__ 5,,__ 2,__ 5,,__ 3,__ 5,,__ 2,__ 5,,__ 5,,__ 5,,__ 6,,__ 5,,__ 1,__ 6,,__ 5,,__ 3,,__";

    // The tiger's heartbeat: long-short, rest, hit.
    private const string BeatE = "6,,,. 6,,,_ 0 6,,,";
    private const string BeatG = "1,,. 1,,_ 0 1,,";
    private const string BeatA = "2,,. 2,,_ 0 2,,";
    private const string BeatD = "5,,,. 5,,,_ 0 5,,,";

    private const string Tune = "| 6' - - [1'']6'_ 5'_ | 3' - 5'_ 3'_ 2'_ 1'_ | 2' - 3'_ 2'_ 1'_ 6_ | 6\\ - - 0 " +
                                "| 3' - 5'_ 6'_ 1''_ 6'_ | 5' - 3'_ 5'_ 6'_ 5'_ | 3'_ 2'_ 1'_ 2'_ 3' 5' | 6' - - 0 |";

    /// <summary>The tune an octave down, where the 唢呐 is warm and huge.</summary>
    private const string TuneLow = "| /6 - - [1']6_ 5_ | 3 - 5_ 3_ 2_ 1_ | 2 - 3_ 2_ 1_ 6,_ | 6,\\ - - 0 " +
                                   "| 3! - 5_ 6_ 1'_ 6_ | 5 - 3_ 5_ 6_ 5_ | 3_ 2_ 1_ 2_ 3 5 | 6 - - 0 |";

    private static readonly Section Intro = new("引子", 2,
        Parts(
            (Voice.Bass, Bars("6,,, - - -", "6,,, - - -")),
            (Voice.Pipa, Bars("6,,% - - -", "6,,% - - -"))),
        Drums(
            (Drum.TangguLow, "X..X..X...X..X..|X..X..X...X.XXXX"),
            (Drum.Bangzi, "o.o.o.o.o.o.o.o."),
            (Drum.Daluo, "X..............." + Rest(1))));

    private static Section Theme(string name, bool climax)
    {
        var parts = Parts(
            (Voice.Dizi, Tune),
            (Voice.Pipa, Bars(RiffE, RiffG, RiffA, RiffE, RiffG, RiffD, RiffA, RiffE)),
            (Voice.Bass, Bars(BeatE, BeatG, BeatA, BeatE, BeatG, BeatD, BeatA, BeatE)));
        var drums = Drums(
            (Drum.TangguLow, "X..X..X...X..x.."),
            (Drum.Bangzi, "o.o.o.o.o.o.o.o."),
            (Drum.NaoMute, "....x.......x..."),
            (Drum.Daluo, "X..............." + Rest(3) + "X..............." + Rest(3)));
        if (climax)
        {
            parts[Voice.Suona] = TuneLow;
            drums[Drum.Tanggu] = "X.x.X.x.X.x.X.x.";
            drums[Drum.Nao] = "..x...x...x...x.";
            drums[Drum.Xiaoluo] = "....X.......X...";
            drums[Drum.Daluo] = Bars(4, "X..............." + Rest(1));
        }
        return new Section(name, 8, parts, drums);
    }

    private static readonly Section Answer = new("B", 8,
        Parts(
            (Voice.Erhu, Bars("6, - 5,_ 3,_ 5,_ 6,_", "/1 - 6,_ 5,_ 3,_ 2,_", "3, - 5,_ 6,_ 5,_ 3,_", "2, - - -",
                "3, - 5,_ 6,_ 1_ 2_", "3 - 2_ 1_ 6,_ 5,_", "6,_ 5,_ 3,_ 2,_ 3, 5,", "6, - - 0")),
            (Voice.Dizi, Bars("3' - - -", "5' - 3' -", "5' - - -", "6 - - -", "6' - - -", "5' - 3' -", "2' - 3' -", "6' - - 0")),
            (Voice.Pipa, Bars("6,,% - - -", "1,% - - -", "3,% - - -", "2,% - - -", "6,,% - - -", "1,% - - -", "2,% - - -", "6,,% - - 0")),
            (Voice.Bass, Bars("6,,, - 6,,, -", "1,, - 1,, -", "3,, - 3,, -", "2,, - 2,, -",
                "6,,, - 6,,, -", "1,, - 1,, -", "2,, - 2,, -", "6,,, - 6,,, -"))),
        Drums(
            (Drum.TangguLow, "X.......X..x...."),
            (Drum.Nao, "........X......."),
            (Drum.Bangzi, "o...o...o...o..."),
            (Drum.Daluo, "X..............." + Rest(7))));

    private static readonly Section Break = new("收", 4,
        Parts(
            (Voice.Erhu, Bars("6, - - -", "1 - - -", "2 - 3 -", "6 - - 0")),
            (Voice.Pipa, Bars("6,,% - - -", "1,% - - -", "2,% - 3,% -", "6,% - - 0")),
            (Voice.Bass, Bars("6,,, - - -", "1,, - - -", "2,, - 3,, -", "6,,, - - 0"))),
        Drums(
            (Drum.TangguLow, "X...X...X...X..." + "X...X...X...X..." + "X.X.X.X.X.X.X.X." + "XxXxXxXxXXX....."),
            (Drum.Daluo, "X..............." + Rest(1) + "X.......X......." + "X...X...X......."),
            (Drum.Nao, Rest(2) + "X.......X......." + "X...X...X......."),
            (Drum.Bangzi, Bars(2, "o.o.o.o.o.o.o.o.") + Rest(2))));

    public static readonly Song Song = new("jingyang", "景阳冈", 132, Pitch.Key("G4"),
        new[] { Intro, Theme("A", climax: false), Answer, Theme("A2", climax: true), Break }, Loop: true);
}
