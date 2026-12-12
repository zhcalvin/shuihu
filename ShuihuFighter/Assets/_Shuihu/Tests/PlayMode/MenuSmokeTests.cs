using System.Collections;
using NUnit.Framework;
using Shuihu.Core.Sim;
using Shuihu.Game;
using Shuihu.Game.Flow;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shuihu.PlayModeTests
{
    /// <summary>The game boots to the title menu with a CPU-vs-CPU demo running behind it.</summary>
    public class MenuSmokeTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
        }

        [UnityTest]
        public IEnumerator BootsToTitle_WithAttractDemo()
        {
            _root = new GameObject("Shuihu Game (test)");
            var fight = _root.AddComponent<FightController>();
            Assert.That(_root.GetComponent<GameDirector>(), Is.Not.Null, "menus are added automatically");

            int start = Time.frameCount;
            while (Time.frameCount < start + 150) yield return null;

            Assert.That(fight.HasError, Is.False);
            Assert.That(fight.Setup.Mode, Is.EqualTo(GameMode.Attract));
            Assert.That(fight.HudVisible, Is.False, "the fight HUD is hidden behind the title");
            Assert.That(fight.P1IsCpu, Is.True);
            Assert.That(fight.State.Phase, Is.Not.EqualTo(MatchPhase.MatchOver));
        }

        [UnityTest]
        public IEnumerator Title_PlaysTheTitleTheme()
        {
            _root = new GameObject("Shuihu Game (test)");
            _root.AddComponent<FightController>();
            var director = _root.GetComponent<GameDirector>();

            int start = Time.frameCount;
            while (Time.frameCount < start + 10) yield return null;

            Assert.That(director.Music, Is.Not.Null);
            Assert.That(director.Music.Cue.Track, Is.EqualTo(Shuihu.Core.Modes.Soundtrack.MenuTheme));
            Assert.That(director.Music.Cue.Loop, Is.True);
            var source = director.Music.GetComponents<AudioSource>();
            Assert.That(System.Array.Exists(source, s => s.clip != null && s.clip.name == "juyi"), "the clip is in Resources/Music");
        }
    }
}
