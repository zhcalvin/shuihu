using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;
using Shuihu.Core.Training;

namespace Shuihu.Core.Tests
{
    public class ComboTrialTests
    {
        private static readonly ComboTrial Sample =
            new ComboTrial("test.trial", CharacterIds.WuSong, new[] { "wusong.5L", "wusong.5L", "wusong.236L" });

        // ---- Tracker rules --------------------------------------------------------------------

        [Test]
        public void Tracker_AdvancesOnEachExpectedHit()
        {
            var p = ComboTrialTracker.Start(Sample);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 1), defenderInCombo: true);
            p = ComboTrialTracker.MoveStarted(p);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 2), defenderInCombo: true);
            Assert.That(p.Next, Is.EqualTo(2));
            Assert.That(p.Completed, Is.False);

            p = ComboTrialTracker.MoveStarted(p);
            p = ComboTrialTracker.Observe(p, Hit("wusong.236L", 3), defenderInCombo: true);
            Assert.That(p.Completed, Is.True);
        }

        [Test]
        public void Tracker_IgnoresExtraHitsOfAMultiHitStep()
        {
            var trial = new ComboTrial("t", CharacterIds.WuSong, new[] { "wusong.623H", "wusong.super" });
            var p = ComboTrialTracker.Start(trial);
            p = ComboTrialTracker.Observe(p, Hit("wusong.623H", 1), true);
            p = ComboTrialTracker.Observe(p, Hit("wusong.623H", 2), true);
            Assert.That(p.Next, Is.EqualTo(1));
        }

        [Test]
        public void Tracker_RepeatedMoveWithoutNewStart_IsNotANewStep()
        {
            var p = ComboTrialTracker.Start(Sample);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 1), true);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 2), true);
            Assert.That(p.Next, Is.EqualTo(1));
        }

        [Test]
        public void Tracker_ResetsOnWrongMove()
        {
            var p = ComboTrialTracker.Start(Sample);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 1), true);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5H", 2), true);
            Assert.That(p.Next, Is.EqualTo(0));
        }

        [Test]
        public void Tracker_WrongMoveThatStartsTheTrial_CountsAsFirstStep()
        {
            var p = ComboTrialTracker.Start(Sample);
            p = ComboTrialTracker.Observe(p, Hit("wusong.236L", 1), true);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 1), true);
            Assert.That(p.Next, Is.EqualTo(1));
        }

        [Test]
        public void Tracker_ResetsWhenTheComboDrops()
        {
            var p = ComboTrialTracker.Start(Sample);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 1), true);
            p = ComboTrialTracker.Observe(p, null, defenderInCombo: false);
            Assert.That(p.Next, Is.EqualTo(0));
        }

        [Test]
        public void Tracker_SecondStepMustContinueTheCombo()
        {
            var p = ComboTrialTracker.Start(Sample);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 1), true);
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 1), true); // fresh combo, not a link
            Assert.That(p.Next, Is.EqualTo(1));
        }

        [Test]
        public void Tracker_StaysCompleted()
        {
            var p = ComboTrialTracker.Start(new ComboTrial("t", CharacterIds.WuSong, new[] { "wusong.5L" }));
            p = ComboTrialTracker.Observe(p, Hit("wusong.5L", 1), true);
            p = ComboTrialTracker.Observe(p, null, false);
            Assert.That(p.Completed, Is.True);
        }

        [Test]
        public void Trial_RejectsEmptySteps()
        {
            Assert.Throws<ArgumentException>(() => new ComboTrial("t", CharacterIds.WuSong, Array.Empty<string>()));
        }

        [Test]
        public void Trials_UnknownCharacter_Throws()
        {
            Assert.Throws<ArgumentException>(() => ComboTrials.For("nobody"));
        }

        [Test]
        public void Trials_ReferenceRealMoves()
        {
            foreach (var id in new[] { CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen, CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing })
            {
                var def = CharacterRegistry.Get(id);
                Assert.That(ComboTrials.For(id).Count, Is.GreaterThanOrEqualTo(4), id);
                foreach (var t in ComboTrials.For(id))
                {
                    foreach (var step in t.Steps) Assert.That(def.Moves.ContainsKey(step), Is.True, $"{t.Id}: {step}");
                }
            }
        }

        // ---- Every shipped trial must actually be possible with real inputs -------------------

        private static IEnumerable<TestCaseData> AllTrials()
        {
            foreach (var id in new[] { CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen, CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing })
            {
                foreach (var t in ComboTrials.For(id)) yield return new TestCaseData(t).SetName("Trial_IsPossible_" + t.Id);
            }
        }

        [TestCaseSource(nameof(AllTrials))]
        public void Trial_IsPossible(ComboTrial trial)
        {
            string opponent = trial.CharacterId == CharacterIds.WuSong ? CharacterIds.LuZhishen : CharacterIds.WuSong;
            var s = TestDriver.Create(trial.CharacterId, opponent, MatchConfig.Training);
            var def = CharacterRegistry.Get(trial.CharacterId);
            var progress = ComboTrialTracker.Start(trial);

            foreach (var step in trial.Steps)
            {
                foreach (var input in ClassicInputs(def, step))
                {
                    s = TestDriver.Step(s, input);
                    progress = ComboTrialTracker.Update(progress, s, 0);
                }
                for (int i = 0; i < 90 && !HitBy(s, step); i++)
                {
                    s = TestDriver.Step(s);
                    progress = ComboTrialTracker.Update(progress, s, 0);
                }
                Assert.That(HitBy(s, step), Is.True, $"{trial.Id}: {step} never hit (P1 is doing {s.P1.MoveId})");
            }
            Assert.That(progress.Completed, Is.True, $"{trial.Id}: stopped at step {progress.Next}");
        }

        private static bool HitBy(MatchState s, string moveId)
        {
            foreach (var e in s.Events)
            {
                if (e.Type == FightEventType.Hit && e.Player == 0 && e.MoveId == moveId) return true;
            }
            return false;
        }

        /// <summary>Frame-by-frame inputs for the classic (non-assisted) command of a move, P1 facing right.</summary>
        private static Buttons[] ClassicInputs(CharacterDef def, string moveId)
        {
            foreach (var c in MoveList.For(def))
            {
                if (c.MoveId != moveId) continue;
                var button = c.Combo == ButtonCombo.Light ? In.L
                    : c.Combo == ButtonCombo.Heavy ? In.H
                    : c.Combo == ButtonCombo.LightHeavy ? In.L | In.H
                    : In.S;
                switch (c.Motion)
                {
                    case Motion.Forward: return new[] { In.Fwd | button };
                    case Motion.Down: return new[] { In.Down | button };
                    case Motion.QuarterCircleForward: return new[] { In.Down, In.DownFwd, In.Fwd | button };
                    case Motion.QuarterCircleBack: return new[] { In.Down, In.DownBack, In.Back | button };
                    case Motion.DragonPunch: return new[] { In.Fwd, In.Down, In.DownFwd | button };
                    default: return new[] { button };
                }
            }
            throw new ArgumentException("No command for " + moveId);
        }

        private static FightEvent Hit(string moveId, int combo) =>
            new FightEvent(FightEventType.Hit, 0, MoveId: moveId, Combo: combo);
    }
}
