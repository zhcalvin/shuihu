using System;
using System.Collections.Generic;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Modes;
using Shuihu.Core.Sim;
using Shuihu.Game.Feel;
using Shuihu.Game.Hud;
using Shuihu.Game.Input;
using UnityEngine;

namespace Shuihu.Game.Flow
{
    /// <summary>
    /// The game around the fights: title (with a CPU-vs-CPU demo behind it), the character select
    /// screen, versus results, and the 十八碗 challenge run. Drives the <see cref="FightController"/> through
    /// <see cref="FightSetup"/>s and reads results back from its match state. Also picks the music
    /// for what is on screen (<see cref="Soundtrack"/>).
    /// </summary>
    [RequireComponent(typeof(FightController))]
    public sealed class GameDirector : MonoBehaviour
    {
        private enum Screen { Title, Select, Fighting, VersusResult, ChallengeCard, ChallengeClear, ChallengeFinal }

        private enum TitleItem { Versus, Challenge, Training, Music, Language, Quit }

        /// <summary>Seconds of the final KO / result banner before the result screen opens.</summary>
        private const int ResultDelayFrames = 90;
        private const string BestStagesKey = "shuihu.challenge.bestStages";
        private const string BestScoreKey = "shuihu.challenge.bestScore";

        private static readonly string[] Roster = { CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen, CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing };

        private FightController _fight;
        private Screen _screen;
        private int _cursor;
        private int _you;
        private int _cpu = 1;
        private AiDifficulty _difficulty = AiDifficulty.Normal;
        private CharacterSelect _select;
        private bool _selectForTraining;
        private string _stage = StageIds.Liangshan;
        /// <summary>Focused row on the select screen's ready step: 0 stage, 1 difficulty.</summary>
        private int _readyRow;
        private MusicPlayer _music;
        private ChallengeRun _run;
        private int _stageMaxCombo;
        private bool _newRecord;
        private int _attractRound;
        private readonly List<TitleItem> _titleItems = new List<TitleItem>();

        /// <summary>The background music (for tests and tools).</summary>
        public MusicPlayer Music => _music;

        private void Start()
        {
            _fight = GetComponent<FightController>();
            _fight.MenuRequested += ToTitle;
            _music = MusicPlayer.Create(transform);
            _titleItems.AddRange(new[] { TitleItem.Versus, TitleItem.Challenge, TitleItem.Training, TitleItem.Music, TitleItem.Language });
            // Only native desktop builds can quit; a web page or phone app is closed by the browser / OS.
            bool canQuit = !Application.isEditor && !Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;
            if (canQuit) _titleItems.Add(TitleItem.Quit);
            ToTitle();
        }

        private void OnDestroy()
        {
            if (_fight != null) _fight.MenuRequested -= ToTitle;
        }

        // ---- Screen changes --------------------------------------------------------------------

        private void Show(Screen screen)
        {
            _screen = screen;
            _cursor = 0;
        }

        private void ToTitle()
        {
            Show(Screen.Title);
            _fight.HudVisible = false;
            StartAttract();
        }

        private void StartAttract()
        {
            _attractRound++;
            var p1 = Roster[_attractRound % Roster.Length];
            var p2 = Roster[(_attractRound + 1) % Roster.Length];
            _fight.Begin(FightSetup.Attract(p1, p2, StageIds.ForRound(_attractRound)));
        }

        private void StartFight(FightSetup setup)
        {
            _fight.HudVisible = true;
            _fight.Begin(setup);
            _stageMaxCombo = 0;
            Show(Screen.Fighting);
        }

        private void StartVersus() =>
            StartFight(FightSetup.Versus(Roster[_you], Roster[_cpu], CpuProfiles.LevelOf(_difficulty), _stage));

        /// <summary>Opens the select screen on the last picks (versus, or training with a dummy).</summary>
        private void OpenSelect(bool training)
        {
            _selectForTraining = training;
            _select = CharacterSelect.Start(Roster, SelectScreen.Columns, _you, _cpu);
            Show(Screen.Select);
        }

        private void ApplySelect((CharacterSelect Next, SelectOutcome Outcome) step)
        {
            bool nowReady = step.Next.Step == SelectStep.Ready && _select.Step != SelectStep.Ready;
            _select = step.Next;
            _you = step.Next.Player;
            _cpu = step.Next.Opponent;
            if (nowReady)
            {
                _readyRow = 0;
                _fight.ShowStage(_stage);
            }
            if (step.Outcome == SelectOutcome.Cancel) ToTitle();
            else if (step.Outcome == SelectOutcome.Start) StartSelected();
        }

        private void StartSelected()
        {
            if (_selectForTraining) StartFight(FightSetup.Training(Roster[_you], Roster[_cpu], _stage));
            else StartVersus();
        }

        private void StartChallengeStage()
        {
            var stage = ChallengeRules.StageFor(_run.Stage);
            var config = ChallengeRules.ConfigFor(_run);
            StartFight(new FightSetup(GameMode.Challenge, ChallengeRules.PlayerId, stage.OpponentId, stage.AiLevel, config,
                Stage: StageIds.ForRound(_run.Stage - 1)));
        }

        // ---- Per frame --------------------------------------------------------------------------

        private void Update()
        {
            var s = _fight.State;
            if (s == null) return;
            _music.Play(CurrentCue(s));
            switch (_screen)
            {
                case Screen.Title:
                    if (s.Phase == MatchPhase.MatchOver && s.PhaseFrame >= ResultDelayFrames) StartAttract();
                    break;
                case Screen.Fighting:
                    _stageMaxCombo = Math.Max(_stageMaxCombo, s.P2.ComboHits);
                    if (s.Phase == MatchPhase.MatchOver && s.PhaseFrame >= ResultDelayFrames) OnMatchOver(s);
                    return;
            }
            HandleKeys();
        }

        private MusicCue CurrentCue(MatchState s)
        {
            bool menu = _screen == Screen.Title || _screen == Screen.Select || _screen == Screen.ChallengeCard;
            return Soundtrack.For(menu ? MusicScene.Menu : MusicScene.Fight, _fight.Setup.Stage, s.Phase, s.Winner);
        }

        private void OnMatchOver(MatchState s)
        {
            // The fight stays on screen (winner pose, fallen loser) under the result screen.
            _fight.HudVisible = false;
            if (_fight.Setup.Mode == GameMode.Challenge)
            {
                var outcome = new StageOutcome(
                    Won: s.Winner == 0,
                    HealthLeft: Math.Max(0, s.P1.Health),
                    SecondsLeft: s.TimerSeconds,
                    MaxCombo: _stageMaxCombo,
                    DamageTaken: Math.Max(0, _run.PlayerHealth - s.P1.Health));
                _run = ChallengeRules.Advance(_run, outcome);
                if (outcome.Won) Show(Screen.ChallengeClear);
                else FinishChallenge();
                return;
            }
            Show(Screen.VersusResult);
        }

        private void FinishChallenge()
        {
            int bestStages = PlayerPrefs.GetInt(BestStagesKey, 0);
            int bestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
            _newRecord = _run.TotalScore > bestScore || _run.StagesCleared > bestStages;
            if (_newRecord)
            {
                PlayerPrefs.SetInt(BestStagesKey, Math.Max(bestStages, _run.StagesCleared));
                PlayerPrefs.SetInt(BestScoreKey, Math.Max(bestScore, _run.TotalScore));
                PlayerPrefs.Save();
            }
            Show(Screen.ChallengeFinal);
        }

        // ---- Keyboard -----------------------------------------------------------------------------

        private void HandleKeys()
        {
            if (_screen == Screen.Select)
            {
                HandleSelectKeys();
                return;
            }
            int rows = RowCount();
            if (rows == 0) return;
            if (PlatformInput.WasPressed(GameKey.Up) || (SideBySide() && PlatformInput.WasPressed(GameKey.Left)))
                _cursor = (_cursor + rows - 1) % rows;
            if (PlatformInput.WasPressed(GameKey.Down) || (SideBySide() && PlatformInput.WasPressed(GameKey.Right)))
                _cursor = (_cursor + 1) % rows;
            if (PlatformInput.WasPressed(GameKey.Confirm)) Choose(_cursor);
            else if (PlatformInput.WasPressed(GameKey.Back)) Back();
        }

        /// <summary>
        /// Arrows move the cursor being chosen; once both are picked, ↑↓ pick the stage or difficulty
        /// row and ←→ change it.
        /// </summary>
        private void HandleSelectKeys()
        {
            int dx = (PlatformInput.WasPressed(GameKey.Right) ? 1 : 0) - (PlatformInput.WasPressed(GameKey.Left) ? 1 : 0);
            int dy = (PlatformInput.WasPressed(GameKey.Down) ? 1 : 0) - (PlatformInput.WasPressed(GameKey.Up) ? 1 : 0);
            if (_select.Step == SelectStep.Ready)
            {
                int rows = _selectForTraining ? 1 : 2;
                if (dy != 0) _readyRow = (_readyRow + dy + rows) % rows;
                if (dx != 0 && _readyRow == 0) NudgeStage(dx);
                else if (dx != 0) NudgeDifficulty(dx);
            }
            else if (dx != 0 || dy != 0)
            {
                ApplySelect((_select.Move(dx, dy), SelectOutcome.None));
            }
            if (PlatformInput.WasPressed(GameKey.Confirm)) ApplySelect(_select.Confirm());
            else if (PlatformInput.WasPressed(GameKey.Back)) ApplySelect(_select.Back());
        }

        private bool SideBySide() => _screen == Screen.ChallengeCard || _screen == Screen.ChallengeFinal;

        private int RowCount()
        {
            switch (_screen)
            {
                case Screen.Title: return _titleItems.Count;
                case Screen.VersusResult: return 2;
                case Screen.ChallengeCard: return 2;
                case Screen.ChallengeClear: return 1;
                case Screen.ChallengeFinal: return 2;
                default: return 0;
            }
        }

        private void Back()
        {
            switch (_screen)
            {
                case Screen.VersusResult:
                case Screen.ChallengeCard:
                case Screen.ChallengeFinal:
                    ToTitle();
                    break;
            }
        }

        // ---- Actions (keyboard and mouse share these) ----------------------------------------

        private void Choose(int row)
        {
            switch (_screen)
            {
                case Screen.Title: ChooseTitle(_titleItems[row]); break;
                case Screen.VersusResult:
                    if (row == 0) StartVersus();
                    else ToTitle();
                    break;
                case Screen.ChallengeCard:
                    if (row == 0) StartChallengeStage();
                    else ToTitle();
                    break;
                case Screen.ChallengeClear:
                    if (_run.Over) FinishChallenge();
                    else Show(Screen.ChallengeCard);
                    break;
                case Screen.ChallengeFinal:
                    if (row == 0) BeginChallenge();
                    else ToTitle();
                    break;
            }
        }

        private void ChooseTitle(TitleItem item)
        {
            switch (item)
            {
                case TitleItem.Versus: OpenSelect(training: false); break;
                case TitleItem.Challenge: BeginChallenge(); break;
                case TitleItem.Training: OpenSelect(training: true); break;
                case TitleItem.Music: _music.On = !_music.On; break;
                case TitleItem.Language: Loc.Cycle(); break;
                case TitleItem.Quit: Application.Quit(); break;
            }
        }

        private void BeginChallenge()
        {
            _run = ChallengeRules.Start();
            _fight.HudVisible = false;
            Show(Screen.ChallengeCard);
        }

        private void NudgeStage(int delta)
        {
            _stage = StageIds.Cycle(_stage, delta);
            _fight.ShowStage(_stage);
        }

        private void NudgeDifficulty(int delta)
        {
            int count = Enum.GetValues(typeof(AiDifficulty)).Length;
            _difficulty = (AiDifficulty)(((int)_difficulty + delta + count) % count);
        }

        // ---- Drawing ----------------------------------------------------------------------------

        private void OnGUI()
        {
            if (_fight == null || _screen == Screen.Fighting) return;
            GUI.depth = -10;
            int clicked = -1;
            switch (_screen)
            {
                case Screen.Title:
                    clicked = MenuScreens.Title(_cursor, TitleLabels(), RecordLine());
                    break;
                case Screen.Select:
                    OnSelectClick(SelectScreen.Draw(_select, _difficulty, _selectForTraining, _stage, _readyRow));
                    break;
                case Screen.VersusResult: clicked = MenuScreens.VersusResult(_cursor, _fight.State); break;
                case Screen.ChallengeCard: clicked = ChallengeScreens.StageCard(_cursor, _run); break;
                case Screen.ChallengeClear: clicked = ChallengeScreens.StageClear(_cursor, _run); break;
                case Screen.ChallengeFinal:
                    clicked = ChallengeScreens.Final(_cursor, _run, PlayerPrefs.GetInt(BestStagesKey, 0), PlayerPrefs.GetInt(BestScoreKey, 0), _newRecord);
                    break;
            }
            if (clicked >= 0)
            {
                _cursor = clicked;
                Choose(clicked);
            }
        }

        private void OnSelectClick(SelectClick click)
        {
            switch (click.Kind)
            {
                case SelectClickKind.Pick: ApplySelect(_select.Pick(click.Value)); break;
                case SelectClickKind.Stage:
                    _readyRow = 0;
                    NudgeStage(click.Value);
                    break;
                case SelectClickKind.Difficulty:
                    _readyRow = 1;
                    NudgeDifficulty(click.Value);
                    break;
                case SelectClickKind.Start: StartSelected(); break;
                case SelectClickKind.Back: ApplySelect(_select.Back()); break;
            }
        }

        private List<string> TitleLabels()
        {
            var labels = new List<string>(_titleItems.Count);
            foreach (var item in _titleItems)
            {
                switch (item)
                {
                    case TitleItem.Versus: labels.Add(Loc.T("menu.versus")); break;
                    case TitleItem.Challenge: labels.Add(Loc.T("menu.challenge")); break;
                    case TitleItem.Training: labels.Add(Loc.T("menu.training")); break;
                    case TitleItem.Music: labels.Add(Loc.T(_music.On ? "menu.music.on" : "menu.music.off")); break;
                    case TitleItem.Language: labels.Add(Loc.T("menu.language")); break;
                    case TitleItem.Quit: labels.Add(Loc.T("menu.quit")); break;
                }
            }
            return labels;
        }

        private static string RecordLine()
        {
            int stages = PlayerPrefs.GetInt(BestStagesKey, 0);
            int score = PlayerPrefs.GetInt(BestScoreKey, 0);
            return stages > 0 || score > 0 ? Loc.T("ch.best", stages, score) : null;
        }
    }
}
