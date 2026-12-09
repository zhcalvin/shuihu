using System.Collections.Generic;

namespace Shuihu.Core.Sim
{
    /// <summary>Round flow: intro → fight → KO / time over → next round or match end.</summary>
    public static class RoundLogic
    {
        public static MatchState Update(MatchState s)
        {
            var events = new List<FightEvent>(s.Events);
            var next = UpdatePhase(s, events);
            return next with { Events = events.ToArray() };
        }

        private static MatchState UpdatePhase(MatchState s, List<FightEvent> events)
        {
            var config = s.Config;
            switch (s.Phase)
            {
                case MatchPhase.Intro:
                {
                    int pf = s.PhaseFrame + 1;
                    if (pf == 1) events.Add(new FightEvent(FightEventType.RoundStart, MatchState.NoWinner, Value: s.Round));
                    if (pf < config.IntroFrames) return s with { PhaseFrame = pf };
                    events.Add(new FightEvent(FightEventType.Fight, MatchState.NoWinner, Value: s.Round));
                    return s with { Phase = MatchPhase.Fight, PhaseFrame = 0 };
                }
                case MatchPhase.Fight:
                    return config.IsTraining ? ApplyTraining(s) : UpdateFight(s, events);
                case MatchPhase.RoundOver:
                {
                    int pf = s.PhaseFrame + 1;
                    if (pf < config.RoundOverFrames) return s with { PhaseFrame = pf };
                    bool p1Done = s.P1Wins >= config.RoundsToWin;
                    bool p2Done = s.P2Wins >= config.RoundsToWin;
                    if (!p1Done && !p2Done) return MatchFactory.NextRound(s);
                    int winner = p1Done && p2Done ? MatchState.DrawResult : p1Done ? 0 : 1;
                    events.Add(new FightEvent(FightEventType.MatchEnd, winner));
                    return s with { Phase = MatchPhase.MatchOver, PhaseFrame = 0, Winner = winner };
                }
                default:
                    return s with { PhaseFrame = s.PhaseFrame + 1 };
            }
        }

        private static MatchState UpdateFight(MatchState s, List<FightEvent> events)
        {
            int timer = s.TimerFrames - 1;
            bool ko1 = s.P1.Health <= 0;
            bool ko2 = s.P2.Health <= 0;
            if (ko1 || ko2)
            {
                int winner = ko1 && ko2 ? MatchState.DrawResult : ko1 ? 1 : 0;
                events.Add(new FightEvent(FightEventType.KO, winner));
                var knocked = s with
                {
                    TimerFrames = timer,
                    P1 = ko1 ? Collapse(s.P1, s.P2) : s.P1,
                    P2 = ko2 ? Collapse(s.P2, s.P1) : s.P2,
                    Hitstop = System.Math.Max(s.Hitstop, CombatTuning.KoHitstop),
                };
                return EndRound(knocked, winner);
            }

            if (timer > 0) return s with { TimerFrames = timer };

            long p1Pct = (long)s.P1.Health * 1000 / s.P1.Def.MaxHealth;
            long p2Pct = (long)s.P2.Health * 1000 / s.P2.Def.MaxHealth;
            int timeWinner = p1Pct == p2Pct ? MatchState.DrawResult : p1Pct > p2Pct ? 0 : 1;
            events.Add(new FightEvent(FightEventType.TimeOver, timeWinner));
            return EndRound(s with { TimerFrames = 0 }, timeWinner);
        }

        /// <summary>A KO'd fighter always falls dramatically, even if the final hit didn't launch.</summary>
        private static FighterState Collapse(FighterState loser, FighterState winner)
        {
            if (loser.Action == FighterAction.Launched || loser.Action == FighterAction.Knockdown) return loser;
            int away = loser.X >= winner.X ? 1 : -1;
            return loser with
            {
                Action = FighterAction.Launched,
                ActionFrame = 1,
                Airborne = true,
                Vx = CombatTuning.KoLaunchVx * away,
                Vy = CombatTuning.KoLaunchVy,
                HardKnockdown = true,
                MoveId = null,
                PushVelocity = 0,
            };
        }

        private static MatchState EndRound(MatchState s, int winner)
        {
            bool p1Point = winner == 0 || winner == MatchState.DrawResult;
            bool p2Point = winner == 1 || winner == MatchState.DrawResult;
            return s with
            {
                Phase = MatchPhase.RoundOver,
                PhaseFrame = 0,
                RoundWinner = winner,
                P1Wins = s.P1Wins + (p1Point ? 1 : 0),
                P2Wins = s.P2Wins + (p2Point ? 1 : 0),
            };
        }

        private static MatchState ApplyTraining(MatchState s) =>
            s with { P1 = Refill(s.P1), P2 = Refill(s.P2) };

        private static FighterState Refill(FighterState f)
        {
            int max = f.Def.MaxHealth;
            bool refillHealth = FighterRules.IsGroundNeutral(f) && f.Health < max;
            if (!refillHealth && f.Meter == CombatTuning.MaxMeter) return f;
            return f with { Health = refillHealth ? max : f.Health, Meter = CombatTuning.MaxMeter };
        }
    }
}
