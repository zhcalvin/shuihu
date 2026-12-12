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

        /// <summary>
        /// The game never uses physics and player builds strip the physics module: a collider (which
        /// CreatePrimitive adds) can't be created there and logs an error, which opens the Development
        /// Console on phones. Scenery and effects are built from bare meshes.
        /// </summary>
        [Test]
        public void SceneryPrimitives_HaveNoColliders()
        {
            _root = new GameObject("Primitives (test)");
            var quad = Shuihu.Game.View.ViewUtil.Unlit(PrimitiveType.Quad, _root.transform, "Quad", Color.white);
            var cube = Shuihu.Game.View.ViewUtil.Prim(PrimitiveType.Cube, _root.transform, "Cube", Vector3.zero, Vector3.one, Color.red);
            Assert.That(quad.GetComponent<Collider>(), Is.Null);
            Assert.That(cube.GetComponent<Collider>(), Is.Null);
            Assert.That(quad.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
            Assert.That(cube.GetComponent<Renderer>().sharedMaterial, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Fight_CreatesNoColliders()
        {
            var fight = Boot();
            fight.Begin(fight.Setup with { Stage = Shuihu.Core.Data.StageIds.Jingyang });
            yield return null;
            Assert.That(Object.FindObjectsByType<Collider>().Length, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Stages_SwitchWithTheFightSetup()
        {
            var fight = Boot();
            yield return null;
            Assert.That(fight.Stage, Is.EqualTo(Shuihu.Core.Data.StageIds.Liangshan));

            fight.Begin(fight.Setup with { Stage = Shuihu.Core.Data.StageIds.Jingyang });
            int start = fight.State.Frame;
            yield return WaitUntil(() => fight.State.Frame >= start + 30);

            Assert.That(fight.HasError, Is.False);
            Assert.That(fight.Stage, Is.EqualTo(Shuihu.Core.Data.StageIds.Jingyang));
            var ridge = GameObject.Find("Stage (景阳冈)");
            Assert.That(ridge, Is.Not.Null, "the 景阳冈 art is in Resources");
            Assert.That(ridge.activeInHierarchy, Is.True);
            Assert.That(GameObject.Find("Stage (水泊梁山)"), Is.Null, "the other stage is hidden");

            fight.ShowStage(Shuihu.Core.Data.StageIds.Liangshan);
            Assert.That(GameObject.Find("Stage (水泊梁山)"), Is.Not.Null);
            Assert.That(ridge.activeInHierarchy, Is.False);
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
