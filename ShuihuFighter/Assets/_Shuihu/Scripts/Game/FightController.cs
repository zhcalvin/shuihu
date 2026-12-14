using System;
using Shuihu.Core;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;
using Shuihu.Core.Training;
using Shuihu.Game.Feel;
using Shuihu.Game.Flow;
using Shuihu.Game.Hud;
using Shuihu.Game.Input;
using Shuihu.Game.View;
using UnityEngine;

namespace Shuihu.Game
{
    /// <summary>
    /// Runs one fight: builds the stage, then the deterministic simulation at a fixed 60 Hz
    /// (independent of render rate), feeding its state to the views and HUD. Which fight to run
    /// comes from a <see cref="FightSetup"/>, chosen by the <see cref="GameDirector"/> menus (added
    /// automatically). Drop this on an empty GameObject, or use the menu Shuihu → 创建原型场景.
    /// </summary>
    public sealed class FightController : MonoBehaviour
    {
        private const float TickSeconds = 1f / Units.FramesPerSecond;
        private const int MaxTicksPerFrame = 4;

        [SerializeField] private string p1Character = CharacterIds.WuSong;
        [SerializeField] private string p2Character = CharacterIds.LinChong;
        [SerializeField] private bool startInTraining = true;
        [SerializeField, Range(1, CpuProfiles.MaxLevel)] private int cpuDifficulty = 3;
        [Tooltip("Add the title / mode-select menus. Off = boot straight into a fight (tests, tools).")]
        [SerializeField] private bool withMenus = true;

        private FightSetup _setup;

        private MatchState _state;
        private CpuBrain _cpu;
        private CpuBrain _p1Cpu;
        private CpuMode _dummyMode = CpuMode.Idle;
        private FrameAdvantageTracker _advantage = new FrameAdvantageTracker();
        private bool _training;
        private bool _paused;
        private float _accumulator;
        private string _error;
        private uint _seed = 1;
        private bool _showMoveList;
        private int _trialIndex = -1;
        private TrialProgress _trial;

        /// <summary>Current simulation snapshot (read-only view for tests and tools).</summary>
        public MatchState State => _state;

        /// <summary>True once the simulation hit an exception and stopped.</summary>
        public bool HasError => _error != null;

        /// <summary>Attract / demo mode: the CPU also plays P1. Toggle at any time.</summary>
        public bool P1IsCpu { get; set; }

        /// <summary>The fight being played.</summary>
        public FightSetup Setup => _setup;

        /// <summary>False hides the fight HUD (attract mode behind the menus).</summary>
        public bool HudVisible { get; set; } = true;

        /// <summary>The player chose "back to menu" in the pause menu.</summary>
        public event Action MenuRequested;

        /// <summary>Starts a new match in versus (CPU opponent) or training mode with the current fighters.</summary>
        public void Restart(bool training)
        {
            var setup = training
                ? FightSetup.Training(p1Character, p2Character, _setup.Stage)
                : FightSetup.Versus(p1Character, p2Character, cpuDifficulty, _setup.Stage);
            Begin(setup with { P1IsCpu = P1IsCpu });
        }

        /// <summary>Starts the fight described by <paramref name="setup"/>.</summary>
        public void Begin(FightSetup setup)
        {
            _setup = setup ?? throw new ArgumentNullException(nameof(setup));
            p1Character = setup.P1;
            p2Character = setup.P2;
            _training = setup.IsTraining;
            P1IsCpu = setup.P1IsCpu;
            _paused = false;
            _showMoveList = false;
            _trialIndex = -1;
            StartMatch();
        }

        public void SetPaused(bool paused) => _paused = paused;

        /// <summary>The stage on screen (the select screen previews a pick behind the menus).</summary>
        public string Stage => _stages?.Current;

        /// <summary>Swaps the scenery without restarting the fight (stage preview).</summary>
        public void ShowStage(string stageId) => _stages?.Show(stageId);

        private PlayerInputReader _input;
        private CameraRig _camera;
        private IFighterView[] _fighters;
        private HitboxDebugView _hitboxes;
        private LassoRopeView _ropes;
        private ProjectileView _bolts;
        private HitFeelDirector _feel;
        private FightHud _hud;
        private Transform _world;
        private HitSparkPool _sparks;
        private ProceduralSfx _sfx;
        private StageSet _stages;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Loc.Init();

            _training = startInTraining;
            _setup = startInTraining
                ? FightSetup.Training(p1Character, p2Character)
                : FightSetup.Versus(p1Character, p2Character, cpuDifficulty);
            _input = new PlayerInputReader();
            _hud = new FightHud();
            BuildStaticWorld();
            StartMatch();
            if (withMenus && GetComponent<GameDirector>() == null) gameObject.AddComponent<GameDirector>();
        }

        private void BuildStaticWorld()
        {
            var config = MatchConfig.Default;
            var lightGo = new GameObject("Sun Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.52f);

            _stages = new StageSet(transform, config, sun);
            _camera = CameraRig.Create(transform, config);
            _sparks = HitSparkPool.Create(transform);
            _sfx = ProceduralSfx.Create(transform);
            _hitboxes = HitboxDebugView.Create(transform);
            _ropes = LassoRopeView.Create(transform);
            _bolts = ProjectileView.Create(transform);
        }

        private void StartMatch()
        {
            _stages.Show(_setup.Stage);
            if (_world != null) Destroy(_world.gameObject);
            _world = new GameObject("Fighters").transform;
            _world.SetParent(transform, false);
            _fighters = new[]
            {
                FighterViews.Create(_world, p1Character, 0),
                FighterViews.Create(_world, p2Character, 1, alternate: p1Character == p2Character),
            };
            _feel = new HitFeelDirector(_camera, _sparks, _sfx, _fighters, Muzzle);

            _state = MatchFactory.Create(p1Character, p2Character, _setup.Config);
            _cpu = CpuBrain.Create(_training ? _dummyMode : CpuMode.Fighter, _setup.CpuLevel, _seed++);
            _p1Cpu = CpuBrain.Create(CpuMode.Fighter, _setup.CpuLevel, _seed++);
            _advantage = new FrameAdvantageTracker();
            _accumulator = 0f;
            _error = null;
            _hud.Reset();
            _trial = TrialFor(_trialIndex);
        }

        private void Update()
        {
            HandleShortcuts();
            _input.Poll();
            _input.Touch.SuperReady = _state.P1.Meter >= CombatTuning.MeterPerBar;

            if (!_paused && _error == null)
            {
                _accumulator += FrameClock.Delta * _feel.TimeScale;
                int ticks = 0;
                while (_accumulator >= TickSeconds && ticks < MaxTicksPerFrame)
                {
                    SimulateTick();
                    _accumulator -= TickSeconds;
                    ticks++;
                }
                if (ticks == MaxTicksPerFrame) _accumulator = 0f; // don't spiral after a hitch
            }
            Render();
        }

        private void SimulateTick()
        {
            try
            {
                var p1 = _input.Consume();
                if (P1IsCpu)
                {
                    var demo = CpuController.Think(_p1Cpu, _state, 0);
                    _p1Cpu = demo.Brain;
                    p1 = demo.Input;
                }
                var cpu = CpuController.Think(_cpu, _state, 1);
                _cpu = cpu.Brain;
                _state = FightSimulator.Step(_state, p1, cpu.Input);
                _feel.Handle(_state);
                _hud.Observe(_state);
                _advantage = _advantage.Observe(_state);
                if (_trial != null) _trial = ComboTrialTracker.Update(_trial, _state, 0);
            }
            catch (Exception ex)
            {
                // Never keep running on a corrupted state: stop, log with context, show on screen.
                Debug.LogError($"[Shuihu] Simulation error at frame {_state.Frame}: {ex}");
                _error = "Simulation error — see console (frame " + _state.Frame + ")";
            }
        }

        /// <summary>Right hand of a rigged fighter (the mocap throw casts with it), or null.</summary>
        private Vector3? ThrowingHand(int player) =>
            _fighters != null && _fighters[player] is RiggedFighterView rigged ? rigged.HandPosition(right: true) : null;

        /// <summary>Tip of a rigged fighter's drawn crossbow, or null.</summary>
        private Vector3? Muzzle(int player) =>
            _fighters != null && _fighters[player] is RiggedFighterView rigged ? rigged.Muzzle : null;

        private void Render()
        {
            bool shaking = _state.Hitstop > 0;
            _fighters[0].Render(_state.P1, shaking && _feel.LastVictim == 0);
            _fighters[1].Render(_state.P2, shaking && _feel.LastVictim == 1);
            _ropes.Render(_state, ThrowingHand);
            _bolts.Render(_state, Muzzle);
            _hitboxes.Render(_state);
            _camera.Tick(_state, FrameClock.Delta);
            _hud.Tick(_state);
        }

        private void OnGUI()
        {
            if (_hud == null || _state == null) return; // not booted yet, or a script reload during Play mode
            if (!HudVisible) return;
            var ctx = new HudContext(_training, _paused, _hitboxes.Visible, _dummyMode, _advantage, _error, withMenus);
            var action = _hud.Draw(_state, ctx);
            // Touch buttons first, so the move list and combo trials stay readable on top of them.
            if (!_paused) _input.Touch.Draw();
            if (!_paused) DrawTrainingPanels();
            if (action != HudAction.None) Apply(action);
        }

        private void HandleShortcuts()
        {
            if (!HudVisible) return; // attract mode behind the menus: the director owns the keys
            if (PlatformInput.WasPressed(GameKey.Pause)) Apply(_paused ? HudAction.Resume : HudAction.Pause);
            if (_training && PlatformInput.WasPressed(GameKey.Restart)) Apply(HudAction.Restart);
            if (_training && !withMenus && PlatformInput.WasPressed(GameKey.SwitchMode)) Apply(HudAction.SwitchMode);
            if (_training && PlatformInput.WasPressed(GameKey.SwapCharacters)) Apply(HudAction.Swap);
            if (PlatformInput.WasPressed(GameKey.ToggleHitboxes)) Apply(HudAction.ToggleHitboxes);
            if (PlatformInput.WasPressed(GameKey.CycleDummy)) Apply(HudAction.CycleDummy);
            if (PlatformInput.WasPressed(GameKey.Language)) Apply(HudAction.Language);
            if (PlatformInput.WasPressed(GameKey.ToggleTouch)) _input.Touch.Visible = !_input.Touch.Visible;
            if (PlatformInput.WasPressed(GameKey.MoveList)) Apply(HudAction.MoveList);
            if (PlatformInput.WasPressed(GameKey.NextTrial)) Apply(HudAction.NextTrial);
        }

        private void Apply(HudAction action)
        {
            switch (action)
            {
                case HudAction.Pause: _paused = true; break;
                case HudAction.Resume: _paused = false; break;
                case HudAction.Restart:
                    _paused = false;
                    StartMatch();
                    break;
                case HudAction.SwitchMode:
                    Restart(!_training);
                    break;
                case HudAction.Swap:
                    Begin(_setup with { P1 = p2Character, P2 = p1Character });
                    break;
                case HudAction.Menu:
                    _paused = false;
                    MenuRequested?.Invoke();
                    break;
                case HudAction.ToggleHitboxes: _hitboxes.Visible = !_hitboxes.Visible; break;
                case HudAction.CycleDummy:
                    if (!_training) break;
                    _dummyMode = (CpuMode)(((int)_dummyMode + 1) % Enum.GetValues(typeof(CpuMode)).Length);
                    _cpu = CpuBrain.Create(_dummyMode, cpuDifficulty, _seed++);
                    break;
                case HudAction.Language: Loc.Cycle(); break;
                case HudAction.MoveList:
                    _showMoveList = !_showMoveList;
                    _paused = false;
                    break;
                case HudAction.NextTrial:
                    if (!_training) break;
                    _paused = false;
                    _showMoveList = false;
                    int count = ComboTrials.For(p1Character).Count;
                    _trialIndex = _trialIndex + 1 >= count ? -1 : _trialIndex + 1;
                    _trial = TrialFor(_trialIndex);
                    break;
            }
        }

        /// <summary>Fresh progress for trial <paramref name="index"/> of P1's character (training only), or null.</summary>
        private TrialProgress TrialFor(int index)
        {
            if (!_training || index < 0) return null;
            var trials = ComboTrials.For(p1Character);
            if (index >= trials.Count) return null;
            return ComboTrialTracker.Start(trials[index]);
        }

        private void DrawTrainingPanels()
        {
            float w = Screen.width / GuiKit.Scale;
            var def = CharacterRegistry.Get(p1Character);
            if (_trial != null) TrainingPanels.DrawTrial(_trial, _trialIndex, ComboTrials.For(p1Character).Count, def);
            if (_showMoveList) TrainingPanels.DrawMoveList(def, w);
        }
    }
}
