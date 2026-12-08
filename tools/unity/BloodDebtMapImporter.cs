// Blood Debt — Unity 6 URP 2D Tileset, RuleTile, Palette, Interactable & Chunk Prefab Importer
// Canonical source in tools/unity/BloodDebtMapImporter.cs (synced to Assets/_Project/Scripts/Editor/).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BloodDebt.Core;
using BloodDebt.Level;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace BloodDebt.Editor
{
    public static class BloodDebtMapImporter
    {
        private const string TilesetsRoot = "Assets/_Project/Art/Tilesets";
        private const string ManifestAssetPath = TilesetsRoot + "/tileset_manifest.json";
        private const string InteractablesOutDir = "Assets/_Project/Prefabs/Interactables";
        private const string ChunksOutDir = "Assets/_Project/Prefabs/Chunks";

        private static readonly string[] ThemeIds =
        {
            "t01_outer_wall",
            "t02_blood_fortress",
            "t03_alchemical_crypt"
        };

        private class CommonAssets
        {
            public Material litMat;
            public RuleTile oneWayPlatformRuleTile;
            public RuleTile chainRuleTile;
            public RuleTile floorSpikesRuleTile;
            public Dictionary<string, Tile> fakeAoTiles = new Dictionary<string, Tile>(StringComparer.Ordinal);
            public GameObject doorPrefab;
            public GameObject chestPrefab;
            public GameObject altarPrefab;
        }

        private class ThemeAssets
        {
            public RuleTile terrainRuleTile;
            public Tile[] terrainFillTiles;
            public Tile[] bgWallPlainTiles;
            public Tile[] bgWallPanelTiles; // 4 tiles: r0c0, r0c1, r1c0, r1c1
            public Dictionary<string, Sprite> propSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        }

        [MenuItem("Blood Debt/Maps/Import All Tilesets And Chunks")]
        public static void MenuImportAllMaps()
        {
            Debug.Log(ImportAllMaps());
        }

        public static string ImportAllMaps()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            if (!File.Exists(ManifestAssetPath))
            {
                throw new FileNotFoundException($"[BloodDebtMapImporter] Missing manifest: {ManifestAssetPath}");
            }

            Material litMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteLitMatPath);
            if (litMat == null)
            {
                throw new Exception($"[BloodDebtMapImporter] Missing {BloodDebtProjectSetup.SpriteLitMatPath}. Run ApplyBaseline first.");
            }

            JObject manifest = JObject.Parse(File.ReadAllText(ManifestAssetPath));

            // Phase A + B (Common)
            CommonAssets common = ImportCommonAssets(manifest["common"] as JObject, litMat);

            // Phase A + B + C (Per Theme)
            var themeAssets = new Dictionary<string, ThemeAssets>(StringComparer.Ordinal);
            var ruletileSpecs = manifest["ruletile_47_specs"] as JArray;
            if (ruletileSpecs == null || ruletileSpecs.Count != 47)
            {
                throw new Exception("[BloodDebtMapImporter] Manifest must contain 47 ruletile_47_specs.");
            }

            foreach (string tid in ThemeIds)
            {
                JObject tObj = manifest["themes"]?[tid] as JObject;
                if (tObj == null)
                {
                    throw new Exception($"[BloodDebtMapImporter] Missing theme '{tid}' in manifest.");
                }
                themeAssets[tid] = ImportThemeAssets(tid, tObj, ruletileSpecs, common);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Phase D: Ensure Interactable Prefabs are clean before nesting into chunks
            EnsureInteractablePrefabs(common);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Phase E: Bake all JSON chunks from design/maps/chunks/
            string chunksRoot = Path.GetFullPath(Path.Combine("..", "design", "maps", "chunks"));
            if (!Directory.Exists(chunksRoot))
            {
                throw new DirectoryNotFoundException($"[BloodDebtMapImporter] Chunk directory not found: {chunksRoot}");
            }

            string[] chunkFiles = Directory.GetFiles(chunksRoot, "*.json", SearchOption.AllDirectories);
            Array.Sort(chunkFiles, StringComparer.Ordinal);

            int bakedCount = 0;
            foreach (string cf in chunkFiles)
            {
                BakeChunkPrefab(cf, common, themeAssets);
                bakedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"[BloodDebtMapImporter] Imported 3 themes (47-RuleTiles, Palettes), 3 interactable prefabs, baked {bakedCount} Chunk Prefabs.";
        }

        // ------------------------------------------------------------------
        // Phase A & B: Common Assets
        // ------------------------------------------------------------------
        private static CommonAssets ImportCommonAssets(JObject commonJson, Material litMat)
        {
            var common = new CommonAssets { litMat = litMat };

            // Single interactable sprites with exact manifest pivots & _NormalMap
            ImportSingleProp(TilesetsRoot + "/" + commonJson["prop_chest_closed"]["path"],
                TilesetsRoot + "/" + commonJson["prop_chest_closed"]["normal_path"],
                ToVec2(commonJson["prop_chest_closed"]["pivot"]));

            ImportSingleProp(TilesetsRoot + "/" + commonJson["prop_chest_opened"]["path"],
                TilesetsRoot + "/" + commonJson["prop_chest_opened"]["normal_path"],
                ToVec2(commonJson["prop_chest_opened"]["pivot"]));

            ImportSingleProp(TilesetsRoot + "/" + commonJson["prop_chest_smashed"]["path"],
                TilesetsRoot + "/" + commonJson["prop_chest_smashed"]["normal_path"],
                ToVec2(commonJson["prop_chest_smashed"]["pivot"]));

            ImportSingleProp(TilesetsRoot + "/" + commonJson["prop_wooden_door_cracked"]["path"],
                TilesetsRoot + "/" + commonJson["prop_wooden_door_cracked"]["normal_path"],
                ToVec2(commonJson["prop_wooden_door_cracked"]["pivot"]));

            ImportSingleProp(TilesetsRoot + "/" + commonJson["prop_sacred_altar_idle"]["path"],
                TilesetsRoot + "/" + commonJson["prop_sacred_altar_idle"]["normal_path"],
                ToVec2(commonJson["prop_sacred_altar_idle"]["pivot"]));

            // Debris 4x2 (32x32 @ PPU=64)
            ImportGridSheet(
                TilesetsRoot + "/" + commonJson["prop_wooden_door_debris"]["path"],
                TilesetsRoot + "/" + commonJson["prop_wooden_door_debris"]["normal_path"],
                cols: 4, rows: 2, cellW: 32, cellH: 32,
                namePrefix: "door_debris",
                pivot: new Vector2(0.5f, 0.5f));

            // One-way platform 5x1 (64x64)
            Sprite[] platSprites = ImportGridSheet(
                TilesetsRoot + "/" + commonJson["oneway_platform_sheet"]["path"],
                TilesetsRoot + "/" + commonJson["oneway_platform_sheet"]["normal_path"],
                cols: 5, rows: 1, cellW: 64, cellH: 64,
                namePrefix: "oneway_plat",
                pivot: new Vector2(0.5f, 0.5f));

            // Chain vertical 3x1 (64x64)
            Sprite[] chainSprites = ImportGridSheet(
                TilesetsRoot + "/" + commonJson["chain_vertical_sheet"]["path"],
                TilesetsRoot + "/" + commonJson["chain_vertical_sheet"]["normal_path"],
                cols: 3, rows: 1, cellW: 64, cellH: 64,
                namePrefix: "chain_v",
                pivot: new Vector2(0.5f, 0.5f));

            // Floor spikes 3x1 (64x64)
            Sprite[] spikeSprites = ImportGridSheet(
                TilesetsRoot + "/" + commonJson["floor_spikes_sheet"]["path"],
                TilesetsRoot + "/" + commonJson["floor_spikes_sheet"]["normal_path"],
                cols: 3, rows: 1, cellW: 64, cellH: 64,
                namePrefix: "floor_spike",
                pivot: new Vector2(0.5f, 0.5f));

            // Fake AO 4x3 (64x64, no normal map)
            var aoNames = commonJson["bg_fake_ao_sheet"]["tiles"].Select(t => (string)t).ToArray();
            Sprite[] aoSprites = ImportGridSheet(
                TilesetsRoot + "/" + commonJson["bg_fake_ao_sheet"]["path"],
                normalPath: null,
                cols: 4, rows: 3, cellW: 64, cellH: 64,
                namePrefix: "fake_ao",
                pivot: new Vector2(0.5f, 0.5f),
                explicitNames: aoNames);

            string commonTilesDir = TilesetsRoot + "/common/Tiles";
            EnsureFolderHierarchy(commonTilesDir);

            // OneWayPlatform RuleTile
            common.oneWayPlatformRuleTile = CreateOrUpdateSimpleRuleTile(
                $"{commonTilesDir}/OneWayPlatform_RuleTile.asset",
                platSprites[4], // 1x1 standalone default
                Tile.ColliderType.Sprite,
                new[]
                {
                    HorizontalRule(platSprites[4], westThis: false, eastThis: false),
                    HorizontalRule(platSprites[0], westThis: false, eastThis: true),
                    HorizontalRule(platSprites[3], westThis: true, eastThis: false),
                    HorizontalRandomRule(new[] { platSprites[1], platSprites[2] }, westThis: true, eastThis: true)
                });

            // Chain RuleTile
            common.chainRuleTile = CreateOrUpdateSimpleRuleTile(
                $"{commonTilesDir}/Chain_RuleTile.asset",
                chainSprites[1],
                Tile.ColliderType.None,
                new[]
                {
                    VerticalRule(chainSprites[0], northThis: false, southThis: true),
                    VerticalRule(chainSprites[2], northThis: true, southThis: false),
                    VerticalRule(chainSprites[1], northThis: true, southThis: true)
                });

            // FloorSpikes RuleTile
            common.floorSpikesRuleTile = CreateOrUpdateSimpleRuleTile(
                $"{commonTilesDir}/FloorSpikes_RuleTile.asset",
                spikeSprites[1],
                Tile.ColliderType.Sprite,
                new[]
                {
                    HorizontalRule(spikeSprites[0], westThis: false, eastThis: true),
                    HorizontalRule(spikeSprites[2], westThis: true, eastThis: false),
                    HorizontalRule(spikeSprites[1], westThis: true, eastThis: true),
                    HorizontalRule(spikeSprites[1], westThis: false, eastThis: false)
                });

            // 12 Fake AO Tile assets
            for (int i = 0; i < aoNames.Length && i < aoSprites.Length; i++)
            {
                string aoTilePath = $"{commonTilesDir}/{aoNames[i]}.asset";
                common.fakeAoTiles[aoNames[i]] = CreateOrUpdateTile(aoTilePath, aoSprites[i], Tile.ColliderType.None);
            }

            return common;
        }

        // ------------------------------------------------------------------
        // Phase A, B & C: Per-Theme Assets & Tile Palette
        // ------------------------------------------------------------------
        private static ThemeAssets ImportThemeAssets(string themeId, JObject tJson, JArray ruletileSpecs, CommonAssets common)
        {
            var ta = new ThemeAssets();
            string themeDir = $"{TilesetsRoot}/{themeId}";
            string tilesDir = $"{themeDir}/Tiles";
            string palettesDir = $"{themeDir}/Palettes";
            EnsureFolderHierarchy(tilesDir);
            EnsureFolderHierarchy(palettesDir);

            // Parallax layers (wrap Repeat, Unlit, PPU=64, pivot bottom-center)
            ImportParallaxTexture($"{themeDir}/parallax_far.png");
            ImportParallaxTexture($"{themeDir}/parallax_mid.png");

            // Props
            foreach (JObject propObj in tJson["props"])
            {
                string pid = (string)propObj["id"];
                string pPath = TilesetsRoot + "/" + (string)propObj["path"];
                string nPath = TilesetsRoot + "/" + (string)propObj["normal_path"];
                Vector2 piv = ToVec2(propObj["pivot"]);
                ta.propSprites[pid] = ImportSingleProp(pPath, nPath, piv);
            }

            // 47-RuleTile sheet (8x6)
            string[] rtNames = new string[48];
            for (int r = 0; r < 6; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    rtNames[r * 8 + c] = $"{themeId}_rt_{r * 8 + c:00}";
                }
            }
            Sprite[] rtSprites = ImportGridSheet(
                TilesetsRoot + "/" + tJson["terrain_ruletile_47"]["path"],
                TilesetsRoot + "/" + tJson["terrain_ruletile_47"]["normal_path"],
                cols: 8, rows: 6, cellW: 64, cellH: 64,
                namePrefix: $"{themeId}_rt",
                pivot: new Vector2(0.5f, 0.5f),
                explicitNames: rtNames);

            ta.terrainRuleTile = BuildTerrain47RuleTile($"{tilesDir}/{themeId}_Terrain_RuleTile.asset", rtSprites, ruletileSpecs);

            // terrain_fill_16 (4x4)
            Sprite[] fillSprites = ImportGridSheet(
                TilesetsRoot + "/" + tJson["terrain_fill_16"]["path"],
                TilesetsRoot + "/" + tJson["terrain_fill_16"]["normal_path"],
                cols: 4, rows: 4, cellW: 64, cellH: 64,
                namePrefix: $"{themeId}_fill",
                pivot: new Vector2(0.5f, 0.5f));
            ta.terrainFillTiles = new Tile[fillSprites.Length];
            for (int i = 0; i < fillSprites.Length; i++)
            {
                ta.terrainFillTiles[i] = CreateOrUpdateTile($"{tilesDir}/{themeId}_fill_{i:00}.asset", fillSprites[i], Tile.ColliderType.Grid);
            }

            // bg_wall_plain_16 (4x4)
            Sprite[] bgPlainSprites = ImportGridSheet(
                TilesetsRoot + "/" + tJson["bg_wall_plain_16"]["path"],
                TilesetsRoot + "/" + tJson["bg_wall_plain_16"]["normal_path"],
                cols: 4, rows: 4, cellW: 64, cellH: 64,
                namePrefix: $"{themeId}_bg_plain",
                pivot: new Vector2(0.5f, 0.5f));
            ta.bgWallPlainTiles = new Tile[bgPlainSprites.Length];
            for (int i = 0; i < bgPlainSprites.Length; i++)
            {
                ta.bgWallPlainTiles[i] = CreateOrUpdateTile($"{tilesDir}/{themeId}_bg_plain_{i:00}.asset", bgPlainSprites[i], Tile.ColliderType.None);
            }

            // bg_wall_panel_2x2 (2x2)
            Sprite[] bgPanelSprites = ImportGridSheet(
                TilesetsRoot + "/" + tJson["bg_wall_panel_2x2"]["path"],
                TilesetsRoot + "/" + tJson["bg_wall_panel_2x2"]["normal_path"],
                cols: 2, rows: 2, cellW: 64, cellH: 64,
                namePrefix: $"{themeId}_bg_panel",
                pivot: new Vector2(0.5f, 0.5f));
            ta.bgWallPanelTiles = new Tile[bgPanelSprites.Length];
            for (int i = 0; i < bgPanelSprites.Length; i++)
            {
                ta.bgWallPanelTiles[i] = CreateOrUpdateTile($"{tilesDir}/{themeId}_bg_panel_{i:00}.asset", bgPanelSprites[i], Tile.ColliderType.None);
            }

            // Phase C: Rectangular GridPalette
            BuildThemePalette(palettesDir, $"{themeId}_Palette", ta, common);

            return ta;
        }

        private static RuleTile BuildTerrain47RuleTile(string assetPath, Sprite[] rtSprites, JArray specs)
        {
            RuleTile rt = AssetDatabase.LoadAssetAtPath<RuleTile>(assetPath);
            if (rt == null)
            {
                rt = ScriptableObject.CreateInstance<RuleTile>();
                AssetDatabase.CreateAsset(rt, assetPath);
            }

            var rulePairs = new List<(RuleTile.TilingRule rule, int specificity)>(47);
            foreach (JObject sp in specs)
            {
                int row = (int)sp["grid_row"];
                int col = (int)sp["grid_col"];
                int spriteIdx = row * 8 + col;
                int specificity = (int)sp["specificity"];
                JArray n3 = (JArray)sp["neighbors_3x3"];

                var neighbors = new List<int>();
                var positions = new List<Vector3Int>();

                // neighbors_3x3 rows: 0=Top(y=+1), 1=Mid(y=0), 2=Bot(y=-1)
                // cols: 0=Left(x=-1), 1=Center(x=0), 2=Right(x=+1)
                for (int gy = 0; gy < 3; gy++)
                {
                    int offsetY = 1 - gy;
                    JArray rowArr = (JArray)n3[gy];
                    for (int gx = 0; gx < 3; gx++)
                    {
                        if (gy == 1 && gx == 1) continue;
                        int offsetX = gx - 1;
                        string req = (string)rowArr[gx];
                        if (req == "This")
                        {
                            neighbors.Add(RuleTile.TilingRuleOutput.Neighbor.This);
                            positions.Add(new Vector3Int(offsetX, offsetY, 0));
                        }
                        else if (req == "NotThis")
                        {
                            neighbors.Add(RuleTile.TilingRuleOutput.Neighbor.NotThis);
                            positions.Add(new Vector3Int(offsetX, offsetY, 0));
                        }
                        // DontCare omitted intentionally
                    }
                }

                var rule = new RuleTile.TilingRule
                {
                    m_Neighbors = neighbors,
                    m_NeighborPositions = positions,
                    m_Sprites = new[] { rtSprites[spriteIdx] },
                    m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                    m_ColliderType = Tile.ColliderType.Grid,
                    m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed
                };
                rulePairs.Add((rule, specificity));
            }

            // Sort most specific first (descending)
            rulePairs.Sort((a, b) => b.specificity.CompareTo(a.specificity));

            rt.m_DefaultSprite = rtSprites[0];
            rt.m_DefaultColliderType = Tile.ColliderType.Grid;
            rt.m_TilingRules.Clear();
            foreach (var pair in rulePairs)
            {
                rt.m_TilingRules.Add(pair.rule);
            }

            EditorUtility.SetDirty(rt);
            return rt;
        }

        private static void BuildThemePalette(string palettesDir, string paletteName, ThemeAssets ta, CommonAssets common)
        {
            string prefabPath = $"{palettesDir}/{paletteName}.prefab";
            if (!File.Exists(prefabPath))
            {
                GridPaletteUtility.CreateNewPalette(
                    palettesDir,
                    paletteName,
                    GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Automatic,
                    new Vector3(1f, 1f, 0f),
                    GridLayout.CellSwizzle.XYZ,
                    TransparencySortMode.Default,
                    new Vector3(0f, 0f, 1f));
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Tilemap tm = root.GetComponentInChildren<Tilemap>();
                if (tm != null)
                {
                    tm.ClearAllTiles();
                    tm.SetTile(new Vector3Int(0, 0, 0), ta.terrainRuleTile);
                    tm.SetTile(new Vector3Int(1, 0, 0), common.oneWayPlatformRuleTile);
                    tm.SetTile(new Vector3Int(2, 0, 0), common.chainRuleTile);
                    tm.SetTile(new Vector3Int(3, 0, 0), common.floorSpikesRuleTile);

                    for (int i = 0; i < 4; i++)
                    {
                        tm.SetTile(new Vector3Int(i, -1, 0), ta.bgWallPlainTiles[i]);
                    }
                    tm.SetTile(new Vector3Int(4, -1, 0), ta.bgWallPanelTiles[0]);
                    tm.SetTile(new Vector3Int(5, -1, 0), ta.bgWallPanelTiles[1]);
                    tm.SetTile(new Vector3Int(4, -2, 0), ta.bgWallPanelTiles[2]);
                    tm.SetTile(new Vector3Int(5, -2, 0), ta.bgWallPanelTiles[3]);

                    var renderer = tm.GetComponent<TilemapRenderer>();
                    if (renderer != null)
                    {
                        renderer.sharedMaterial = common.litMat;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------------
        // Phase D: Interactable Prefabs
        // ------------------------------------------------------------------
        private static void EnsureInteractablePrefabs(CommonAssets common)
        {
            EnsureFolderHierarchy(InteractablesOutDir);

            // 1. DestructibleDoor (1x2u, Layer DestructibleDoor)
            Sprite doorSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TilesetsRoot + "/common/prop_wooden_door_cracked.png");
            common.doorPrefab = SaveSimpleInteractablePrefab(
                $"{InteractablesOutDir}/DestructibleDoor.prefab",
                "DestructibleDoor",
                BloodDebtConstants.LayerDestructibleDoor,
                doorSprite,
                common.litMat,
                sortingOrder: 0,
                boxSize: new Vector2(1.0f, 2.0f),
                boxOffset: new Vector2(0f, 1.0f),
                isTrigger: false,
                addWarmLight: false);

            // 2. HunterChest (1x0.75u, Layer Interactable + subtle gold glint Light2D)
            Sprite chestSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TilesetsRoot + "/common/prop_chest_closed.png");
            common.chestPrefab = SaveSimpleInteractablePrefab(
                $"{InteractablesOutDir}/HunterChest.prefab",
                "HunterChest",
                BloodDebtConstants.LayerInteractable,
                chestSprite,
                common.litMat,
                sortingOrder: -1,
                boxSize: new Vector2(1.0f, 0.75f),
                boxOffset: new Vector2(0f, 0.375f),
                isTrigger: true,
                addWarmLight: false,
                addChestGlint: true);

            // 3. SacredAltar (3x3u, Layer Interactable + Warm Flame Light2D)
            Sprite altarSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TilesetsRoot + "/common/prop_sacred_altar_idle.png");
            common.altarPrefab = SaveSimpleInteractablePrefab(
                $"{InteractablesOutDir}/SacredAltar.prefab",
                "SacredAltar",
                BloodDebtConstants.LayerInteractable,
                altarSprite,
                common.litMat,
                sortingOrder: -1,
                boxSize: new Vector2(2.6f, 2.5f),
                boxOffset: new Vector2(0f, 1.25f),
                isTrigger: true,
                addWarmLight: true);
        }

        private static GameObject SaveSimpleInteractablePrefab(
            string path,
            string goName,
            int layer,
            Sprite sprite,
            Material litMat,
            int sortingOrder,
            Vector2 boxSize,
            Vector2 boxOffset,
            bool isTrigger,
            bool addWarmLight,
            bool addChestGlint = false)
        {
            var go = new GameObject(goName);
            try
            {
                go.layer = layer;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sharedMaterial = litMat;
                sr.sortingLayerName = "Gameplay_Actors";
                sr.sortingOrder = sortingOrder;

                var box = go.AddComponent<BoxCollider2D>();
                box.size = boxSize;
                box.offset = boxOffset;
                box.isTrigger = isTrigger;

                if (addWarmLight)
                {
                    var lightGo = new GameObject("AltarFlameLight");
                    lightGo.transform.SetParent(go.transform, false);
                    lightGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
                    var light2d = lightGo.AddComponent<Light2D>();
                    light2d.lightType = Light2D.LightType.Point;
                    light2d.pointLightOuterRadius = 8.5f;
                    light2d.pointLightInnerRadius = 1.50f;
                    light2d.intensity = 2.40f;
                    light2d.falloffIntensity = 0.40f;
                    light2d.color = new Color(1.0f, 0.78f, 0.44f, 1f);
                }
                else if (addChestGlint)
                {
                    var glintGo = new GameObject("ChestGlintLight");
                    glintGo.transform.SetParent(go.transform, false);
                    glintGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                    var glint2d = glintGo.AddComponent<Light2D>();
                    glint2d.lightType = Light2D.LightType.Point;
                    glint2d.pointLightOuterRadius = 3.4f;
                    glint2d.pointLightInnerRadius = 0.45f;
                    glint2d.intensity = 1.05f;
                    glint2d.falloffIntensity = 0.46f;
                    glint2d.color = new Color(1.0f, 0.82f, 0.46f, 1f);
                }

                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        // ------------------------------------------------------------------
        // Phase E: Chunk Prefab Baking
        // ------------------------------------------------------------------
        private static void BakeChunkPrefab(
            string jsonPath,
            CommonAssets common,
            Dictionary<string, ThemeAssets> themeAssets)
        {
            JObject data = JObject.Parse(File.ReadAllText(jsonPath));
            string chunkId = (string)data["chunk_id"];
            string themeIdStr = (string)data["theme_id"];
            string slotTypeStr = (string)data["slot_type"];
            int w = (int)data["width"];
            int h = (int)data["height"];
            int floorY = (int)data["socket_floor_y"];
            int openH = (int)data["socket_open_height"];
            bool isOutdoor = (bool)data["is_outdoor"];
            string[] terrainRows = data["terrain"].Select(t => (string)t).ToArray();
            string[] bgRows = data["background"].Select(t => (string)t).ToArray();

            ThemeAssets ta = themeAssets[themeIdStr];
            string outFolder = $"{ChunksOutDir}/{themeIdStr}";
            EnsureFolderHierarchy(outFolder);
            string prefabPath = $"{outFolder}/{chunkId}.prefab";

            var root = new GameObject(chunkId);
            try
            {
                var grid = root.AddComponent<Grid>();
                grid.cellLayout = GridLayout.CellLayout.Rectangle;
                grid.cellSize = new Vector3(1f, 1f, 0f);

                var desc = root.AddComponent<ChunkDescriptor>();
                desc.chunkId = chunkId;
                desc.themeId = ParseThemeId(themeIdStr);
                desc.slotType = ParseSlotType(slotTypeStr);
                desc.variant = (int)data["variant"];
                desc.widthCells = w;
                desc.heightCells = h;
                desc.socketFloorY = floorY;
                desc.socketOpenHeight = openH;
                desc.isOutdoor = isOutdoor;
                desc.spawns = new List<ChunkSpawnPoint>();

                Tilemap tmBgWall = CreateChildTilemap(root.transform, "Bg_Wall", 0, "Bg_Wall", 0, common.litMat);
                Tilemap tmBgAo = CreateChildTilemap(root.transform, "Bg_FakeAO", 0, "Bg_Props_And_AO", -1, common.litMat);
                Tilemap tmChains = CreateChildTilemap(root.transform, "Bg_Chains", 0, "Terrain_OneWay", -1, common.litMat);

                Tilemap tmOneWay = CreateChildTilemap(root.transform, "Terrain_OneWay", BloodDebtConstants.LayerTerrainOneWay, "Terrain_OneWay", 0, common.litMat);
                AddOneWayCollider(tmOneWay.gameObject);

                Tilemap tmSolid = CreateChildTilemap(root.transform, "Terrain_Solid", BloodDebtConstants.LayerTerrainSolid, "Terrain_Solid", 0, common.litMat);
                AddSolidCompositeCollider(tmSolid.gameObject);

                Tilemap tmSpikes = CreateChildTilemap(root.transform, "Terrain_Spikes", BloodDebtConstants.LayerHazard, "Terrain_Solid", 1, common.litMat);
                var spikeCol = tmSpikes.gameObject.AddComponent<TilemapCollider2D>();
                spikeCol.isTrigger = true;

                // Track 2x2 panel tiles ':' top-down
                var visitedPanel = new bool[h, w];
                var doorLocations = new List<Vector2Int>();

                bool IsSolidAt(int gx, int gy)
                {
                    if (gx < 0 || gx >= w) return false;
                    if (gy < 0) return true;
                    if (gy >= h) return !isOutdoor;
                    return terrainRows[h - 1 - gy][gx] == '#';
                }

                for (int y = 0; y < h; y++)
                {
                    int rowTopDown = h - 1 - y;
                    for (int x = 0; x < w; x++)
                    {
                        char tc = terrainRows[rowTopDown][x];
                        char bc = bgRows[rowTopDown][x];
                        var cellPos = new Vector3Int(x, y, 0);

                        // Background tiles
                        if (bc == '.')
                        {
                            int tileIdx = (rowTopDown % 4) * 4 + (x % 4);
                            tmBgWall.SetTile(cellPos, ta.bgWallPlainTiles[tileIdx]);
                        }

                        // Terrain tiles
                        if (tc == '#')
                        {
                            tmSolid.SetTile(cellPos, ta.terrainRuleTile);
                        }
                        else if (tc == '=')
                        {
                            tmOneWay.SetTile(cellPos, common.oneWayPlatformRuleTile);
                        }
                        else if (tc == '|')
                        {
                            tmChains.SetTile(cellPos, common.chainRuleTile);
                        }
                        else if (tc == '^')
                        {
                            tmSpikes.SetTile(cellPos, common.floorSpikesRuleTile);
                        }
                        else if (tc == 'D')
                        {
                            doorLocations.Add(new Vector2Int(x, y));
                        }

                        // Fake AO inside enclosed bg_wall cells bordering solid walls
                        if (bc != '~' && tc != '#')
                        {
                            if (IsSolidAt(x, y + 1)) tmBgAo.SetTile(cellPos, common.fakeAoTiles["ao_wall_N"]);
                            else if (IsSolidAt(x - 1, y)) tmBgAo.SetTile(cellPos, common.fakeAoTiles["ao_wall_W"]);
                            else if (IsSolidAt(x + 1, y)) tmBgAo.SetTile(cellPos, common.fakeAoTiles["ao_wall_E"]);
                            else if (IsSolidAt(x, y - 1)) tmBgAo.SetTile(cellPos, common.fakeAoTiles["ao_wall_S"]);
                        }
                    }
                }

                // Place 2x2 panels cleanly top-down
                for (int r = 0; r < h; r++)
                {
                    for (int c = 0; c < w; c++)
                    {
                        if (bgRows[r][c] == ':' && !visitedPanel[r, c] && r + 1 < h && c + 1 < w)
                        {
                            visitedPanel[r, c] = visitedPanel[r, c + 1] = visitedPanel[r + 1, c] = visitedPanel[r + 1, c + 1] = true;
                            tmBgWall.SetTile(new Vector3Int(c, h - 1 - r, 0), ta.bgWallPanelTiles[0]);
                            tmBgWall.SetTile(new Vector3Int(c + 1, h - 1 - r, 0), ta.bgWallPanelTiles[1]);
                            tmBgWall.SetTile(new Vector3Int(c, h - 1 - (r + 1), 0), ta.bgWallPanelTiles[2]);
                            tmBgWall.SetTile(new Vector3Int(c + 1, h - 1 - (r + 1), 0), ta.bgWallPanelTiles[3]);
                        }
                    }
                }

                // Uniform non-random bottom foundation & indoor solid top masonry + outer stage seals
                const int IndoorUniformTopY = 32;
                const int BottomFoundationMinY = -4;
                for (int x = 0; x < w; x++)
                {
                    for (int y = BottomFoundationMinY; y < 0; y++)
                    {
                        tmSolid.SetTile(new Vector3Int(x, y, 0), ta.terrainRuleTile);
                    }
                    if (!isOutdoor)
                    {
                        for (int y = h; y < IndoorUniformTopY; y++)
                        {
                            var cellPos = new Vector3Int(x, y, 0);
                            tmSolid.SetTile(cellPos, ta.terrainRuleTile);
                            tmBgWall.SetTile(cellPos, ta.bgWallPlainTiles[(Mathf.Abs(y) % 4) * 4 + (x % 4)]);
                        }
                    }
                }

                if (desc.slotType == ChunkSlotType.StartPorch)
                {
                    int sealTopY = isOutdoor ? 13 : IndoorUniformTopY;
                    for (int x = -10; x <= -1; x++)
                    {
                        for (int y = BottomFoundationMinY; y < sealTopY; y++)
                        {
                            var cellPos = new Vector3Int(x, y, 0);
                            tmSolid.SetTile(cellPos, ta.terrainRuleTile);
                            if (!isOutdoor && y >= floorY)
                            {
                                tmBgWall.SetTile(cellPos, ta.bgWallPlainTiles[(Mathf.Abs(y) % 4) * 4 + (Mathf.Abs(x) % 4)]);
                            }
                        }
                    }
                }
                else if (desc.slotType == ChunkSlotType.AltarSanctuary)
                {
                    int sealTopY = isOutdoor ? 13 : IndoorUniformTopY;
                    for (int x = w; x < w + 10; x++)
                    {
                        for (int y = BottomFoundationMinY; y < sealTopY; y++)
                        {
                            var cellPos = new Vector3Int(x, y, 0);
                            tmSolid.SetTile(cellPos, ta.terrainRuleTile);
                            if (!isOutdoor && y >= floorY)
                            {
                                tmBgWall.SetTile(cellPos, ta.bgWallPlainTiles[(Mathf.Abs(y) % 4) * 4 + (Mathf.Abs(x) % 4)]);
                            }
                        }
                    }
                }

                // Child object containers
                var propsRoot = new GameObject("_Props");
                propsRoot.transform.SetParent(root.transform, false);

                var interactablesRoot = new GameObject("_Interactables");
                interactablesRoot.transform.SetParent(root.transform, false);

                var lightsRoot = new GameObject("_Lights");
                lightsRoot.transform.SetParent(root.transform, false);

                var markersRoot = new GameObject("_SpawnMarkers");
                markersRoot.transform.SetParent(root.transform, false);

                // Instantiate DestructibleDoor prefabs at each 'D'
                foreach (Vector2Int dPos in doorLocations)
                {
                    var doorInst = (GameObject)PrefabUtility.InstantiatePrefab(common.doorPrefab, interactablesRoot.transform);
                    doorInst.name = $"DestructibleDoor_{dPos.x}_{dPos.y}";
                    doorInst.transform.localPosition = new Vector3(dPos.x + 0.5f, dPos.y, 0f);
                }

                // Process JSON spawns
                JArray spawns = data["spawns"] as JArray;
                if (spawns != null)
                {
                    int idx = 0;
                    foreach (JObject sp in spawns)
                    {
                        string stype = (string)sp["type"];
                        int sx = (int)sp["x"];
                        int sy = (int)sp["y"];
                        string eid = (string)sp["id"];
                        string tier = (string)sp["tier"];
                        float rad = sp["radius"] != null ? (float)sp["radius"] : 5.0f;
                        float inten = sp["intensity"] != null ? (float)sp["intensity"] : 0.9f;
                        string colHex = (string)sp["color"];

                        desc.spawns.Add(new ChunkSpawnPoint
                        {
                            spawnType = stype,
                            entityId = eid,
                            tier = tier,
                            gridPosition = new Vector2Int(sx, sy),
                            lightRadius = rad,
                            lightIntensity = inten,
                            lightColorHex = colHex
                        });

                        if (stype == "prop" && !string.IsNullOrEmpty(eid) && ta.propSprites.TryGetValue(eid, out Sprite propSp))
                        {
                            var pGo = new GameObject($"{eid}_{idx}");
                            pGo.transform.SetParent(propsRoot.transform, false);
                            float posY = sy;
                            if (Mathf.Approximately(propSp.pivot.y / propSp.rect.height, 1f))
                            {
                                posY = sy + 1f; // Hanging props attach to bottom of solid tile at sy+1
                            }
                            else if (Mathf.Approximately(propSp.pivot.y / propSp.rect.height, 0.5f))
                            {
                                posY = sy + 0.5f;
                            }
                            pGo.transform.localPosition = new Vector3(sx + 0.5f, posY, 0f);
                            var sr = pGo.AddComponent<SpriteRenderer>();
                            sr.sprite = propSp;
                            sr.sharedMaterial = common.litMat;
                            sr.sortingLayerName = "Bg_Props_And_AO";
                            sr.sortingOrder = 0;
                        }
                        else if (stype == "chest")
                        {
                            var chInst = (GameObject)PrefabUtility.InstantiatePrefab(common.chestPrefab, interactablesRoot.transform);
                            chInst.name = $"HunterChest_{tier ?? "standard"}_{sx}_{sy}";
                            chInst.transform.localPosition = new Vector3(sx + 0.5f, sy, 0f);
                        }
                        else if (stype == "altar")
                        {
                            var alInst = (GameObject)PrefabUtility.InstantiatePrefab(common.altarPrefab, interactablesRoot.transform);
                            alInst.name = $"SacredAltar_{sx}_{sy}";
                            alInst.transform.localPosition = new Vector3(sx + 0.5f, sy, 0f);
                        }
                        else if (stype == "light")
                        {
                            var lGo = new GameObject($"ChunkLight_{idx}");
                            lGo.transform.SetParent(lightsRoot.transform, false);
                            lGo.transform.localPosition = new Vector3(sx + 0.5f, sy + 0.5f, 0f);
                            var l2d = lGo.AddComponent<Light2D>();
                            l2d.lightType = Light2D.LightType.Point;
                            l2d.pointLightOuterRadius = rad * 1.65f;
                            l2d.pointLightInnerRadius = rad * 0.34f;
                            l2d.intensity = Mathf.Clamp(inten * 2.35f, 1.75f, 2.65f);
                            l2d.falloffIntensity = 0.40f;
                            l2d.color = ParseHexColor(colHex, new Color(1f, 0.74f, 0.38f, 1f));
                        }
                        else if (stype == "player_start" || stype == "enemy" || stype == "exit_portal")
                        {
                            var mGo = new GameObject($"{stype}_{eid ?? "point"}_{sx}_{sy}");
                            mGo.transform.SetParent(markersRoot.transform, false);
                            mGo.transform.localPosition = new Vector3(sx + 0.5f, sy, 0f);
                        }
                        idx++;
                    }
                }

                tmSolid.RefreshAllTiles();
                tmOneWay.RefreshAllTiles();
                tmChains.RefreshAllTiles();
                tmSpikes.RefreshAllTiles();

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Tilemap CreateChildTilemap(Transform parent, string name, int layer, string sortingLayer, int sortingOrder, Material mat)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<Tilemap>();
            var tmr = go.AddComponent<TilemapRenderer>();
            tmr.sharedMaterial = mat;
            tmr.sortingLayerName = sortingLayer;
            tmr.sortingOrder = sortingOrder;
            return tm;
        }

        private static void AddSolidCompositeCollider(GameObject go)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var tc = go.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var cc = go.AddComponent<CompositeCollider2D>();
            cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
        }

        private static void AddOneWayCollider(GameObject go)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var tc = go.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var cc = go.AddComponent<CompositeCollider2D>();
            cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
            cc.usedByEffector = true;
            var pe = go.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;
        }

        // ------------------------------------------------------------------
        // Texture & Tile Import Helpers (ISpriteEditorDataProvider + Capability Check)
        // ------------------------------------------------------------------
        private static void ConfigureNormalMap(string normalPath)
        {
            TextureImporter normImp = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (normImp == null)
            {
                throw new Exception($"[BloodDebtMapImporter] Missing normal map importer: {normalPath}");
            }
            normImp.textureType = TextureImporterType.NormalMap;
            normImp.filterMode = FilterMode.Point;
            normImp.mipmapEnabled = false;
            normImp.textureCompression = TextureImporterCompression.Uncompressed;
            normImp.npotScale = TextureImporterNPOTScale.None;
            normImp.maxTextureSize = 4096;
            EditorUtility.SetDirty(normImp);
            normImp.SaveAndReimport();
        }

        private static Sprite ImportSingleProp(string assetPath, string normalPath, Vector2 pivot)
        {
            Texture2D normalTex = null;
            if (!string.IsNullOrEmpty(normalPath) && File.Exists(normalPath))
            {
                ConfigureNormalMap(normalPath);
                normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            }

            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                throw new Exception($"[BloodDebtMapImporter] Missing TextureImporter: {assetPath}");
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spritePixelsPerUnit = BloodDebtConstants.PixelsPerUnit;
            settings.filterMode = FilterMode.Point;
            settings.mipmapEnabled = false;
            settings.npotScale = TextureImporterNPOTScale.None;
            imp.SetTextureSettings(settings);

            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 4096;
            if (normalTex != null)
            {
                imp.secondarySpriteTextures = new[]
                {
                    new SecondarySpriteTexture { name = "_NormalMap", texture = normalTex }
                };
            }
            EditorUtility.SetDirty(imp);
            imp.SaveAndReimport();

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp == null)
            {
                throw new Exception($"[BloodDebtMapImporter] Failed to load single Sprite at {assetPath}");
            }
            return sp;
        }

        private static void ImportParallaxTexture(string assetPath)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                throw new Exception($"[BloodDebtMapImporter] Missing parallax importer: {assetPath}");
            }
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0.0f);
            settings.spritePixelsPerUnit = BloodDebtConstants.PixelsPerUnit;
            settings.filterMode = FilterMode.Point;
            settings.wrapMode = TextureWrapMode.Repeat;
            settings.mipmapEnabled = false;
            settings.npotScale = TextureImporterNPOTScale.None;
            imp.SetTextureSettings(settings);

            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 4096;
            EditorUtility.SetDirty(imp);
            imp.SaveAndReimport();
        }

        private static Sprite[] ImportGridSheet(
            string assetPath,
            string normalPath,
            int cols,
            int rows,
            int cellW,
            int cellH,
            string namePrefix,
            Vector2 pivot,
            string[] explicitNames = null)
        {
            Texture2D normalTex = null;
            if (!string.IsNullOrEmpty(normalPath) && File.Exists(normalPath))
            {
                ConfigureNormalMap(normalPath);
                normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            }

            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                throw new Exception($"[BloodDebtMapImporter] Missing TextureImporter: {assetPath}");
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = BloodDebtConstants.PixelsPerUnit;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 4096;
            if (normalTex != null)
            {
                imp.secondarySpriteTextures = new[]
                {
                    new SecondarySpriteTexture { name = "_NormalMap", texture = normalTex }
                };
            }
            EditorUtility.SetDirty(imp);
            imp.SaveAndReimport();

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(imp);
            if (dataProvider == null)
            {
                throw new Exception($"[BloodDebtMapImporter] ISpriteEditorDataProvider unavailable for {assetPath}");
            }
            dataProvider.InitSpriteEditorDataProvider();

            var editCap = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
            if (editCap == null)
            {
                throw new Exception($"[BloodDebtMapImporter] ISpriteFrameEditCapability unavailable for {assetPath}");
            }
            EditCapability cap = editCap.GetEditCapability();
            if (!cap.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
                !cap.HasCapability(EEditCapability.EditSpriteName) ||
                !cap.HasCapability(EEditCapability.EditSpriteRect) ||
                !cap.HasCapability(EEditCapability.EditPivot))
            {
                throw new Exception($"[BloodDebtMapImporter] Required sprite edit capability missing for {assetPath}");
            }

            SpriteRect[] existing = dataProvider.GetSpriteRects();
            var existingIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            if (existing != null)
            {
                foreach (var ex in existing)
                {
                    if (!string.IsNullOrEmpty(ex.name) && !existingIds.ContainsKey(ex.name))
                    {
                        existingIds[ex.name] = ex.spriteID;
                    }
                }
            }

            int total = cols * rows;
            var rects = new List<SpriteRect>(total);
            var pairs = new List<SpriteNameFileIdPair>(total);
            var orderedNames = new List<string>(total);

            for (int r = 0; r < rows; r++)
            {
                int unityY = (rows - 1 - r) * cellH;
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    string spName = (explicitNames != null && idx < explicitNames.Length)
                        ? explicitNames[idx]
                        : $"{namePrefix}_{idx:00}";
                    GUID sid = existingIds.TryGetValue(spName, out GUID prev) ? prev : GUID.Generate();

                    var sr = new SpriteRect
                    {
                        name = spName,
                        spriteID = sid,
                        rect = new Rect(c * cellW, unityY, cellW, cellH),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        border = Vector4.zero
                    };
                    rects.Add(sr);
                    pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
                    orderedNames.Add(spName);
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            var nameFileId = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileId != null)
            {
                nameFileId.SetNameFileIdPairs(pairs);
            }
            dataProvider.Apply();
            imp.SaveAndReimport();

            var byName = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is Sprite sp) byName[sp.name] = sp;
            }

            var result = new Sprite[total];
            for (int i = 0; i < total; i++)
            {
                if (!byName.TryGetValue(orderedNames[i], out result[i]))
                {
                    throw new Exception($"[BloodDebtMapImporter] Sliced sprite '{orderedNames[i]}' missing from {assetPath}");
                }
            }
            return result;
        }

        private static Tile CreateOrUpdateTile(string assetPath, Sprite sprite, Tile.ColliderType colliderType)
        {
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, assetPath);
            }
            tile.sprite = sprite;
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static RuleTile CreateOrUpdateSimpleRuleTile(
            string assetPath,
            Sprite defaultSprite,
            Tile.ColliderType defaultCollider,
            RuleTile.TilingRule[] rules)
        {
            RuleTile rt = AssetDatabase.LoadAssetAtPath<RuleTile>(assetPath);
            if (rt == null)
            {
                rt = ScriptableObject.CreateInstance<RuleTile>();
                AssetDatabase.CreateAsset(rt, assetPath);
            }
            rt.m_DefaultSprite = defaultSprite;
            rt.m_DefaultColliderType = defaultCollider;
            rt.m_TilingRules.Clear();
            rt.m_TilingRules.AddRange(rules);
            EditorUtility.SetDirty(rt);
            return rt;
        }

        private static RuleTile.TilingRule HorizontalRule(Sprite sprite, bool westThis, bool eastThis)
        {
            return new RuleTile.TilingRule
            {
                m_Neighbors = new List<int>
                {
                    westThis ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                    eastThis ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis
                },
                m_NeighborPositions = new List<Vector3Int>
                {
                    new Vector3Int(-1, 0, 0),
                    new Vector3Int(1, 0, 0)
                },
                m_Sprites = new[] { sprite },
                m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                m_ColliderType = Tile.ColliderType.Sprite,
                m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed
            };
        }

        private static RuleTile.TilingRule HorizontalRandomRule(Sprite[] sprites, bool westThis, bool eastThis)
        {
            return new RuleTile.TilingRule
            {
                m_Neighbors = new List<int>
                {
                    westThis ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                    eastThis ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis
                },
                m_NeighborPositions = new List<Vector3Int>
                {
                    new Vector3Int(-1, 0, 0),
                    new Vector3Int(1, 0, 0)
                },
                m_Sprites = sprites,
                m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random,
                m_PerlinScale = 0.5f,
                m_ColliderType = Tile.ColliderType.Sprite,
                m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed
            };
        }

        private static RuleTile.TilingRule VerticalRule(Sprite sprite, bool northThis, bool southThis)
        {
            return new RuleTile.TilingRule
            {
                m_Neighbors = new List<int>
                {
                    northThis ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                    southThis ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis
                },
                m_NeighborPositions = new List<Vector3Int>
                {
                    new Vector3Int(0, 1, 0),
                    new Vector3Int(0, -1, 0)
                },
                m_Sprites = new[] { sprite },
                m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                m_ColliderType = Tile.ColliderType.None,
                m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed
            };
        }

        private static Vector2 ToVec2(JToken arr)
        {
            return new Vector2((float)arr[0], (float)arr[1]);
        }

        private static Color ParseHexColor(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            string clean = hex.TrimStart('#');
            if (clean.Length == 6 &&
                byte.TryParse(clean.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r) &&
                byte.TryParse(clean.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g) &&
                byte.TryParse(clean.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
            {
                return new Color(r / 255f, g / 255f, b / 255f, 1f);
            }
            return fallback;
        }

        private static ThemeId ParseThemeId(string tid)
        {
            switch (tid)
            {
                case "t01_outer_wall": return ThemeId.T01_OuterWall;
                case "t02_blood_fortress": return ThemeId.T02_BloodFortress;
                case "t03_alchemical_crypt": return ThemeId.T03_AlchemicalCrypt;
                default: throw new Exception($"Unknown theme_id: {tid}");
            }
        }

        private static ChunkSlotType ParseSlotType(string st)
        {
            if (Enum.TryParse(st, true, out ChunkSlotType val)) return val;
            throw new Exception($"Unknown slot_type: {st}");
        }

        private static void EnsureFolderHierarchy(string folderPath)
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
