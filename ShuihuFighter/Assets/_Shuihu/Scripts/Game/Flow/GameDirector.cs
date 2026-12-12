using System;
using System.Collections.Generic;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Modes;
using Shuihu.Core.Sim;
using Shuihu.Game.Hud;
using Shuihu.Game.Input;
using UnityEngine;

namespace Shuihu.Game.Flow
{
    /// <summary>
    /// The game around the fights: title (with a CPU-vs-CPU demo behind it), versus setup and
    /// results, and the 十八碗 challenge run. Drives the <see cref="FightController"/> through
    /// <see cref="FightSetup"/>s and reads results back from its match state.
    /// </summary>
    [RequireComponent(typeof(FightController))]
    public sealed class GameDirector : MonoBehaviour
    {
        private enum Screen { Title, VersusSetup, Fighting, VersusResult, ChallengeCard, ChallengeClear, ChallengeFinal }

        private enum TitleItem { Versus, Challenge, Training, Language, Quit }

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
        private ChallengeRun _run;
        private int _stageMaxCombo;
        private bool _newRecord;
        private int _attractRound;
        private readonly List<TitleItem> _titleItems = new List<TitleItem>();

        private void Start()
        {
            _fight = GetComponent<FightController>();
            _fight.MenuRequested += ToTitle;
            _titleItems.AddRange(new[] { TitleItem.Versus, TitleItem.Challenge, TitleItem.Training, TitleItem.Language });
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
            _fight.Begin(FightSetup.Attract(p1, p2));
        }

        private void StartFight(FightSetup setup)
        {
            _fight.HudVisible = true;
            _fight.Begin(setup);
            _stageMaxCombo = 0;
            Show(Screen.Fighting);
        }

        private void StartVersus() =>
            StartFight(FightSetup.Versus(Roster[_you], Roster[_cpu], CpuProfiles.LevelOf(_difficulty)));

        private void StartChallengeStage()
        {
            var stage = ChallengeRules.StageFor(_run.Stage);
            var config = ChallengeRules.ConfigFor(_run);
            StartFight(new FightSetup(GameMode.Challenge, ChallengeRules.PlayerId, stage.OpponentId, stage.AiLevel, config));
        }

        // ---- Per frame --------------------------------------------------------------------------

        private void Update()
        {
            var s = _fight.State;
            if (s == null) return;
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
            int rows = RowCount();
            if (rows == 0) return;
            if (PlatformInput.WasPressed(GameKey.Up) || (SideBySide() && PlatformInput.WasPressed(GameKey.Left)))
                _cursor = (_cursor + rows - 1) % rows;
            if (PlatformInput.WasPressed(GameKey.Down) || (SideBySide() && PlatformInput.WasPressed(GameKey.Right)))
                _cursor = (_cursor + 1) % rows;
            if (_screen == Screen.VersusSetup)
            {
                if (PlatformInput.WasPressed(GameKey.Left)) Nudge(_cursor, -1);
                if (PlatformInput.WasPressed(GameKey.Right)) Nudge(_cursor, 1);
            }
            if (PlatformInput.WasPressed(GameKey.Confirm)) Choose(_cursor);
            else if (PlatformInput.WasPressed(GameKey.Back)) Back();
        }

        private bool SideBySide() => _screen == Screen.ChallengeCard || _screen == Screen.ChallengeFinal;

        private int RowCount()
        {
            switch (_screen)
            {
                case Screen.Title: return _titleItems.Count;
                case Screen.VersusSetup: return 5;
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
                case Screen.VersusSetup:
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
                case Screen.VersusSetup:
                    if (row == 3) StartVersus();
                    else if (row == 4) ToTitle();
                    else Nudge(row, 1);
                    break;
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
                case TitleItem.Versus: Show(Screen.VersusSetup); break;
                case TitleItem.Challenge: BeginChallenge(); break;
                case TitleItem.Training: StartFight(FightSetup.Training(Roster[_you], Roster[_cpu])); break;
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

        private void Nudge(int row, int delta)
        {
            int n = Roster.Length;
            if (row == 0) _you = (_you + delta + n) % n;
            else if (row == 1) _cpu = (_cpu + delta + n) % n;
            else if (row == 2)
            {
                int count = Enum.GetValues(typeof(AiDifficulty)).Length;
                _difficulty = (AiDifficulty)(((int)_difficulty + delta + count) % count);
            }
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
                case Screen.VersusSetup:
                {
                    var click = MenuScreens.VersusSetup(_cursor, Loc.CharacterName(Roster[_you]), Loc.CharacterName(Roster[_cpu]), _difficulty);
                    if (click.Any && click.Delta != 0)
                    {
                        _cursor = click.Row;
                        Nudge(click.Row, click.Delta);
                    }
                    else if (click.Any) clicked = click.Row;
                    break;
                }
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
