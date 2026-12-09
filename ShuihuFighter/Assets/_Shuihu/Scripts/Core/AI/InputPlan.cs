using System;
using System.Collections.Generic;
using Shuihu.Core.Input;

namespace Shuihu.Core.AI
{
    /// <summary>
    /// Tiny notation for scripted input sequences, one token per frame, relative to facing:
    /// "5L 5*3 2 3 6L" = jab, wait 3 frames, then quarter-circle-forward + light.
    /// Digits are numpad directions; letters L/H/S add 轻/重/绝; "*n" repeats the token.
    /// </summary>
    public static class InputPlan
    {
        public static IReadOnlyList<Buttons> Parse(string plan, int facing)
        {
            if (string.IsNullOrWhiteSpace(plan)) throw new FormatException("Empty input plan");
            var frames = new List<Buttons>();
            foreach (var token in plan.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                ParseToken(token, facing, frames);
            }
            return frames;
        }

        private static void ParseToken(string token, int facing, List<Buttons> frames)
        {
            int repeat = 1;
            string body = token;
            int star = token.IndexOf('*');
            if (star >= 0)
            {
                if (!int.TryParse(token.Substring(star + 1), out repeat) || repeat < 1 || repeat > 120)
                    throw new FormatException($"Bad repeat count in '{token}'");
                body = token.Substring(0, star);
            }

            if (body.Length == 0 || body[0] < '1' || body[0] > '9')
                throw new FormatException($"Token '{token}' must start with a numpad digit 1-9");

            var buttons = Numpad.ToButtons(body[0] - '0', facing);
            for (int i = 1; i < body.Length; i++)
            {
                switch (body[i])
                {
                    case 'L': buttons |= Buttons.Light; break;
                    case 'H': buttons |= Buttons.Heavy; break;
                    case 'S': buttons |= Buttons.Special; break;
                    default: throw new FormatException($"Unknown button '{body[i]}' in '{token}'");
                }
            }
            for (int i = 0; i < repeat; i++) frames.Add(buttons);
        }
    }
}
