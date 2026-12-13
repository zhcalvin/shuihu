using System.Collections;
using NUnit.Framework;
using Shuihu.Core.Sim;
using Shuihu.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shuihu.PlayModeTests
{
    /// <summary>
    /// While frames are captured (Time.captureDeltaTime set, e.g. recording a trailer) the fight must run
    /// frame-locked: one simulation tick and 1/60 s of presentation time per rendered frame, however long
    /// each frame really takes. Normal play follows real (unscaled) time.
    /// </summary>
    public class FrameClockTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            if (_root != null) Object.Destroy(_root);
        }

        [UnityTest]
        public IEnumerator Capture_AdvancesExactlyOneFramePerFrame()
        {
            Time.captureDeltaTime = 1f / 60f;
            yield return null;
            float start = FrameClock.Now;
            for (int i = 0; i < 10; i++)
            {
                System.Threading.Thread.Sleep(30); // a slow frame, as when writing each frame to disk
                yield return null;
                Assert.That(FrameClock.Delta, Is.EqualTo(1f / 60f).Within(1e-6f));
            }
            Assert.That(FrameClock.Now - start, Is.EqualTo(10f / 60f).Within(1e-4f));
        }

        [UnityTest]
        public IEnumerator Capture_StepsTheFightOneTickPerFrame()
        {
            _root = new GameObject("Shuihu Fight (test)");
            var fight = _root.AddComponent<FightController>();
            var director = _root.GetComponent<Shuihu.Game.Flow.GameDirector>();
            if (director != null) Object.DestroyImmediate(director);
            yield return null;
            Time.captureDeltaTime = 1f / 60f;
            yield return null;
            int start = fight.State.Frame;
            for (int i = 0; i < 20; i++)
            {
                System.Threading.Thread.Sleep(30);
                yield return null;
            }
            Assert.That(fight.State.Frame - start, Is.EqualTo(20));
        }

        [UnityTest]
        public IEnumerator Normal_FollowsUnscaledTime()
        {
            yield return null;
            Assert.That(FrameClock.Delta, Is.EqualTo(Time.unscaledDeltaTime));
            float before = FrameClock.Now;
            yield return null;
            Assert.That(FrameClock.Now - before, Is.EqualTo(Time.unscaledDeltaTime).Within(1e-5f));
        }
    }
}
