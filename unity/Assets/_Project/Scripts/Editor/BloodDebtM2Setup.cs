using System;
using System.IO;
using BloodDebt.Core;
using BloodDebt.Gameplay.Animation;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Gameplay.Input;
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
    public static class BloodDebtM2Setup
    {
        private const string ConfigsDir = "Assets/_Project/Configs";
        private const string EnemiesConfigDir = ConfigsDir + "/Enemies";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string PlayerPrefabDir = PrefabsDir + "/Player";
        private const string EnemiesPrefabDir = PrefabsDir + "/Enemies";
        private const string VfxPrefabDir = PrefabsDir + "/VFX";
        private const string InteractablesDir = PrefabsDir + "/Interactables";
        private const string ChunksT01Dir = PrefabsDir + "/Chunks/t01_outer_wall";

        [MenuItem("Blood Debt/Setup/Build M2 Vertical Slice")]
        public static void MenuBuildAll()
        {
            Debug.Log(BuildAll());
        }

        public static string BuildAll()
        {
            CleanStaleRollbackArtifacts();

            EnsureFolder(ConfigsDir);
            EnsureFolder(EnemiesConfigDir);
            EnsureFolder(PlayerPrefabDir);
            EnsureFolder(EnemiesPrefabDir);
            EnsureFolder(VfxPrefabDir);

            Material litMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteLitMatPath);
            Material unlitMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteUnlitMatPath);
            if (litMat == null || unlitMat == null)
            {
                throw new Exception("Missing M1 materials. Run BloodDebtProjectSetup.ApplyBaseline() first.");
            }

            // 1. PhysicsMaterial2D (zero friction for crisp platforming & 1x2u doorway clearance)
            PhysicsMaterial2D zeroFriction = CreateOrUpdateZeroFrictionMaterial();

            // 2. InputActionAsset (.inputactions)
            InputActionAsset inputActions = CreateOrUpdateInputActionsAsset();

            // 3. Config ScriptableObjects
            PlayerFormConfigSO formCfg = CreateOrUpdateAsset<PlayerFormConfigSO>($"{ConfigsDir}/PlayerFormConfig.asset", so =>
            {
                so.maxHp = 100f;
                so.capsuleSize = new Vector2(0.68f, 1.72f);
                so.capsuleOffset = new Vector2(0f, 0.86f);
                so.maxSilverBullets = 5;
                so.rollIFrameSec = 0.32f;
                so.rollCooldownSec = 0.46f;
                so.slashADamage = 16f;
                so.slashADurationSec = 0.46f;
                so.slashAActiveStartSec = 0.12f;
                so.slashAActiveEndSec = 0.26f;
                so.slashACancelSec = 0.32f;
                so.slashBDamage = 21f;
                so.slashBDurationSec = 0.52f;
                so.slashBActiveStartSec = 0.13f;
                so.slashBActiveEndSec = 0.28f;
                so.slashBCancelSec = 0.38f;
                so.mordecaiSlashAFatigueSec = 0.18f;
                so.mordecaiSlashBFatigueSec = 0.34f;
                so.flintlockDamage = 40f;
                so.shootDurationSec = 0.46f;
                so.shootFireAtSec = 0.10f;
                so.mordecaiShootFatigueSec = 0.36f;
                so.mordecaiPostHitInvulnSec = 0.78f;
                so.viegoPostHitInvulnSec = 0.65f;
                so.dashDistance = 3.9f;
                so.dashDurationSec = 0.16f;
            });

            BloodDebtFormulaConfigSO debtCfg = CreateOrUpdateAsset<BloodDebtFormulaConfigSO>($"{ConfigsDir}/BloodDebtFormulaConfig.asset", _ => { });

            EnemyConfigSO thrallCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/BloodThrallConfig.asset", so =>
            {
                so.entityId = "blood_thrall";
                so.displayName = "血奴杂兵";
                so.maxHp = 40f;
                so.moveSpeed = 3.4f;
                so.patrolSpeed = 1.6f;
                so.patrolRadius = 3.5f;
                so.aggroRange = 8.0f;
                so.attackRange = 1.5f;
                so.windupSec = 0.42f;
                so.activeSec = 0.14f;
                so.recoverySec = 0.35f;
                so.cooldownSec = 1.10f;
                so.attackDamage = 12f;
                so.bloodDebtReward = 1;
                so.goldReward = 8;
                so.ammoRewardOnKill = 0;
                so.isElite = false;
                so.isHighArmor = false;
                so.hasFrontShield = false;
                so.hasSuperArmor = false;
                so.colliderSize = new Vector2(0.72f, 1.60f);
                so.colliderOffset = new Vector2(0f, 0.80f);
            });

            EnemyConfigSO inquisitorCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/InquisitorConfig.asset", so =>
            {
                so.entityId = "inquisitor";
                so.displayName = "教廷火铳手";
                so.maxHp = 45f;
                so.moveSpeed = 2.0f;
                so.patrolSpeed = 1.2f;
                so.patrolRadius = 2.2f;
                so.aggroRange = 11.5f;
                so.attackRange = 11.0f;
                so.windupSec = 1.00f;
                so.activeSec = 0.12f;
                so.recoverySec = 0.32f;
                so.cooldownSec = 2.15f;
                so.attackDamage = 16f;
                so.projectileSpeed = 13.5f;
                so.recoilStepSpeed = 3.2f;
                so.bloodDebtReward = 1;
                so.goldReward = 12;
                so.ammoRewardOnKill = 1;
                so.isElite = false;
                so.isHighArmor = false;
                so.hasFrontShield = false;
                so.hasSuperArmor = false;
                so.colliderSize = new Vector2(0.72f, 1.72f);
                so.colliderOffset = new Vector2(0f, 0.86f);
            });

            EnemyConfigSO sentinelCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/SilverSentinelConfig.asset", so =>
            {
                so.entityId = "silver_sentinel";
                so.displayName = "圣银重盾卫兵";
                so.maxHp = 95f;
                so.moveSpeed = 1.8f;
                so.patrolSpeed = 1.1f;
                so.patrolRadius = 3.0f;
                so.aggroRange = 8.5f;
                so.attackRange = 1.8f;
                so.windupSec = 0.65f;
                so.activeSec = 0.16f;
                so.recoverySec = 0.45f;
                so.cooldownSec = 1.45f;
                so.attackDamage = 22f;
                so.bloodDebtReward = 2;
                so.goldReward = 22;
                so.ammoRewardOnKill = 0;
                so.isElite = false;
                so.isHighArmor = true;
                so.hasFrontShield = true;
                so.hasSuperArmor = true;
                so.colliderSize = new Vector2(0.84f, 1.82f);
                so.colliderOffset = new Vector2(0f, 0.91f);
            });

            EnemyConfigSO sentinelEliteCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/SilverSentinelEliteConfig.asset", so =>
            {
                so.entityId = "blood_knight";
                so.displayName = "重盾守关精英";
                so.maxHp = 220f;
                so.moveSpeed = 2.1f;
                so.patrolSpeed = 1.2f;
                so.patrolRadius = 4.0f;
                so.aggroRange = 10.5f;
                so.attackRange = 2.0f;
                so.windupSec = 0.60f;
                so.activeSec = 0.18f;
                so.recoverySec = 0.50f;
                so.cooldownSec = 1.20f;
                so.attackDamage = 34f;
                so.bloodDebtReward = 3;
                so.goldReward = 40;
                so.ammoRewardOnKill = 0;
                so.isElite = true;
                so.isHighArmor = true;
                so.hasFrontShield = true;
                so.hasSuperArmor = true;
                so.colliderSize = new Vector2(0.92f, 1.92f);
                so.colliderOffset = new Vector2(0f, 0.96f);
            });

            EnemyConfigSO priestTempCfg = CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesConfigDir}/BloodPriestTempConfig.asset", so =>
            {
                so.entityId = "blood_priest";
                so.displayName = "高阶督战铳手";
                so.maxHp = 65f;
                so.moveSpeed = 2.0f;
                so.patrolSpeed = 1.1f;
                so.patrolRadius = 2.0f;
                so.aggroRange = 12.0f;
                so.attackRange = 11.5f;
                so.windupSec = 0.80f;
                so.activeSec = 0.12f;
                so.recoverySec = 0.30f;
                so.cooldownSec = 1.70f;
                so.attackDamage = 24f;
                so.projectileSpeed = 16.0f;
                so.recoilStepSpeed = 3.2f;
                so.bloodDebtReward = 3;
                so.goldReward = 18;
                so.ammoRewardOnKill = 0;
                so.isElite = true;
                so.isHighArmor = true;
                so.hasFrontShield = false;
                so.hasSuperArmor = false;
                so.colliderSize = new Vector2(0.72f, 1.72f);
                so.colliderOffset = new Vector2(0f, 0.86f);
            });

            // 4. Pooled VFX & Projectile Prefabs
            DoorDebrisShard debrisPrefab = BuildDoorDebrisPrefab(litMat);
            EnemyProjectile boltPrefab = BuildEnemyBoltPrefab(unlitMat);

            // 5. Wire runtime scripts onto M1 Interactables (updating nested chunk prefabs seamlessly)
            WireInteractablePrefabs(debrisPrefab);

            // 6. Player & P0 Enemy Prefabs
            GameObject playerPrefab = BuildPlayerRootPrefab(formCfg, debtCfg, inputActions, zeroFriction, litMat, unlitMat);
            GameObject thrallPrefab = BuildEnemyPrefab<BloodThrallAI>("BloodThrall", "blood_thrall", "blood_thrall_anim_idle_00", thrallCfg, litMat, unlitMat, zeroFriction, null);
            GameObject inquisitorPrefab = BuildEnemyPrefab<InquisitorAI>("Inquisitor", "inquisitor", "inquisitor_anim_idle_00", inquisitorCfg, litMat, unlitMat, zeroFriction, boltPrefab);
            GameObject sentinelPrefab = BuildEnemyPrefab<SilverSentinelAI>("SilverSentinel", "silver_sentinel", "silver_sentinel_anim_idle_00", sentinelCfg, litMat, unlitMat, zeroFriction, null);

            // 7. Enemy Spawn Catalog
            EnemySpawnCatalogSO spawnCatalog = CreateOrUpdateAsset<EnemySpawnCatalogSO>($"{ConfigsDir}/Theme01EnemySpawnCatalog.asset", so =>
            {
                so.entries = new[]
                {
                    new EnemySpawnCatalogEntry { entityId = "blood_thrall", prefab = thrallPrefab, configOverride = thrallCfg },
                    new EnemySpawnCatalogEntry { entityId = "inquisitor", prefab = inquisitorPrefab, configOverride = inquisitorCfg },
                    new EnemySpawnCatalogEntry { entityId = "silver_sentinel", prefab = sentinelPrefab, configOverride = sentinelCfg },
                    new EnemySpawnCatalogEntry { entityId = "blood_knight", prefab = sentinelPrefab, configOverride = sentinelEliteCfg },
                    new EnemySpawnCatalogEntry { entityId = "blood_priest", prefab = inquisitorPrefab, configOverride = priestTempCfg }
                };
            });

            // 8. Assemble Gameplay_Run.unity
            AssembleGameplayScene(playerPrefab, spawnCatalog, litMat, unlitMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return "M2 Vertical Slice Built | Configs=7 Prefabs=8 Scene=Gameplay_Run.unity";
        }

        private static PhysicsMaterial2D CreateOrUpdateZeroFrictionMaterial()
        {
            string path = $"{ConfigsDir}/ZeroFriction2D.physicsMaterial2D";
            PhysicsMaterial2D mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (mat == null)
            {
                mat = new PhysicsMaterial2D("ZeroFriction2D");
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.friction = 0f;
            mat.bounciness = 0f;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static InputActionAsset CreateOrUpdateInputActionsAsset()
        {
            string path = $"{ConfigsDir}/BloodDebtControls.inputactions";
            InputActionAsset tempAsset = ScriptableObject.CreateInstance<InputActionAsset>();
            tempAsset.name = "BloodDebtControls";

            InputActionMap map = new InputActionMap("Gameplay");
            tempAsset.AddActionMap(map);

            InputAction move = map.AddAction("Move", InputActionType.Value);
            move.expectedControlType = "Vector2";
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            move.AddBinding("<Gamepad>/dpad");

            InputAction jump = map.AddAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Keyboard>/w");
            jump.AddBinding("<Keyboard>/upArrow");
            jump.AddBinding("<Gamepad>/buttonSouth");

            InputAction primary = map.AddAction("PrimaryAttack", InputActionType.Button);
            primary.AddBinding("<Mouse>/leftButton");
            primary.AddBinding("<Keyboard>/j");
            primary.AddBinding("<Gamepad>/buttonWest");

            InputAction secondary = map.AddAction("SecondaryAttack", InputActionType.Button);
            secondary.AddBinding("<Mouse>/rightButton");
            secondary.AddBinding("<Keyboard>/k");
            secondary.AddBinding("<Gamepad>/rightTrigger");
            secondary.AddBinding("<Gamepad>/rightShoulder");

            InputAction dodge = map.AddAction("DodgeDash", InputActionType.Button);
            dodge.AddBinding("<Keyboard>/leftShift");
            dodge.AddBinding("<Keyboard>/l");
            dodge.AddBinding("<Gamepad>/buttonEast");
            dodge.AddBinding("<Gamepad>/leftTrigger");

            InputAction shatter = map.AddAction("ShatterLantern", InputActionType.Button);
            shatter.AddBinding("<Keyboard>/f");
            shatter.AddBinding("<Gamepad>/buttonNorth");

            InputAction interact = map.AddAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/leftShoulder");

            InputAction restart = map.AddAction("Restart", InputActionType.Button);
            restart.AddBinding("<Keyboard>/r");
            restart.AddBinding("<Gamepad>/select");

            string json = tempAsset.ToJson();
            UnityEngine.Object.DestroyImmediate(tempAsset);

            File.WriteAllText(path, json);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        }

        private static DoorDebrisShard BuildDoorDebrisPrefab(Material litMat)
        {
            string path = $"{VfxPrefabDir}/DoorDebrisShard.prefab";
            Sprite[] sprites = LoadSpritesFromAsset("Assets/_Project/Art/Tilesets/common/prop_wooden_door_debris.png");

            var go = new GameObject("DoorDebrisShard");
            try
            {
                go.layer = BloodDebtConstants.LayerDebris;
                var sr = go.AddComponent<SpriteRenderer>();
                if (sprites.Length > 0) sr.sprite = sprites[0];
                sr.sharedMaterial = litMat;
                sr.sortingLayerName = "Gameplay_Actors";
                sr.sortingOrder = 2;

                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0f;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;

                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.32f, 0.24f);

                go.AddComponent<DoorDebrisShard>();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                return saved.GetComponent<DoorDebrisShard>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static EnemyProjectile BuildEnemyBoltPrefab(Material unlitMat)
        {
            string path = $"{EnemiesPrefabDir}/InquisitorBolt.prefab";
            Sprite pixelSp = CreateTinyWhiteSprite();

            var go = new GameObject("InquisitorBolt");
            try
            {
                go.layer = BloodDebtConstants.LayerEnemyHitbox;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = pixelSp;
                sr.sharedMaterial = unlitMat;
                sr.color = new Color(1.0f, 0.78f, 0.28f, 1f);
                sr.sortingLayerName = "Fg_Weather_VFX";
                sr.sortingOrder = 5;
                go.transform.localScale = new Vector3(0.42f, 0.11f, 1f);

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

        private static void WireInteractablePrefabs(DoorDebrisShard debrisPrefab)
        {
            // 1. DestructibleDoor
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

            // 2. HunterChest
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

            // 3. SacredAltar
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

        private static GameObject BuildPlayerRootPrefab(
            PlayerFormConfigSO formCfg,
            BloodDebtFormulaConfigSO debtCfg,
            InputActionAsset inputAsset,
            PhysicsMaterial2D zeroFriction,
            Material litMat,
            Material unlitMat)
        {
            string path = $"{PlayerPrefabDir}/PlayerRoot.prefab";
            Sprite mordecaiIdle = FindSpriteInAtlas("Assets/_Project/Art/Spritesheets/mordecai/mordecai_atlas_pixel.png", "mordecai_anim_idle_00");
            Sprite viegoIdle = FindSpriteInAtlas("Assets/_Project/Art/Spritesheets/viego/viego_atlas_pixel.png", "viego_anim_idle_00");
            RuntimeAnimatorController mordCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/mordecai/mordecai_Controller.controller");
            RuntimeAnimatorController viegoCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/viego/viego_Controller.controller");

            var root = new GameObject("PlayerRoot");
            try
            {
                root.layer = BloodDebtConstants.LayerPlayer;
                root.tag = "Player";

                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.gravityScale = 0f;

                var cap = root.AddComponent<CapsuleCollider2D>();
                cap.direction = CapsuleDirection2D.Vertical;
                cap.size = formCfg.capsuleSize;
                cap.offset = formCfg.capsuleOffset;
                cap.sharedMaterial = zeroFriction;

                // Mordecai Visual
                var mGo = new GameObject("MordecaiVisual");
                mGo.transform.SetParent(root.transform, false);
                var mSr = mGo.AddComponent<SpriteRenderer>();
                mSr.sprite = mordecaiIdle;
                mSr.sharedMaterial = litMat;
                mSr.sortingLayerName = "Gameplay_Actors";
                mSr.sortingOrder = 2;
                var mAnim = mGo.AddComponent<Animator>();
                mAnim.runtimeAnimatorController = mordCtrl;
                var mDriver = mGo.AddComponent<ActorAnimatorDriver>();

                var lanternGo = new GameObject("LanternLight2D");
                lanternGo.transform.SetParent(mGo.transform, false);
                lanternGo.transform.localPosition = new Vector3(0.32f, 1.05f, 0f);
                var lanternLight = lanternGo.AddComponent<Light2D>();
                lanternLight.lightType = Light2D.LightType.Point;
                lanternLight.pointLightOuterRadius = 8.8f;
                lanternLight.pointLightInnerRadius = 1.60f;
                lanternLight.intensity = 2.35f;
                lanternLight.falloffIntensity = 0.40f;
                lanternLight.color = new Color(1.0f, 0.80f, 0.48f, 1f);

                var muzzleGo = new GameObject("MuzzleFlashLight2D");
                muzzleGo.transform.SetParent(mGo.transform, false);
                muzzleGo.transform.localPosition = new Vector3(0.75f, 1.15f, 0f);
                var muzzleLight = muzzleGo.AddComponent<Light2D>();
                muzzleLight.lightType = Light2D.LightType.Point;
                muzzleLight.pointLightOuterRadius = 8.0f;
                muzzleLight.pointLightInnerRadius = 1.20f;
                muzzleLight.intensity = 2.80f;
                muzzleLight.falloffIntensity = 0.45f;
                muzzleLight.color = new Color(1.0f, 0.86f, 0.62f, 1f);
                muzzleLight.enabled = false;

                var tracerGo = new GameObject("FlintlockTracer");
                tracerGo.transform.SetParent(root.transform, false);
                var tracer = tracerGo.AddComponent<LineRenderer>();
                tracer.useWorldSpace = true;
                tracer.startWidth = 0.08f;
                tracer.endWidth = 0.02f;
                tracer.startColor = new Color(1.0f, 0.92f, 0.65f, 0.95f);
                tracer.endColor = new Color(0.85f, 0.92f, 1.0f, 0.25f);
                tracer.sortingLayerName = "Fg_Weather_VFX";
                tracer.sortingOrder = 4;
                tracer.sharedMaterial = unlitMat;
                tracer.enabled = false;

                // Viego Visual
                var vGo = new GameObject("ViegoVisual");
                vGo.transform.SetParent(root.transform, false);
                var vSr = vGo.AddComponent<SpriteRenderer>();
                vSr.sprite = viegoIdle;
                vSr.sharedMaterial = litMat;
                vSr.sortingLayerName = "Gameplay_Actors";
                vSr.sortingOrder = 2;
                var vAnim = vGo.AddComponent<Animator>();
                vAnim.runtimeAnimatorController = viegoCtrl;
                var vDriver = vGo.AddComponent<ActorAnimatorDriver>();

                var auraGo = new GameObject("BloodAuraLight2D");
                auraGo.transform.SetParent(vGo.transform, false);
                auraGo.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                var auraLight = auraGo.AddComponent<Light2D>();
                auraLight.lightType = Light2D.LightType.Point;
                auraLight.pointLightOuterRadius = 3.4f;
                auraLight.pointLightInnerRadius = 0.45f;
                auraLight.intensity = 0.62f;
                auraLight.falloffIntensity = 0.64f;
                auraLight.color = new Color(0.88f, 0.16f, 0.23f, 1f);
                auraLight.enabled = false;
                vGo.SetActive(false);

                // Player Components
                var inputSm = root.AddComponent<PlayerInputStateMachine>();
                inputSm.ConfigureInputActions(inputAsset);

                root.AddComponent<BloodDebtSystem>();
                root.AddComponent<PlayerController2D>();
                root.AddComponent<PlayerCombat>();
                var hfsm = root.AddComponent<DualFormHFSM>();
                hfsm.WireReferences(formCfg, debtCfg, mGo, vGo, mDriver, vDriver, lanternLight, auraLight, muzzleLight, tracer);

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
            Material litMat,
            Material unlitMat,
            PhysicsMaterial2D zeroFriction,
            EnemyProjectile optionalBoltPrefab) where T : EnemyBase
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

                if (ai is InquisitorAI inq)
                {
                    var lineGo = new GameObject("AimTelegraph");
                    lineGo.transform.SetParent(go.transform, false);
                    var lr = lineGo.AddComponent<LineRenderer>();
                    lr.useWorldSpace = true;
                    lr.startWidth = 0.045f;
                    lr.endWidth = 0.02f;
                    lr.startColor = new Color(0.95f, 0.14f, 0.22f, 0.85f);
                    lr.endColor = new Color(0.95f, 0.14f, 0.22f, 0.25f);
                    lr.sortingLayerName = "Fg_Weather_VFX";
                    lr.sortingOrder = 3;
                    lr.sharedMaterial = unlitMat;
                    lr.enabled = false;

                    inq.SetProjectilePrefab(optionalBoltPrefab);
                }

                // Subtle crimson eye glow on enemies in darkness
                var eyeLightGo = new GameObject("EnemyEyeGlow");
                eyeLightGo.transform.SetParent(go.transform, false);
                eyeLightGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                var eyeLight = eyeLightGo.AddComponent<Light2D>();
                eyeLight.lightType = Light2D.LightType.Point;
                eyeLight.pointLightOuterRadius = cfg.isElite ? 1.65f : 1.20f;
                eyeLight.pointLightInnerRadius = 0.18f;
                eyeLight.intensity = cfg.isElite ? 0.42f : 0.26f;
                eyeLight.falloffIntensity = 0.68f;
                eyeLight.color = new Color(0.9f, 0.18f, 0.24f, 1f);

                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void AssembleGameplayScene(
            GameObject playerPrefab,
            EnemySpawnCatalogSO spawnCatalog,
            Material litMat,
            Material unlitMat)
        {
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BloodDebtProjectSetup.DefaultVolumeProfilePath);
            if (volumeProfile == null)
            {
                throw new Exception($"Missing DefaultVolumeProfile at {BloodDebtProjectSetup.DefaultVolumeProfilePath}");
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject systemsGo = new GameObject("_Systems");
            GameObject worldRoot = new GameObject("_WorldRoot");
            GameObject parallaxRig = EnsureChild(worldRoot, "ParallaxRig");
            GameObject activeChunks = EnsureChild(worldRoot, "ActiveChunks");
            GameObject actorsRoot = new GameObject("_Actors");
            new GameObject("_VFX_Pools");
            GameObject camLightingRoot = new GameObject("_CameraAndLighting");
            GameObject uiCanvasGo = new GameObject("_UI_OverlayCanvas");

            // 1. Main Camera, URP PixelPerfectCamera, Cinemachine 3, GlobalLight2D, PostProcessVolume
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camLightingRoot.transform, false);
            camGo.transform.position = new Vector3(4.5f, 6.0f, -10f);

            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.orthographic = true;
            mainCam.orthographicSize = BloodDebtConstants.ReferenceHeight / 2f / BloodDebtConstants.PixelsPerUnit;
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.014f, 0.017f, 0.028f, 1f);
            mainCam.allowHDR = true;
            mainCam.allowMSAA = false;
            mainCam.allowDynamicResolution = false;

            camGo.AddComponent<AudioListener>();

            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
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
            brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;

            var cmGo = new GameObject("CinemachineCam");
            cmGo.transform.SetParent(camLightingRoot.transform, false);
            var cmCam = cmGo.AddComponent<CinemachineCamera>();
            cmCam.Lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            cmCam.Lens.OrthographicSize = BloodDebtConstants.ReferenceHeight / 2f / BloodDebtConstants.PixelsPerUnit;
            cmCam.Lens.NearClipPlane = 0.3f;
            cmCam.Lens.FarClipPlane = 1000f;

            var posComposer = cmGo.AddComponent<CinemachinePositionComposer>();
            posComposer.CameraDistance = 10f;
            posComposer.TargetOffset = new Vector3(0f, 1.35f, 0f);
            posComposer.Damping = new Vector3(0.22f, 0.32f, 0f);
            posComposer.Composition.DeadZone = new ScreenComposerSettings.DeadZoneSettings
            {
                Enabled = true,
                Size = new Vector2(0.08f, 0.12f)
            };
            posComposer.Lookahead = new LookaheadSettings
            {
                Enabled = true,
                Time = 0.25f,
                Smoothing = 8f,
                IgnoreY = true
            };

            cmGo.AddComponent<CinemachinePixelPerfect>();

            var impulseListener = cmGo.AddComponent<CinemachineImpulseListener>();
            impulseListener.ApplyAfter = CinemachineCore.Stage.Aim;
            impulseListener.ChannelMask = -1;
            impulseListener.Gain = 1.0f;
            impulseListener.Use2DDistance = true;

            var glGo = new GameObject("GlobalLight2D");
            glGo.transform.SetParent(camLightingRoot.transform, false);
            var globalLight = glGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.115f;
            globalLight.color = new Color(0.58f, 0.65f, 0.80f, 1f);

            var volGo = new GameObject("PostProcessVolume");
            volGo.transform.SetParent(camLightingRoot.transform, false);
            var postVol = volGo.AddComponent<Volume>();
            postVol.isGlobal = true;
            postVol.sharedProfile = volumeProfile;
            EditorUtility.SetDirty(postVol);

            // 2. Player instance
            GameObject playerInst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, actorsRoot.transform);
            playerInst.name = "PlayerRoot";
            playerInst.transform.position = new Vector3(4.5f, 4.0f, 0f);
            cmCam.Target = new CameraTarget { TrackingTarget = playerInst.transform };

            // 3. 3x Parallax Far + 3x Parallax Mid
            Sprite farSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/t01_outer_wall/parallax_far.png");
            Sprite midSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/t01_outer_wall/parallax_mid.png");
            Transform[] farPanels = new Transform[3];
            Transform[] midPanels = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                farPanels[i] = CreateParallaxSprite(parallaxRig.transform, $"Parallax_Far_{i}", farSp, unlitMat, "Parallax_Far");
                midPanels[i] = CreateParallaxSprite(parallaxRig.transform, $"Parallax_Mid_{i}", midSp, unlitMat, "Parallax_Mid");
            }
            var parallaxCtrl = GetOrAddComponent<ParallaxController>(parallaxRig);
            parallaxCtrl.ConfigurePanels(mainCam, farPanels, midPanels);

            // 4. Systems (PoolManager, ChunkStitcher, RunSessionController, CombatFeedbackDirector)
            systemsGo.AddComponent<PoolManager>();

            string[] t01ChunkNames =
            {
                "t01_01_start_porch_v1",
                "t01_02_combat_fork_v1",
                "t01_03_greed_vault_v1",
                "t01_04_bastion_mid_v1",
                "t01_05_blood_highway_v1",
                "t01_06_elite_arena_v1",
                "t01_07_altar_sanctuary_v1"
            };
            var chunkPrefabs = new GameObject[t01ChunkNames.Length];
            for (int i = 0; i < t01ChunkNames.Length; i++)
            {
                chunkPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>($"{ChunksT01Dir}/{t01ChunkNames[i]}.prefab");
                if (chunkPrefabs[i] == null)
                {
                    throw new Exception($"Missing t01 chunk prefab: {t01ChunkNames[i]}");
                }
            }

            var stitcher = systemsGo.AddComponent<ChunkStitcher>();
            stitcher.Configure(chunkPrefabs, spawnCatalog, activeChunks.transform, actorsRoot.transform);

            var runSession = systemsGo.AddComponent<RunSessionController>();
            runSession.Configure(stitcher, playerInst.GetComponent<DualFormHFSM>());

            var impulseSrc = systemsGo.AddComponent<CinemachineImpulseSource>();
            impulseSrc.ImpulseDefinition = new CinemachineImpulseDefinition
            {
                ImpulseChannel = 1,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump,
                CustomImpulseShape = new AnimationCurve(),
                ImpulseDuration = 0.20f,
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
                DissipationDistance = 100f,
                DissipationRate = 0.25f,
                PropagationSpeed = 343f
            };

            var feedbackDir = systemsGo.AddComponent<CombatFeedbackDirector>();
            feedbackDir.Configure(impulseSrc, globalLight, postVol);

            // 5. Screen Space - Overlay HUD & EventSystem
            BuildOverlayHud(uiCanvasGo);
            EnsureEventSystem();

            // Register Gameplay_Run in Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BloodDebtProjectSetup.GameplayScenePath, true)
            };

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, BloodDebtProjectSetup.GameplayScenePath);
        }

        private static void BuildOverlayHud(GameObject canvasGo)
        {
            var canvas = GetOrAddComponent<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = GetOrAddComponent<CanvasScaler>(canvasGo);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GetOrAddComponent<GraphicRaycaster>(canvasGo);

            // Top-Left Panel: Form, HP Bar, Blood Debt Bar, Silver Bullets, Gold
            var topLeft = CreateUiPanel(canvasGo.transform, "TopLeftVitals", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(460f, 190f), new Color(0.05f, 0.06f, 0.09f, 0.78f));

            TextMeshProUGUI formTxt = CreateTmpText(topLeft.transform, "FormBadge", "莫德凯 · 持灯压制", 26, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -10f), new Vector2(-16f, 34f), TextAlignmentOptions.Left);

            // HP Bar
            var hpBg = CreateUiPanel(topLeft.transform, "HpBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(-32f, 26f), new Color(0.14f, 0.06f, 0.08f, 0.95f));
            var hpFillGo = CreateStretchFill(hpBg.transform, "HpFill", new Color(0.84f, 0.24f, 0.26f, 1f), out RectTransform hpFillRect, out UnityEngine.UI.Image hpFillImg);
            TextMeshProUGUI hpValTxt = CreateTmpText(hpBg.transform, "HpValue", "100 / 100", 18, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            // Blood Debt Bar
            var debtBg = CreateUiPanel(topLeft.transform, "DebtBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(-32f, 24f), new Color(0.10f, 0.05f, 0.08f, 0.95f));
            CreateStretchFill(debtBg.transform, "DebtFill", new Color(0.55f, 0.22f, 0.28f, 1f), out RectTransform debtFillRect, out UnityEngine.UI.Image debtFillImg);
            debtFillRect.anchorMax = new Vector2(0f, 1f);
            TextMeshProUGUI debtTxt = CreateTmpText(debtBg.transform, "DebtValue", "血债 0/20 (需>=8层)", 17, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            // Silver Bullets (5 pips) + Gold
            var bulletPips = new UnityEngine.UI.Image[5];
            for (int i = 0; i < 5; i++)
            {
                var pip = CreateUiPanel(topLeft.transform, $"BulletPip_{i}", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f + i * 28f, 20f), new Vector2(20f, 20f), new Color(0.92f, 0.95f, 1f, 1f));
                bulletPips[i] = pip.GetComponent<UnityEngine.UI.Image>();
            }
            TextMeshProUGUI goldTxt = CreateTmpText(topLeft.transform, "GoldText", "金币: 0 G", 22, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(170f, 16f), new Vector2(-16f, 32f), TextAlignmentOptions.Right);

            // Bottom-Center Prompt Box
            var promptBox = CreateUiPanel(canvasGo.transform, "PromptBanner", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(980f, 54f), new Color(0.05f, 0.06f, 0.09f, 0.84f));
            TextMeshProUGUI promptTxt = CreateTmpText(promptBox.transform, "PromptText", "", 22, Vector2.zero, Vector2.one, new Vector2(18f, 4f), new Vector2(-18f, -4f), TextAlignmentOptions.Center);

            // Center Victory / Defeat Banner
            var endPanel = CreateUiPanel(canvasGo.transform, "EndBannerPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 220f), new Color(0.04f, 0.04f, 0.06f, 0.92f));
            TextMeshProUGUI endTitle = CreateTmpText(endPanel.transform, "EndTitle", "圣油重燃", 44, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(20f, -10f), new Vector2(-20f, -10f), TextAlignmentOptions.Center);
            TextMeshProUGUI endSub = CreateTmpText(endPanel.transform, "EndSub", "按 [R] 再次游玩", 24, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(20f, 10f), new Vector2(-20f, 10f), TextAlignmentOptions.Center);
            endPanel.SetActive(false);

            var hud = GetOrAddComponent<HudPresenter>(canvasGo);
            hud.WireReferences(hpFillRect, hpFillImg, hpValTxt, formTxt, debtFillRect, debtFillImg, debtTxt, bulletPips, goldTxt, promptBox, promptTxt, endPanel, endTitle, endSub);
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
            TextAlignmentOptions align)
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
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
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

        private static Transform CreateParallaxSprite(Transform parent, string name, Sprite sp, Material mat, string sortingLayer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = 0;
            return go.transform;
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
            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp) list.Add(sp);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        private static Sprite CreateTinyWhiteSprite()
        {
            string texPath = $"{VfxPrefabDir}/TinyWhitePixel.png";
            if (!File.Exists(texPath))
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var cols = new Color[16];
                for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
                tex.SetPixels(cols);
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spritePixelsPerUnit = 4;
                    imp.filterMode = FilterMode.Point;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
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

        private static void RemoveMissingScriptsRecursive(GameObject root)
        {
            if (root == null) return;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
            foreach (Transform child in root.transform)
            {
                RemoveMissingScriptsRecursive(child.gameObject);
            }
        }

        private static void CleanStaleRollbackArtifacts()
        {
            string[] staleAssetPaths =
            {
                "Assets/_Project/Configs/Enemies/Enemy_BloodThrall.asset",
                "Assets/_Project/Configs/Enemies/Enemy_Inquisitor.asset",
                "Assets/_Project/Configs/Enemies/Enemy_SilverSentinel.asset",
                "Assets/_Project/Configs/Enemies/Enemy_SilverSentinel_Elite.asset",
                "Assets/_Project/Configs/PhysicsMat_ActorNoFriction.physicsMaterial2D",
                "Assets/_Project/Prefabs/Enemies/SilverSentinel_Elite.prefab",
                "Assets/_Project/Prefabs/VFX/DoorDebris.prefab",
                "Assets/_Project/Prefabs/VFX/EnemyProjectile.prefab",
                "Assets/_Project/Art/VFX/InquisitorBolt.png",
                "Assets/_Project/Tests",
                "Assets/_Project/Scripts/Gameplay/Config"
            };
            foreach (string assetPath in staleAssetPaths)
            {
                if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null || AssetDatabase.IsValidFolder(assetPath))
                {
                    AssetDatabase.DeleteAsset(assetPath);
                }
            }
        }

        private static GameObject EnsureChild(GameObject parent, string name)
        {
            Transform tr = parent.transform.Find(name);
            if (tr != null) return tr.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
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
