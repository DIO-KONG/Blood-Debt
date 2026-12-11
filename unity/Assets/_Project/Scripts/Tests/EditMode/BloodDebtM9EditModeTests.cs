using System.Collections.Generic;
using System.IO;
using BloodDebt.Core;
using BloodDebt.Editor;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM9EditModeTests
    {
        [Test]
        public void FiveCutsceneScriptsAnd12CgSlides_ExistWithExpectedSlideCountsAndSprites()
        {
            string[] slideGuids = AssetDatabase.FindAssets("t:Sprite", new[] { BloodDebtM9Setup.CutsceneSlidesDir });
            Assert.GreaterOrEqual(slideGuids.Length, 12, "Expected all 12 CG slides imported under Art/CutsceneSlides.");

            string[] cgFiles =
            {
                "CG_00_MenuLoop.asset",
                "CG_01_Opening.asset",
                "CG_02_Act2Fortress.asset",
                "CG_03_Act3Crypt.asset",
                "CG_04_EndingNormal.asset"
            };
            int[] minBeatCounts = { 1, 4, 3, 10, 1 };

            for (int i = 0; i < cgFiles.Length; i++)
            {
                string path = $"{BloodDebtM9Setup.CutscenesConfigDir}/{cgFiles[i]}";
                CutsceneScriptSO script = AssetDatabase.LoadAssetAtPath<CutsceneScriptSO>(path);
                Assert.IsNotNull(script, $"Missing CutsceneScriptSO at {path}");
                Assert.AreEqual((CutsceneId)i, script.cutsceneId);
                Assert.IsNotNull(script.fallbackArtwork, $"Missing fallback artwork on {cgFiles[i]}");
                Assert.IsTrue(script.HasPlayableSlides, $"Expected slideBeats on {cgFiles[i]}");
                Assert.GreaterOrEqual(script.slideBeats.Length, minBeatCounts[i], $"Unexpected slide count on {cgFiles[i]}");
                for (int b = 0; b < script.slideBeats.Length; b++)
                {
                    Assert.IsNotNull(script.slideBeats[b].sprite, $"{cgFiles[i]} beat {b} missing sprite");
                }
            }

            CutsceneScriptSO cg0 = AssetDatabase.LoadAssetAtPath<CutsceneScriptSO>($"{BloodDebtM9Setup.CutscenesConfigDir}/CG_00_MenuLoop.asset");
            Assert.IsNotNull(cg0.postClearMenuSprite, "CG_00_MenuLoop must bind postClearMenuSprite (ending_viego_killed_mordcai).");
            Assert.AreEqual("menu", cg0.fallbackArtwork.name);
            Assert.AreEqual("ending_viego_killed_mordcai", cg0.postClearMenuSprite.name);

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
            CodexPresenter codex = Object.FindAnyObjectByType<CodexPresenter>(FindObjectsInactive.Include);
            Assert.IsNotNull(codex);
            Assert.IsNotNull(Object.FindAnyObjectByType<GalleryPresenter>(FindObjectsInactive.Include));
            Assert.IsNotNull(Object.FindAnyObjectByType<CutscenePlayerController>(FindObjectsInactive.Include));

            // Validate every Codex entry resolves valid LocalizationKeys and accurate/placeholder artwork
            SerializedObject codexSo = new SerializedObject(codex);
            SerializedProperty itemsProp = codexSo.FindProperty("catalogItems");
            Assert.IsNotNull(itemsProp);
            Assert.AreEqual(20, itemsProp.arraySize, "Expected 5 Characters + 6 Bestiary + 6 Relics + 3 Lore Tablets = 20 Codex entries.");
            for (int idx = 0; idx < itemsProp.arraySize; idx++)
            {
                SerializedProperty elem = itemsProp.GetArrayElementAtIndex(idx);
                string titleKey = elem.FindPropertyRelative("titleKey").stringValue;
                string subKey = elem.FindPropertyRelative("subtitleKey").stringValue;
                string bodyKey = elem.FindPropertyRelative("bodyKey").stringValue;
                Sprite artSp = elem.FindPropertyRelative("artwork").objectReferenceValue as Sprite;

                Assert.IsTrue(table.TryGetEntry(titleKey, out _), $"Codex item {idx} missing titleKey '{titleKey}' in LocalizationTable.");
                Assert.IsTrue(table.TryGetEntry(subKey, out _), $"Codex item {idx} missing subtitleKey '{subKey}' in LocalizationTable.");
                Assert.IsTrue(table.TryGetEntry(bodyKey, out _), $"Codex item {idx} missing bodyKey '{bodyKey}' in LocalizationTable.");
                Assert.IsNotNull(artSp, $"Codex item {idx} ({titleKey}) must have non-null artwork.");
                Assert.AreNotEqual("transparent_placeholder", artSp.name, $"Codex item {idx} ({titleKey}) must use dedicated art (zero placeholders remaining).");
            }

            // Validate all 6 RelicConfigSO assets have dedicated icon sprites
            string[] relicPaths =
            {
                "Assets/_Project/Configs/Relics/OverloadShatter.asset",
                "Assets/_Project/Configs/Relics/PiercingSilver.asset",
                "Assets/_Project/Configs/Relics/BoilingBloodwave.asset",
                "Assets/_Project/Configs/Relics/BlackpowderShrapnel.asset",
                "Assets/_Project/Configs/Relics/CrimsonPhantomSpikes.asset",
                "Assets/_Project/Configs/Relics/ConsecratedOilAegis.asset"
            };
            foreach (string rp in relicPaths)
            {
                RelicConfigSO rCfg = AssetDatabase.LoadAssetAtPath<RelicConfigSO>(rp);
                Assert.IsNotNull(rCfg, $"Missing RelicConfigSO: {rp}");
                Assert.IsNotNull(rCfg.icon, $"RelicConfigSO '{rCfg.name}' missing icon sprite.");
            }

            // Validate PlayerSettings app_icon
            Texture2D[] unknownIcons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            Assert.IsNotNull(unknownIcons);
            Assert.Greater(unknownIcons.Length, 0);
            Assert.IsNotNull(unknownIcons[0], "PlayerSettings Unknown/Any icon must be assigned.");
            Assert.AreEqual("app_icon", unknownIcons[0].name);

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Gameplay_Run.unity", OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<CutscenePlayerController>(FindObjectsInactive.Include));
        }

        [Test]
        public void MetaSaveService_PersistsUnlockedCutscenesAndPostClearMenuFlag()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), $"blood_debt_m9_cg_{System.Guid.NewGuid():N}.json");
            try
            {
                MetaSaveService.SetDiskPersistenceEnabledForTests(true);
                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.ResetProfileForTests();

                Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.MenuLoop));
                Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.Opening));
                Assert.IsFalse(MetaSaveService.HasClearedCampaign);

                Assert.IsTrue(MetaSaveService.MarkCutsceneUnlocked(CutsceneId.Act2Fortress));
                Assert.IsTrue(MetaSaveService.MarkCutsceneUnlocked(CutsceneId.EndingNormal));

                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.LoadIfNeeded();
                Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.Act2Fortress));
                Assert.IsTrue(MetaSaveService.IsCutsceneUnlocked(CutsceneId.EndingNormal));
                Assert.IsTrue(MetaSaveService.HasClearedCampaign);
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
