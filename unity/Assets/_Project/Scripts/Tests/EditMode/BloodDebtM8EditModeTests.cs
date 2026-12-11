using System.Collections.Generic;
using System.IO;
using BloodDebt.Core;
using BloodDebt.Editor;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Level;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM8EditModeTests
    {
        [Test]
        public void All42ChunksAndThreeThemePools_HaveThreeCombatVariantsPropDensityAndIndoorWindows()
        {
            string[] themeConfigPaths =
            {
                "Assets/_Project/Configs/Themes/T01_OuterWall.asset",
                "Assets/_Project/Configs/Themes/T02_BloodFortress.asset",
                "Assets/_Project/Configs/Themes/T03_AlchemicalCrypt.asset"
            };

            foreach (string tp in themeConfigPaths)
            {
                ThemeConfigSO theme = AssetDatabase.LoadAssetAtPath<ThemeConfigSO>(tp);
                Assert.IsNotNull(theme, $"Missing ThemeConfigSO: {tp}");
                Assert.AreEqual(7, theme.slotPools.Length);
                // CombatFork(1), GreedVault(2), BastionMid(3) each upgraded to >= 3 variants
                for (int s = 1; s <= 3; s++)
                {
                    Assert.GreaterOrEqual(theme.slotPools[s].variantPrefabs.Length, 3,
                        $"{theme.name} slot {s} should have >= 3 variants (v1/v2/v3).");
                }
            }

            string[] chunkGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Chunks" });
            Assert.AreEqual(42, chunkGuids.Length, "Expected 42 baked chunk prefabs (14 per theme x 3 themes).");

            foreach (string g in chunkGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                GameObject chunkGo = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                ChunkDescriptor desc = chunkGo != null ? chunkGo.GetComponent<ChunkDescriptor>() : null;
                Assert.IsNotNull(desc, $"Chunk prefab missing ChunkDescriptor: {path}");

                int propCount = 0;
                for (int i = 0; i < desc.spawns.Count; i++)
                {
                    if (desc.spawns[i].spawnType == "prop") propCount++;
                }
                int expectedMinProps = (desc.slotType == ChunkSlotType.StartPorch || desc.slotType == ChunkSlotType.AltarSanctuary) ? 3 : 4;
                Assert.GreaterOrEqual(propCount, expectedMinProps, $"Chunk {desc.chunkId} prop density too low: {propCount}");

                // Indoor themes T02 & T03 must have solid ceiling at y=31, and non-Porch/non-Highway slots have arched clerestory '~' windows (empty Bg_Wall cells in upper ceiling rows)
                if (!desc.isOutdoor)
                {
                    Tilemap solidTm = chunkGo.transform.Find("Terrain_Solid")?.GetComponent<Tilemap>();
                    Assert.IsNotNull(solidTm);
                    Assert.IsTrue(solidTm.HasTile(new Vector3Int(desc.widthCells / 2, 31, 0)), $"{desc.chunkId} missing ceiling tile at y=31");

                    if (desc.slotType != ChunkSlotType.StartPorch && desc.slotType != ChunkSlotType.BloodHighway)
                    {
                        Tilemap bgTm = chunkGo.transform.Find("Bg_Wall")?.GetComponent<Tilemap>();
                        Assert.IsNotNull(bgTm);
                        bool hasWindowOpening = false;
                        int yTarget = desc.heightCells - 2;
                        for (int x = 3; x < desc.widthCells - 3; x++)
                        {
                            var pos = new Vector3Int(x, yTarget, 0);
                            if (!solidTm.HasTile(pos) && !bgTm.HasTile(pos))
                            {
                                hasWindowOpening = true;
                                break;
                            }
                        }
                        Assert.IsTrue(hasWindowOpening, $"Indoor chunk {desc.chunkId} expected '#'-framed parallax window opening near y={yTarget}");
                    }
                }
            }
        }

        [Test]
        public void GameplayRunM8UiAndLocalization_WiredWithZeroMissingGlyphs()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(BloodDebtM4Setup.LocalizationTableAssetPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BloodDebtM4Setup.CjkFontAssetPath);
            Assert.IsNotNull(table);
            Assert.IsNotNull(font);

            var missing = new HashSet<char>();
            foreach (LocalizationEntry expected in BloodDebtM8Setup.GetM8LocalizationEntries())
            {
                Assert.IsTrue(table.TryGetEntry(expected.key, out LocalizationEntry entry), $"Missing M8 LocKey: {expected.key}");
                foreach (char ch in entry.zh + entry.en)
                {
                    if (!char.IsControl(ch) && !font.HasCharacter(ch))
                    {
                        missing.Add(ch);
                    }
                }
            }
            Assert.AreEqual(0, missing.Count, $"Missing M8 glyphs in BloodDebt_CJK_SDF: {string.Join(",", missing)}");

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Gameplay_Run.unity", OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<BossEncounterController>(FindObjectsInactive.Include),
                "Gameplay_Run missing BossEncounterController.");
            Assert.IsNotNull(Object.FindAnyObjectByType<BossHealthBarView>(FindObjectsInactive.Include),
                "Gameplay_Run missing BossHealthBarView.");
            Assert.IsNotNull(Object.FindAnyObjectByType<LoreModalView>(FindObjectsInactive.Include),
                "Gameplay_Run missing LoreModalView.");
        }

        [Test]
        public void MetaSaveService_PersistsDiscoveredLoreTabletsAtomically()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), $"blood_debt_m8_lore_{System.Guid.NewGuid():N}.json");
            try
            {
                MetaSaveService.SetDiskPersistenceEnabledForTests(true);
                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.ResetProfileForTests();

                Assert.AreEqual(0, MetaSaveService.DiscoveredLoreCount);
                Assert.IsFalse(MetaSaveService.IsLoreTabletDiscovered(0));

                Assert.IsTrue(MetaSaveService.MarkLoreTabletDiscovered(0));
                Assert.IsFalse(MetaSaveService.MarkLoreTabletDiscovered(0), "Marking same tablet twice must return false.");
                Assert.IsTrue(MetaSaveService.MarkLoreTabletDiscovered(2));

                // Reload cleanly from disk
                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.LoadIfNeeded();
                Assert.IsTrue(MetaSaveService.IsLoreTabletDiscovered(0));
                Assert.IsFalse(MetaSaveService.IsLoreTabletDiscovered(1));
                Assert.IsTrue(MetaSaveService.IsLoreTabletDiscovered(2));
                Assert.AreEqual(2, MetaSaveService.DiscoveredLoreCount);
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
