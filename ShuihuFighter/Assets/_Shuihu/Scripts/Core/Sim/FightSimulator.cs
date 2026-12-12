using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Core.Sim
{
    /// <summary>
    /// The whole game rules as one pure function: (state, inputs) → next state.
    /// Deterministic and side-effect free, which is what rollback netcode needs.
    /// </summary>
    public static class FightSimulator
    {
        public static MatchState Step(MatchState s, Buttons p1Input, Buttons p2Input)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));

            bool frozen = s.Hitstop > 0 || s.SuperFreeze > 0;
            bool live = s.Phase == MatchPhase.Fight;
            var p1 = s.P1 with { Inputs = s.P1.Inputs.Push(live ? p1Input & Buttons.All : Buttons.None, frozen) };
            var p2 = s.P2 with { Inputs = s.P2.Inputs.Push(live ? p2Input & Buttons.All : Buttons.None, frozen) };
            int frame = s.Frame + 1;

            if (frozen)
            {
                // Hitstop drains first; a super freeze resumes once it is over.
                int freeze = s.Hitstop > 0 ? s.SuperFreeze : s.SuperFreeze - 1;
                return s with
                {
                    Frame = frame,
                    P1 = p1,
                    P2 = p2,
                    Hitstop = Math.Max(0, s.Hitstop - 1),
                    SuperFreeze = freeze,
                    SuperFreezeOwner = freeze > 0 ? s.SuperFreezeOwner : MatchState.NoWinner,
                    Events = Array.Empty<FightEvent>(),
                };
            }

            var r1 = FighterLogic.Advance(p1, p2, frame);
            var r2 = FighterLogic.Advance(p2, p1, frame);
            var (c1, c2) = PhysicsResolver.Resolve(p1, p2, r1.State, r2.State, s.Config);

            var events = new List<FightEvent>(r1.Events);
            events.AddRange(r2.Events);
            var b1 = BounceRules.WallBounce(c1, c2, s.Config, events);
            var b2 = BounceRules.WallBounce(c2, c1, s.Config, events);
            var bolts = ProjectileFlight.Advance(s.Projectiles, b1, b2, s.Config);
            foreach (var b in bolts)
            {
                if (b.Age == 0) events.Add(new FightEvent(FightEventType.Shot, b.Owner, b.X, b.Y, HitStrength.Medium, MoveId: b.MoveId));
            }

            int hitstop = 0;
            if (live)
            {
                var hits = HitResolver.Resolve(b1, b2, s.Config);
                var shots = ProjectileResolver.Resolve(bolts, hits.P1, hits.P2, s.Config);
                b1 = shots.P1;
                b2 = shots.P2;
                bolts = shots.Projectiles;
                hitstop = Math.Max(hits.Hitstop, shots.Hitstop);
                events.AddRange(hits.Events);
                events.AddRange(shots.Events);
            }

            int freezeOwner = r1.SuperFreeze > 0 ? 0 : r2.SuperFreeze > 0 ? 1 : MatchState.NoWinner;
            var next = s with
            {
                Frame = frame,
                P1 = b1,
                P2 = b2,
                Hitstop = hitstop,
                SuperFreeze = Math.Max(r1.SuperFreeze, r2.SuperFreeze),
                SuperFreezeOwner = freezeOwner,
                Events = events,
                Projectiles = bolts,
            };
            return RoundLogic.Update(next);
        }
    }

    public static class MatchFactory
    {
        public static MatchState Create(string p1CharacterId, string p2CharacterId, MatchConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!CharacterRegistry.Exists(p1CharacterId)) throw new ArgumentException($"Unknown character '{p1CharacterId}'", nameof(p1CharacterId));
            if (!CharacterRegistry.Exists(p2CharacterId)) throw new ArgumentException($"Unknown character '{p2CharacterId}'", nameof(p2CharacterId));
            if (config.RoundsToWin < 1) throw new ArgumentException("RoundsToWin must be >= 1", nameof(config));

            var s = new MatchState
            {
                Config = config,
                P1 = NewFighter(0, p1CharacterId, config),
                P2 = NewFighter(1, p2CharacterId, config),
                TimerFrames = config.RoundSeconds * Units.FramesPerSecond,
                Phase = config.IntroFrames > 0 ? MatchPhase.Intro : MatchPhase.Fight,
            };
            return s;
        }

        public static MatchState NextRound(MatchState s)
        {
            var config = s.Config;
            return s with
            {
                P1 = ResetFighter(s.P1, config),
                P2 = ResetFighter(s.P2, config),
                Round = s.Round + 1,
                Phase = config.IntroFrames > 0 ? MatchPhase.Intro : MatchPhase.Fight,
                PhaseFrame = 0,
                TimerFrames = config.RoundSeconds * Units.FramesPerSecond,
                Hitstop = 0,
                SuperFreeze = 0,
                RoundWinner = MatchState.NoWinner,
                Projectiles = Array.Empty<ProjectileState>(),
            };
        }

        private static FighterState NewFighter(int player, string characterId, MatchConfig config)
        {
            var def = CharacterRegistry.Get(characterId);
            return new FighterState
            {
                Player = player,
                CharacterId = characterId,
                X = player == 0 ? -config.StartDistance / 2 : config.StartDistance / 2,
                Facing = player == 0 ? 1 : -1,
                Health = config.StartHealthOf(player) > 0 ? Math.Min(config.StartHealthOf(player), def.MaxHealth) : def.MaxHealth,
                Meter = config.IsTraining ? CombatTuning.MaxMeter : 0,
            };
        }

        /// <summary>Health and position reset; meter carries over between rounds.</summary>
        private static FighterState ResetFighter(FighterState f, MatchConfig config) =>
            NewFighter(f.Player, f.CharacterId, config) with
            {
                Meter = f.Meter,
                Inputs = f.Inputs,
                LastConsumedPressFrame = f.LastConsumedPressFrame,
            };
    }
}
