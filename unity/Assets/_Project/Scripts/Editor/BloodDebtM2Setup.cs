using System;
using System.Collections.Generic;
using System.IO;
using BloodDebt.Core;
using BloodDebt.Gameplay;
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

namespace BloodDebt.Editor
{
    /// <summary>
    /// Idempotently creates all M2 ScriptableObjects, Player/Enemy/VFX prefabs,
    /// wires Interactables cleanly across chunks, and assembles Gameplay_Run.unity.
    /// </summary>
    public static class BloodDebtM2Setup
    {
        private const string ConfigsRoot = "Assets/_Project/Configs";
        private const string EnemyConfigsRoot = ConfigsRoot + "/Enemies";
        private const string PrefabsPlayerRoot = "Assets/_Project/Prefabs/Player";
        private const string PrefabsEnemiesRoot = "Assets/_Project/Prefabs/Enemies";
        private const string PrefabsVfxRoot = "Assets/_Project/Prefabs/VFX";
        private const string ArtVfxRoot = "Assets/_Project/Art/VFX";
        private const string ArtUiRoot = "Assets/_Project/Art/UI";

        [MenuItem("Blood Debt/Setup/Build M2 Vertical Slice")]
        public static void MenuBuildM2VerticalSlice()
        {
            Debug.Log(BuildM2VerticalSlice());
        }

        public static string BuildM2VerticalSlice()
        {
            EnsureFolder(ConfigsRoot);
            EnsureFolder(EnemyConfigsRoot);
            EnsureFolder(PrefabsPlayerRoot);
            EnsureFolder(PrefabsEnemiesRoot);
            EnsureFolder(PrefabsVfxRoot);
            EnsureFolder(ArtVfxRoot);
            EnsureFolder(ArtUiRoot);

            Material litMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteLitMatPath);
            Material unlitMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteUnlitMatPath);
            if (litMat == null || unlitMat == null)
            {
                throw new Exception("Missing baseline materials. Run M1 ApplyBaseline first.");
            }

            // 1. Utility sprites (UI WhiteRect & InquisitorBolt)
            Sprite whiteRectSprite = CreatePixelPngSprite($"{ArtUiRoot}/WhiteRect.png", 8, 8, Color.white, Color.white);
            Sprite boltSprite = CreatePixelPngSprite($"{ArtVfxRoot}/InquisitorBolt.png", 16, 6,
                new Color(1f, 0.28f, 0.24f, 1f), new Color(1f, 0.92f, 0.65f, 1f));

            // 2. Zero-friction PhysicsMaterial2D for actor capsules/boxes
            PhysicsMaterial2D noFrictionMat = CreateOrUpdateNoFrictionPhysicsMat($"{ConfigsRoot}/PhysicsMat_ActorNoFriction.physicsMaterial2D");

            // 3. ScriptableObject Configs
            PlayerFormConfigSO formCfg = CreateOrUpdateAsset<PlayerFormConfigSO>($"{ConfigsRoot}/PlayerFormConfig.asset", cfg =>
            {
                cfg.maxHealth = 100f;
                cfg.gravityScale = 4.5f;
                cfg.fallGravityScale = 5.4f;
                cfg.maxFallSpeed = 24f;
                cfg.coyoteTime = 0.10f;
                cfg.jumpBufferTime = 0.12f;
                cfg.jumpCutMultiplier = 0.48f;
                cfg.dropThroughDuration = 0.24f;
                cfg.hurtInvulnDuration = 0.55f;
                cfg.spikeDamage = 15f;
                cfg.capsuleSize = new Vector2(0.72f, 1.72f);
                cfg.capsuleOffset = new Vector2(0f, 0.86f);
                cfg.mordecaiMoveSpeed = 5.8f;
                cfg.mordecaiJumpHeight = 3.55f;
                cfg.rollDistance = 3.4f;
                cfg.rollDuration = 0.32f;
                cfg.rollIFrameDuration = 0.28f;
                cfg.rollCooldown = 0.55f;
                cfg.maxAmmo = 3;
                cfg.swordSlashADamage = 18f;
                cfg.swordSlashBDamage = 24f;
                cfg.flintlockDamage = 48f;
                cfg.viegoBaseMoveSpeed = 9.5f;
                cfg.viegoMaxMoveSpeed = 12.2f;
                cfg.viegoFirstJumpHeight = 3.55f;
                cfg.viegoDoubleJumpHeight = 2.60f;
                cfg.dashDistance = 6.5f;
                cfg.dashDuration = 0.22f;
                cfg.dashCooldown = 0.45f;
                cfg.dashAirCharges = 1;
                cfg.claw1BaseDamage = 32f;
                cfg.claw2BaseDamage = 36f;
                cfg.claw3BaseDamage = 48f;
            });

            BloodDebtFormulaConfigSO debtCfg = CreateOrUpdateAsset<BloodDebtFormulaConfigSO>($"{ConfigsRoot}/BloodDebtFormulaConfig.asset", cfg =>
            {
                cfg.awakeningThreshold = 8;
                cfg.normalMaxStacks = 20;
                cfg.overflowMaxStacks = 25;
                cfg.unawakenedAtkBase = 0.35f;
                cfg.unawakenedAtkPerStack = 0.06f;
                cfg.unawakenedSpdPerStack = 0.015f;
                cfg.awakenedAtkBase = 1.15f;
                cfg.awakenedAtkPerExtraStack = 0.10f;
                cfg.awakenedSpdPerStack = 0.025f;
                cfg.baseDrainPctPerSec = 0.045f;
                cfg.drainPctPerStackPerSec = 0.0045f;
                cfg.killHealPctNormal = 0.12f;
                cfg.killHealPctElite = 0.20f;
                cfg.killGraceDuration = 0.65f;
                cfg.eliteHitStanchDuration = 0.30f;
                cfg.breachDilationDuration = 0.80f;
                cfg.breachWorldTimeScale = 0.25f;
                cfg.lastStandMinHpPct = 0.20f;
                cfg.lastStandBonusDebt = 5;
                cfg.lastStandInvulnDuration = 0.55f;
            });

            EnemyConfigSO thrallCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemyConfigsRoot}/Enemy_BloodThrall.asset", c =>
            {
                c.enemyId = "blood_thrall";
                c.displayName = "Blood Thrall";
                c.maxHealth = 40f;
                c.isElite = false;
                c.isHeavyArmor = false;
                c.hasFrontShield = false;
                c.bloodDebtReward = 1;
                c.moveSpeed = 4.2f;
                c.aggroRange = 8.0f;
                c.attackRange = 1.5f;
                c.attackWindup = 0.35f;
                c.attackRecovery = 0.30f;
                c.attackCooldown = 1.10f;
                c.attackDamage = 15f;
                c.knockbackResistance = 0.15f;
                c.colliderSize = new Vector2(0.80f, 1.65f);
                c.colliderOffset = new Vector2(0f, 0.825f);
                c.visualScale = 1.0f;
            });

            EnemyConfigSO inqCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemyConfigsRoot}/Enemy_Inquisitor.asset", c =>
            {
                c.enemyId = "inquisitor";
                c.displayName = "Church Inquisitor";
                c.maxHealth = 45f;
                c.isElite = false;
                c.isHeavyArmor = false;
                c.hasFrontShield = false;
                c.bloodDebtReward = 1;
                c.moveSpeed = 2.6f;
                c.aggroRange = 11.0f;
                c.attackRange = 10.5f;
                c.attackWindup = 0.85f;
                c.attackRecovery = 0.25f;
                c.attackCooldown = 1.80f;
                c.attackDamage = 22f;
                c.projectileSpeed = 16.0f;
                c.recoilDistance = 1.1f;
                c.knockbackResistance = 0.25f;
                c.colliderSize = new Vector2(0.80f, 1.75f);
                c.colliderOffset = new Vector2(0f, 0.875f);
                c.visualScale = 1.0f;
            });

            EnemyConfigSO sentCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemyConfigsRoot}/Enemy_SilverSentinel.asset", c =>
            {
                c.enemyId = "silver_sentinel";
                c.displayName = "Silver Sentinel";
                c.maxHealth = 110f;
                c.isElite = false;
                c.isHeavyArmor = true;
                c.hasFrontShield = true;
                c.bloodDebtReward = 1;
                c.moveSpeed = 2.2f;
                c.aggroRange = 8.5f;
                c.attackRange = 1.85f;
                c.attackWindup = 0.55f;
                c.attackRecovery = 0.35f;
                c.attackCooldown = 1.40f;
                c.attackDamage = 30f;
                c.knockbackResistance = 0.85f;
                c.colliderSize = new Vector2(0.95f, 1.80f);
                c.colliderOffset = new Vector2(0f, 0.90f);
                c.visualScale = 1.0f;
            });

            EnemyConfigSO eliteCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemyConfigsRoot}/Enemy_SilverSentinel_Elite.asset", c =>
            {
                c.enemyId = "blood_knight";
                c.displayName = "Sanctum Captain";
                c.maxHealth = 240f;
                c.isElite = true;
                c.isHeavyArmor = true;
                c.hasFrontShield = true;
                c.bloodDebtReward = 3;
                c.moveSpeed = 2.5f;
                c.aggroRange = 10.0f;
                c.attackRange = 2.10f;
                c.attackWindup = 0.60f;
                c.attackRecovery = 0.35f;
                c.attackCooldown = 1.30f;
                c.attackDamage = 36f;
                c.knockbackResistance = 0.95f;
                c.colliderSize = new Vector2(1.05f, 1.95f);
                c.colliderOffset = new Vector2(0f, 0.975f);
                c.visualScale = 1.18f;
            });

            // 4. VFX Prefabs
            GameObject debrisPrefab = BuildDoorDebrisPrefab(litMat);
            GameObject projPrefab = BuildEnemyProjectilePrefab(boltSprite, unlitMat);

            // 5. Wire existing Interactable Prefabs in-place so all 21 chunks inherit M2 scripts
            WireInteractablePrefabs(debrisPrefab);

            // 6. Player & Enemy Prefabs
            GameObject playerPrefab = BuildPlayerPrefab(formCfg, debtCfg, noFrictionMat, litMat);
            GameObject thrallPrefab = BuildEnemyPrefab<BloodThrallAI>("BloodThrall", "blood_thrall", "blood_thrall_anim_idle_00", thrallCfg, noFrictionMat, litMat, Color.white);
            GameObject inqPrefab = BuildInquisitorPrefab(inqCfg, noFrictionMat, litMat, unlitMat, projPrefab);
            GameObject sentPrefab = BuildEnemyPrefab<SilverSentinelAI>("SilverSentinel", "silver_sentinel", "silver_sentinel_anim_idle_00", sentCfg, noFrictionMat, litMat, Color.white);
            GameObject elitePrefab = BuildEnemyPrefab<SilverSentinelAI>("SilverSentinel_Elite", "silver_sentinel", "silver_sentinel_anim_idle_00", eliteCfg, noFrictionMat, litMat, new Color(1.0f, 0.72f, 0.72f, 1f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 7. Assemble Gameplay_Run.unity
            AssembleGameplayScene(
                formCfg,
                debtCfg,
                unlitMat,
                whiteRectSprite,
                debrisPrefab,
                projPrefab,
                playerPrefab,
                thrallPrefab,
                inqPrefab,
                sentPrefab,
                elitePrefab);

            // 8. Register Gameplay_Run in Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BloodDebtProjectSetup.GameplayScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "M2 Vertical Slice Built & Assembled Cleanly.";
        }

        private static GameObject BuildDoorDebrisPrefab(Material litMat)
        {
            string path = $"{PrefabsVfxRoot}/DoorDebris.prefab";
            Sprite defaultShard = LoadNamedSprite("Assets/_Project/Art/Tilesets/common/prop_wooden_door_debris.png", "door_debris_00");

            var go = new GameObject("DoorDebris");
            try
            {
                go.layer = BloodDebtConstants.LayerDebris;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = defaultShard;
                sr.sharedMaterial = litMat;
                sr.sortingLayerName = "Gameplay_Actors";
                sr.sortingOrder = 2;

                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.gravityScale = 3.2f;

                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.32f, 0.32f);

                go.AddComponent<DoorDebrisPiece>();
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static GameObject BuildEnemyProjectilePrefab(Sprite boltSprite, Material unlitMat)
        {
            string path = $"{PrefabsVfxRoot}/EnemyProjectile.prefab";
            var go = new GameObject("EnemyProjectile");
            try
            {
                go.layer = BloodDebtConstants.LayerEnemyHitbox;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = boltSprite;
                sr.sharedMaterial = unlitMat;
                sr.sortingLayerName = "Fg_Weather_VFX";
                sr.sortingOrder = 5;

                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;

                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.18f;

                go.AddComponent<EnemyProjectile>();
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void WireInteractablePrefabs(GameObject debrisPrefab)
        {
            var debrisSprites = new List<Sprite>(8);
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilesets/common/prop_wooden_door_debris.png"))
            {
                if (obj is Sprite sp) debrisSprites.Add(sp);
            }
            debrisSprites.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            EditPrefab("Assets/_Project/Prefabs/Interactables/DestructibleDoor.prefab", root =>
            {
                root.layer = BloodDebtConstants.LayerDestructibleDoor;
                var door = root.GetComponent<DestructibleDoor>();
                if (door == null) door = root.AddComponent<DestructibleDoor>();
                door.SetDebrisAssets(debrisPrefab, debrisSprites.ToArray());
            });

            Sprite closed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/common/prop_chest_closed.png");
            Sprite opened = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/common/prop_chest_opened.png");
            Sprite smashed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/common/prop_chest_smashed.png");

            EditPrefab("Assets/_Project/Prefabs/Interactables/HunterChest.prefab", root =>
            {
                root.layer = BloodDebtConstants.LayerInteractable;
                var box = root.GetComponent<BoxCollider2D>();
                if (box != null) box.isTrigger = true;
                var chest = root.GetComponent<HunterChest>();
                if (chest == null) chest = root.AddComponent<HunterChest>();
                chest.SetSprites(closed, opened, smashed);
            });

            EditPrefab("Assets/_Project/Prefabs/Interactables/SacredAltar.prefab", root =>
            {
                root.layer = BloodDebtConstants.LayerInteractable;
                var box = root.GetComponent<BoxCollider2D>();
                if (box != null) box.isTrigger = true;
                var altar = root.GetComponent<SacredAltar>();
                if (altar == null) altar = root.AddComponent<SacredAltar>();
                altar.SetAltarLight(root.GetComponentInChildren<Light2D>());
            });
        }

        private static GameObject BuildPlayerPrefab(
            PlayerFormConfigSO formCfg,
            BloodDebtFormulaConfigSO debtCfg,
            PhysicsMaterial2D noFrictionMat,
            Material litMat)
        {
            string path = $"{PrefabsPlayerRoot}/PlayerRoot.prefab";
            var root = new GameObject("PlayerRoot");
            try
            {
                root.tag = "Player";
                root.layer = BloodDebtConstants.LayerPlayer;

                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.freezeRotation = true;
                rb.gravityScale = formCfg.gravityScale;

                var cap = root.AddComponent<CapsuleCollider2D>();
                cap.size = formCfg.capsuleSize;
                cap.offset = formCfg.capsuleOffset;
                cap.sharedMaterial = noFrictionMat;

                var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>($"{ConfigsRoot}/BloodDebtInputActions.inputactions");
                var inputHandler = root.AddComponent<PlayerInputHandler>();
                inputHandler.SetInputActionAsset(inputAsset);

                var vitals = root.AddComponent<PlayerHealthAndResources>();
                vitals.SetConfigs(formCfg, debtCfg);

                var ctrl = root.AddComponent<PlayerController2D>();
                var hfsm = root.AddComponent<DualFormHFSM>();

                // VisualRoot
                var visRoot = new GameObject("VisualRoot");
                visRoot.transform.SetParent(root.transform, false);

                // MordecaiVisual
                var mordGo = CreateActorVisualChild(
                    visRoot.transform,
                    "MordecaiVisual",
                    "Assets/_Project/Art/Spritesheets/mordecai/mordecai_atlas_pixel.png",
                    "mordecai_anim_idle_00",
                    "Assets/_Project/Art/Animations/mordecai/mordecai_Controller.controller",
                    litMat,
                    out Animator mordAnim);
                mordGo.SetActive(true);

                var lantern = CreatePointLight(mordGo.transform, "LanternLight", new Vector3(0.32f, 1.0f, 0f),
                    5.8f, 1.15f, new Color(1.0f, 0.706f, 0.329f, 1f), true);
                var muzzle = CreatePointLight(mordGo.transform, "MuzzleFlashLight", new Vector3(0.85f, 1.15f, 0f),
                    10.0f, 2.6f, new Color(1.0f, 0.90f, 0.55f, 1f), false);

                // ViegoVisual
                var viegoGo = CreateActorVisualChild(
                    visRoot.transform,
                    "ViegoVisual",
                    "Assets/_Project/Art/Spritesheets/viego/viego_atlas_pixel.png",
                    "viego_anim_idle_00",
                    "Assets/_Project/Art/Animations/viego/viego_Controller.controller",
                    litMat,
                    out Animator viegoAnim);
                viegoGo.SetActive(false);

                var aura = CreatePointLight(viegoGo.transform, "BloodAuraLight", new Vector3(0f, 1.0f, 0f),
                    3.4f, 0.95f, new Color(0.863f, 0.149f, 0.220f, 1f), false);

                ctrl.SetConfigs(formCfg, visRoot.transform);
                hfsm.SetReferences(formCfg, mordGo, mordAnim, viegoGo, viegoAnim, lantern, muzzle, aura);

                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildEnemyPrefab<T>(
            string prefabName,
            string entityId,
            string idleSpriteName,
            EnemyConfigSO cfg,
            PhysicsMaterial2D noFrictionMat,
            Material litMat,
            Color tint) where T : EnemyBase
        {
            string path = $"{PrefabsEnemiesRoot}/{prefabName}.prefab";
            var go = new GameObject(prefabName);
            try
            {
                go.layer = BloodDebtConstants.LayerEnemy;

                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.freezeRotation = true;
                rb.gravityScale = 4.0f;

                var box = go.AddComponent<BoxCollider2D>();
                box.size = cfg.colliderSize;
                box.offset = cfg.colliderOffset;
                box.sharedMaterial = noFrictionMat;

                Sprite idleSp = LoadNamedSprite($"Assets/_Project/Art/Spritesheets/{entityId}/{entityId}_atlas_pixel.png", idleSpriteName);
                RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                    $"Assets/_Project/Art/Animations/{entityId}/{entityId}_Controller.controller");

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = idleSp;
                sr.sharedMaterial = litMat;
                sr.sortingLayerName = "Gameplay_Actors";
                sr.sortingOrder = 0;
                sr.color = tint;

                var anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = animCtrl;

                var ai = go.AddComponent<T>();
                ai.SetConfig(cfg, sr, anim, tint);

                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static GameObject BuildInquisitorPrefab(
            EnemyConfigSO cfg,
            PhysicsMaterial2D noFrictionMat,
            Material litMat,
            Material unlitMat,
            GameObject projPrefab)
        {
            GameObject prefab = BuildEnemyPrefab<InquisitorAI>(
                "Inquisitor", "inquisitor", "inquisitor_anim_idle_00",
                cfg, noFrictionMat, litMat, Color.white);

            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform existing = root.transform.Find("TelegraphLine");
                GameObject lineGo = existing != null ? existing.gameObject : new GameObject("TelegraphLine");
                lineGo.transform.SetParent(root.transform, false);
                var lr = lineGo.GetComponent<LineRenderer>();
                if (lr == null) lr = lineGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.startWidth = 0.04f;
                lr.endWidth = 0.02f;
                lr.sharedMaterial = unlitMat;
                lr.sortingLayerName = "Fg_Weather_VFX";
                lr.sortingOrder = 4;
                lr.startColor = new Color(1f, 0.15f, 0.18f, 0.9f);
                lr.endColor = new Color(1f, 0.15f, 0.18f, 0.25f);
                lr.enabled = false;

                var ai = root.GetComponent<InquisitorAI>();
                ai.SetProjectileAssets(projPrefab, lr);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static void AssembleGameplayScene(
            PlayerFormConfigSO formCfg,
            BloodDebtFormulaConfigSO debtCfg,
            Material unlitMat,
            Sprite whiteRectSprite,
            GameObject debrisPrefab,
            GameObject projPrefab,
            GameObject playerPrefab,
            GameObject thrallPrefab,
            GameObject inqPrefab,
            GameObject sentPrefab,
            GameObject elitePrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. _Systems
            var systemsGo = new GameObject("_Systems");
            systemsGo.AddComponent<LocalTimeScaleService>();
            var debtSys = systemsGo.AddComponent<BloodDebtSystem>();
            debtSys.SetConfig(debtCfg);
            var stitcher = systemsGo.AddComponent<ChunkStitcher>();
            var runMgr = systemsGo.AddComponent<RunManager>();
            var impSrc = systemsGo.AddComponent<CinemachineImpulseSource>();
            impSrc.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impSrc.ImpulseDefinition.ImpulseDuration = 0.16f;
            var fbDir = systemsGo.AddComponent<CombatFeedbackDirector>();
            fbDir.SetReferences(unlitMat);

            // 2. _WorldRoot
            var worldRoot = new GameObject("_WorldRoot");
            var parallaxGo = new GameObject("ParallaxRig");
            parallaxGo.transform.SetParent(worldRoot.transform, false);
            var parallaxCtrl = parallaxGo.AddComponent<ParallaxController>();
            Sprite farSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/t01_outer_wall/parallax_far.png");
            Sprite midSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/t01_outer_wall/parallax_mid.png");
            parallaxCtrl.SetSprites(farSp, midSp, unlitMat);

            var activeChunksGo = new GameObject("ActiveChunks");
            activeChunksGo.transform.SetParent(worldRoot.transform, false);

            // 3. _Actors
            var actorsGo = new GameObject("_Actors");
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, actorsGo.transform);
            playerGo.name = "PlayerRoot";
            playerGo.transform.position = new Vector3(4.5f, 4.0f, 0f);

            var enemiesGo = new GameObject("Enemies");
            enemiesGo.transform.SetParent(actorsGo.transform, false);

            // Wire ChunkStitcher + RunManager
            var t01Chunks = new List<GameObject>
            {
                LoadChunk("t01_01_start_porch_v1"),
                LoadChunk("t01_02_combat_fork_v1"),
                LoadChunk("t01_03_greed_vault_v1"),
                LoadChunk("t01_04_bastion_mid_v1"),
                LoadChunk("t01_05_blood_highway_v1"),
                LoadChunk("t01_06_elite_arena_v1"),
                LoadChunk("t01_07_altar_sanctuary_v1")
            };

            var bindings = new List<EnemyPrefabBinding>
            {
                new EnemyPrefabBinding { entityId = "blood_thrall", prefab = thrallPrefab },
                new EnemyPrefabBinding { entityId = "inquisitor", prefab = inqPrefab },
                new EnemyPrefabBinding { entityId = "silver_sentinel", prefab = sentPrefab },
                new EnemyPrefabBinding { entityId = "blood_priest", prefab = inqPrefab },
                new EnemyPrefabBinding { entityId = "blood_knight", prefab = elitePrefab }
            };

            stitcher.SetReferences(activeChunksGo.transform, enemiesGo.transform, playerGo.transform, t01Chunks, bindings);
            runMgr.SetReferences(stitcher, playerGo.GetComponent<DualFormHFSM>(), playerGo.GetComponent<PlayerHealthAndResources>());

            // 4. _VFX_Pools
            var poolsGo = new GameObject("_VFX_Pools");
            var poolMgr = poolsGo.AddComponent<PoolManager>();
            poolMgr.SetPrewarmEntries(new List<PoolManager.PrewarmEntry>
            {
                new PoolManager.PrewarmEntry { prefab = debrisPrefab, count = 24 },
                new PoolManager.PrewarmEntry { prefab = projPrefab, count = 16 }
            });

            // 5. _CameraAndLighting
            var camLightingRoot = new GameObject("_CameraAndLighting");

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camLightingRoot.transform, false);
            camGo.transform.position = new Vector3(4.5f, 5.4f, -10f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = BloodDebtConstants.ReferenceHeight / 2f / BloodDebtConstants.PixelsPerUnit;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(12f / 255f, 16f / 255f, 24f / 255f, 1f);
            cam.allowHDR = true;
            cam.allowMSAA = false;
            cam.allowDynamicResolution = false;
            camGo.AddComponent<AudioListener>();

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = -1;

            var ppCam = camGo.AddComponent<PixelPerfectCamera>();
            ppCam.assetsPPU = BloodDebtConstants.PixelsPerUnit;
            ppCam.refResolutionX = BloodDebtConstants.ReferenceWidth;
            ppCam.refResolutionY = BloodDebtConstants.ReferenceHeight;
            ppCam.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            ppCam.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;

            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;

            // Cinemachine Virtual Camera
            var vcamGo = new GameObject("CinemachineCam");
            vcamGo.transform.SetParent(camLightingRoot.transform, false);
            vcamGo.transform.position = new Vector3(4.5f, 5.4f, -10f);
            var cmCam = vcamGo.AddComponent<CinemachineCamera>();
            var target = cmCam.Target;
            target.TrackingTarget = playerGo.transform;
            cmCam.Target = target;
            var lens = cmCam.Lens;
            lens.OrthographicSize = BloodDebtConstants.ReferenceHeight / 2f / BloodDebtConstants.PixelsPerUnit;
            cmCam.Lens = lens;

            var posComp = vcamGo.AddComponent<CinemachinePositionComposer>();
            posComp.CameraDistance = 10f;
            posComp.TargetOffset = new Vector3(0f, 1.35f, 0f);
            posComp.Damping = new Vector3(0.28f, 0.38f, 0f);
            var lookahead = posComp.Lookahead;
            lookahead.Enabled = true;
            lookahead.Time = 0.22f;
            lookahead.Smoothing = 6f;
            posComp.Lookahead = lookahead;

            var impLst = vcamGo.AddComponent<CinemachineImpulseListener>();
            impLst.Use2DDistance = true;

            vcamGo.AddComponent<CinemachinePixelPerfect>();
            vcamGo.AddComponent<CameraRigController>();

            // GlobalLight2D & Volume
            var lightGo = new GameObject("GlobalLight2D");
            lightGo.transform.SetParent(camLightingRoot.transform, false);
            var globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.25f;
            globalLight.color = new Color(0.62f, 0.70f, 0.80f, 1f);

            var volGo = new GameObject("PostProcessVolume");
            volGo.transform.SetParent(camLightingRoot.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BloodDebtProjectSetup.DefaultVolumeProfilePath);

            // 6. _UI_OverlayCanvas + EventSystem
            BuildM2HudCanvas(whiteRectSprite);
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, BloodDebtProjectSetup.GameplayScenePath);
            EditorSceneManager.OpenScene(BloodDebtProjectSetup.GameplayScenePath, OpenSceneMode.Single);
        }

        private static void BuildM2HudCanvas(Sprite whiteRectSprite)
        {
            var canvasGo = new GameObject("_UI_OverlayCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var presenter = canvasGo.AddComponent<M2HudPresenter>();

            // Top-Left Panel
            var panelGo = CreateUiRect("TopLeftHudPanel", canvasGo.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -24f), new Vector2(540f, 220f));
            var panelBg = panelGo.AddComponent<UnityEngine.UI.Image>();
            panelBg.color = new Color(0.05f, 0.06f, 0.09f, 0.74f);
            panelBg.raycastTarget = false;

            TMP_Text formLbl = CreateTmpText("FormLabel", panelGo.transform, new Vector2(18f, -14f), new Vector2(500f, 36f),
                24, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.95f, 0.72f, 0.30f, 1f), "MORDECAI [F] Shatter");

            // HP Bar
            CreateBar(panelGo.transform, "HpBar", whiteRectSprite, new Vector2(18f, -56f), new Vector2(400f, 24f),
                new Color(0.75f, 0.14f, 0.18f, 1f), out UnityEngine.UI.Image hpFill);
            TMP_Text hpLbl = CreateTmpText("HpText", panelGo.transform, new Vector2(24f, -54f), new Vector2(380f, 24f),
                17, FontStyles.Bold, TextAlignmentOptions.Left, Color.white, "HP 100/100");

            // Blood Debt Bar
            CreateBar(panelGo.transform, "DebtBar", whiteRectSprite, new Vector2(18f, -92f), new Vector2(400f, 22f),
                new Color(0.55f, 0.14f, 0.18f, 1f), out UnityEngine.UI.Image debtFill);
            debtFill.fillAmount = 0f;
            TMP_Text debtLbl = CreateTmpText("DebtText", panelGo.transform, new Vector2(24f, -90f), new Vector2(390f, 22f),
                16, FontStyles.Bold, TextAlignmentOptions.Left, Color.white, "DEBT 0/20");

            TMP_Text statusLbl = CreateTmpText("StatusBadge", panelGo.transform, new Vector2(430f, -56f), new Vector2(150f, 52f),
                16, FontStyles.Bold, TextAlignmentOptions.Left, Color.white, "");

            TMP_Text ammoLbl = CreateTmpText("AmmoText", panelGo.transform, new Vector2(18f, -128f), new Vector2(260f, 32f),
                20, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.82f, 0.90f, 1.0f, 1f), "SILVER [*] [*] [*]");

            TMP_Text goldLbl = CreateTmpText("GoldText", panelGo.transform, new Vector2(290f, -128f), new Vector2(220f, 32f),
                20, FontStyles.Bold, TextAlignmentOptions.Left, new Color(1.0f, 0.84f, 0.30f, 1f), "GOLD 0");

            CreateTmpText("ControlsHint", panelGo.transform, new Vector2(18f, -168f), new Vector2(510f, 32f),
                14, FontStyles.Normal, TextAlignmentOptions.Left, new Color(0.75f, 0.78f, 0.82f, 0.9f),
                "A/D Move | W/Space Jump | S+Space Drop | J/LMB Attack | K/RMB Shot | Shift Dodge | F Shatter | E Use");

            // Bottom-Center Prompt
            var promptGo = CreateUiRect("PromptLabel", canvasGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 54f), new Vector2(900f, 48f));
            var promptLbl = promptGo.AddComponent<TextMeshProUGUI>();
            promptLbl.fontSize = 24;
            promptLbl.fontStyle = FontStyles.Bold;
            promptLbl.alignment = TextAlignmentOptions.Center;
            promptLbl.color = new Color(1.0f, 0.90f, 0.55f, 1f);
            promptLbl.raycastTarget = false;
            promptLbl.text = string.Empty;

            // Center Result Banner
            var bannerGo = CreateUiRect("ResultBanner", canvasGo.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(820f, 180f));
            var bannerBg = bannerGo.AddComponent<UnityEngine.UI.Image>();
            bannerBg.color = new Color(0.04f, 0.04f, 0.06f, 0.88f);
            bannerBg.raycastTarget = false;

            var bannerTextGo = CreateUiRect("BannerText", bannerGo.transform,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            var bannerLbl = bannerTextGo.AddComponent<TextMeshProUGUI>();
            bannerLbl.fontSize = 32;
            bannerLbl.fontStyle = FontStyles.Bold;
            bannerLbl.alignment = TextAlignmentOptions.Center;
            bannerLbl.raycastTarget = false;
            bannerGo.SetActive(false);

            presenter.SetWidgets(formLbl, hpLbl, hpFill, debtLbl, debtFill, statusLbl, ammoLbl, goldLbl, promptLbl, bannerGo, bannerLbl);
        }

        private static GameObject CreateUiRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private static TMP_Text CreateTmpText(string name, Transform parent, Vector2 pos, Vector2 size,
            float fontSize, FontStyles style, TextAlignmentOptions align, Color color, string initialText)
        {
            var go = CreateUiRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.text = initialText;
            return tmp;
        }

        private static void CreateBar(Transform parent, string name, Sprite whiteRect, Vector2 pos, Vector2 size, Color fillColor, out UnityEngine.UI.Image fillImg)
        {
            var bgGo = CreateUiRect(name + "_Bg", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            var bgImg = bgGo.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = whiteRect;
            bgImg.color = new Color(0.12f, 0.12f, 0.16f, 0.95f);
            bgImg.raycastTarget = false;

            var fillGo = CreateUiRect(name + "_Fill", bgGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = whiteRect;
            fillImg.type = UnityEngine.UI.Image.Type.Filled;
            fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
        }

        private static GameObject LoadChunk(string chunkName)
        {
            string p = $"Assets/_Project/Prefabs/Chunks/t01_outer_wall/{chunkName}.prefab";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (go == null) throw new FileNotFoundException($"Missing chunk prefab: {p}");
            return go;
        }

        private static GameObject CreateActorVisualChild(
            Transform parent,
            string name,
            string atlasPngPath,
            string initialSpriteName,
            string controllerPath,
            Material litMat,
            out Animator anim)
        {
            Sprite sp = LoadNamedSprite(atlasPngPath, initialSpriteName);
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = litMat;
            sr.sortingLayerName = "Gameplay_Actors";
            sr.sortingOrder = 1;

            anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            return go;
        }

        private static Light2D CreatePointLight(Transform parent, string name, Vector3 localPos, float radius, float intensity, Color color, bool enabled)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l2d = go.AddComponent<Light2D>();
            l2d.lightType = Light2D.LightType.Point;
            l2d.pointLightOuterRadius = radius;
            l2d.pointLightInnerRadius = radius * 0.25f;
            l2d.intensity = intensity;
            l2d.color = color;
            l2d.enabled = enabled;
            return l2d;
        }

        private static void EditPrefab(string prefabPath, Action<GameObject> editAction)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                editAction(root);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Sprite LoadNamedSprite(string assetPath, string spriteName)
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is Sprite sp && sp.name == spriteName) return sp;
            }
            throw new Exception($"Sprite '{spriteName}' not found inside {assetPath}");
        }

        private static Sprite CreatePixelPngSprite(string assetPath, int width, int height, Color outerColor, Color coreColor)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool isInner = x > 1 && x < width - 2 && y > 0 && y < height - 1;
                    tex.SetPixel(x, y, isInner ? coreColor : outerColor);
                }
            }
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = BloodDebtConstants.PixelsPerUnit;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static PhysicsMaterial2D CreateOrUpdateNoFrictionPhysicsMat(string assetPath)
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(assetPath);
            if (mat == null)
            {
                mat = new PhysicsMaterial2D("PhysicsMat_ActorNoFriction");
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            mat.friction = 0f;
            mat.bounciness = 0f;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T CreateOrUpdateAsset<T>(string assetPath, Action<T> configure) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            configure?.Invoke(asset);
            EditorUtility.SetDirty(asset);
            return asset;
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
