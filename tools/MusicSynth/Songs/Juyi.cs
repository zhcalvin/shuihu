using MusicSynth.Score;
using static MusicSynth.Score.Pattern;
using static MusicSynth.Songs.Write;

namespace MusicSynth.Songs;

/// <summary>
/// 聚义 (title and menus): broad and heroic, 92 BPM, 1 = D, 徵 mode. A 锣鼓 opening, then a 唢呐
/// tune over 琵琶 扫弦 and a plucked bass; the second half climbs high with 笛子 doubling.
/// </summary>
internal static class Juyi
{
    private static readonly Section Intro = new("锣鼓", 2,
        Parts(
            (Voice.Bass, Bars("1, - - -", "1, - - 5,,")),
            (Voice.Pipa, Bars("0 0 0 0", "5% - - 5*_ 6*_"))),
        Drums(
            (Drum.Daluo, "X.......X.......|X.......X...X..."),
            (Drum.Nao, "X...x...X...x...|X...x...X.x.X..."),
            (Drum.Tanggu, "X..x..x.X..x..x.|X.x.X.x.XxXxXXXX"),
            (Drum.Bangu, "....x.......x.x.|x.x.x.x.xxxxxxxx"),
            (Drum.Xiaoluo, "..x...x...x...x.|..x...x.........")));

    private static readonly Section A = new("A", 8,
        Parts(
            (Voice.Suona, Bars("/5. 6_ 1' 2'", "3' - 2'_ 3'_ 2'_ 1'_", "6 - 5_ 6_ 1'_ 2'_", @"5\ - - -",
                "/1'. 2'_ 3' 5'", "6'_ 5'_ 3'_ 2'_ 3' -", "2'_ 3'_ 2'_ 1'_ 6 1'", "2' - - 0")),
            (Voice.Pipa, Bars("1* 0_ 1*_ 1* 1*_ 0_", "6,* 0_ 6,*_ 6,* 6,*_ 0_", "2* 0_ 2*_ 2* 2*_ 0_", "5,* 0_ 5,*_ 5,% -",
                "1* 0_ 1*_ 1* 1*_ 0_", "6,* 0_ 6,*_ 6,* 6,*_ 0_", "5,* 0_ 5,*_ 5,* 5,*_ 0_", "5,* 0_ 5,*_ 5,% -")),
            (Voice.Bass, Bars("1, - 5,, -", "6,, - 3, -", "2, - 6,, -", "5,, - - 5,,",
                "1, - 5,, -", "6,, - 3, -", "5,, - 2, -", "5,, - 5,, -"))),
        Drums(
            (Drum.Tanggu, Bars(7, "X.....x.x.......") + "X.....x.X.x.XxXx"),
            (Drum.Xiaoluo, "....X.......X..."),
            (Drum.Bangzi, "..o...o...o...o."),
            (Drum.Daluo, "X..............." + Rest(3) + "X..............." + Rest(3)),
            (Drum.Nao, "X..............." + Rest(3) + "X..............." + Rest(2) + "........X...X.X.")));

    private static readonly Section B = new("B", 8,
        Parts(
            (Voice.Suona, Bars("5' - 6'_ 5'_ 3'_ 5'_", "6' - 1''_ 6'_ 5'_ 3'_", "2'_ 3'_ 5'_ 6'_ 5'_ 3'_ 2'_ 1'_", @"2'\ - - 0",
                "/5. 6_ 1' 2'", "3'_ 5'_ 3'_ 2'_ 1' 6", "5_ 6_ 1'_ 2'_ 3'_ 2'_ 1'_ 6_", "1' - - 0")),
            (Voice.Dizi, Bars("5' - 6'_ 5'_ 3'_ 5'_", "6' - 1''_ 6'_ 5'_ 3'_", "2'_ 3'_ 5'_ 6'_ 5'_ 3'_ 2'_ 1'_", "2' - - 0",
                "1'' - - -", "6' - - -", "5' - 6' -", "1'' - - 0")),
            (Voice.Pipa, Bars("1* 1*_ 1*_ 1*_ 1*_ 1*", "6,* 6,*_ 6,*_ 6,*_ 6,*_ 6,*", "2* 2*_ 2*_ 2*_ 2*_ 2*", "5,% - - 0",
                "1* 1*_ 1*_ 1*_ 1*_ 1*", "6,* 6,*_ 6,*_ 6,*_ 6,*_ 6,*", "5,* 5,*_ 5,*_ 5,*_ 5,*_ 5,*", "1* - - 0")),
            (Voice.Bass, Bars("1, - 5,, 1,", "6,, - 3, 6,,", "2, - 6,, 2,", "5,, - - 0",
                "1, - 5,, 1,", "6,, - 3, 6,,", "5,, - 2, 5,,", "1, - - 0"))),
        Drums(
            (Drum.Tanggu, Bars(3, "X...x.X.X...x.x.") + "X...X...X......." + Bars(3, "X...x.X.X...x.x.") + "X...X...X......."),
            (Drum.Xiaoluo, Bars(7, "....X.......X...") + "....X..........."),
            (Drum.Bangzi, Bars(7, "o.o.o.o.o.o.o.o.") + "o.o.o.o.o......."),
            (Drum.Nao, Bars(3, "....x.......x...") + "X...X...X......." + Bars(3, "....x.......x...") + "X...X...X......."),
            (Drum.Daluo, "X..............." + Rest(2) + "........X......." + "X..............." + Rest(2) + "X..............."),
            (Drum.Bangu, Rest(7) + "............x.x.")));

    public static readonly Song Song = new("juyi", "聚义", 92, Pitch.Key("D4"), new[] { Intro, A, B }, Loop: true);
}
