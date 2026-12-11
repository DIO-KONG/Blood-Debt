using System.IO;
using BloodDebt.Core;
using BloodDebt.Editor;
using BloodDebt.Gameplay.Player;
using BloodDebt.Presentation;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SettingsService = BloodDebt.Core.SettingsService;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM6EditModeTests
    {
        [Test]
        public void M6LocalizationAndFontCoverage_AllNewKeysPresentAndZeroMissingGlyphs()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(BloodDebtM4Setup.LocalizationTableAssetPath);
            Assert.IsNotNull(table);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BloodDebtM4Setup.CjkFontAssetPath);
            Assert.IsNotNull(font);

            foreach (LocalizationEntry expected in BloodDebtM6Setup.GetM6LocalizationEntries())
            {
                Assert.IsTrue(table.TryGetEntry(expected.key, out LocalizationEntry entry), $"Missing M6 LocKey: {expected.key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.zh), $"Empty ZH for {expected.key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.en), $"Empty EN for {expected.key}");

                foreach (char ch in entry.zh + entry.en)
                {
                    if (!char.IsControl(ch))
                    {
                        Assert.IsTrue(font.HasCharacter(ch), $"Missing glyph '{ch}' in BloodDebt_CJK_SDF for key {expected.key}");
                    }
                }
            }
        }

        [Test]
        public void SettingsService_SaveLoadClampAndCorruptFallbackRoundtrip()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), $"blood_debt_settings_test_{System.Guid.NewGuid():N}.json");
            try
            {
                SettingsService.SetDiskPersistenceEnabledForTests(true);
                SettingsService.OverrideFilePathForTests(tempPath);
                SettingsService.ResetToDefaults(applyDisplay: false);

                SettingsService.SetMasterVolume(0.42f, save: false);
                SettingsService.SetBgmVolume(0.65f, save: false);
                SettingsService.SetSfxVolume(0.80f, save: false);
                SettingsService.SetBrightnessOffset(0.75f, save: false);
                SettingsService.SetScreenShakeEnabled(false, save: false);
                SettingsService.SetResolutionIndex(2, applyNow: false, save: false);
                SettingsService.MarkTutorialCompleted(true, save: true);

                Assert.IsTrue(File.Exists(tempPath), "SettingsService must write settings JSON atomically.");

                // Force reload from disk
                SettingsService.OverrideFilePathForTests(tempPath);
                SettingsService.LoadIfNeeded();
                Assert.AreEqual(0.42f, SettingsService.MasterVolume, 0.01f);
                Assert.AreEqual(0.65f, SettingsService.BgmVolume, 0.01f);
                Assert.AreEqual(0.80f, SettingsService.SfxVolume, 0.01f);
                Assert.AreEqual(0.75f, SettingsService.BrightnessOffset, 0.01f);
                Assert.IsFalse(SettingsService.ScreenShakeEnabled);
                Assert.AreEqual(2, SettingsService.ResolutionIndex);
                Assert.IsTrue(SettingsService.TutorialCompleted);

                // Corrupt JSON recovery
                File.WriteAllText(tempPath, "{ broken json !!");
                SettingsService.OverrideFilePathForTests(tempPath);
                SettingsService.LoadIfNeeded();
                Assert.AreEqual(1.0f, SettingsService.MasterVolume, 0.01f);
                Assert.AreEqual(0.0f, SettingsService.BrightnessOffset, 0.01f);
                Assert.IsTrue(SettingsService.ScreenShakeEnabled);
            }
            finally
            {
                SettingsService.OverrideFilePathForTests(null);
                SettingsService.SetDiskPersistenceEnabledForTests(true);
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        [Test]
        public void PrefabsAndScenes_HaveM6ComponentsWired()
        {
            string[] enemyNames = { "BloodThrall", "Inquisitor", "SilverSentinel", "BloodBat", "BloodPriest", "BloodKnight" };
            foreach (string enemyName in enemyNames)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/{enemyName}.prefab");
                Assert.IsNotNull(prefab, $"Missing enemy prefab: {enemyName}");
                Assert.IsNotNull(prefab.GetComponent<EnemyWorldStatusBar>(), $"{enemyName} prefab missing EnemyWorldStatusBar.");
            }

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<SettingsPanelView>(FindObjectsInactive.Include),
                "MainMenu.unity missing SettingsPanelView.");

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Gameplay_Run.unity", OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<RunStatsTracker>(FindObjectsInactive.Include), "Gameplay_Run missing RunStatsTracker.");
            Assert.IsNotNull(Object.FindAnyObjectByType<FloatingCombatTextManager>(FindObjectsInactive.Include), "Gameplay_Run missing FloatingCombatTextManager.");
            Assert.IsNotNull(Object.FindAnyObjectByType<PauseMenuPresenter>(FindObjectsInactive.Include), "Gameplay_Run missing PauseMenuPresenter.");
            Assert.IsNotNull(Object.FindAnyObjectByType<SettingsPanelView>(FindObjectsInactive.Include), "Gameplay_Run missing SettingsPanelView.");
            Assert.IsNotNull(Object.FindAnyObjectByType<DiegeticTutorialController>(FindObjectsInactive.Include), "Gameplay_Run missing DiegeticTutorialController.");
        }
    }
}
