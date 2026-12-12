using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Modes;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    public class StageTests
    {
        [Test]
        public void TwoStages_LiangshanFirst()
        {
            Assert.That(StageIds.All, Is.EqualTo(new[] { StageIds.Liangshan, StageIds.Jingyang }));
        }

        [Test]
        public void Cycle_WrapsBothWays()
        {
            Assert.That(StageIds.Cycle(StageIds.Liangshan, 1), Is.EqualTo(StageIds.Jingyang));
            Assert.That(StageIds.Cycle(StageIds.Jingyang, 1), Is.EqualTo(StageIds.Liangshan));
            Assert.That(StageIds.Cycle(StageIds.Liangshan, -1), Is.EqualTo(StageIds.Jingyang));
            Assert.That(StageIds.Cycle(StageIds.Liangshan, 0), Is.EqualTo(StageIds.Liangshan));
        }

        [Test]
        public void UnknownStage_FallsBackToLiangshan()
        {
            Assert.That(StageIds.IndexOf("nowhere"), Is.EqualTo(0));
            Assert.That(StageIds.Cycle("nowhere", 1), Is.EqualTo(StageIds.Jingyang));
        }

        [Test]
        public void Rounds_AlternateStages()
        {
            Assert.That(StageIds.ForRound(0), Is.EqualTo(StageIds.Liangshan));
            Assert.That(StageIds.ForRound(1), Is.EqualTo(StageIds.Jingyang));
            Assert.That(StageIds.ForRound(2), Is.EqualTo(StageIds.Liangshan));
            Assert.That(StageIds.ForRound(-1), Is.EqualTo(StageIds.Jingyang));
        }
    }

    public class SoundtrackTests
    {
        [Test]
        public void Menus_LoopTheTitleTheme()
        {
            var cue = Soundtrack.For(MusicScene.Menu, StageIds.Jingyang, MatchPhase.MatchOver, 1);
            Assert.That(cue, Is.EqualTo(new MusicCue(Soundtrack.MenuTheme, Loop: true)));
        }

        [TestCase(StageIds.Liangshan, "titian")]
        [TestCase(StageIds.Jingyang, "jingyang")]
        [TestCase("nowhere", "titian")]
        public void EachStage_HasItsOwnBattleTheme(string stage, string track)
        {
            Assert.That(Soundtrack.BattleTheme(stage), Is.EqualTo(track));
        }

        [TestCase(MatchPhase.Intro)]
        [TestCase(MatchPhase.Fight)]
        [TestCase(MatchPhase.RoundOver)]
        public void Fights_KeepTheBattleThemeBetweenRounds(MatchPhase phase)
        {
            var cue = Soundtrack.For(MusicScene.Fight, StageIds.Jingyang, phase, MatchState.NoWinner);
            Assert.That(cue, Is.EqualTo(new MusicCue("jingyang", Loop: true)));
        }

        [Test]
        public void Winning_PlaysTheVictoryFanfareOnce()
        {
            var cue = Soundtrack.For(MusicScene.Fight, StageIds.Liangshan, MatchPhase.MatchOver, 0);
            Assert.That(cue, Is.EqualTo(new MusicCue(Soundtrack.VictoryTheme, Loop: false)));
        }

        [TestCase(1)]
        [TestCase(MatchState.DrawResult)]
        public void LosingOrDrawing_FallsSilent(int winner)
        {
            var cue = Soundtrack.For(MusicScene.Fight, StageIds.Liangshan, MatchPhase.MatchOver, winner);
            Assert.That(cue, Is.EqualTo(MusicCue.Silence));
            Assert.That(cue.Track, Is.Null);
        }
    }
}
