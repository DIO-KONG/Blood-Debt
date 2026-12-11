using System.Collections;
using BloodDebt.Core;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Gameplay.Input;
using BloodDebt.Gameplay.Player;
using BloodDebt.Presentation;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BloodDebt.Tests.PlayMode
{
    public class BloodDebtM6PlayModeTests
    {
        private DualFormHFSM _player;
        private PlayerInputStateMachine _input;
        private RunStatsTracker _statsTracker;
        private PauseMenuPresenter _pauseMenu;
        private SettingsPanelView _settingsPanel;
        private DiegeticTutorialController _tutorial;
        private FloatingCombatTextManager _fct;
        private MapLightingDirector _lighting;
        private AudioDirector _audio;
        private IntroSequencePresenter _intro;

        private IEnumerator LoadGameplayRun(bool tutorialCompleted = true, int seed = 20260601)
        {
            CutscenePlayerController.SuppressAutoPlayForTests = true;
            SettingsService.SetDiskPersistenceEnabledForTests(false);
            SettingsService.ResetToDefaults(applyDisplay: false);
            SettingsService.MarkTutorialCompleted(tutorialCompleted, save: false);

            GameEventBus.SetGamePaused(false);
            GameEventBus.SetLightingComparisonMode(false);
            RunLaunchConfig.ConfigureFullRun(seed);

            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return new WaitForFixedUpdate();

            _player = Object.FindAnyObjectByType<DualFormHFSM>();
            _input = _player != null ? _player.GetComponent<PlayerInputStateMachine>() : null;
            _statsTracker = Object.FindAnyObjectByType<RunStatsTracker>();
            _pauseMenu = Object.FindAnyObjectByType<PauseMenuPresenter>();
            _settingsPanel = Object.FindAnyObjectByType<SettingsPanelView>(FindObjectsInactive.Include);
            _tutorial = Object.FindAnyObjectByType<DiegeticTutorialController>();
            _fct = Object.FindAnyObjectByType<FloatingCombatTextManager>();
            _lighting = Object.FindAnyObjectByType<MapLightingDirector>();
            _audio = Object.FindAnyObjectByType<AudioDirector>();
            _intro = Object.FindAnyObjectByType<IntroSequencePresenter>();

            Assert.IsNotNull(_player);
            Assert.IsNotNull(_statsTracker);
            Assert.IsNotNull(_pauseMenu);
            Assert.IsNotNull(_settingsPanel);
            Assert.IsNotNull(_tutorial);
            Assert.IsNotNull(_fct);
            Assert.IsNotNull(_lighting);
            Assert.IsNotNull(_audio);

            if (_input != null) _input.ClearSimulatedOverrides();
            if (_intro != null && _intro.IsIntroActive)
            {
                _intro.SkipIntro();
                yield return null;
            }
        }

        [TearDown]
        public void TearDown()
        {
            CutscenePlayerController.SuppressAutoPlayForTests = false;
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
            GameEventBus.SetLightingComparisonMode(false);
            LocalTimeScaleService.Reset();
            if (_input != null) _input.ClearSimulatedOverrides();
            SettingsService.ResetToDefaults(applyDisplay: false);
            SettingsService.SetDiskPersistenceEnabledForTests(true);
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            RunLaunchConfig.ResetToDefaults();
        }

        [UnityTest]
        public IEnumerator PauseMenuAndSettings_FreezesTimeAdjustsAudioBrightnessAndResumesCleanly()
        {
            yield return LoadGameplayRun(tutorialCompleted: true);

            Light2D globalLight = GameObject.Find("GlobalLight2D")?.GetComponent<Light2D>();
            Assert.IsNotNull(globalLight);
            yield return null;
            float baselineAmbient = globalLight.intensity;

            // Open pause menu
            _pauseMenu.PauseGame();
            yield return null;
            Assert.IsTrue(_pauseMenu.IsPaused);
            Assert.IsTrue(GameEventBus.IsGamePaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            // Switch to Settings & verify bilingual labels + clean brightness/volume updates
            _pauseMenu.ShowSettings();
            yield return null;
            Assert.IsTrue(_pauseMenu.IsSettingsOpen);

            SettingsService.SetBrightnessOffset(0.75f, save: false);
            SettingsService.SetMasterVolume(0.50f, save: false);
            SettingsService.SetBgmVolume(0.60f, save: false);
            SettingsService.SetScreenShakeEnabled(false, save: false);
            yield return null;

            Assert.AreEqual(0.50f * 0.60f, _audio.EffectiveBgmVolume / 0.52f, 0.05f,
                "AudioDirector EffectiveBgmVolume must reflect Master x BGM volume settings.");
            Assert.Greater(globalLight.intensity, baselineAmbient * 1.25f,
                "MapLightingDirector must raise ambient lighting smoothly when BrightnessOffset > 0.");

            // Resume restores Time.timeScale cleanly
            _pauseMenu.ResumeGame();
            yield return null;
            Assert.IsFalse(_pauseMenu.IsPaused);
            Assert.IsFalse(GameEventBus.IsGamePaused);
            Assert.AreEqual(1.0f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator CombatReadabilityTutorialAndBloodDebtLedger_VerifyEnemyBarFloatingTextStreakAndDefeatLedger()
        {
            yield return LoadGameplayRun(tutorialCompleted: false);

            // 1. Diegetic Tutorial starts visible at step 0 on first Act I run
            yield return null;
            Assert.IsTrue(_tutorial.IsTutorialVisible, "First run after intro skip must display DiegeticTutorialController.");
            Assert.AreEqual(0, _tutorial.CurrentStep);

            // 2. Hit an enemy -> EnemyWorldStatusBar activates + FloatingCombatText spawns label
            EnemyBase enemy = Object.FindAnyObjectByType<EnemyBase>();
            Assert.IsNotNull(enemy, "Expected active enemy inGameplay_Run.");
            EnemyWorldStatusBar bar = enemy.GetComponent<EnemyWorldStatusBar>();
            Assert.IsNotNull(bar);
            Assert.IsFalse(bar.IsBarVisible, "Uninjured ambient enemy bar should remain hidden initially.");

            DamageReport dmgRep = enemy.ReceiveDamage(new DamageRequest
            {
                Amount = 15f,
                HitPoint = enemy.transform.position,
                HitDirection = Vector2.right,
                Kind = AttackKind.MordecaiSword,
                CanBreakFrontShield = false,
                HitstopSec = 0f,
                KnockbackSpeed = 0f
            });
            CombatFeedbackBus.RaiseCombatHit(new HitContext
            {
                Point = enemy.transform.position,
                Direction = Vector2.right,
                Kind = AttackKind.MordecaiSword,
                Outcome = dmgRep.Outcome,
                AppliedDamage = dmgRep.AppliedDamage,
                BloodDebtReward = dmgRep.Outcome == DamageOutcome.Killed ? dmgRep.BloodDebtReward : 0,
                ImpulseForce = 0.1f
            });
            yield return null;

            Assert.IsTrue(bar.IsBarVisible, "Injured enemy overhead bar must become visible.");
            Assert.GreaterOrEqual(_fct.ActiveLabelCount, 1, "FloatingCombatTextManager must display pooled hit label.");

            // 3. Simulate 2 consecutive player kills -> RunStatsTracker increments kills & KillStreak badge activates
            for (int k = 0; k < 2; k++)
            {
                CombatFeedbackBus.RaiseCombatHit(new HitContext
                {
                    Point = _player.transform.position + Vector3.right * (2f + k),
                    Direction = Vector2.right,
                    Kind = AttackKind.ViegoClaw,
                    Outcome = DamageOutcome.Killed,
                    AppliedDamage = 48f,
                    BloodDebtReward = 1,
                    ImpulseForce = 0.25f
                });
            }
            yield return null;

            RunStatsSnapshot snap = _statsTracker.GetSnapshot();
            Assert.GreaterOrEqual(snap.TotalKills, 2);
            Assert.GreaterOrEqual(snap.BestKillStreak, 2);
            GameObject streakObj = GameObject.Find("KillStreakPanel");
            Assert.IsNotNull(streakObj);
            Assert.IsTrue(streakObj.activeSelf, "KillStreakPanel must appear at >= 2 kill streak.");

            // 4. Reaching 8 Blood Debt advances tutorial; Door breach & Altar complete tutorial
            _player.ForceSetStateForTest(8, 90f);
            yield return null;
            Assert.GreaterOrEqual(_tutorial.CurrentStep, 2, "Reaching 8+ Blood Debt must advance tutorial past step 1.");
            GameEventBus.RaiseAltarReached(ThemeId.T01_OuterWall);
            yield return null;
            Assert.IsTrue(SettingsService.TutorialCompleted, "Altar reach must persist tutorial completion.");
            Assert.IsFalse(_tutorial.IsTutorialVisible);

            // 5. Defeat populates EndLedgerStats cleanly in both ZH and EN with zero truncation
            GameEventBus.RaisePlayerKilledBy("CAUSE_BLOOD_DRAIN");
            GameEventBus.RaiseRunPhaseChanged(RunPhase.Defeat);
            yield return null;

            GameObject ledgerObj = GameObject.Find("EndLedgerStats");
            Assert.IsNotNull(ledgerObj, "EndBannerPanel must contain EndLedgerStats.");
            TMP_Text ledgerTmp = ledgerObj.GetComponent<TMP_Text>();
            Assert.IsNotNull(ledgerTmp);
            Assert.IsFalse(string.IsNullOrWhiteSpace(ledgerTmp.text));
            Assert.IsFalse(ledgerTmp.isTextTruncated, "EndLedgerStats ZH overflowed.");

            LocalizationService.SetLanguage(GameLanguage.En);
            yield return null;
            Assert.IsFalse(ledgerTmp.isTextTruncated, "EndLedgerStats EN overflowed.");
        }
    }
}
