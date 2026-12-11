using System.IO;
using BloodDebt.Core;
using BloodDebt.Editor;
using BloodDebt.Gameplay.Player;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM7EditModeTests
    {
        [Test]
        public void SixRelicsAndM7Localization_AllConfigsAndGlyphsComplete()
        {
            string[] expectedPaths =
            {
                "Assets/_Project/Configs/Relics/OverloadShatter.asset",
                "Assets/_Project/Configs/Relics/PiercingSilver.asset",
                "Assets/_Project/Configs/Relics/BoilingBloodwave.asset",
                "Assets/_Project/Configs/Relics/BlackpowderShrapnel.asset",
                "Assets/_Project/Configs/Relics/CrimsonPhantomSpikes.asset",
                "Assets/_Project/Configs/Relics/ConsecratedOilAegis.asset"
            };
            foreach (string path in expectedPaths)
            {
                RelicConfigSO cfg = AssetDatabase.LoadAssetAtPath<RelicConfigSO>(path);
                Assert.IsNotNull(cfg, $"Missing RelicConfigSO: {path}");
                Assert.IsFalse(string.IsNullOrEmpty(cfg.displayNameZh));
                Assert.IsFalse(string.IsNullOrEmpty(cfg.displayNameEn));
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerRoot.prefab");
            PlayerRelicInventory inv = playerPrefab != null ? playerPrefab.GetComponent<PlayerRelicInventory>() : null;
            Assert.IsNotNull(inv);
            for (int i = 0; i < PlayerRelicInventory.RelicSlotCount; i++)
            {
                Assert.IsNotNull(inv.GetConfig((RelicId)i), $"PlayerRoot missing RelicConfigSO for {(RelicId)i}");
            }

            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(BloodDebtM4Setup.LocalizationTableAssetPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BloodDebtM4Setup.CjkFontAssetPath);
            Assert.IsNotNull(table);
            Assert.IsNotNull(font);

            foreach (LocalizationEntry expected in BloodDebtM7Setup.GetM7LocalizationEntries())
            {
                Assert.IsTrue(table.TryGetEntry(expected.key, out LocalizationEntry entry), $"Missing M7 LocKey: {expected.key}");
                foreach (char ch in entry.zh + entry.en)
                {
                    if (!char.IsControl(ch))
                    {
                        Assert.IsTrue(font.HasCharacter(ch), $"Missing M7 glyph '{ch}' for key {expected.key}");
                    }
                }
            }
        }

        [Test]
        public void BloodOathCatalogAndMetaSaveService_ScaleMonotonicallyAndPersistAtomically()
        {
            float prevHp = 0f;
            float prevMult = 0f;
            for (int tier = 0; tier <= BloodOathCatalog.MaxOathTier; tier++)
            {
                BloodOathModifiers m = BloodOathCatalog.GetModifiers(tier);
                Assert.Greater(m.EnemyHpMultiplier, prevHp, $"Oath {tier} HP mult must increase strictly.");
                Assert.Greater(m.RemnantsRewardMultiplier, prevMult, $"Oath {tier} Remnants mult must increase strictly.");
                prevHp = m.EnemyHpMultiplier;
                prevMult = m.RemnantsRewardMultiplier;
            }

            string tempPath = Path.Combine(Path.GetTempPath(), $"blood_debt_profile_test_{System.Guid.NewGuid():N}.json");
            try
            {
                MetaSaveService.SetDiskPersistenceEnabledForTests(true);
                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.ResetProfileForTests();

                Assert.AreEqual(0, MetaSaveService.BloodRemnants);
                Assert.AreEqual(0, MetaSaveService.HighestUnlockedOath);
                Assert.IsTrue(MetaSaveService.IsRelicUnlockedInPool(RelicId.OverloadShatter));
                Assert.IsFalse(MetaSaveService.IsRelicUnlockedInPool(RelicId.BlackpowderShrapnel));

                MetaSaveService.GrantRemnants(500);
                Assert.AreEqual(500, MetaSaveService.BloodRemnants);
                Assert.IsTrue(MetaSaveService.TryBuyUpgrade(MetaUpgradeId.LanternCapacity));
                Assert.AreEqual(1, MetaSaveService.GetUpgradeLevel(MetaUpgradeId.LanternCapacity));
                Assert.AreEqual(15f, MetaSaveService.BonusMaxHp, 0.01f);

                Assert.IsTrue(MetaSaveService.TryUnlockRelicWithRemnants(RelicId.BlackpowderShrapnel));
                Assert.IsTrue(MetaSaveService.IsRelicUnlockedInPool(RelicId.BlackpowderShrapnel));

                // Reload from disk and verify atomic persistence
                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.LoadIfNeeded();
                Assert.AreEqual(1, MetaSaveService.GetUpgradeLevel(MetaUpgradeId.LanternCapacity));
                Assert.IsTrue(MetaSaveService.IsRelicUnlockedInPool(RelicId.BlackpowderShrapnel));

                // Refund all upgrades returns exact spent cost
                int balBeforeRefund = MetaSaveService.BloodRemnants;
                int refunded = MetaSaveService.RefundAllUpgrades();
                Assert.AreEqual(40, refunded);
                Assert.AreEqual(balBeforeRefund + 40, MetaSaveService.BloodRemnants);
                Assert.AreEqual(0, MetaSaveService.GetUpgradeLevel(MetaUpgradeId.LanternCapacity));

                // Settle Victory at Oath 0 -> unlocks Oath I & BlackpowderShrapnel (and increments victories)
                RunMetaSettlement s = MetaSaveService.SettleCompletedRun(
                    new RunStatsSnapshot { TotalKills = 12, EliteKills = 2, DoorsBreached = 3, ChestsOpened = 2, StagesCleared = 3 },
                    isVictory: true,
                    RunGameMode.FullThreeThemeRun,
                    oathTier: 0);
                Assert.Greater(s.TotalRemnantsEarned, 100);
                Assert.IsTrue(s.UnlockedNewOath);
                Assert.AreEqual(1, MetaSaveService.HighestUnlockedOath);

                // Corrupt JSON recovery
                File.WriteAllText(tempPath, "{ corrupt meta json !!!");
                MetaSaveService.OverrideFilePathForTests(tempPath);
                MetaSaveService.LoadIfNeeded();
                Assert.AreEqual(0, MetaSaveService.BloodRemnants);
            }
            finally
            {
                MetaSaveService.OverrideFilePathForTests(null);
                MetaSaveService.SetDiskPersistenceEnabledForTests(true);
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        [Test]
        public void MainMenuAndGameplayRun_HaveSanctumAnd6RelicForgeWired()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<BloodPactSanctumView>(FindObjectsInactive.Include),
                "MainMenu missing BloodPactSanctumView.");

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Gameplay_Run.unity", OpenSceneMode.Single);
            AltarDraftPresenter altar = Object.FindAnyObjectByType<AltarDraftPresenter>(FindObjectsInactive.Include);
            Assert.IsNotNull(altar);
            Assert.IsNotNull(GameObject.Find("AltarOverlayPanel/ForgeStepContainer/ForgeRow_5") != null
                ? GameObject.Find("AltarOverlayPanel/ForgeStepContainer/ForgeRow_5")
                : altar.transform.Find("AltarOverlayPanel/ForgeStepContainer/ForgeRow_5")?.gameObject,
                "Gameplay_Run Altar missing 6th Relic ForgeRow_5.");
        }
    }
}
