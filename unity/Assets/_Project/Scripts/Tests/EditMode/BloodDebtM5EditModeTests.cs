using System.IO;
using BloodDebt.Core;
using BloodDebt.Editor;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM5EditModeTests
    {
        [Test]
        public void SpriteAtlasV2_AllSixBuiltInAtlasesPackedWithSeamFreeSettingsAndNormalMapsIntact()
        {
            // Verify SpritePackerMode is genuinely enabled (never Disabled)
            Assert.AreEqual(SpritePackerMode.SpriteAtlasV2, EditorSettings.spritePackerMode,
                "EditorSettings.spritePackerMode must be SpriteAtlasV2 (not Disabled).");

            // Ensure all 6 .spriteatlasv2 exist, are packed, and satisfy GDD Vol.4 §3.2 anti-seam settings
            foreach (string atlasPath in SpriteAtlasV2Prebuild.ExpectedAtlasPaths)
            {
                Assert.IsTrue(File.Exists(atlasPath), $"Missing SpriteAtlasV2 file on disk: {atlasPath}");

                SpriteAtlasImporter importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
                Assert.IsNotNull(importer, $"Missing SpriteAtlasImporter at {atlasPath}");
                Assert.IsTrue(importer.includeInBuild, $"{atlasPath} must have includeInBuild=true");

                SpriteAtlasPackingSettings packing = importer.packingSettings;
                Assert.IsFalse(packing.enableTightPacking, $"{atlasPath} must disable TightPacking to prevent Tilemap seams.");
                Assert.IsFalse(packing.enableRotation, $"{atlasPath} must disable Rotation packing.");
                Assert.GreaterOrEqual(packing.padding, 4, $"{atlasPath} padding must be >= 4px.");

                SpriteAtlasTextureSettings texSettings = importer.textureSettings;
                Assert.AreEqual(FilterMode.Point, texSettings.filterMode, $"{atlasPath} must use Point filtering.");
                Assert.IsFalse(texSettings.generateMipMaps, $"{atlasPath} must disable mipmaps.");

                SpriteAtlas runtimeAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
                Assert.IsNotNull(runtimeAtlas, $"Failed to load runtime SpriteAtlas at {atlasPath}");
                Assert.Greater(runtimeAtlas.spriteCount, 0, $"{atlasPath} must pack > 0 sprites.");

                if (atlasPath.Contains("Tilesets_T0"))
                {
                    Assert.GreaterOrEqual(runtimeAtlas.spriteCount, 60,
                        $"{atlasPath} expected >= 60 packed tiles & props (47-RuleTile + fill + bg_wall + props).");
                }
            }

            // Confirm _NormalMap secondary textures remain intact on packed tileset & common sprites
            string[] normalCheckedTextures =
            {
                "Assets/_Project/Art/Tilesets/common/prop_wooden_door_cracked.png",
                "Assets/_Project/Art/Tilesets/t01_outer_wall/terrain_ruletile_47.png",
                "Assets/_Project/Art/Tilesets/t02_blood_fortress/terrain_ruletile_47.png",
                "Assets/_Project/Art/Tilesets/t03_alchemical_crypt/terrain_ruletile_47.png"
            };
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            foreach (string texPath in normalCheckedTextures)
            {
                TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                Assert.IsNotNull(ti, $"Missing TextureImporter at {texPath}");
                ISpriteEditorDataProvider dp = factories.GetSpriteEditorDataProviderFromObject(ti);
                Assert.IsNotNull(dp, $"ISpriteEditorDataProvider unavailable for {texPath}");
                dp.InitSpriteEditorDataProvider();
                var secProvider = dp.GetDataProvider<ISecondaryTextureDataProvider>();
                Assert.IsNotNull(secProvider, $"Missing ISecondaryTextureDataProvider for {texPath}");
                SecondarySpriteTexture[] secs = secProvider.textures;
                bool hasNormal = false;
                if (secs != null)
                {
                    for (int i = 0; i < secs.Length; i++)
                    {
                        if (secs[i].name == "_NormalMap" && secs[i].texture != null)
                        {
                            hasNormal = true;
                            break;
                        }
                    }
                }
                Assert.IsTrue(hasNormal, $"Texture '{texPath}' must preserve _NormalMap secondary texture.");
            }
        }

        [Test]
        public void StandaloneBuildReadiness_ScenesPlayerSettingsAndDemoOverlayConfigured()
        {
            Assert.AreEqual("Blood Debt", PlayerSettings.productName);
            Assert.IsTrue(PlayerSettings.runInBackground, "Standalone desktop build should enable runInBackground.");

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(3, scenes.Length, "Build Settings must contain Boot, MainMenu, and Gameplay_Run.");
            Assert.IsTrue(scenes[0].path.EndsWith("Boot.unity") && scenes[0].enabled);
            Assert.IsTrue(scenes[1].path.EndsWith("MainMenu.unity") && scenes[1].enabled);
            Assert.IsTrue(scenes[2].path.EndsWith("Gameplay_Run.unity") && scenes[2].enabled);

            // Verify all M5 DemoDebugOverlay localization keys & font coverage
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(BloodDebtM4Setup.LocalizationTableAssetPath);
            Assert.IsNotNull(table);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BloodDebtM4Setup.CjkFontAssetPath);
            Assert.IsNotNull(font);

            string[] demoKeys =
            {
                "DEMO_PANEL_TITLE", "DEMO_F1_BTN", "DEMO_F2_LIT", "DEMO_F2_FLAT",
                "DEMO_F3_BTN", "DEMO_F4_BTN", "DEMO_F5_BTN",
                "DEMO_PROMPT_F1", "DEMO_PROMPT_F2_FLAT", "DEMO_PROMPT_F2_LIT",
                "DEMO_PROMPT_F3", "DEMO_PROMPT_F4", "DEMO_PROMPT_F5"
            };
            foreach (string key in demoKeys)
            {
                Assert.IsTrue(table.TryGetEntry(key, out LocalizationEntry entry), $"Missing M5 LocKey: {key}");
                foreach (char ch in entry.zh + entry.en)
                {
                    if (!char.IsControl(ch))
                    {
                        Assert.IsTrue(font.HasCharacter(ch), $"Missing M5 glyph '{ch}' in BloodDebt_CJK_SDF for key {key}");
                    }
                }
            }

            // Confirm DemoDebugOverlay is wired inside Gameplay_Run.unity
            if (!EditorSceneManager.GetActiveScene().path.EndsWith("Gameplay_Run.unity"))
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Gameplay_Run.unity", OpenSceneMode.Single);
            }
            DemoDebugOverlay overlay = Object.FindAnyObjectByType<DemoDebugOverlay>();
            Assert.IsNotNull(overlay, "DemoDebugOverlay component missing in Gameplay_Run.unity");
        }
    }
}
