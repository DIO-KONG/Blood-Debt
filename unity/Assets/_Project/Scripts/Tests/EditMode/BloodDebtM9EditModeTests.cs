using System.Collections.Generic;
using System.IO;
using BloodDebt.Core;
using BloodDebt.Editor;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM9EditModeTests
    {
        [Test]
        public void SixCutsceneScriptsAndCodexArt_ExistWithValidFallbackSprites()
        {
            string[] cgFiles =
            {
                "CG_00_MenuLoop.asset",
                "CG_01_Opening.asset",
                "CG_02_Act2Fortress.asset",
                "CG_03_Act3Crypt.asset",
                "CG_04_EndingNormal.asset",
                "CG_05_EndingTrue.asset"
            };

            for (int i = 0; i < cgFiles.Length; i++)
            {
                string path = $"{BloodDebtM9Setup.CutscenesConfigDir}/{cgFiles[i]}";
                CutsceneScriptSO script = AssetDatabase.LoadAssetAtPath<CutsceneScriptSO>(path);
                Assert.IsNotNull(script, $"Missing CutsceneScriptSO at {path}");
                Assert.AreEqual((CutsceneId)i, script.cutsceneId);
                Assert.IsFalse(string.IsNullOrEmpty(script.videoFileName));
                Assert.IsNotNull(script.fallbackArtwork, $"Missing fallback artwork on {cgFiles[i]}");
            }

            string[] codexGuids = AssetDatabase.FindAssets("t:Sprite", new[] { BloodDebtM9Setup.CodexArtDir });
            Assert.GreaterOrEqual(codexGuids.Length, 14, "Expected imported Codex concept art sprites under Art/Codex.");
        }

        [Test]
        public void MainMenuAndGameplayRun_HaveM9CodexGalleryAndCutscenePlayerWiredWithZeroMissingGlyphs()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(BloodDebtM4Setup.LocalizationTableAssetPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BloodDebtM4Setup.CjkFontAssetPath);
            Assert.IsNotNull(table);
            Assert.IsNotNull(font);

            var missing = new HashSet<char>();
            foreach (LocalizationEntry expected in BloodDebtM9Setup.GetM9LocalizationEntries())
            {
                Assert.IsTrue(table.TryGetEntry(expected.key, out LocalizationEntry entry), $"Missing M9 LocKey: {expected.key}");
                foreach (char ch in entry.zh + entry.en)
                {
                    if (!char.IsControl(ch) && !font.HasCharacter(ch))
                    {
                        missing.Add(ch);
                    }
                }
            }
            Assert.AreEqual(0, missing.Count, $"Missing M9 glyphs in BloodDebt_CJK_SDF: {string.Join(",", missing)}");

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<MenuBackdropVideoController>(FindObjectsInactive.Include));
            Assert.IsNotNull(Object.FindAnyObjectByType<CodexPresenter>(FindObjectsInactive.Include));
            Assert.IsNotNull(Object.FindAnyObjectByType<GalleryPresenter>(FindObjectsInactive.Include));
            Assert.IsNotNull(Object.FindAnyObjectByType<CutscenePlayerController>(FindObjectsInactive.Include));

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Gameplay_Run.unity", OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<CutscenePlayerController>(FindObjectsInactive.Include));
        }

        [Test]
        public void MetaSaveService_PersistsUnlockedCutscenesWithDefaultsIntact()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), $"blood_debt_m9_cg_{System.Guid.NewGuid():N}.json");
            try
            {
                MetaSaveService.SetDiskPersistenceEnabledForTests(true);
                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.ResetProfileForTests();

                Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.MenuLoop));
                Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.Opening));
                Assert.IsFalse(MetaSaveService.IsCutsceneUnlocked(CutsceneId.EndingTrue));

                Assert.IsTrue(MetaSaveService.MarkCutsceneUnlocked(CutsceneId.Act2Fortress));
                Assert.IsTrue(MetaSaveService.MarkCutsceneUnlocked(CutsceneId.EndingTrue));

                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.LoadIfNeeded();
                Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.Act2Fortress));
                Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.EndingTrue));
                Assert.AreEqual(4, MetaSaveService.UnlockedCutsceneCount);
            }
            finally
            {
                MetaSaveService.OverrideFilePathForTests(null);
                MetaSaveService.SetDiskPersistenceEnabledForTests(true);
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }
    }
}
