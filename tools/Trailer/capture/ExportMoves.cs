// Exports every hero's move names and commands (as the game shows them) for the trailer's input callouts.
//   unity command script run --file ../tools/Trailer/capture/ExportMoves.cs --entry ExportMoves.Run --args '["<raw dir>/moves.json"]'
// Run in Play mode so the game's text (Loc) is loaded in the player's language.
using System.IO;
using System.Text;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Game.Hud;

public static class ExportMoves
{
    private static readonly string[] Roster =
    {
        CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen,
        CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing,
    };

    public static string Run(string path)
    {
        var sb = new StringBuilder("{\n");
        int count = 0;
        foreach (var id in Roster)
        {
            var def = CharacterRegistry.Get(id);
            foreach (var c in MoveList.For(def))
            {
                string arrows = MotionInputs.Arrows(c.Motion);
                string input = (c.IsFollowUp || arrows.Length == 0 ? "" : arrows + "+") + MoveNotation.Button(c.Combo);
                if (count++ > 0) sb.Append(",\n");
                sb.Append("  \"").Append(c.MoveId).Append("\": { \"name\": \"").Append(Json(Loc.T(c.MoveId)))
                  .Append("\", \"input\": \"").Append(Json(input)).Append("\", \"kind\": \"").Append(def.Move(c.MoveId).Kind).Append("\" }");
            }
        }
        File.WriteAllText(path, sb.Append("\n}\n").ToString());
        return $"{count} moves -> {path}";
    }

    private static string Json(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
