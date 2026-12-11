using System.Collections;
using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using BloodDebt.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BloodDebt.Tests.PlayMode
{
    public class BloodDebtM9PlayModeTests
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
            LocalTimeScaleService.Reset();
            MetaSaveService.SetDiskPersistenceEnabledForTests(false);
            MetaSaveService.ResetProfileForTests();
            MetaSaveService.SetDiskPersistenceEnabledForTests(true);
            SettingsService.ResetToDefaults(applyDisplay: false);
            SettingsService.SetDiskPersistenceEnabledForTests(true);
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            RunLaunchConfig.ResetToDefaults();
        }

        [UnityTest]
        public IEnumerator MainMenuCodexAndGallery_NavigateTabsPlayKenBurnsFallbackCutsceneAndSkipCleanly()
        {
            MetaSaveService.SetDiskPersistenceEnabledForTests(false);
            MetaSaveService.ResetProfileForTests();
            SettingsService.SetDiskPersistenceEnabledForTests(false);

            AsyncOperation op = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            MenuBackdropVideoController backdrop = Object.FindAnyObjectByType<MenuBackdropVideoController>();
            CodexPresenter codex = Object.FindAnyObjectByType<CodexPresenter>(FindObjectsInactive.Include);
            GalleryPresenter gallery = Object.FindAnyObjectByType<GalleryPresenter>(FindObjectsInactive.Include);
            CutscenePlayerController cgPlayer = Object.FindAnyObjectByType<CutscenePlayerController>(FindObjectsInactive.Include);

            Assert.IsNotNull(backdrop);
            Assert.IsNotNull(codex);
            Assert.IsNotNull(gallery);
            Assert.IsNotNull(cgPlayer);

            // 1. Codex: open, switch all 4 tabs & entries cleanly, then close
            codex.Open();
            yield return null;
            Assert.IsTrue(codex.IsOpen);
            for (int tab = 0; tab < 4; tab++)
            {
                codex.SelectTab(tab);
                Assert.AreEqual(tab, codex.ActiveTabIndex);
                codex.SelectEntry(1);
                yield return null;
            }
            codex.Close();
            yield return null;
            Assert.IsFalse(codex.IsOpen);

            // 2. Gallery: open & play CG_01_Opening (falls back cleanly to Ken Burns if no .mp4 present)
            gallery.Open();
            yield return null;
            Assert.IsTrue(gallery.IsOpen);
            gallery.PlayCardForTest(1); // CutsceneId.Opening
            yield return null;

            Assert.IsTrue(cgPlayer.IsPlaying, "CutscenePlayerController must play Opening reel from Gallery.");
            Assert.AreEqual(CutsceneId.Opening, cgPlayer.ActiveCutsceneId);

            // Toggle language mid-cutscene -> zero errors
            LocalizationService.SetLanguage(GameLanguage.En);
            yield return null;
            LocalizationService.SetLanguage(GameLanguage.ZhHans);

            cgPlayer.SkipImmediate();
            yield return null;
            Assert.IsFalse(cgPlayer.IsPlaying, "SkipImmediate must end cutscene cleanly.");
            gallery.Close();
            Assert.IsFalse(gallery.IsOpen);
        }

        [UnityTest]
        public IEnumerator GameplayCutscenePlayer_UnlocksCutscenesOnStageTransitionAndPausesCleanlyOnManualPlay()
        {
            MetaSaveService.SetDiskPersistenceEnabledForTests(false);
            MetaSaveService.ResetProfileForTests();
            SettingsService.SetDiskPersistenceEnabledForTests(false);
            SettingsService.MarkTutorialCompleted(true, save: false);
            RunLaunchConfig.ConfigureFullRun(20260901, oathTier: 0);

            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return new WaitForFixedUpdate();

            RunSessionController session = Object.FindAnyObjectByType<RunSessionController>();
            IntroSequencePresenter intro = Object.FindAnyObjectByType<IntroSequencePresenter>();
            CutscenePlayerController cgPlayer = Object.FindAnyObjectByType<CutscenePlayerController>(FindObjectsInactive.Include);

            Assert.IsNotNull(session);
            Assert.IsNotNull(cgPlayer);
            if (intro != null && intro.IsIntroActive) intro.SkipIntro();

            Assert.IsFalse(MetaSaveService.IsCutsceneUnlocked(CutsceneId.Act2Fortress));

            // Advance from Act I -> Act II unlocks Act2Fortress in MetaSaveService
            Assert.IsTrue(session.AdvanceAfterAltar());
            yield return null;
            Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.Act2Fortress),
                "Advancing into Act II must unlock CutsceneId.Act2Fortress.");

            // Play Act2Fortress explicitly on Gameplay_Run -> freezes Time.timeScale & restores cleanly on skip
            Assert.IsTrue(cgPlayer.PlayCutsceneById(CutsceneId.Act2Fortress));
            yield return null;
            Assert.IsTrue(cgPlayer.IsPlaying);
            Assert.AreEqual(0f, Time.timeScale, 0.01f);
            Assert.IsTrue(GameEventBus.IsGamePaused);

            cgPlayer.SkipImmediate();
            yield return null;
            Assert.IsFalse(cgPlayer.IsPlaying);
            Assert.AreEqual(1.0f, Time.timeScale, 0.01f);
            Assert.IsFalse(GameEventBus.IsGamePaused);
        }
    }
}
