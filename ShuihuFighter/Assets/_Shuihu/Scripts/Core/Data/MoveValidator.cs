using System.Collections.Generic;

namespace Shuihu.Core.Data
{
    /// <summary>Catches frame-data authoring mistakes before they become in-game bugs.</summary>
    public static class MoveValidator
    {
        public static IReadOnlyList<string> Validate(CharacterDef def)
        {
            var errors = new List<string>();
            if (def.MaxHealth <= 0) errors.Add("MaxHealth must be positive");
            if (def.Gravity <= 0) errors.Add("Gravity must be positive");
            if (def.JumpSquatFrames < 1) errors.Add("JumpSquatFrames must be >= 1");

            foreach (var kv in def.Moves)
            {
                if (kv.Key != kv.Value.Id) errors.Add($"Move key '{kv.Key}' != id '{kv.Value.Id}'");
                ValidateMove(kv.Value, errors);
            }

            foreach (var c in def.Commands)
            {
                if (c.MoveId == null || !def.Moves.ContainsKey(c.MoveId))
                {
                    errors.Add($"Command references unknown move '{c.MoveId}'");
                }
                else if ((c.Context == CommandContext.Air) != (def.Moves[c.MoveId].Posture == Posture.Airborne))
                {
                    errors.Add($"{c.MoveId}: command context does not match move posture");
                }
                if (c.IsFollowUp && !def.Moves.ContainsKey(c.After))
                {
                    errors.Add($"{c.MoveId}: follow-up of unknown move '{c.After}'");
                }
            }
            return errors;
        }

        private static void ValidateMove(MoveData m, List<string> errors)
        {
            string p = m.Id + ": ";
            if (m.TotalFrames < 1) errors.Add(p + "TotalFrames must be >= 1");
            if (m.Hits.Count == 0 && m.Projectile == null) errors.Add(p + "needs a hit window or a projectile");
            if (m.CatchesAirborne && !m.IsThrow) errors.Add(p + "only throws catch airborne opponents");
            if (m.Projectile != null) ValidateProjectile(m, errors);
            if (m.LastActiveFrame > m.TotalFrames) errors.Add(p + "active frames exceed TotalFrames");
            if (m.Kind == MoveKind.Super && m.MeterCost <= 0) errors.Add(p + "supers must cost meter");
            if (m.Kind != MoveKind.Super && m.SuperFreezeFrames > 0) errors.Add(p + "only supers freeze the screen");

            var groups = new HashSet<int>();
            foreach (var h in m.Hits)
            {
                if (h.StartFrame < 1 || h.EndFrame < h.StartFrame) errors.Add(p + "bad hit window range");
                if (h.Group < 0 || h.Group > 30) errors.Add(p + "hit group must be 0..30");
                if (!groups.Add(h.Group)) errors.Add(p + $"duplicate hit group {h.Group}");
                if (h.Props.Damage < 0 || h.Props.Hitstun < 0 || h.Props.Blockstun < 0)
                    errors.Add(p + "negative damage or stun");
                if (!m.IsThrow && h.Props.Hitstun == 0 && !h.Props.Knockdown && h.Props.LaunchVy == 0)
                    errors.Add(p + "hit leaves no hitstun");
            }
        }

        private static void ValidateProjectile(MoveData m, List<string> errors)
        {
            string p = m.Id + ": ";
            var b = m.Projectile;
            if (m.IsThrow) errors.Add(p + "a throw can't fire a projectile");
            if (b.SpawnFrame < 1 || b.SpawnFrame > m.TotalFrames) errors.Add(p + "projectile spawns outside the move");
            if (b.Vx <= 0) errors.Add(p + "projectile must fly forward");
            if (b.Lifetime < 1) errors.Add(p + "projectile needs a lifetime");
            if (b.Props.Damage < 0 || b.Props.Blockstun < 0) errors.Add(p + "negative projectile damage or stun");
            if (b.Props.Hitstun <= 0 && !b.Props.Knockdown) errors.Add(p + "projectile hit leaves no hitstun");
        }
    }
}
