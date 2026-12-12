using System.Collections.Generic;
using Shuihu.Core.Data;

namespace Shuihu.Core.Sim
{
    /// <summary>Pure queries about a fighter's state (posture, boxes, invulnerability).</summary>
    public static class FighterRules
    {
        public static bool IsGroundNeutral(FighterState f) =>
            !f.Airborne && (f.Action == FighterAction.Idle || f.Action == FighterAction.WalkForward ||
                            f.Action == FighterAction.WalkBack || f.Action == FighterAction.Crouch);

        public static MoveData CurrentMove(FighterState f) =>
            f.Action == FighterAction.Attack ? f.Def.Move(f.MoveId) : null;

        public static Posture PostureOf(FighterState f)
        {
            if (f.Airborne) return Posture.Airborne;
            switch (f.Action)
            {
                case FighterAction.Crouch:
                    return Posture.Crouching;
                case FighterAction.Hitstun:
                case FighterAction.Blockstun:
                    return f.Crouching ? Posture.Crouching : Posture.Standing;
                case FighterAction.Attack:
                    return CurrentMove(f).Posture == Posture.Crouching ? Posture.Crouching : Posture.Standing;
                default:
                    return Posture.Standing;
            }
        }

        public static IReadOnlyList<Box> Hurtboxes(FighterState f)
        {
            if (f.Action == FighterAction.Knockdown) return System.Array.Empty<Box>();
            var def = f.Def;
            var posture = PostureOf(f);
            var body = posture == Posture.Airborne ? def.AirHurtbox
                : posture == Posture.Crouching ? def.CrouchHurtbox
                : def.StandHurtbox;
            var boxes = new List<Box>(2) { Box.Place(body, f.X, f.Y, f.Facing) };

            var move = CurrentMove(f);
            if (move?.HurtExtension != null && move.HurtExtensionFrames != null &&
                move.HurtExtensionFrames.Contains(f.ActionFrame))
            {
                boxes.Add(Box.Place(move.HurtExtension.Value, f.X, f.Y, f.Facing));
            }
            return boxes;
        }

        public static Box Pushbox(FighterState f)
        {
            var def = f.Def;
            return Box.Place(f.Airborne ? def.AirPushbox : def.GroundPushbox, f.X, f.Y, f.Facing);
        }

        public static int PushHalfWidth(CharacterDef def) => def.GroundPushbox.W / 2;

        public static IReadOnlyList<Box> ActiveHitboxes(FighterState f)
        {
            var move = CurrentMove(f);
            if (move == null) return System.Array.Empty<Box>();
            var boxes = new List<Box>();
            foreach (var w in move.Hits)
            {
                if (f.ActionFrame < w.StartFrame || f.ActionFrame > w.EndFrame) continue;
                if ((f.HitGroupsMask & (1 << w.Group)) != 0) continue;
                boxes.Add(Box.Place(w.Box, f.X, f.Y, f.Facing));
            }
            return boxes;
        }

        public static bool IsInvulnerable(FighterState f)
        {
            if (f.Action == FighterAction.BackDash) return f.ActionFrame <= f.Def.BackDashInvulnFrames;
            var move = CurrentMove(f);
            return move?.Invulnerable != null && move.Invulnerable.Contains(f.ActionFrame);
        }

        /// <summary>Hit during your own startup or active frames = counter hit.</summary>
        public static bool IsInCounterHitState(FighterState f)
        {
            var move = CurrentMove(f);
            return move != null && f.ActionFrame <= move.LastActiveFrame;
        }

        public static bool CanBeStruck(FighterState f) =>
            f.Action != FighterAction.Knockdown &&
            !IsInvulnerable(f) &&
            !(f.Action == FighterAction.Launched && f.JuggleCount >= CombatTuning.MaxJuggle);

        /// <summary>Jumping or attacking in the air: what an anti-air throw catches (not juggled bodies).</summary>
        public static bool CanBeAirThrown(FighterState f) =>
            f.Airborne &&
            !IsInvulnerable(f) &&
            (f.Action == FighterAction.Jump || f.Action == FighterAction.Attack);

        public static bool CanBeThrown(FighterState f) =>
            !f.Airborne &&
            !IsInvulnerable(f) &&
            f.Action != FighterAction.Hitstun &&
            f.Action != FighterAction.Blockstun &&
            f.Action != FighterAction.Knockdown &&
            f.Action != FighterAction.Launched;
    }
}
