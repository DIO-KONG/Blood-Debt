using System;
using System.Collections.Generic;
using System.IO;
using BloodDebt.Core;
using BloodDebt.Gameplay.Animation;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using BloodDebt.Presentation;
using BloodDebt.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BloodDebt.Editor
{
    public static class BloodDebtM3Setup
    {
        private const string ConfigsDir = "Assets/_Project/Configs";
        private const string EnemiesConfigDir = ConfigsDir + "/Enemies";
        private const string ThemesConfigDir = ConfigsDir + "/Themes";
        private const string RelicsConfigDir = ConfigsDir + "/Relics";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string PlayerPrefabDir = PrefabsDir + "/Player";
        private const string EnemiesPrefabDir = PrefabsDir + "/Enemies";
        private const string VfxPrefabDir = PrefabsDir + "/VFX";
        private const string InteractablesDir = PrefabsDir + "/Interactables";
        private const string ScenesDir = "Assets/_Project/Scenes";

        public const string BootScenePath = ScenesDir + "/Boot.unity";
        public const string MainMenuScenePath = ScenesDir + "/MainMenu.unity";
        public const string GameplayScenePath = ScenesDir + "/Gameplay_Run.unity";

        [MenuItem("Blood Debt/Setup/Build M3 Roguelike Loop")]
        public static void MenuBuildAll()
        {
            Debug.Log(BuildAll());
        }

        public static string BuildAll()
        {
            // Ensure M2 base assets (InputActions, ZeroFriction, P0 enemies, PlayerRoot) exist cleanly first
            BloodDebtM2Setup.BuildAll();

            // 1. Re-import maps to bake all 33 JSON chunks into prefabs across T01/T02/T03
            string mapReport = BloodDebtMapImporter.ImportAllMaps();

            // 2. CRITICAL: Re-wire runtime scripts onto Door/Chest/Altar prefabs overwritten by ImportAllMaps!
            EnsureFolder(ThemesConfigDir);
            EnsureFolder(RelicsConfigDir);
            Material litMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteLitMatPath);
            Material unlitMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteUnlitMatPath);
            DoorDebrisShard debrisPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VfxPrefabDir}/DoorDebrisShard.prefab")?.GetComponent<DoorDebrisShard>();
            WireInteractablePrefabs(debrisPrefab);

            // Clean up M2 temporary fallback configs
            DeleteAssetIfExists($"{EnemiesConfigDir}/SilverSentinelEliteConfig.asset");
            DeleteAssetIfExists($"{EnemiesConfigDir}/BloodPriestTempConfig.asset");

            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>($"{ConfigsDir}/ZeroFriction2D.physicsMaterial2D");

            // 3. Create/update remaining 3 EnemyConfigSOs + Enemy Prefabs
            EnemyConfigSO batCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/BloodBatConfig.asset", so =>
            {
                so.entityId = "blood_bat";
                so.displayName = "血蝠斥候";
                so.maxHp = 35f;
                so.moveSpeed = 10.8f;
                so.patrolSpeed = 2.6f;
                so.patrolRadius = 3.5f;
                so.aggroRange = 9.0f;
                so.attackRange = 9.0f;
                so.windupSec = 0.55f;
                so.activeSec = 0.42f;
                so.recoverySec = 0.55f;
                so.cooldownSec = 1.65f;
                so.attackDamage = 13f;
                so.bloodDebtReward = 1;
                so.goldReward = 10;
                so.ammoRewardOnKill = 0;
                so.isElite = false;
                so.isHighArmor = false;
                so.grantsMajorKillHeal = false;
                so.hasFrontShield = false;
                so.hasSuperArmor = false;
                // Center pivot sprite (0.5, 0.5)!
                so.colliderSize = new Vector2(0.78f, 0.65f);
                so.colliderOffset = Vector2.zero;
            });

            EnemyConfigSO priestCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/BloodPriestConfig.asset", so =>
            {
                so.entityId = "blood_priest";
                so.displayName = "猩红血祭司";
                so.maxHp = 75f;
                so.moveSpeed = 2.4f;
                so.patrolSpeed = 1.2f;
                so.patrolRadius = 2.5f;
                so.aggroRange = 13.0f;
                so.attackRange = 10.0f;
                so.windupSec = 1.00f;
                so.activeSec = 0.10f;
                so.recoverySec = 0.20f;
                so.cooldownSec = 5.20f;
                so.attackDamage = 0f;
                so.bloodDebtReward = 3;
                so.goldReward = 24;
                so.ammoRewardOnKill = 0;
                so.isElite = false;
                so.isHighArmor = false;
                so.grantsMajorKillHeal = true;
                so.hasFrontShield = false;
                so.hasSuperArmor = false;
                so.colliderSize = new Vector2(0.76f, 1.72f);
                so.colliderOffset = new Vector2(0f, 0.86f);
            });

            EnemyConfigSO knightCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/BloodKnightConfig.asset", so =>
            {
                so.entityId = "blood_knight";
                so.displayName = "重甲血骑";
                so.maxHp = 340f;
                so.moveSpeed = 2.8f;
                so.patrolSpeed = 1.4f;
                so.patrolRadius = 3.8f;
                so.aggroRange = 12.0f;
                so.attackRange = 2.65f;
                so.windupSec = 0.50f;
                so.activeSec = 0.16f;
                so.recoverySec = 0.30f;
                so.cooldownSec = 0.85f;
                so.attackDamage = 30f;
                so.bloodDebtReward = 3;
                so.goldReward = 45;
                so.ammoRewardOnKill = 0;
                so.isElite = true;
                so.isHighArmor = true;
                so.grantsMajorKillHeal = true;
                so.hasFrontShield = false;
                so.hasSuperArmor = true;
                so.colliderSize = new Vector2(1.08f, 2.35f);
                so.colliderOffset = new Vector2(0f, 1.18f);
            });

            GameObject batPrefab = BuildSimpleEnemyPrefab<BloodBatAI>(
                "BloodBat", "blood_bat", "blood_bat_anim_hover_00", batCfg, litMat, zeroFriction, new Vector3(0f, 0.08f, 0f));
            GameObject priestPrefab = BuildSimpleEnemyPrefab<BloodPriestAI>(
                "BloodPriest", "blood_priest", "blood_priest_anim_idle_00", priestCfg, litMat, zeroFriction, new Vector3(0f, 1.35f, 0f));
            GameObject knightPrefab = BuildSimpleEnemyPrefab<BloodKnightAI>(
                "BloodKnight", "blood_knight", "blood_knight_anim_idle_00", knightCfg, litMat, zeroFriction, new Vector3(0f, 1.95f, 0f));

            EnemyConfigSO valeriusCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/BossValeriusConfig.asset", so =>
            {
                so.entityId = "boss_valerius";
                so.displayName = "大主教 · 瓦莱里乌斯";
                so.maxHp = 430f;
                so.moveSpeed = 2.6f;
                so.patrolSpeed = 1.3f;
                so.patrolRadius = 3.5f;
                so.aggroRange = 14.5f;
                so.attackRange = 12.0f;
                so.projectileSpeed = 13.5f;
                so.windupSec = 0.65f;
                so.activeSec = 0.24f;
                so.recoverySec = 0.42f;
                so.cooldownSec = 1.25f;
                so.attackDamage = 28f;
                so.bloodDebtReward = 5;
                so.goldReward = 50;
                so.ammoRewardOnKill = 2;
                so.isElite = true;
                so.isHighArmor = false;
                so.grantsMajorKillHeal = true;
                so.hasFrontShield = false;
                so.hasSuperArmor = true;
                so.colliderSize = new Vector2(1.05f, 2.70f);
                so.colliderOffset = new Vector2(0f, 1.35f);
            });

            EnemyConfigSO konradCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/BossKonradConfig.asset", so =>
            {
                so.entityId = "boss_konrad";
                so.displayName = "叛主 · 康拉德";
                so.maxHp = 560f;
                so.moveSpeed = 5.4f;
                so.patrolSpeed = 2.0f;
                so.patrolRadius = 4.2f;
                so.aggroRange = 15.0f;
                so.attackRange = 2.75f;
                so.projectileSpeed = 14.5f;
                so.windupSec = 0.36f;
                so.activeSec = 0.18f;
                so.recoverySec = 0.28f;
                so.cooldownSec = 0.72f;
                so.attackDamage = 32f;
                so.bloodDebtReward = 6;
                so.goldReward = 65;
                so.ammoRewardOnKill = 0;
                so.isElite = true;
                so.isHighArmor = true;
                so.grantsMajorKillHeal = true;
                so.hasFrontShield = false;
                so.hasSuperArmor = true;
                so.colliderSize = new Vector2(1.00f, 2.55f);
                so.colliderOffset = new Vector2(0f, 1.28f);
            });

            GameObject inqBoltGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemiesPrefabDir}/InquisitorBolt.prefab");
            EnemyProjectile inqBolt = inqBoltGo != null ? inqBoltGo.GetComponent<EnemyProjectile>() : null;
            EnemyProjectile konradWave = BuildKonradWaveBoltPrefab(unlitMat);

            GameObject valeriusPrefab = BuildSimpleEnemyPrefab<ValeriusBossAI>(
                "BossValerius", "boss_valerius", "boss_valerius_anim_idle_00", valeriusCfg, litMat, zeroFriction, new Vector3(0.18f, 2.25f, 0f));
            WireBossProjectilePrefab<ValeriusBossAI>(valeriusPrefab, ai => ai.SetProjectilePrefab(inqBolt));

            GameObject konradPrefab = BuildSimpleEnemyPrefab<KonradBossAI>(
                "BossKonrad", "boss_konrad", "boss_konrad_anim_idle_00", konradCfg, litMat, zeroFriction, new Vector3(0.20f, 2.05f, 0f));
            WireBossProjectilePrefab<KonradBossAI>(konradPrefab, ai => ai.SetWavePrefab(konradWave));

            // 4. Update EnemySpawnCatalog with all 6 real enemy prefabs + 2 Act Bosses
            EnemyConfigSO thrallCfg = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{EnemiesConfigDir}/BloodThrallConfig.asset");
            EnemyConfigSO inquisitorCfg = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{EnemiesConfigDir}/InquisitorConfig.asset");
            EnemyConfigSO sentinelCfg = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{EnemiesConfigDir}/SilverSentinelConfig.asset");

            GameObject thrallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemiesPrefabDir}/BloodThrall.prefab");
            GameObject inquisitorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemiesPrefabDir}/Inquisitor.prefab");
            GameObject sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemiesPrefabDir}/SilverSentinel.prefab");

            EnemySpawnCatalogEntry[] fullEntries =
            {
                new EnemySpawnCatalogEntry { entityId = "blood_thrall", prefab = thrallPrefab, configOverride = thrallCfg },
                new EnemySpawnCatalogEntry { entityId = "inquisitor", prefab = inquisitorPrefab, configOverride = inquisitorCfg },
                new EnemySpawnCatalogEntry { entityId = "silver_sentinel", prefab = sentinelPrefab, configOverride = sentinelCfg },
                new EnemySpawnCatalogEntry { entityId = "blood_bat", prefab = batPrefab, configOverride = batCfg },
                new EnemySpawnCatalogEntry { entityId = "blood_priest", prefab = priestPrefab, configOverride = priestCfg },
                new EnemySpawnCatalogEntry { entityId = "blood_knight", prefab = knightPrefab, configOverride = knightCfg },
                new EnemySpawnCatalogEntry { entityId = "boss_valerius", prefab = valeriusPrefab, configOverride = valeriusCfg },
                new EnemySpawnCatalogEntry { entityId = "boss_konrad", prefab = konradPrefab, configOverride = konradCfg }
            };

            EnemySpawnCatalogSO mainCatalog = CreateOrUpdateAsset<EnemySpawnCatalogSO>($"{ConfigsDir}/EnemySpawnCatalog.asset", so =>
            {
                so.entries = fullEntries;
            });
            CreateOrUpdateAsset<EnemySpawnCatalogSO>($"{ConfigsDir}/Theme01EnemySpawnCatalog.asset", so =>
            {
                so.entries = fullEntries;
            });

            // 5. Build 3 RelicConfigSO assets + pooled Relic VFX Prefabs + attach to PlayerRoot.prefab
            RelicConfigSO[] relicConfigs = BuildAllRelicConfigs();
            BloodwaveProjectile wavePrefab = BuildBloodwavePrefab(unlitMat);
            RelicHazardZone zonePrefab = BuildRelicHazardZonePrefab(unlitMat);
            WireRelicsOntoPlayerPrefab(relicConfigs, wavePrefab, zonePrefab);

            // 6. Build 3 ThemeConfigSO assets (Act I Crypt -> Act II Outer Wall -> Act III Fortress):
            ThemeConfigSO t03 = BuildThemeConfig(
                "T03_AlchemicalCrypt",
                ThemeId.T03_AlchemicalCrypt,
                "t03_alchemical_crypt",
                "第一幕 · 炼金地窖",
                "Act I · Alchemical Crypt",
                new Color(0.009f, 0.017f, 0.016f, 1f),
                new Color(0.50f, 0.66f, 0.60f, 1f), 0.115f,
                new Color(0.58f, 0.20f, 0.34f, 1f), 0.085f,
                40f, 45f, 95f, 35f, 75f, 340f);

            ThemeConfigSO t01 = BuildThemeConfig(
                "T01_OuterWall",
                ThemeId.T01_OuterWall,
                "t01_outer_wall",
                "第二幕 · 雨夜外城",
                "Act II · Rain-Swept Outer Wall",
                new Color(0.014f, 0.017f, 0.028f, 1f),
                new Color(0.58f, 0.65f, 0.80f, 1f), 0.108f,
                new Color(0.62f, 0.22f, 0.30f, 1f), 0.080f,
                48f, 55f, 120f, 45f, 90f, 440f);

            ThemeConfigSO t02 = BuildThemeConfig(
                "T02_BloodFortress",
                ThemeId.T02_BloodFortress,
                "t02_blood_fortress",
                "第三幕 · 血染要塞",
                "Act III · Crimson Fortress",
                new Color(0.018f, 0.009f, 0.013f, 1f),
                new Color(0.64f, 0.50f, 0.54f, 1f), 0.100f,
                new Color(0.68f, 0.18f, 0.26f, 1f), 0.075f,
                60f, 65f, 150f, 55f, 110f, 550f);

            ThemeConfigSO[] allThemes = { t03, t01, t02 };

            // 7. Build Boot.unity, MainMenu.unity & upgrade Gameplay_Run.unity with Altar UI + multi-theme Session
            BuildBootScene();
            BuildMainMenuScene();
            UpgradeGameplayRunScene(allThemes, mainCatalog);

            // 8. Register full scene flow in Build Settings: Boot -> MainMenu -> Gameplay_Run
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameplayScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            return $"M3 Roguelike Loop Built | {mapReport} | Enemies=6 Bosses=2+1 Themes=3 Relics=3 Scenes=3";
        }

        private static EnemyProjectile BuildKonradWaveBoltPrefab(Material unlitMat)
        {
            string path = $"{EnemiesPrefabDir}/KonradWaveBolt.prefab";
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply(false, true);
            Sprite pixelSp = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

            // Use existing InquisitorBolt sprite if available so prefab has a persisted asset sprite!
            GameObject existingInqBolt = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemiesPrefabDir}/InquisitorBolt.prefab");
            SpriteRenderer existingBoltSr = existingInqBolt != null ? existingInqBolt.GetComponent<SpriteRenderer>() : null;
            Sprite boltSprite = existingBoltSr != null ? existingBoltSr.sprite : null;
            if (boltSprite == null) boltSprite = pixelSp;

            var go = new GameObject("KonradWaveBolt");
            try
            {
                go.layer = BloodDebtConstants.LayerEnemyHitbox;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = boltSprite;
                sr.sharedMaterial = unlitMat;
                sr.color = new Color(0.96f, 0.16f, 0.28f, 1f);
                sr.sortingLayerName = "Fg_Weather_VFX";
                sr.sortingOrder = 5;
                go.transform.localScale = new Vector3(0.58f, 0.16f, 1f);

                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(1.0f, 1.0f);

                go.AddComponent<EnemyProjectile>();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                return saved.GetComponent<EnemyProjectile>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void WireBossProjectilePrefab<T>(GameObject bossPrefab, Action<T> assign) where T : EnemyBase
        {
            if (bossPrefab == null || assign == null) return;
            string pPath = AssetDatabase.GetAssetPath(bossPrefab);
            GameObject contents = PrefabUtility.LoadPrefabContents(pPath);
            try
            {
                T comp = contents.GetComponent<T>();
                if (comp != null)
                {
                    assign(comp);
                }
                PrefabUtility.SaveAsPrefabAsset(contents, pPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static Sprite ImportLoreTabletSprite()
        {
            const string assetPath = "Assets/_Project/Art/Props/prop_lore_tablet.png";
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = BloodDebtConstants.PixelsPerUnit;
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.alphaIsTransparency = true;
                imp.maxTextureSize = 512;

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0.0f);
                imp.SetTextureSettings(settings);

                EditorUtility.SetDirty(imp);
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static RelicConfigSO[] BuildAllRelicConfigs()
        {
            RelicConfigSO overload = CreateOrUpdateAsset<RelicConfigSO>($"{RelicsConfigDir}/OverloadShatter.asset", so =>
            {
                so.relicId = RelicId.OverloadShatter;
                so.displayNameZh = "过载爆裂";
                so.displayNameEn = "Overload Shatter";
                so.accentColor = new Color(1.0f, 0.34f, 0.22f, 1f);
                so.upgradeCostLv2 = 60;
                so.upgradeCostLv3 = 110;
                so.descLv1Zh = "主动摔灯引爆 14 米血焰冲击波（80+18×层数 伤害），每命中一名敌军获得 8% 生命上限血盾（上限 40%）";
                so.descLv2Zh = "冲击半径扩至 18 米（110+24×层数 伤害），对精英施加 1 秒破防硬直，血盾上限提升至 55%";
                so.descLv3Zh = "原地残留 4 秒灼烧血焰领域，化形后前 3 秒免疫失血，血盾上限提升至 70%";
                so.lv1 = new RelicLevelParams
                {
                    radiusOrRange = 14f,
                    baseDamage = 80f,
                    stackDamageScale = 18f,
                    shieldPerHitFrac = 0.08f,
                    shieldCapFrac = 0.40f
                };
                so.lv2 = new RelicLevelParams
                {
                    radiusOrRange = 18f,
                    baseDamage = 110f,
                    stackDamageScale = 24f,
                    shieldPerHitFrac = 0.08f,
                    shieldCapFrac = 0.55f,
                    eliteStaggerSec = 1.0f
                };
                so.lv3 = new RelicLevelParams
                {
                    radiusOrRange = 18f,
                    baseDamage = 110f,
                    stackDamageScale = 24f,
                    shieldPerHitFrac = 0.08f,
                    shieldCapFrac = 0.70f,
                    eliteStaggerSec = 1.0f,
                    drainImmunitySec = 3.0f,
                    zoneDurationSec = 4.0f,
                    zoneTickDamage = 16f
                };
            });

            RelicConfigSO silver = CreateOrUpdateAsset<RelicConfigSO>($"{RelicsConfigDir}/PiercingSilver.asset", so =>
            {
                so.relicId = RelicId.PiercingSilver;
                so.displayNameZh = "贯通银弹";
                so.displayNameEn = "Piercing Silver";
                so.accentColor = new Color(0.84f, 0.94f, 1.0f, 1f);
                so.upgradeCostLv2 = 60;
                so.upgradeCostLv3 = 110;
                so.descLv1Zh = "火铳升级为贯穿直线全体敌军的穿甲银弹，每次命中双倍叠加血债（每人 +2 层）";
                so.descLv2Zh = "贯穿伤害提升 35%；单发贯穿命中两名以上敌军时，额外叠加 3 层血债";
                so.descLv3Zh = "弹道残留 1.5 秒炽银灼烧火线；击杀目标触发 2.5 米银屑爆散（额外 +3 层血债）";
                so.lv1 = new RelicLevelParams
                {
                    stackDamageScale = 2f,
                    damageMultiplier = 1.0f
                };
                so.lv2 = new RelicLevelParams
                {
                    stackDamageScale = 2f,
                    damageMultiplier = 1.35f,
                    multiHitRefundThreshold = 2
                };
                so.lv3 = new RelicLevelParams
                {
                    stackDamageScale = 2f,
                    damageMultiplier = 1.35f,
                    multiHitRefundThreshold = 2,
                    zoneDurationSec = 1.5f,
                    zoneTickDamage = 12f,
                    shrapnelRadius = 2.5f,
                    shrapnelBonusStacks = 3
                };
            });

            RelicConfigSO bloodwave = CreateOrUpdateAsset<RelicConfigSO>($"{RelicsConfigDir}/BoilingBloodwave.asset", so =>
            {
                so.relicId = RelicId.BoilingBloodwave;
                so.displayNameZh = "沸血波纹";
                so.displayNameEn = "Boiling Bloodwave";
                so.accentColor = new Color(0.95f, 0.16f, 0.30f, 1f);
                so.upgradeCostLv2 = 60;
                so.upgradeCostLv3 = 110;
                so.descLv1Zh = "佛耶戈生命低于 50% 时，血爪挥出 7.5 米猩红剑气（65% 伤害，命中精英触发 0.3 秒止血）";
                so.descLv2Zh = "触发阈值放宽至 65% 以下；剑气射程扩至 10 米（85% 伤害），并可正面劈碎重盾";
                so.descLv3Zh = "触发阈值放宽至 80% 以下；剑气击杀将止血锁延长至 0.9 秒，并残留 2 秒燃烧血径";
                so.lv1 = new RelicLevelParams
                {
                    radiusOrRange = 7.5f,
                    damageMultiplier = 0.65f,
                    hpThreshold = 0.50f
                };
                so.lv2 = new RelicLevelParams
                {
                    radiusOrRange = 10.0f,
                    damageMultiplier = 0.85f,
                    hpThreshold = 0.65f
                };
                so.lv3 = new RelicLevelParams
                {
                    radiusOrRange = 10.0f,
                    damageMultiplier = 0.85f,
                    hpThreshold = 0.80f,
                    killGraceOverrideSec = 0.90f,
                    zoneDurationSec = 2.0f,
                    zoneTickDamage = 10f
                };
            });

            return new[] { overload, silver, bloodwave };
        }

        private static BloodwaveProjectile BuildBloodwavePrefab(Material unlitMat)
        {
            string path = $"{VfxPrefabDir}/BloodwaveProjectile.prefab";
            var go = new GameObject("BloodwaveProjectile");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = null;
                sr.sharedMaterial = unlitMat;
                sr.color = Color.white;
                sr.sortingLayerName = "Fg_Weather_VFX";
                sr.sortingOrder = 5;
                go.AddComponent<BloodwaveProjectile>();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                return saved.GetComponent<BloodwaveProjectile>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static RelicHazardZone BuildRelicHazardZonePrefab(Material unlitMat)
        {
            string path = $"{VfxPrefabDir}/RelicHazardZone.prefab";
            var go = new GameObject("RelicHazardZone");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = null;
                sr.sharedMaterial = unlitMat;
                sr.color = Color.clear;
                sr.enabled = false;
                sr.sortingLayerName = "Bg_Props_And_AO";
                sr.sortingOrder = 4;
                go.AddComponent<RelicHazardZone>();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                return saved.GetComponent<RelicHazardZone>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void WireRelicsOntoPlayerPrefab(
            RelicConfigSO[] relicConfigs,
            BloodwaveProjectile wavePrefab,
            RelicHazardZone zonePrefab)
        {
            string playerPath = $"{PlayerPrefabDir}/PlayerRoot.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(playerPath);
            try
            {
                var inv = GetOrAddComponent<PlayerRelicInventory>(root);
                inv.SetConfigs(relicConfigs);
                var combat = GetOrAddComponent<PlayerCombat>(root);
                combat.SetRelicPrefabs(wavePrefab, zonePrefab);
                PrefabUtility.SaveAsPrefabAsset(root, playerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject BuildSimpleEnemyPrefab<T>(
            string prefabName,
            string entityId,
            string idleSpriteName,
            EnemyConfigSO cfg,
            Material litMat,
            PhysicsMaterial2D zeroFriction,
            Vector3 eyeGlowLocalPos) where T : EnemyBase
        {
            string path = $"{EnemiesPrefabDir}/{prefabName}.prefab";
            Sprite idleSp = FindSpriteInAtlas($"Assets/_Project/Art/Spritesheets/{entityId}/{entityId}_atlas_pixel.png", idleSpriteName);
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/_Project/Art/Animations/{entityId}/{entityId}_Controller.controller");

            var go = new GameObject(prefabName);
            try
            {
                go.layer = BloodDebtConstants.LayerEnemy;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.gravityScale = 0f;

                var cap = go.AddComponent<CapsuleCollider2D>();
                cap.size = cfg.colliderSize;
                cap.offset = cfg.colliderOffset;
                cap.sharedMaterial = zeroFriction;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = idleSp;
                sr.sharedMaterial = litMat;
                sr.sortingLayerName = "Gameplay_Actors";
                sr.sortingOrder = 1;

                var anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                go.AddComponent<ActorAnimatorDriver>();

                T ai = go.AddComponent<T>();
                ai.ApplyConfigOverride(cfg);

                var eyeLightGo = new GameObject("EnemyEyeGlow");
                eyeLightGo.transform.SetParent(go.transform, false);
                eyeLightGo.transform.localPosition = eyeGlowLocalPos;
                var eyeLight = eyeLightGo.AddComponent<Light2D>();
                eyeLight.lightType = Light2D.LightType.Point;
                eyeLight.pointLightOuterRadius = cfg.isElite ? 1.65f : 1.20f;
                eyeLight.pointLightInnerRadius = 0.18f;
                eyeLight.intensity = cfg.isElite ? 0.42f : 0.26f;
                eyeLight.falloffIntensity = 0.68f;
                eyeLight.color = new Color(0.95f, 0.16f, 0.24f, 1f);

                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static ThemeConfigSO BuildThemeConfig(
            string fileName,
            ThemeId themeId,
            string folderKey,
            string nameZh,
            string nameEn,
            Color camBg,
            Color mordColor,
            float mordIntensity,
            Color viegoColor,
            float viegoIntensity,
            float thrallHp,
            float inqHp,
            float sentHp,
            float batHp,
            float priestHp,
            float knightHp)
        {
            string shortPrefix = folderKey.Substring(0, 3); // t01 / t02 / t03
            string chunksFolder = $"{PrefabsDir}/Chunks/{folderKey}";

            GameObject[] LoadSlotVariants(string slotPrefix)
            {
                var list = new List<GameObject>();
                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { chunksFolder });
                foreach (string g in guids)
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    string stem = Path.GetFileNameWithoutExtension(p);
                    if (stem.StartsWith($"{shortPrefix}_{slotPrefix}", StringComparison.Ordinal))
                    {
                        list.Add(AssetDatabase.LoadAssetAtPath<GameObject>(p));
                    }
                }
                list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                return list.ToArray();
            }

            Sprite farSp = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/Tilesets/{folderKey}/parallax_far.png");
            Sprite midSp = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/Tilesets/{folderKey}/parallax_mid.png");

            return CreateOrUpdateAsset<ThemeConfigSO>($"{ThemesConfigDir}/{fileName}.asset", so =>
            {
                so.themeId = themeId;
                so.displayNameZh = nameZh;
                so.displayNameEn = nameEn;
                so.parallaxFarSprite = farSp;
                so.parallaxMidSprite = midSp;
                so.cameraBackgroundColor = camBg;
                so.mordecaiAmbientColor = mordColor;
                so.mordecaiAmbientIntensity = mordIntensity;
                so.viegoAmbientColor = viegoColor;
                so.viegoAmbientIntensity = viegoIntensity;
                so.slotPools = new[]
                {
                    new ChunkSlotPool { slotType = ChunkSlotType.StartPorch, variantPrefabs = LoadSlotVariants("01_start_porch") },
                    new ChunkSlotPool { slotType = ChunkSlotType.CombatFork, variantPrefabs = LoadSlotVariants("02_combat_fork") },
                    new ChunkSlotPool { slotType = ChunkSlotType.GreedVault, variantPrefabs = LoadSlotVariants("03_greed_vault") },
                    new ChunkSlotPool { slotType = ChunkSlotType.BastionMid, variantPrefabs = LoadSlotVariants("04_bastion_mid") },
                    new ChunkSlotPool { slotType = ChunkSlotType.BloodHighway, variantPrefabs = LoadSlotVariants("05_blood_highway") },
                    new ChunkSlotPool { slotType = ChunkSlotType.EliteArena, variantPrefabs = LoadSlotVariants("06_elite_arena") },
                    new ChunkSlotPool { slotType = ChunkSlotType.AltarSanctuary, variantPrefabs = LoadSlotVariants("07_altar_sanctuary") }
                };
                so.enemyHpTable = new[]
                {
                    new ThemeEnemyHpEntry { entityId = "blood_thrall", maxHp = thrallHp },
                    new ThemeEnemyHpEntry { entityId = "inquisitor", maxHp = inqHp },
                    new ThemeEnemyHpEntry { entityId = "silver_sentinel", maxHp = sentHp },
                    new ThemeEnemyHpEntry { entityId = "blood_bat", maxHp = batHp },
                    new ThemeEnemyHpEntry { entityId = "blood_priest", maxHp = priestHp },
                    new ThemeEnemyHpEntry { entityId = "blood_knight", maxHp = knightHp },
                    new ThemeEnemyHpEntry { entityId = "boss_valerius", maxHp = 430f },
                    new ThemeEnemyHpEntry { entityId = "boss_konrad", maxHp = 560f }
                };
            });
        }

        private static void BuildBootScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.05f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var sys = new GameObject("_BootSystems");
            sys.AddComponent<BootSceneController>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, BootScenePath);
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var canvasGo = new GameObject("_UI_MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            CreateUiPanel(canvasGo.transform, "BgBackdrop", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.07f, 1f));

            var panel = CreateUiPanel(canvasGo.transform, "MenuPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 700f), new Color(0.08f, 0.08f, 0.12f, 0.94f));

            CreateTmpText(panel.transform, "Title", "血  债    BLOOD DEBT", 58, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -100f), new Vector2(-30f, -24f), TextAlignmentOptions.Center, new Color(0.95f, 0.24f, 0.30f, 1f));
            TextMeshProUGUI summaryTxt = CreateTmpText(panel.transform, "ModeSummary", "模式：完整三主题征途", 24, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -154f), new Vector2(-30f, -112f), TextAlignmentOptions.Center, new Color(0.92f, 0.84f, 0.65f, 1f));

            UnityEngine.UI.Button fullBtn = CreateUiButton(panel.transform, "BtnFullRun", "完整三主题肉鸽征途 (T01 → T02 → T03)", 24, new Vector2(0.28f, 0.72f), new Vector2(380f, 64f), new Color(0.76f, 0.20f, 0.26f, 1f), out _);
            UnityEngine.UI.Button showcaseBtn = CreateUiButton(panel.transform, "BtnShowcase", "单关速通演示模式 (Showcase)", 24, new Vector2(0.72f, 0.72f), new Vector2(380f, 64f), new Color(0.18f, 0.20f, 0.26f, 0.92f), out _);

            var themeGroup = CreateUiPanel(panel.transform, "ShowcaseThemeGroup", new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 64f), new Color(0f, 0f, 0f, 0f));
            var themeBtns = new UnityEngine.UI.Button[3];
            string[] themeNames = { "Theme 01 · 雨夜外城", "Theme 02 · 血染要塞", "Theme 03 · 炼金地窖" };
            for (int i = 0; i < 3; i++)
            {
                float ax = 0.17f + i * 0.33f;
                themeBtns[i] = CreateUiButton(themeGroup.transform, $"BtnTheme_{i}", themeNames[i], 20, new Vector2(ax, 0.5f), new Vector2(250f, 52f), new Color(0.18f, 0.20f, 0.26f, 0.92f), out _);
            }

            CreateTmpText(panel.transform, "SeedLabel", "随机种子 (Seed):", 22, new Vector2(0.12f, 0.41f), new Vector2(0.38f, 0.49f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Right, Color.white);
            TMP_InputField seedInput = CreateTmpInputField(panel.transform, "SeedInputField", RunLaunchConfig.DefaultSeed.ToString(), new Vector2(0.53f, 0.45f), new Vector2(240f, 52f));
            UnityEngine.UI.Button randBtn = CreateUiButton(panel.transform, "BtnRandSeed", "随机", 22, new Vector2(0.76f, 0.45f), new Vector2(120f, 52f), new Color(0.24f, 0.26f, 0.32f, 1f), out _);

            UnityEngine.UI.Button startBtn = CreateUiButton(panel.transform, "BtnStartGame", "踏入血夜 · 开始游戏", 32, new Vector2(0.5f, 0.26f), new Vector2(460f, 82f), new Color(0.80f, 0.18f, 0.24f, 1f), out _);
            UnityEngine.UI.Button quitBtn = CreateUiButton(panel.transform, "BtnQuit", "退出游戏", 22, new Vector2(0.5f, 0.11f), new Vector2(240f, 52f), new Color(0.18f, 0.18f, 0.22f, 0.90f), out _);

            var presenter = canvasGo.AddComponent<MainMenuPresenter>();
            presenter.WireReferences(fullBtn, showcaseBtn, themeGroup, themeBtns, seedInput, randBtn, startBtn, quitBtn, summaryTxt);

            EnsureEventSystem();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void UpgradeGameplayRunScene(ThemeConfigSO[] themes, EnemySpawnCatalogSO spawnCatalog)
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            GameObject systemsGo = GameObject.Find("_Systems");
            GameObject activeChunks = GameObject.Find("_WorldRoot/ActiveChunks");
            GameObject parallaxRig = GameObject.Find("_WorldRoot/ParallaxRig");
            GameObject actorsRoot = GameObject.Find("_Actors");
            GameObject uiCanvasGo = GameObject.Find("_UI_OverlayCanvas");
            GameObject playerGo = GameObject.Find("_Actors/PlayerRoot");

            if (systemsGo == null || activeChunks == null || actorsRoot == null || uiCanvasGo == null || playerGo == null)
            {
                throw new Exception("Gameplay_Run missing expected M2 hierarchy. Run BloodDebtM2Setup first.");
            }

            // Configure ChunkStitcher with full 8-enemy catalog, lore tablet prop sprite, and T03 Act I default
            var stitcher = systemsGo.GetComponent<ChunkStitcher>();
            if (stitcher == null) stitcher = systemsGo.AddComponent<ChunkStitcher>();
            stitcher.Configure(
                themes[0].slotPools != null ? ExtractFirstVariants(themes[0]) : null,
                spawnCatalog,
                activeChunks.transform,
                actorsRoot.transform,
                themes[0]);
            stitcher.SetLoreTabletSprite(ImportLoreTabletSprite());

            var parallax = parallaxRig != null ? parallaxRig.GetComponent<ParallaxController>() : null;
            var pool = systemsGo.GetComponent<PoolManager>();
            var session = systemsGo.GetComponent<RunSessionController>();
            if (session == null) session = systemsGo.AddComponent<RunSessionController>();
            session.Configure(stitcher, playerGo.GetComponent<DualFormHFSM>(), themes, parallax, pool);

            // Rebuild _UI_OverlayCanvas cleanly to attach updated HudPresenter + AltarDraftPresenter
            for (int i = uiCanvasGo.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(uiCanvasGo.transform.GetChild(i).gameObject);
            }

            BuildM3OverlayUI(uiCanvasGo);
            EnsureEventSystem();

            EditorUtility.SetDirty(stitcher);
            EditorUtility.SetDirty(session);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GameplayScenePath);
        }

        private static GameObject[] ExtractFirstVariants(ThemeConfigSO t)
        {
            var list = new List<GameObject>();
            if (t.slotPools == null) return list.ToArray();
            for (int i = 0; i < t.slotPools.Length; i++)
            {
                if (t.slotPools[i].variantPrefabs != null && t.slotPools[i].variantPrefabs.Length > 0)
                {
                    list.Add(t.slotPools[i].variantPrefabs[0]);
                }
            }
            return list.ToArray();
        }

        private static void BuildM3OverlayUI(GameObject canvasGo)
        {
            var canvas = GetOrAddComponent<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = GetOrAddComponent<CanvasScaler>(canvasGo);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            GetOrAddComponent<GraphicRaycaster>(canvasGo);

            // 1. Top-Left Vitals Panel
            var topLeft = CreateUiPanel(canvasGo.transform, "TopLeftVitals", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(490f, 224f), new Color(0.05f, 0.06f, 0.09f, 0.80f));
            TextMeshProUGUI stageSeedTxt = CreateTmpText(topLeft.transform, "StageSeedText", "第 1/3 幕 · 雨夜外城 | Seed: 20260320", 17, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -28f), new Vector2(-16f, -6f), TextAlignmentOptions.Left, new Color(0.75f, 0.82f, 0.92f, 1f));
            TextMeshProUGUI formTxt = CreateTmpText(topLeft.transform, "FormBadge", "莫德凯 · 持灯压制", 25, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -62f), new Vector2(-16f, -30f), TextAlignmentOptions.Left, new Color(1.0f, 0.78f, 0.42f, 1f));

            var hpBg = CreateUiPanel(topLeft.transform, "HpBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(-32f, 26f), new Color(0.14f, 0.06f, 0.08f, 0.95f));
            CreateStretchFill(hpBg.transform, "HpFill", new Color(0.84f, 0.24f, 0.26f, 1f), out RectTransform hpFillRect, out UnityEngine.UI.Image hpFillImg);
            TextMeshProUGUI hpValTxt = CreateTmpText(hpBg.transform, "HpValue", "100 / 100", 18, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, Color.white);

            var debtBg = CreateUiPanel(topLeft.transform, "DebtBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(-32f, 24f), new Color(0.10f, 0.05f, 0.08f, 0.95f));
            CreateStretchFill(debtBg.transform, "DebtFill", new Color(0.55f, 0.22f, 0.28f, 1f), out RectTransform debtFillRect, out UnityEngine.UI.Image debtFillImg);
            debtFillRect.anchorMax = new Vector2(0f, 1f);
            TextMeshProUGUI debtTxt = CreateTmpText(debtBg.transform, "DebtValue", "血债 0/20 (需>=8层)", 17, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, Color.white);

            var bulletPips = new UnityEngine.UI.Image[5];
            for (int i = 0; i < 5; i++)
            {
                var pip = CreateUiPanel(topLeft.transform, $"BulletPip_{i}", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f + i * 28f, 52f), new Vector2(20f, 20f), new Color(0.92f, 0.95f, 1f, 1f));
                bulletPips[i] = pip.GetComponent<UnityEngine.UI.Image>();
            }
            TextMeshProUGUI goldTxt = CreateTmpText(topLeft.transform, "GoldText", "金币: 0 G", 22, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(170f, 48f), new Vector2(-16f, 78f), TextAlignmentOptions.Right, new Color(1.0f, 0.84f, 0.32f, 1f));
            TextMeshProUGUI relicsTxt = CreateTmpText(topLeft.transform, "RelicsText", "圣物: 无", 16, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 10f), new Vector2(-16f, 42f), TextAlignmentOptions.Left, new Color(0.92f, 0.72f, 0.76f, 1f));

            // 2. Bottom Prompt Banner
            var promptBox = CreateUiPanel(canvasGo.transform, "PromptBanner", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1020f, 54f), new Color(0.05f, 0.06f, 0.09f, 0.84f));
            TextMeshProUGUI promptTxt = CreateTmpText(promptBox.transform, "PromptText", "", 22, Vector2.zero, Vector2.one, new Vector2(18f, 4f), new Vector2(-18f, -4f), TextAlignmentOptions.Center, Color.white);

            // 3. Center Victory / Defeat Banner with Restart + Main Menu buttons
            var endPanel = CreateUiPanel(canvasGo.transform, "EndBannerPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 300f), new Color(0.04f, 0.04f, 0.06f, 0.94f));
            TextMeshProUGUI endTitle = CreateTmpText(endPanel.transform, "EndTitle", "圣油重燃", 46, new Vector2(0f, 0.62f), new Vector2(1f, 0.96f), new Vector2(20f, 0f), new Vector2(-20f, 0f), TextAlignmentOptions.Center, new Color(1.0f, 0.80f, 0.36f, 1f));
            TextMeshProUGUI endSub = CreateTmpText(endPanel.transform, "EndSub", "按 [R] 再次游玩", 24, new Vector2(0f, 0.34f), new Vector2(1f, 0.60f), new Vector2(20f, 0f), new Vector2(-20f, 0f), TextAlignmentOptions.Center, Color.white);
            UnityEngine.UI.Button restartBtn = CreateUiButton(endPanel.transform, "BtnEndRestart", "再战一局 [R]", 22, new Vector2(0.30f, 0.16f), new Vector2(240f, 56f), new Color(0.76f, 0.20f, 0.26f, 1f), out _);
            UnityEngine.UI.Button menuBtn = CreateUiButton(endPanel.transform, "BtnEndMenu", "返回主菜单", 22, new Vector2(0.70f, 0.16f), new Vector2(240f, 56f), new Color(0.20f, 0.22f, 0.28f, 1f), out _);
            endPanel.SetActive(false);

            var hud = GetOrAddComponent<HudPresenter>(canvasGo);
            hud.WireReferences(hpFillRect, hpFillImg, hpValTxt, formTxt, debtFillRect, debtFillImg, debtTxt, bulletPips, goldTxt, promptBox, promptTxt, endPanel, endTitle, endSub, stageSeedTxt, relicsTxt, restartBtn, menuBtn);

            // 4. Sacred Oil Altar Overlay (Step 1: 2-Choose-1 Draft, Step 2: Gold Forge + 40G Full Heal)
            var altarRoot = CreateUiPanel(canvasGo.transform, "AltarOverlayPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1140f, 680f), new Color(0.05f, 0.05f, 0.08f, 0.95f));
            TextMeshProUGUI altarHeader = CreateTmpText(altarRoot.transform, "AltarHeader", "圣油祭坛", 34, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -66f), new Vector2(-24f, -14f), TextAlignmentOptions.Center, new Color(1.0f, 0.78f, 0.36f, 1f));
            TextMeshProUGUI altarVitals = CreateTmpText(altarRoot.transform, "AltarVitals", "金币: 0 G", 22, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -108f), new Vector2(-24f, -70f), TextAlignmentOptions.Center, Color.white);

            // Step 1 container
            var draftStep = CreateUiPanel(altarRoot.transform, "DraftStepContainer", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            draftStep.GetComponent<RectTransform>().offsetMin = new Vector2(24f, 24f);
            draftStep.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -120f);

            UnityEngine.UI.Button dBtn0 = CreateUiButton(draftStep.transform, "DraftCard0", "", 22, new Vector2(0.26f, 0.52f), new Vector2(460f, 390f), new Color(0.14f, 0.12f, 0.18f, 0.96f), out _);
            TextMeshProUGUI dTitle0 = CreateTmpText(dBtn0.transform, "Title", "圣物 1", 28, new Vector2(0f, 0.72f), new Vector2(1f, 0.96f), new Vector2(18f, 0f), new Vector2(-18f, 0f), TextAlignmentOptions.Center, new Color(1.0f, 0.78f, 0.38f, 1f));
            TextMeshProUGUI dDesc0 = CreateTmpText(dBtn0.transform, "Desc", "说明", 21, new Vector2(0f, 0.10f), new Vector2(1f, 0.70f), new Vector2(22f, 0f), new Vector2(-22f, 0f), TextAlignmentOptions.TopLeft, Color.white);

            UnityEngine.UI.Button dBtn1 = CreateUiButton(draftStep.transform, "DraftCard1", "", 22, new Vector2(0.74f, 0.52f), new Vector2(460f, 390f), new Color(0.14f, 0.12f, 0.18f, 0.96f), out _);
            TextMeshProUGUI dTitle1 = CreateTmpText(dBtn1.transform, "Title", "圣物 2", 28, new Vector2(0f, 0.72f), new Vector2(1f, 0.96f), new Vector2(18f, 0f), new Vector2(-18f, 0f), TextAlignmentOptions.Center, new Color(1.0f, 0.78f, 0.38f, 1f));
            TextMeshProUGUI dDesc1 = CreateTmpText(dBtn1.transform, "Desc", "说明", 21, new Vector2(0f, 0.10f), new Vector2(1f, 0.70f), new Vector2(22f, 0f), new Vector2(-22f, 0f), TextAlignmentOptions.TopLeft, Color.white);

            // Step 2 container
            var forgeStep = CreateUiPanel(altarRoot.transform, "ForgeStepContainer", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            forgeStep.GetComponent<RectTransform>().offsetMin = new Vector2(24f, 24f);
            forgeStep.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -120f);

            var fBtns = new UnityEngine.UI.Button[3];
            var fLabels = new TextMeshProUGUI[3];
            var fCosts = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                float ay = 0.80f - i * 0.22f;
                var row = CreateUiPanel(forgeStep.transform, $"ForgeRow_{i}", new Vector2(0.5f, ay), new Vector2(0.5f, ay), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 98f), new Color(0.12f, 0.12f, 0.17f, 0.94f));
                fLabels[i] = CreateTmpText(row.transform, "RelicInfo", $"Relic {i}", 21, new Vector2(0f, 0f), new Vector2(0.74f, 1f), new Vector2(18f, 8f), new Vector2(-10f, -8f), TextAlignmentOptions.Left, Color.white);
                fBtns[i] = CreateUiButton(row.transform, "UpgradeBtn", "锻造", 20, new Vector2(0.87f, 0.5f), new Vector2(220f, 64f), new Color(0.68f, 0.24f, 0.26f, 1f), out fCosts[i]);
            }

            UnityEngine.UI.Button healBtn = CreateUiButton(forgeStep.transform, "BtnHealFull", "圣油愈合 (40 G)", 22, new Vector2(0.28f, 0.10f), new Vector2(360f, 66f), new Color(0.22f, 0.46f, 0.34f, 1f), out TextMeshProUGUI healLbl);
            UnityEngine.UI.Button proceedBtn = CreateUiButton(forgeStep.transform, "BtnProceedNext", "踏入雾门 · 前往下一幕", 24, new Vector2(0.72f, 0.10f), new Vector2(400f, 66f), new Color(0.82f, 0.56f, 0.18f, 1f), out TextMeshProUGUI proceedLbl);

            var altarPresenter = GetOrAddComponent<AltarDraftPresenter>(canvasGo);
            altarPresenter.WireReferences(
                altarRoot,
                altarHeader,
                altarVitals,
                draftStep,
                forgeStep,
                dBtn0, dTitle0, dDesc0,
                dBtn1, dTitle1, dDesc1,
                fBtns, fLabels, fCosts,
                healBtn, healLbl,
                proceedBtn, proceedLbl);
        }

        private static void WireInteractablePrefabs(DoorDebrisShard debrisPrefab)
        {
            string doorPath = $"{InteractablesDir}/DestructibleDoor.prefab";
            Sprite doorIntact = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/common/prop_wooden_door_cracked.png");
            Sprite[] debrisSprites = LoadSpritesFromAsset("Assets/_Project/Art/Tilesets/common/prop_wooden_door_debris.png");

            GameObject doorRoot = PrefabUtility.LoadPrefabContents(doorPath);
            try
            {
                RemoveMissingScriptsRecursive(doorRoot);
                doorRoot.layer = BloodDebtConstants.LayerDestructibleDoor;
                var box = GetOrAddComponent<BoxCollider2D>(doorRoot);
                box.isTrigger = false;
                box.size = new Vector2(1.0f, 2.0f);
                box.offset = new Vector2(0f, 1.0f);
                var doorComp = GetOrAddComponent<DestructibleDoor>(doorRoot);
                doorComp.ConfigureAssets(doorIntact, debrisSprites, debrisPrefab);
                PrefabUtility.SaveAsPrefabAsset(doorRoot, doorPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(doorRoot);
            }

            string chestPath = $"{InteractablesDir}/HunterChest.prefab";
            Sprite chestClosed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/common/prop_chest_closed.png");
            Sprite chestOpened = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/common/prop_chest_opened.png");
            Sprite chestSmashed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/common/prop_chest_smashed.png");

            GameObject chestRoot = PrefabUtility.LoadPrefabContents(chestPath);
            try
            {
                RemoveMissingScriptsRecursive(chestRoot);
                chestRoot.layer = BloodDebtConstants.LayerInteractable;
                var box = GetOrAddComponent<BoxCollider2D>(chestRoot);
                box.isTrigger = true;
                var chestComp = GetOrAddComponent<HunterChest>(chestRoot);
                chestComp.ConfigureAssets(chestClosed, chestOpened, chestSmashed);
                PrefabUtility.SaveAsPrefabAsset(chestRoot, chestPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(chestRoot);
            }

            string altarPath = $"{InteractablesDir}/SacredAltar.prefab";
            GameObject altarRoot = PrefabUtility.LoadPrefabContents(altarPath);
            try
            {
                RemoveMissingScriptsRecursive(altarRoot);
                altarRoot.layer = BloodDebtConstants.LayerInteractable;
                var box = GetOrAddComponent<BoxCollider2D>(altarRoot);
                box.isTrigger = true;
                GetOrAddComponent<SacredAltar>(altarRoot);
                PrefabUtility.SaveAsPrefabAsset(altarRoot, altarPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(altarRoot);
            }
        }

        private static GameObject CreateUiPanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static GameObject CreateStretchFill(
            Transform parent,
            string name,
            Color color,
            out RectTransform rect,
            out UnityEngine.UI.Image image)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image = go.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return go;
        }

        private static TextMeshProUGUI CreateTmpText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            TextAlignmentOptions align,
            Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateUiButton(
            Transform parent,
            string name,
            string label,
            float fontSize,
            Vector2 anchorCenter,
            Vector2 size,
            Color bgColor,
            out TextMeshProUGUI labelOut)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorCenter;
            rt.anchorMax = anchorCenter;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            labelOut = CreateTmpText(go.transform, "Label", label, fontSize, Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f), TextAlignmentOptions.Center, Color.white);
            return btn;
        }

        private static TMP_InputField CreateTmpInputField(
            Transform parent,
            string name,
            string initialValue,
            Vector2 anchorCenter,
            Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorCenter;
            rt.anchorMax = anchorCenter;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            var bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.14f, 0.16f, 0.22f, 1f);
            bg.raycastTarget = true;

            var areaGo = new GameObject("Text Area");
            areaGo.transform.SetParent(go.transform, false);
            var areaRt = areaGo.AddComponent<RectTransform>();
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(10f, 4f);
            areaRt.offsetMax = new Vector2(-10f, -4f);
            areaGo.AddComponent<RectMask2D>();

            TextMeshProUGUI placeholder = CreateTmpText(areaGo.transform, "Placeholder", "输入数字种子...", 20, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.6f, 0.6f, 0.65f, 0.6f));
            TextMeshProUGUI textComp = CreateTmpText(areaGo.transform, "Text", initialValue, 22, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, Color.white);

            var field = go.AddComponent<TMP_InputField>();
            field.textViewport = areaRt;
            field.textComponent = textComp;
            field.placeholder = placeholder;
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.text = initialValue;
            return field;
        }

        private static void EnsureEventSystem()
        {
            EventSystem es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
            }
            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static Sprite FindSpriteInAtlas(string atlasPngPath, string spriteName)
        {
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(atlasPngPath))
            {
                if (obj is Sprite sp && sp.name == spriteName)
                {
                    return sp;
                }
            }
            throw new Exception($"Sprite '{spriteName}' not found in '{atlasPngPath}'");
        }

        private static Sprite[] LoadSpritesFromAsset(string assetPath)
        {
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var list = new List<Sprite>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp) list.Add(sp);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        private static void RemoveMissingScriptsRecursive(GameObject root)
        {
            if (root == null) return;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
            foreach (Transform child in root.transform)
            {
                RemoveMissingScriptsRecursive(child.gameObject);
            }
        }

        private static void DeleteAssetIfExists(string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static T CreateOrUpdateAsset<T>(string path, Action<T> configure) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            configure?.Invoke(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }
    }
}
