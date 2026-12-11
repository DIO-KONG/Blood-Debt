using BloodDebt.Core;
using BloodDebt.Gameplay.Animation;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM3EditModeTests
    {
        [Test]
        public void AllThreeThemeConfigs_Have7SlotPoolsParallaxSpritesAndGddEnemyHpScaling()
        {
            string[] paths =
            {
                "Assets/_Project/Configs/Themes/T03_AlchemicalCrypt.asset",
                "Assets/_Project/Configs/Themes/T01_OuterWall.asset",
                "Assets/_Project/Configs/Themes/T02_BloodFortress.asset"
            };
            float[] expectedKnightHp = { 340f, 440f, 550f };
            float[] expectedPriestHp = { 75f, 90f, 110f };
            float[] expectedBatHp = { 35f, 45f, 55f };

            for (int t = 0; t < paths.Length; t++)
            {
                ThemeConfigSO theme = AssetDatabase.LoadAssetAtPath<ThemeConfigSO>(paths[t]);
                Assert.IsNotNull(theme, $"Missing ThemeConfigSO at {paths[t]}");
                Assert.IsNotNull(theme.parallaxFarSprite, $"{theme.name} missing parallaxFarSprite");
                Assert.IsNotNull(theme.parallaxMidSprite, $"{theme.name} missing parallaxMidSprite");
                Assert.IsNotNull(theme.slotPools);
                Assert.AreEqual(7, theme.slotPools.Length, $"{theme.name} must define 7 chunk slot pools");

                for (int s = 0; s < 7; s++)
                {
                    Assert.GreaterOrEqual(theme.slotPools[s].variantPrefabs.Length, 1, $"{theme.name} slot {s} empty");
                    if (s >= 1 && s <= 4)
                    {
                        Assert.GreaterOrEqual(theme.slotPools[s].variantPrefabs.Length, 2,
                            $"{theme.name} combat slot {s} should have >=2 variants for seeded variation");
                    }
                }

                Assert.IsTrue(theme.TryGetEnemyMaxHp("blood_knight", out float knightHp));
                Assert.AreEqual(expectedKnightHp[t], knightHp, 0.01f);
                Assert.IsTrue(theme.TryGetEnemyMaxHp("blood_priest", out float priestHp));
                Assert.AreEqual(expectedPriestHp[t], priestHp, 0.01f);
                Assert.IsTrue(theme.TryGetEnemyMaxHp("blood_bat", out float batHp));
                Assert.AreEqual(expectedBatHp[t], batHp, 0.01f);
                Assert.IsTrue(theme.TryGetEnemyMaxHp("boss_valerius", out float valeriusHp));
                Assert.AreEqual(430f, valeriusHp, 0.01f);
                Assert.IsTrue(theme.TryGetEnemyMaxHp("boss_konrad", out float konradHp));
                Assert.AreEqual(560f, konradHp, 0.01f);
            }
        }

        [Test]
        public void AllSixEnemyPrefabs_HaveValidCollidersAndClipSets()
        {
            // BloodBat center pivot check
            GameObject bat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/BloodBat.prefab");
            Assert.IsNotNull(bat);
            Assert.IsNotNull(bat.GetComponent<BloodBatAI>());
            CapsuleCollider2D batCap = bat.GetComponent<CapsuleCollider2D>();
            Assert.AreEqual(Vector2.zero, batCap.offset, "BloodBat center-pivot collider offset must be (0,0)");
            ActorAnimatorDriver batDriver = bat.GetComponent<ActorAnimatorDriver>();
            Assert.IsTrue(batDriver.HasAction("hover"));
            Assert.IsTrue(batDriver.HasAction("dive"));
            Assert.IsTrue(batDriver.HasAction("death"));

            // BloodPriest real idle+cast clip check & +3 debt + major heal
            GameObject priest = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/BloodPriest.prefab");
            Assert.IsNotNull(priest);
            BloodPriestAI priestAi = priest.GetComponent<BloodPriestAI>();
            Assert.IsNotNull(priestAi);
            Assert.AreEqual(3, priestAi.Config.bloodDebtReward);
            Assert.IsTrue(priestAi.Config.grantsMajorKillHeal);
            ActorAnimatorDriver priestDriver = priest.GetComponent<ActorAnimatorDriver>();
            Assert.IsTrue(priestDriver.HasAction("idle"));
            Assert.IsTrue(priestDriver.HasAction("cast"));

            // BloodKnight elite heavy cleave + super armor + buffed HP & faster attack speed
            GameObject knight = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/BloodKnight.prefab");
            Assert.IsNotNull(knight);
            BloodKnightAI knightAi = knight.GetComponent<BloodKnightAI>();
            Assert.IsNotNull(knightAi);
            Assert.IsTrue(knightAi.Config.isElite);
            Assert.IsTrue(knightAi.Config.hasSuperArmor);
            Assert.AreEqual(340f, knightAi.Config.maxHp, 0.01f);
            Assert.LessOrEqual(knightAi.Config.windupSec, 0.52f, "BloodKnight windup must match balanced config.");
            Assert.LessOrEqual(knightAi.Config.cooldownSec, 0.90f, "BloodKnight cooldown must match balanced config.");
            Assert.AreEqual(30f, knightAi.Config.attackDamage, 0.01f);
            ActorAnimatorDriver knightDriver = knight.GetComponent<ActorAnimatorDriver>();
            Assert.IsTrue(knightDriver.HasAction("idle"));
            Assert.IsTrue(knightDriver.HasAction("walk"));
            Assert.IsTrue(knightDriver.HasAction("cleave"));
            Assert.IsTrue(knightDriver.HasAction("death"));

            // BossValerius dedicated Boss prefab & clips
            GameObject valerius = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/BossValerius.prefab");
            Assert.IsNotNull(valerius, "Missing BossValerius prefab.");
            ValeriusBossAI valeriusAi = valerius.GetComponent<ValeriusBossAI>();
            Assert.IsNotNull(valeriusAi);
            Assert.IsTrue(valeriusAi.Config.isElite);
            Assert.IsTrue(valeriusAi.Config.hasSuperArmor);
            ActorAnimatorDriver valeriusDriver = valerius.GetComponent<ActorAnimatorDriver>();
            Assert.IsTrue(valeriusDriver.HasAction("idle"));
            Assert.IsTrue(valeriusDriver.HasAction("walk"));
            Assert.IsTrue(valeriusDriver.HasAction("cast"));
            Assert.IsTrue(valeriusDriver.HasAction("death"));

            // BossKonrad dedicated Boss prefab & clips
            GameObject konrad = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/BossKonrad.prefab");
            Assert.IsNotNull(konrad, "Missing BossKonrad prefab.");
            KonradBossAI konradAi = konrad.GetComponent<KonradBossAI>();
            Assert.IsNotNull(konradAi);
            Assert.IsTrue(konradAi.Config.isElite);
            Assert.IsTrue(konradAi.Config.hasSuperArmor);
            ActorAnimatorDriver konradDriver = konrad.GetComponent<ActorAnimatorDriver>();
            Assert.IsTrue(konradDriver.HasAction("idle"));
            Assert.IsTrue(konradDriver.HasAction("walk"));
            Assert.IsTrue(konradDriver.HasAction("slash"));
            Assert.IsTrue(konradDriver.HasAction("lunge"));
            Assert.IsTrue(konradDriver.HasAction("death"));

            // Verify ONLY Inquisitor grants ammo on kill
            EnemyConfigSO inqCfg = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>("Assets/_Project/Configs/Enemies/InquisitorConfig.asset");
            EnemyConfigSO thrallCfg = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>("Assets/_Project/Configs/Enemies/BloodThrallConfig.asset");
            Assert.AreEqual(1, inqCfg.ammoRewardOnKill, "Inquisitor must grant +1 ammo on kill.");
            Assert.AreEqual(0, thrallCfg.ammoRewardOnKill, "BloodThrall must not grant ammo on kill.");
            Assert.AreEqual(0, knightAi.Config.ammoRewardOnKill, "BloodKnight must not grant ammo on kill.");
        }

        [Test]
        public void AllThreeRelicConfigsAndScenes_AreConfiguredCleanly()
        {
            string[] relicPaths =
            {
                "Assets/_Project/Configs/Relics/OverloadShatter.asset",
                "Assets/_Project/Configs/Relics/PiercingSilver.asset",
                "Assets/_Project/Configs/Relics/BoilingBloodwave.asset"
            };
            foreach (string path in relicPaths)
            {
                RelicConfigSO cfg = AssetDatabase.LoadAssetAtPath<RelicConfigSO>(path);
                Assert.IsNotNull(cfg, $"Missing RelicConfigSO at {path}");
                Assert.AreEqual(60, cfg.upgradeCostLv2);
                Assert.AreEqual(110, cfg.upgradeCostLv3);
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerRoot.prefab");
            Assert.IsNotNull(playerPrefab?.GetComponent<PlayerRelicInventory>());
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/VFX/BloodwaveProjectile.prefab")?.GetComponent<BloodwaveProjectile>());
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/VFX/RelicHazardZone.prefab")?.GetComponent<RelicHazardZone>());

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(3, scenes.Length);
            Assert.IsTrue(scenes[0].path.EndsWith("Boot.unity") && scenes[0].enabled);
            Assert.IsTrue(scenes[1].path.EndsWith("MainMenu.unity") && scenes[1].enabled);
            Assert.IsTrue(scenes[2].path.EndsWith("Gameplay_Run.unity") && scenes[2].enabled);
        }
    }
}
