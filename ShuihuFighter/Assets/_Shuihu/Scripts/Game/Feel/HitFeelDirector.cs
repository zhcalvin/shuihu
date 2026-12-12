using System;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;
using Shuihu.Game.Platform;
using Shuihu.Game.View;
using UnityEngine;

namespace Shuihu.Game.Feel
{
    /// <summary>
    /// Turns simulation events into 打击感: sparks, ink, camera shake/punch, white flash on the
    /// victim, layered impact sounds, haptics and KO slow motion. Hitstop itself lives in the
    /// deterministic core (CombatTuning) so it's identical online and offline.
    /// </summary>
    public sealed class HitFeelDirector
    {
        private const float KoSlowMoSeconds = 1.4f;
        private const float KoSlowMoScale = 0.3f;
        private static readonly Color HitGlow = new Color(1f, 0.55f, 0.3f);
        private static readonly Color CounterGlow = new Color(1f, 0.15f, 0.1f);

        private readonly CameraRig _camera;
        private readonly HitSparkPool _sparks;
        private readonly ProceduralSfx _sfx;
        private readonly IFighterView[] _fighters;
        private float _slowMoUntil;

        private readonly Func<int, Vector3?> _muzzle;

        /// <param name="muzzle">Where player 0/1's drawn crossbow points from (shot flashes), or null.</param>
        public HitFeelDirector(CameraRig camera, HitSparkPool sparks, ProceduralSfx sfx, IFighterView[] fighters,
            Func<int, Vector3?> muzzle = null)
        {
            _camera = camera;
            _sparks = sparks;
            _sfx = sfx;
            _fighters = fighters;
            _muzzle = muzzle;
        }

        /// <summary>Simulation speed multiplier (KO slow motion).</summary>
        public float TimeScale => Time.unscaledTime < _slowMoUntil ? KoSlowMoScale : 1f;

        /// <summary>Index of the fighter that was just hit (shakes during hitstop), or -1.</summary>
        public int LastVictim { get; private set; } = -1;

        public void Handle(MatchState s)
        {
            foreach (var e in s.Events) HandleEvent(e);
        }

        private void HandleEvent(FightEvent e)
        {
            var pos = ViewUtil.World(e.X, e.Y);
            switch (e.Type)
            {
                case FightEventType.Hit:
                    OnHit(e, pos);
                    break;
                case FightEventType.Block:
                    LastVictim = 1 - e.Player;
                    _sparks.Spawn(pos, SparkKind.Block, e.Strength);
                    _camera.Shake(0.02f);
                    _sfx.Play(Sfx.Block, 0.8f);
                    break;
                case FightEventType.Throw:
                    LastVictim = 1 - e.Player;
                    _sparks.Spawn(pos, SparkKind.Hit, HitStrength.Heavy);
                    _camera.Shake(0.14f);
                    _camera.Punch(0.08f);
                    _fighters[1 - e.Player].Flash(HitGlow, 0.2f);
                    _sfx.Play(Sfx.HitHeavy);
                    Haptics.Impact(HapticStrength.Heavy);
                    break;
                case FightEventType.Shot:
                    // The crossbow's twang: a puff at the tip, a quick whoosh and a wooden tick.
                    _sparks.Spawn(_muzzle?.Invoke(e.Player) ?? pos, SparkKind.Dust, HitStrength.Light);
                    _sfx.Play(Sfx.Whoosh, 0.9f, 0.1f);
                    _sfx.Play(Sfx.Step, 0.5f, 0.15f);
                    break;
                case FightEventType.Clash:
                    _sparks.Spawn(pos, SparkKind.Block, HitStrength.Medium);
                    _camera.Shake(0.03f);
                    _sfx.Play(Sfx.Block, 0.9f);
                    break;
                case FightEventType.SuperFreeze:
                    _sfx.Play(Sfx.Gong, 0.9f, 0f);
                    _fighters[e.Player].Flash(new Color(1f, 0.8f, 0.3f), 0.25f);
                    Haptics.Impact(HapticStrength.Medium);
                    break;
                case FightEventType.MoveStart:
                    if (e.Strength >= HitStrength.Heavy) _sfx.Play(Sfx.Whoosh, 0.6f, 0.12f);
                    break;
                case FightEventType.KnockdownLand:
                    _sparks.Spawn(pos + new Vector3(0f, 0.1f, 0f), SparkKind.Dust, HitStrength.Light);
                    _camera.Shake(e.Strength >= HitStrength.Heavy ? 0.08f : 0.04f);
                    _sfx.Play(Sfx.Thud);
                    Haptics.Impact(HapticStrength.Light);
                    break;
                case FightEventType.GroundBounce:
                    _sparks.Spawn(pos + new Vector3(0f, 0.1f, 0f), SparkKind.Dust, HitStrength.Heavy);
                    _camera.Shake(0.12f);
                    _camera.Punch(0.05f);
                    _sfx.Play(Sfx.Thud, 1f, 0f);
                    _sfx.Play(Sfx.HitHeavy, 0.5f);
                    Haptics.Impact(HapticStrength.Heavy);
                    break;
                case FightEventType.WallBounce:
                    _sparks.Spawn(pos + new Vector3(0f, 0.9f, 0f), SparkKind.Dust, HitStrength.Heavy);
                    _sparks.Spawn(pos + new Vector3(0f, 0.9f, 0f), SparkKind.Hit, HitStrength.Medium);
                    _camera.Shake(0.15f);
                    _sfx.Play(Sfx.Thud, 1f, 0f);
                    _sfx.Play(Sfx.HitHeavy, 0.6f);
                    Haptics.Impact(HapticStrength.Heavy);
                    break;
                case FightEventType.Land:
                    _sfx.Play(Sfx.Step, 0.8f, 0.1f);
                    break;
                case FightEventType.KO:
                    _slowMoUntil = Time.unscaledTime + KoSlowMoSeconds;
                    _camera.Shake(0.25f);
                    _camera.Punch(0.15f);
                    _sfx.Play(Sfx.Ko, 1f, 0f);
                    Haptics.Impact(HapticStrength.Heavy);
                    break;
                case FightEventType.RoundStart:
                    _sfx.Play(Sfx.Drum, 0.9f, 0f);
                    break;
                case FightEventType.Fight:
                    _sfx.Play(Sfx.Gong, 0.6f, 0f);
                    break;
            }
        }

        private void OnHit(FightEvent e, Vector3 pos)
        {
            LastVictim = 1 - e.Player;
            var kind = e.Strength == HitStrength.Super ? SparkKind.Super : e.Counter ? SparkKind.Counter : SparkKind.Hit;
            _sparks.Spawn(pos, kind, e.Strength);
            _fighters[1 - e.Player].Flash(e.Counter ? CounterGlow : HitGlow, e.Strength >= HitStrength.Heavy ? 0.22f : 0.14f);

            switch (e.Strength)
            {
                case HitStrength.Light:
                    _camera.Shake(0.025f);
                    _sfx.Play(Sfx.HitLight);
                    Haptics.Impact(HapticStrength.Light);
                    break;
                case HitStrength.Medium:
                    _camera.Shake(0.05f);
                    _sfx.Play(Sfx.HitMedium);
                    Haptics.Impact(HapticStrength.Medium);
                    break;
                case HitStrength.Heavy:
                    _camera.Shake(0.1f);
                    _camera.Punch(0.04f);
                    _sfx.Play(Sfx.HitHeavy);
                    Haptics.Impact(HapticStrength.Heavy);
                    break;
                default:
                    _camera.Shake(0.18f);
                    _camera.Punch(0.1f);
                    _sfx.Play(Sfx.HitSuper);
                    Haptics.Impact(HapticStrength.Heavy);
                    break;
            }
            if (e.Counter)
            {
                _camera.Shake(0.06f);
                _sfx.Play(Sfx.Block, 0.5f, 0f); // metallic "ting" layered on counter hits
            }
        }
    }
}
