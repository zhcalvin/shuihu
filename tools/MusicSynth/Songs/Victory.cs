using MusicSynth.Score;
using static MusicSynth.Songs.Write;

namespace MusicSynth.Songs;

/// <summary>凯旋 (a win): a short 唢呐 fanfare over 锣鼓, ending on a big 仓.</summary>
internal static class Victory
{
    private const string Fanfare = "| 5_ 5_ 6_ 1'_ 2' 3'_ 2'_ | 1' - 6_ 1'_ 2'_ 3'_ | /1'' - - - |";

    private static readonly Section Fanfares = new("凯旋", 3,
        Parts(
            (Voice.Suona, Fanfare),
            (Voice.Dizi, Fanfare.Replace("/", "")),
            (Voice.Pipa, Bars("1* 0 5,* 0", "6,* 0 5,* 0", "1'% - - -")),
            (Voice.Bass, Bars("1, - 5,, -", "6,, - 5,, -", "1, - - -"))),
        Drums(
            (Drum.Bangu, "x.x.x.x.........|................|................"),
            (Drum.Daluo, "X...X...X.......|X.......X.......|X..............."),
            (Drum.Nao, "X...X...X.......|X...X...X...X...|X..............."),
            (Drum.Tanggu, "X...X...X.xxxxxx|X.x.X.x.XxXxXXXX|X..............."),
            (Drum.Xiaoluo, "..........X.X...|................|................")));

    public static readonly Song Song = new("victory", "凯旋", 120, Pitch.Key("D4"), new[] { Fanfares }, Loop: false);
}
