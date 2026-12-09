namespace Shuihu.Core.Sim
{
    /// <summary>
    /// Training-mode readout: after each hit or block, counts frames until both fighters are
    /// back in neutral and reports the attacker's frame advantage (+ = attacker acts first).
    /// </summary>
    public sealed record FrameAdvantageTracker
    {
        private const int GiveUpAfterFrames = 300;

        public bool Tracking { get; init; }
        public int Attacker { get; init; }
        public int Frames { get; init; }
        public int AttackerFreeAt { get; init; } = -1;
        public int DefenderFreeAt { get; init; } = -1;
        public bool HasResult { get; init; }
        public int LastAdvantage { get; init; }
        public bool LastWasBlock { get; init; }

        public FrameAdvantageTracker Observe(MatchState s)
        {
            foreach (var e in s.Events)
            {
                if (e.Type == FightEventType.Hit || e.Type == FightEventType.Block)
                {
                    // Restart on every contact: the readout always describes the last hit.
                    return this with
                    {
                        Tracking = true,
                        Attacker = e.Player,
                        Frames = 0,
                        AttackerFreeAt = -1,
                        DefenderFreeAt = -1,
                        LastWasBlock = e.Type == FightEventType.Block,
                    };
                }
            }
            if (!Tracking) return this;

            int frame = Frames + 1;
            int attackerFree = AttackerFreeAt >= 0 || !FighterRules.IsGroundNeutral(s.Fighter(Attacker)) ? AttackerFreeAt : frame;
            int defenderFree = DefenderFreeAt >= 0 || !FighterRules.IsGroundNeutral(s.Fighter(1 - Attacker)) ? DefenderFreeAt : frame;

            if (attackerFree >= 0 && defenderFree >= 0)
            {
                return this with
                {
                    Tracking = false,
                    Frames = frame,
                    HasResult = true,
                    LastAdvantage = defenderFree - attackerFree,
                };
            }
            if (frame > GiveUpAfterFrames) return this with { Tracking = false, Frames = frame };
            return this with { Frames = frame, AttackerFreeAt = attackerFree, DefenderFreeAt = defenderFree };
        }
    }
}
