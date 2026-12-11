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
            CutscenePlayerController.SuppressAutoPlayForTests = false;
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
        public IEnumerator MainMenuCodexGalleryAndBackdrop_SwitchBetweenPreClearAndPostClearTakeover()
        {
            CutscenePlayerController.SuppressAutoPlayForTests = false;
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
            Assert.IsFalse(backdrop.IsShowingPostClearBackdrop, "Fresh profile must display pre-clear menu backdrop.");
            Assert.AreEqual("menu", backdrop.ActiveBackdropSprite.name);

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

            // 2. Gallery: play CG_01_Opening multi-slide sequence & toggle language mid-cutscene
            gallery.Open();
            yield return null;
            Assert.IsTrue(gallery.IsOpen);
            gallery.PlayCardForTest(1); // CutsceneId.Opening
            yield return null;

            Assert.IsTrue(cgPlayer.IsPlaying, "CutscenePlayerController must play Opening reel from Gallery.");
            Assert.IsTrue(cgPlayer.IsUsingSlideSequence, "Opening reel must play multi-slide CG sequence.");
            Assert.AreEqual(CutsceneId.Opening, cgPlayer.ActiveCutsceneId);

            LocalizationService.SetLanguage(GameLanguage.En);
            yield return null;
            LocalizationService.SetLanguage(GameLanguage.ZhHans);

            cgPlayer.SkipImmediate();
            yield return null;
            Assert.IsFalse(cgPlayer.IsPlaying);
            gallery.Close();

            // 3. Clearing campaign permanently switches MainMenu backdrop to ending_viego_killed_mordcai
            MetaSaveService.MarkCutsceneUnlocked(CutsceneId.EndingNormal);
            yield return null;
            Assert.IsTrue(MetaSaveService.HasClearedCampaign);
            Assert.IsTrue(backdrop.IsShowingPostClearBackdrop, "Post-clear campaign must replace MainMenu backdrop.");
            Assert.AreEqual("ending_viego_killed_mordcai", backdrop.ActiveBackdropSprite.name);
        }

        [UnityTest]
        public IEnumerator FullCampaignCgFlow_PlaysOpeningAct2StrobeAct3AndSingleEndingThenReplacesMenuBackdrop()
        {
            CutscenePlayerController.SuppressAutoPlayForTests = false;
            MetaSaveService.SetDiskPersistenceEnabledForTests(false);
            MetaSaveService.ResetProfileForTests();
            SettingsService.SetDiskPersistenceEnabledForTests(false);
            SettingsService.MarkTutorialCompleted(true, save: false);
            RunLaunchConfig.ConfigureFullRun(20260901, oathTier: 0);

            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            RunSessionController session = Object.FindAnyObjectByType<RunSessionController>();
            CutscenePlayerController cgPlayer = Object.FindAnyObjectByType<CutscenePlayerController>(FindObjectsInactive.Include);
            Assert.IsNotNull(session);
            Assert.IsNotNull(cgPlayer);

            // 1. Before Act I (Crypt): Opening CG auto-plays & freezes gameplay cleanly
            Assert.IsTrue(cgPlayer.IsPlaying, "Launching FullThreeThemeRun must auto-play Act I Opening CG.");
            Assert.IsTrue(cgPlayer.IsUsingSlideSequence);
            Assert.AreEqual(CutsceneId.Opening, cgPlayer.ActiveCutsceneId);
            Assert.AreEqual(ThemeId.T03_AlchemicalCrypt, session.Stitcher.CurrentThemeId, "Act I must be Alchemical Crypt.");
            Assert.AreEqual(0f, Time.timeScale, 0.01f);
            cgPlayer.SkipImmediate();
            yield return null;
            Assert.AreEqual(1.0f, Time.timeScale, 0.01f);

            // 2. Act I -> Act II (Outer Wall): Act II Outer Gate CG auto-plays
            Assert.IsTrue(session.AdvanceAfterAltar());
            yield return null;
            Assert.AreEqual(ThemeId.T01_OuterWall, session.Stitcher.CurrentThemeId, "Act II must be Outer Wall.");
            Assert.IsTrue(cgPlayer.IsPlaying);
            Assert.AreEqual(CutsceneId.Act2Fortress, cgPlayer.ActiveCutsceneId);
            Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.Act2Fortress));
            cgPlayer.SkipImmediate();
            yield return null;

            // 3. Act II -> Act III (Blood Fortress): Act III Belfry madness strobe CG auto-plays
            Assert.IsTrue(session.AdvanceAfterAltar());
            yield return null;
            Assert.AreEqual(ThemeId.T02_BloodFortress, session.Stitcher.CurrentThemeId, "Act III must be Blood Fortress.");
            Assert.IsTrue(cgPlayer.IsPlaying);
            Assert.AreEqual(CutsceneId.Act3Crypt, cgPlayer.ActiveCutsceneId);
            Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.Act3Crypt));
            cgPlayer.SkipImmediate();
            yield return null;

            // 4. Victory triggers single ending (EndingNormal) and unlocks MainMenu takeover
            session.Player.CompleteFinalVictory();
            yield return null;
            Assert.IsTrue(cgPlayer.IsPlaying);
            Assert.AreEqual(CutsceneId.EndingNormal, cgPlayer.ActiveCutsceneId);
            Assert.IsTrue(MetaSaveService.HasClearedCampaign);
            cgPlayer.SkipImmediate();
            yield return null;
            Assert.AreEqual(1.0f, Time.timeScale, 0.01f);

            // 5. Return to MainMenu verifies ending_viego_killed_mordcai backdrop is active
            AsyncOperation menuOp = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            while (!menuOp.isDone) yield return null;
            yield return null;
            MenuBackdropVideoController backdrop = Object.FindAnyObjectByType<MenuBackdropVideoController>();
            Assert.IsNotNull(backdrop);
            Assert.IsTrue(backdrop.IsShowingPostClearBackdrop);
            Assert.AreEqual("ending_viego_killed_mordcai", backdrop.ActiveBackdropSprite.name);
        }
    }
}
