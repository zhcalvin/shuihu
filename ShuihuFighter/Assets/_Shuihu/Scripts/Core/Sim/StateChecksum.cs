namespace Shuihu.Core.Sim
{
    /// <summary>
    /// Stable FNV-1a hash of the gameplay-relevant state. Used to detect desyncs between peers
    /// in online play and to verify determinism in tests. Never uses string.GetHashCode (randomized).
    /// </summary>
    public static class StateChecksum
    {
        private const uint Offset = 2166136261;
        private const uint Prime = 16777619;

        public static uint Compute(MatchState s)
        {
            uint h = Offset;
            h = Mix(h, s.Frame);
            h = Mix(h, s.Hitstop);
            h = Mix(h, s.SuperFreeze);
            h = Mix(h, s.TimerFrames);
            h = Mix(h, s.Round);
            h = Mix(h, s.P1Wins);
            h = Mix(h, s.P2Wins);
            h = Mix(h, (int)s.Phase);
            h = Mix(h, s.PhaseFrame);
            h = Mix(h, s.Winner);
            h = MixFighter(h, s.P1);
            h = MixFighter(h, s.P2);
            h = Mix(h, s.Projectiles.Count);
            foreach (var b in s.Projectiles) h = MixProjectile(h, b);
            return h;
        }

        private static uint MixProjectile(uint h, ProjectileState b)
        {
            h = Mix(h, b.Owner);
            h = Mix(h, b.MoveId);
            h = Mix(h, b.X);
            h = Mix(h, b.Y);
            h = Mix(h, b.Vx);
            h = Mix(h, b.Age);
            return Mix(h, b.DamagePercent);
        }

        private static uint MixFighter(uint h, FighterState f)
        {
            h = Mix(h, f.CharacterId);
            h = Mix(h, f.X);
            h = Mix(h, f.Y);
            h = Mix(h, f.Vx);
            h = Mix(h, f.Vy);
            h = Mix(h, f.Airborne ? 1 : 0);
            h = Mix(h, f.Facing);
            h = Mix(h, f.Health);
            h = Mix(h, f.Meter);
            h = Mix(h, (int)f.Action);
            h = Mix(h, f.ActionFrame);
            h = Mix(h, f.StunFrames);
            h = Mix(h, f.JumpDir);
            h = Mix(h, f.MoveId);
            h = Mix(h, f.HitGroupsMask);
            h = Mix(h, f.MoveContact ? 1 : 0);
            h = Mix(h, f.DamagePercent);
            h = Mix(h, f.AirAttackUsed ? 1 : 0);
            h = Mix(h, f.Crouching ? 1 : 0);
            h = Mix(h, f.PushVelocity);
            h = Mix(h, f.ComboHits);
            h = Mix(h, f.JuggleCount);
            h = Mix(h, f.HardKnockdown ? 1 : 0);
            h = Mix(h, f.PendingGroundBounce ? 1 : 0);
            h = Mix(h, f.PendingWallBounce ? 1 : 0);
            h = Mix(h, f.LastConsumedPressFrame);
            for (int age = 0; age < 16; age++) h = Mix(h, (int)f.Inputs.At(age));
            return h;
        }

        private static uint Mix(uint h, int value)
        {
            unchecked
            {
                for (int i = 0; i < 4; i++)
                {
                    h ^= (uint)(value >> (i * 8)) & 0xFF;
                    h *= Prime;
                }
            }
            return h;
        }

        private static uint Mix(uint h, string value)
        {
            if (value == null) return Mix(h, -1);
            unchecked
            {
                foreach (char c in value)
                {
                    h ^= c;
                    h *= Prime;
                }
            }
            return Mix(h, value.Length);
        }
    }
}
