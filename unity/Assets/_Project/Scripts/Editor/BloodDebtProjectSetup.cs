using System;
using System.Collections.Generic;
using System.IO;
using BloodDebt.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace BloodDebt.Editor
{
    public static class BloodDebtProjectSetup
    {
        private const string ShadersFolder = "Assets/_Project/Art/Shaders";
        private const string ConfigsFolder = "Assets/_Project/Configs";
        private const string ScenesFolder = "Assets/_Project/Scenes";

        public const string SpriteLitMatPath = ShadersFolder + "/Mat_BloodDebt_SpriteLit.mat";
        public const string SpriteUnlitMatPath = ShadersFolder + "/Mat_BloodDebt_SpriteUnlit.mat";
        public const string ActorLitMatPath = ShadersFolder + "/Mat_BloodDebt_ActorLit.mat";
        public const string WeatherParticleMatPath = ShadersFolder + "/Mat_BloodDebt_WeatherParticle.mat";
        public const string DefaultVolumeProfilePath = ConfigsFolder + "/DefaultVolumeProfile.asset";
        public const string GameplayScenePath = ScenesFolder + "/Gameplay_Run.unity";

        [MenuItem("Blood Debt/Setup/Apply M1 Baseline")]
        public static void MenuApplyBaseline()
        {
            Debug.Log(ApplyBaseline());
        }

        public static string ApplyBaseline()
        {
            EnsureFolder(ShadersFolder);
            EnsureFolder(ConfigsFolder);
            EnsureFolder(ScenesFolder);

            // 1. Player & Editor settings
            PlayerSettings.productName = "Blood Debt";
            PlayerSettings.companyName = "BloodDebtStudio";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;

            // Fixed timestep 1/60s
            Time.fixedDeltaTime = 1f / 60f;
            var timeManagers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
            if (timeManagers != null && timeManagers.Length > 0)
            {
                var tmSo = new SerializedObject(timeManagers[0]);
                var fixedProp = tmSo.FindProperty("Fixed Timestep");
                if (fixedProp != null)
                {
                    fixedProp.floatValue = 1f / 60f;
                    tmSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // SpriteAtlas V2 mode
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
            {
                throw new Exception("Failed to enable SpritePackerMode.SpriteAtlasV2.");
            }

            // 2. Quality settings: AA=0, Anisotropic=Disabled on every tier, select highest desktop tier
            string[] qNames = QualitySettings.names;
            int highestTier = Mathf.Max(0, qNames.Length - 1);
            for (int i = 0; i < qNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.antiAliasing = 0;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            }
            QualitySettings.SetQualityLevel(highestTier, true);
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;

            // 3. Active URP Asset HDR + MSAA off
            var urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset == null)
            {
                throw new Exception("GraphicsSettings.currentRenderPipeline is null or not UniversalRenderPipelineAsset.");
            }
            urpAsset.supportsHDR = true;
            urpAsset.msaaSampleCount = 1;
            EditorUtility.SetDirty(urpAsset);

            // 4. Create canonical URP 2D Sprite materials
            Material litMat = CreateOrUpdateMaterial(SpriteLitMatPath, "Universal Render Pipeline/2D/Sprite-Lit-Default");
            Material unlitMat = CreateOrUpdateMaterial(SpriteUnlitMatPath, "Universal Render Pipeline/2D/Sprite-Unlit-Default");

            // 5. TagManager: 8 Sorting Layers + Physics2D Layers 8..18
            ConfigureTagManager();

            // 6. Physics2D Collision Matrix
            ConfigurePhysics2DMatrix();

            // 7. Default VolumeProfile asset — save & refresh before assigning to scene Volume
            CreateOrUpdateVolumeProfile(DefaultVolumeProfilePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultVolumeProfilePath);
            if (volumeProfile == null)
            {
                throw new Exception($"DefaultVolumeProfile failed to reload at {DefaultVolumeProfilePath}");
            }

            // 8. Create baseline Gameplay_Run scene
            BuildBaselineGameplayScene(volumeProfile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            return $"M1 Baseline Applied | QualityTier={qNames[QualitySettings.GetQualityLevel()]} AA={QualitySettings.antiAliasing} Aniso={QualitySettings.anisotropicFiltering} "
                 + $"URP.HDR={urpAsset.supportsHDR} Packer={EditorSettings.spritePackerMode} "
                 + $"LitShader={litMat.shader.name} UnlitShader={unlitMat.shader.name} Scene={GameplayScenePath}";
        }

        private static Material CreateOrUpdateMaterial(string assetPath, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new Exception($"Required URP 2D shader not found: {shaderName}");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureTagManager()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                throw new Exception("ProjectSettings/TagManager.asset could not be loaded.");
            }

            var tagManager = new SerializedObject(assets[0]);

            // Sorting Layers: keep Default (uniqueID=0) at index 0, followed by 8 custom layers far-to-near
            SerializedProperty sortingProp = tagManager.FindProperty("m_SortingLayers");
            var existingIds = new Dictionary<string, int>();
            for (int i = 0; i < sortingProp.arraySize; i++)
            {
                var elem = sortingProp.GetArrayElementAtIndex(i);
                string n = elem.FindPropertyRelative("name").stringValue;
                int uid = elem.FindPropertyRelative("uniqueID").intValue;
                if (!existingIds.ContainsKey(n)) existingIds[n] = uid;
            }

            int totalLayers = 1 + BloodDebtConstants.SortingLayers.Length;
            sortingProp.arraySize = totalLayers;

            // Default layer
            var defElem = sortingProp.GetArrayElementAtIndex(0);
            defElem.FindPropertyRelative("name").stringValue = "Default";
            defElem.FindPropertyRelative("uniqueID").intValue = 0;
            defElem.FindPropertyRelative("locked").boolValue = false;

            for (int i = 0; i < BloodDebtConstants.SortingLayers.Length; i++)
            {
                string layerName = BloodDebtConstants.SortingLayers[i];
                int uid = existingIds.TryGetValue(layerName, out int oldUid) && oldUid != 0
                    ? oldUid
                    : 1001 + i;

                var elem = sortingProp.GetArrayElementAtIndex(1 + i);
                elem.FindPropertyRelative("name").stringValue = layerName;
                elem.FindPropertyRelative("uniqueID").intValue = uid;
                elem.FindPropertyRelative("locked").boolValue = false;
            }

            // Physics/GameObject Layers 8..18
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp != null && layersProp.arraySize >= 32)
            {
                foreach (var (index, name) in BloodDebtConstants.Physics2DLayers)
                {
                    layersProp.GetArrayElementAtIndex(index).stringValue = name;
                }
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ConfigurePhysics2DMatrix()
        {
            // First ignore all pairs among custom layers 8..18 and between custom layers and 0..7
            for (int a = 8; a <= 18; a++)
            {
                for (int b = 0; b <= 31; b++)
                {
                    Physics2D.IgnoreLayerCollision(a, b, true);
                }
            }

            // Re-enable strictly allowed Physics2D matrix per GDD Vol.3 §4.1
            void Allow(int a, int b)
            {
                Physics2D.IgnoreLayerCollision(a, b, false);
            }

            // TerrainSolid (8)
            Allow(BloodDebtConstants.LayerTerrainSolid, BloodDebtConstants.LayerPlayer);
            Allow(BloodDebtConstants.LayerTerrainSolid, BloodDebtConstants.LayerPlayerDodge);
            Allow(BloodDebtConstants.LayerTerrainSolid, BloodDebtConstants.LayerEnemy);
            Allow(BloodDebtConstants.LayerTerrainSolid, BloodDebtConstants.LayerDebris);
            Allow(BloodDebtConstants.LayerTerrainSolid, BloodDebtConstants.LayerPlayerHitbox);
            Allow(BloodDebtConstants.LayerTerrainSolid, BloodDebtConstants.LayerEnemyHitbox);

            // TerrainOneWay (9)
            Allow(BloodDebtConstants.LayerTerrainOneWay, BloodDebtConstants.LayerPlayer);
            Allow(BloodDebtConstants.LayerTerrainOneWay, BloodDebtConstants.LayerPlayerDodge);
            Allow(BloodDebtConstants.LayerTerrainOneWay, BloodDebtConstants.LayerEnemy);

            // Player (10)
            Allow(BloodDebtConstants.LayerPlayer, BloodDebtConstants.LayerInteractable);
            Allow(BloodDebtConstants.LayerPlayer, BloodDebtConstants.LayerDestructibleDoor);
            Allow(BloodDebtConstants.LayerPlayer, BloodDebtConstants.LayerEnemyHitbox);
            Allow(BloodDebtConstants.LayerPlayer, BloodDebtConstants.LayerHazard);

            // PlayerDodge (11)
            Allow(BloodDebtConstants.LayerPlayerDodge, BloodDebtConstants.LayerInteractable);
            Allow(BloodDebtConstants.LayerPlayerDodge, BloodDebtConstants.LayerDestructibleDoor);

            // Enemy (12) & EnemyHitbox (14) — closed wooden doors physically block enemies and enemy projectiles
            Allow(BloodDebtConstants.LayerEnemy, BloodDebtConstants.LayerPlayerHitbox);
            Allow(BloodDebtConstants.LayerEnemy, BloodDebtConstants.LayerDestructibleDoor);
            Allow(BloodDebtConstants.LayerEnemyHitbox, BloodDebtConstants.LayerDestructibleDoor);

            var p2dAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset");
            if (p2dAssets != null && p2dAssets.Length > 0)
            {
                EditorUtility.SetDirty(p2dAssets[0]);
            }
            AssetDatabase.SaveAssets();
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile(string assetPath)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(assetPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, assetPath);
            }

            if (!profile.TryGet<Tonemapping>(out var tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(true);
            }
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;
            EnsureSubAsset(tonemapping, profile);

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.04f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.25f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.58f;
            bloom.tint.overrideState = true;
            bloom.tint.value = new Color(1.0f, 0.82f, 0.78f, 1f);
            EnsureSubAsset(bloom, profile);

            if (!profile.TryGet<Vignette>(out var vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.38f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.44f;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.02f, 0.01f, 0.03f, 1f);
            EnsureSubAsset(vignette, profile);

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(true);
            }
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.02f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 17f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -25f;
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.94f, 0.96f, 1.0f, 1f);
            EnsureSubAsset(colorAdj, profile);

            if (!profile.TryGet<FilmGrain>(out var grain))
            {
                grain = profile.Add<FilmGrain>(true);
            }
            grain.type.overrideState = true;
            grain.type.value = FilmGrainLookup.Medium3;
            grain.intensity.overrideState = true;
            grain.intensity.value = 0.30f;
            grain.response.overrideState = true;
            grain.response.value = 0.80f;
            EnsureSubAsset(grain, profile);

            if (!profile.TryGet<SplitToning>(out var split))
            {
                split = profile.Add<SplitToning>(true);
            }
            split.shadows.overrideState = true;
            split.shadows.value = new Color(0.34f, 0.40f, 0.52f, 1f);
            split.highlights.overrideState = true;
            split.highlights.value = new Color(0.62f, 0.50f, 0.44f, 1f);
            split.balance.overrideState = true;
            split.balance.value = -18f;
            EnsureSubAsset(split, profile);

            if (!profile.TryGet<LiftGammaGain>(out var lgg))
            {
                lgg = profile.Add<LiftGammaGain>(true);
            }
            lgg.lift.overrideState = true;
            lgg.lift.value = new Vector4(0.97f, 0.98f, 1.02f, 0.004f);
            lgg.gamma.overrideState = true;
            lgg.gamma.value = new Vector4(1.00f, 0.99f, 1.01f, 0.010f);
            lgg.gain.overrideState = true;
            lgg.gain.value = new Vector4(1.04f, 1.00f, 0.96f, 0.03f);
            EnsureSubAsset(lgg, profile);

            if (!profile.TryGet<ChromaticAberration>(out var chromatic))
            {
                chromatic = profile.Add<ChromaticAberration>(true);
            }
            chromatic.intensity.overrideState = true;
            chromatic.intensity.value = 0.035f;
            EnsureSubAsset(chromatic, profile);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void EnsureSubAsset(VolumeComponent comp, VolumeProfile profile)
        {
            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            if (!AssetDatabase.Contains(comp))
            {
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            EditorUtility.SetDirty(comp);
        }

        private static void BuildBaselineGameplayScene(VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            new GameObject("_Systems");

            var worldRoot = new GameObject("_WorldRoot");
            var parallaxRig = new GameObject("ParallaxRig");
            parallaxRig.transform.SetParent(worldRoot.transform, false);
            var activeChunks = new GameObject("ActiveChunks");
            activeChunks.transform.SetParent(worldRoot.transform, false);

            new GameObject("_Actors");
            new GameObject("_VFX_Pools");

            var camLightingRoot = new GameObject("_CameraAndLighting");

            // Main Camera + URP PixelPerfectCamera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camLightingRoot.transform, false);
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = BloodDebtConstants.ReferenceHeight / 2f / BloodDebtConstants.PixelsPerUnit;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.014f, 0.017f, 0.028f, 1f);
            cam.allowHDR = true;
            cam.allowMSAA = false;
            cam.allowDynamicResolution = false;

            camGo.AddComponent<AudioListener>();

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>() ?? camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = -1;

            var ppCam = camGo.AddComponent<PixelPerfectCamera>();
            ppCam.assetsPPU = BloodDebtConstants.PixelsPerUnit;
            ppCam.refResolutionX = BloodDebtConstants.ReferenceWidth;
            ppCam.refResolutionY = BloodDebtConstants.ReferenceHeight;
            ppCam.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            ppCam.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;

            // GlobalLight2D
            var lightGo = new GameObject("GlobalLight2D");
            lightGo.transform.SetParent(camLightingRoot.transform, false);
            var globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.115f;
            globalLight.color = new Color(0.58f, 0.65f, 0.80f, 1f);

            // PostProcessVolume
            var volGo = new GameObject("PostProcessVolume");
            volGo.transform.SetParent(camLightingRoot.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;
            EditorUtility.SetDirty(vol);

            new GameObject("_UI_OverlayCanvas");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GameplayScenePath);
        }

        public static string VerifyRuleTilesAndPrefabs()
        {
            string[] themes = { "t01_outer_wall", "t02_blood_fortress", "t03_alchemical_crypt" };
            var expected3x3 = new Dictionary<Vector3Int, string>
            {
                { new Vector3Int(0, 2, 0), "rt_08" },
                { new Vector3Int(1, 2, 0), "rt_15" },
                { new Vector3Int(2, 2, 0), "rt_05" },
                { new Vector3Int(0, 1, 0), "rt_27" },
                { new Vector3Int(1, 1, 0), "rt_31" },
                { new Vector3Int(2, 1, 0), "rt_19" },
                { new Vector3Int(0, 0, 0), "rt_13" },
                { new Vector3Int(1, 0, 0), "rt_23" },
                { new Vector3Int(2, 0, 0), "rt_10" },
            };

            int checkedRules = 0;
            int checkedCells = 0;

            foreach (string tid in themes)
            {
                string palettePath = $"Assets/_Project/Art/Tilesets/{tid}/Palettes/{tid}_Palette.prefab";
                UnityEngine.Object[] paletteObjs = AssetDatabase.LoadAllAssetsAtPath(palettePath);
                bool hasGridPalette = false;
                Grid paletteGrid = null;
                foreach (var obj in paletteObjs)
                {
                    if (obj is GridPalette) hasGridPalette = true;
                    if (obj is Grid g) paletteGrid = g;
                }
                if (!hasGridPalette || paletteGrid == null || paletteGrid.cellLayout != GridLayout.CellLayout.Rectangle || paletteGrid.cellSize != new Vector3(1f, 1f, 0f))
                {
                    throw new Exception($"Palette validation failed for {palettePath}");
                }

                string rtPath = $"Assets/_Project/Art/Tilesets/{tid}/Tiles/{tid}_Terrain_RuleTile.asset";
                RuleTile rt = AssetDatabase.LoadAssetAtPath<RuleTile>(rtPath);
                if (rt == null || rt.m_TilingRules.Count != 47)
                {
                    throw new Exception($"RuleTile count != 47 for {rtPath}: {rt?.m_TilingRules.Count}");
                }
                foreach (var r in rt.m_TilingRules)
                {
                    if (r.m_Sprites == null || r.m_Sprites.Length != 1 || r.m_Sprites[0] == null)
                    {
                        throw new Exception($"RuleTile rule missing sprite in {rtPath}");
                    }
                    checkedRules++;
                }

                Scene tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    var gridGo = new GameObject("VerifyGrid");
                    SceneManager.MoveGameObjectToScene(gridGo, tempScene);
                    var grid = gridGo.AddComponent<Grid>();
                    grid.cellSize = Vector3.one;

                    var tmGo = new GameObject("VerifyTilemap");
                    tmGo.transform.SetParent(gridGo.transform, false);
                    var tm = tmGo.AddComponent<Tilemap>();

                    for (int y = 0; y < 3; y++)
                    {
                        for (int x = 0; x < 3; x++)
                        {
                            tm.SetTile(new Vector3Int(x, y, 0), rt);
                        }
                    }
                    tm.RefreshAllTiles();

                    foreach (var kv in expected3x3)
                    {
                        Sprite sp = tm.GetSprite(kv.Key);
                        string expectedSuffix = $"{tid}_{kv.Value}";
                        if (sp == null || sp.name != expectedSuffix)
                        {
                            throw new Exception($"3x3 mismatch in {tid} at {kv.Key}: expected {expectedSuffix}, got {sp?.name ?? "NULL"}");
                        }
                        checkedCells++;
                    }
                }
                finally
                {
                    EditorSceneManager.CloseScene(tempScene, true);
                }
            }

            // Scan all chunk + interactable prefabs for null/error shaders
            int scannedPrefabs = 0;
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" });
            foreach (string g in prefabGuids)
            {
                string pPath = AssetDatabase.GUIDToAssetPath(g);
                GameObject pRoot = AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
                foreach (var rend in pRoot.GetComponentsInChildren<Renderer>(true))
                {
                    Material mat = rend.sharedMaterial;
                    if (mat == null || mat.shader == null || !mat.shader.isSupported || mat.shader.name == "Hidden/InternalErrorShader")
                    {
                        throw new Exception($"Invalid/pink/unsupported material on {pPath} renderer {rend.name}");
                    }
                    if (mat.shader.name != "Universal Render Pipeline/2D/Sprite-Lit-Default" &&
                        mat.shader.name != "Universal Render Pipeline/2D/Sprite-Unlit-Default" &&
                        mat.shader.name != "BloodDebt/2D/Sprite-Lit-Actor" &&
                        mat.shader.name != "BloodDebt/2D/Particle-Unlit")
                    {
                        throw new Exception($"Unexpected shader on {pPath}/{rend.name}: {mat.shader.name}");
                    }
                }
                scannedPrefabs++;
            }

            return $"RuleTile & Prefab Check PASSED | Palettes=3 RuleTileRules={checkedRules} Cells3x3={checkedCells}/27 Prefabs={scannedPrefabs} (0 pink/error shaders)";
        }

        public static string AssembleM1ShowcaseScene()
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            Material litMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteLitMatPath);
            Material unlitMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMatPath);
            if (litMat == null || unlitMat == null) throw new Exception("Missing project materials.");

            GameObject activeChunks = GameObject.Find("_WorldRoot/ActiveChunks");
            GameObject parallaxRig = GameObject.Find("_WorldRoot/ParallaxRig");
            GameObject actorsRoot = GameObject.Find("_Actors");
            if (activeChunks == null || parallaxRig == null || actorsRoot == null)
            {
                throw new Exception("Gameplay_Run hierarchy missing expected root nodes.");
            }

            ClearChildren(activeChunks.transform);
            ClearChildren(parallaxRig.transform);
            ClearChildren(actorsRoot.transform);

            // Chunks t01_01 (x=0) + t01_02 (x=18)
            var c1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Chunks/t01_outer_wall/t01_01_start_porch_v1.prefab");
            var c2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Chunks/t01_outer_wall/t01_02_combat_fork_v1.prefab");
            if (c1Prefab == null || c2Prefab == null) throw new Exception("Missing t01 chunk prefabs.");

            var c1 = (GameObject)PrefabUtility.InstantiatePrefab(c1Prefab, activeChunks.transform);
            c1.transform.localPosition = Vector3.zero;
            var c2 = (GameObject)PrefabUtility.InstantiatePrefab(c2Prefab, activeChunks.transform);
            c2.transform.localPosition = new Vector3(18f, 0f, 0f);

            // Parallax layers
            Sprite farSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/t01_outer_wall/parallax_far.png");
            Sprite midSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/t01_outer_wall/parallax_mid.png");
            CreateParallaxLayer(parallaxRig.transform, "Parallax_Far_0", farSp, unlitMat, "Parallax_Far", new Vector3(10.5f, 3.5f, 0f));
            CreateParallaxLayer(parallaxRig.transform, "Parallax_Mid_0", midSp, unlitMat, "Parallax_Mid", new Vector3(10.5f, 3.5f, 0f));

            // Mordecai & Viego Actors with generated AnimatorControllers & Point Lights
            SpawnShowcaseActor(
                actorsRoot.transform,
                "Mordecai_Actor",
                new Vector3(4.5f, 4.0f, 0f),
                "Assets/_Project/Art/Spritesheets/mordecai/mordecai_atlas_pixel.png",
                "mordecai_anim_idle_00",
                "Assets/_Project/Art/Animations/mordecai/mordecai_Controller.controller",
                litMat,
                "LanternLight",
                new Vector3(0.3f, 1.0f, 0f),
                5.5f,
                1.1f,
                new Color(1.0f, 0.706f, 0.329f, 1f));

            SpawnShowcaseActor(
                actorsRoot.transform,
                "Viego_Actor",
                new Vector3(8.5f, 4.0f, 0f),
                "Assets/_Project/Art/Spritesheets/viego/viego_atlas_pixel.png",
                "viego_anim_idle_00",
                "Assets/_Project/Art/Animations/viego/viego_Controller.controller",
                litMat,
                "BloodAuraLight",
                new Vector3(0f, 1.0f, 0f),
                3.2f,
                0.95f,
                new Color(0.863f, 0.149f, 0.220f, 1f));

            if (Camera.main != null)
            {
                Camera.main.transform.position = new Vector3(7.5f, 6.2f, -10f);
                EditorUtility.SetDirty(Camera.main.transform);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GameplayScenePath);
            return "Assembled Gameplay_Run M1 showcase scene cleanly.";
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        private static void CreateParallaxLayer(Transform parent, string name, Sprite sp, Material mat, string sortingLayer, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = 0;
        }

        private static void SpawnShowcaseActor(
            Transform parent,
            string name,
            Vector3 pos,
            string atlasPngPath,
            string initialSpriteName,
            string controllerPath,
            Material litMat,
            string lightName,
            Vector3 lightOffset,
            float lightRadius,
            float lightIntensity,
            Color lightColor)
        {
            Sprite initialSp = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(atlasPngPath))
            {
                if (obj is Sprite sp && sp.name == initialSpriteName)
                {
                    initialSp = sp;
                    break;
                }
            }
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
            if (initialSp == null || ctrl == null)
            {
                throw new Exception($"Missing actor sprite or controller for {name}");
            }

            var go = new GameObject(name);
            go.layer = BloodDebtConstants.LayerPlayer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = initialSp;
            sr.sharedMaterial = litMat;
            sr.sortingLayerName = "Gameplay_Actors";
            sr.sortingOrder = 1;

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;

            var lGo = new GameObject(lightName);
            lGo.transform.SetParent(go.transform, false);
            lGo.transform.localPosition = lightOffset;
            var l2d = lGo.AddComponent<Light2D>();
            l2d.lightType = Light2D.LightType.Point;
            l2d.pointLightOuterRadius = lightRadius;
            l2d.pointLightInnerRadius = lightRadius * 0.25f;
            l2d.intensity = lightIntensity;
            l2d.color = lightColor;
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
