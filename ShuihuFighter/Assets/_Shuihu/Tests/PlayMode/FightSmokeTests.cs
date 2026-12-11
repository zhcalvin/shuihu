using System.Collections;
using NUnit.Framework;
using Shuihu.Core.Sim;
using Shuihu.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shuihu.PlayModeTests
{
    /// <summary>
    /// End-to-end smoke tests: the real FightController, views, HUD, audio and input layers running
    /// in Play Mode. Any Debug.LogError or exception fails the test (Unity Test Framework default).
    /// </summary>
    public class FightSmokeTests
    {
        private const float Timeout = 30f;
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
        }

        private FightController Boot()
        {
            _root = new GameObject("Shuihu Fight (test)");
            var fight = _root.AddComponent<FightController>();
            // Boot straight into the fight: no title menu / attract demo.
            var director = _root.GetComponent<Shuihu.Game.Flow.GameDirector>();
            if (director != null) Object.DestroyImmediate(director);
            return fight;
        }

        [UnityTest]
        public IEnumerator Training_BootsAndAdvancesFrames()
        {
            var fight = Boot();
            int start = fight.State.Frame;
            yield return WaitUntil(() => fight.State.Frame >= start + 60);

            Assert.That(fight.HasError, Is.False);
            Assert.That(fight.State.Phase, Is.EqualTo(MatchPhase.Fight));
            // Rigged model if the character has one, grey-box mannequin otherwise — two fighters either way.
            int views = Object.FindObjectsByType<Shuihu.Game.View.FighterView>().Length
                      + Object.FindObjectsByType<Shuihu.Game.View.RiggedFighterView>().Length;
            Assert.That(views, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator VersusDemo_CpuVsCpu_LandsHits()
        {
            var fight = Boot();
            fight.P1IsCpu = true;
            fight.Restart(training: false);
            int p1Max = fight.State.P1.Health, p2Max = fight.State.P2.Health;

            yield return WaitUntil(() => fight.State.P1.Health < p1Max || fight.State.P2.Health < p2Max);

            Assert.That(fight.HasError, Is.False);
            Assert.That(fight.State.P1.Health < p1Max || fight.State.P2.Health < p2Max, Is.True, "no damage dealt");
        }

        private static IEnumerator WaitUntil(System.Func<bool> done)
        {
            float t = 0f;
            while (!done() && t < Timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }
    }
}
