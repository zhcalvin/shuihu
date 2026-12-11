using System;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Training
{
    /// <summary>
    /// Progress through one trial: <see cref="Next"/> is the index of the step to land next.
    /// <see cref="FreshMove"/> is set when the player starts a move, so a repeated move (5L, 5L)
    /// counts as a new step while the second hit of one multi-hit move does not.
    /// </summary>
    public sealed record TrialProgress(ComboTrial Trial, int Next, bool Completed, bool FreshMove = true)
    {
        public int StepCount => Trial.Steps.Count;
    }

    /// <summary>
    /// Pure trial checker driven by the simulation's hit events. Extra hits of a multi-hit step are
    /// ignored; a wrong move or a dropped combo restarts the trial.
    /// </summary>
    public static class ComboTrialTracker
    {
        public static TrialProgress Start(ComboTrial trial)
        {
            if (trial == null) throw new ArgumentNullException(nameof(trial));
            return new TrialProgress(trial, 0, false);
        }

        /// <summary>Feeds one simulated frame: every hit by <paramref name="player"/>, then the combo state.</summary>
        public static TrialProgress Update(TrialProgress progress, MatchState state, int player)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            if (state == null) throw new ArgumentNullException(nameof(state));

            bool inCombo = IsInCombo(state.Fighter(1 - player));
            var current = progress;
            bool sawHit = false;
            foreach (var e in state.Events)
            {
                if (e.Player != player) continue;
                if (e.Type == FightEventType.MoveStart) current = MoveStarted(current);
                if (e.Type != FightEventType.Hit) continue;
                current = Observe(current, e, inCombo);
                sawHit = true;
            }
            return sawHit ? current : Observe(current, null, inCombo);
        }

        public static TrialProgress MoveStarted(TrialProgress progress)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            return progress.FreshMove ? progress : progress with { FreshMove = true };
        }

        /// <param name="hit">A hit event by the trial player, or null for a frame without one.</param>
        /// <param name="defenderInCombo">Whether the defender is still stuck in the combo.</param>
        public static TrialProgress Observe(TrialProgress progress, FightEvent hit, bool defenderInCombo)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            if (progress.Completed) return progress;

            if (hit == null)
            {
                return progress.Next > 0 && !defenderInCombo ? progress with { Next = 0 } : progress;
            }

            var steps = progress.Trial.Steps;
            int next = progress.Next;
            bool continues = next > 0 && hit.Combo >= 2;
            if (continues && !progress.FreshMove && hit.MoveId == steps[next - 1]) return progress; // same move, later hit

            if (continues && hit.MoveId == steps[next])
            {
                int advanced = next + 1;
                return progress with { Next = advanced, Completed = advanced == steps.Count, FreshMove = false };
            }

            bool startsTrial = hit.MoveId == steps[0] && hit.Combo <= 1;
            int restart = startsTrial ? 1 : 0;
            return progress with { Next = restart, Completed = restart == steps.Count, FreshMove = false };
        }

        private static bool IsInCombo(FighterState defender) =>
            defender.Action == FighterAction.Hitstun || defender.Action == FighterAction.Launched;
    }
}
