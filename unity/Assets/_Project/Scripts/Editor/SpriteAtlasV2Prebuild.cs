// [UNITY-SKILL:SPRITEATLAS]
// [TYPE:PREBUILD]
// Automated SpriteAtlas V2 Prebuild Processor for Blood Debt (Built-in Data delivery, Pixel-Perfect seam-free settings).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace BloodDebt.Editor
{
    /// <summary>
    /// Automatically ensures SpritePackerMode.SpriteAtlasV2 is active and generates/validates
    /// all Built-in .spriteatlasv2 assets (Tilesets, VFX, UI) with TightPacking=false, Rotation=false,
    /// Padding=4, Point filtering, and Uncompressed RGBA32 before every Player build.
    /// </summary>
    public sealed class SpriteAtlasV2Prebuild : IPreprocessBuildWithReport
    {
        public const string AtlasesFolder = "Assets/_Project/Art/Atlases";

        public static readonly string[] ExpectedAtlasPaths =
        {
            AtlasesFolder + "/Tilesets_Common.spriteatlasv2",
            AtlasesFolder + "/Tilesets_T01.spriteatlasv2",
            AtlasesFolder + "/Tilesets_T02.spriteatlasv2",
            AtlasesFolder + "/Tilesets_T03.spriteatlasv2",
            AtlasesFolder + "/VFX_Atlas.spriteatlasv2",
            AtlasesFolder + "/UI_Atlas.spriteatlasv2"
        };

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            BuildTarget target = report != null ? report.summary.platform : EditorUserBuildSettings.activeBuildTarget;
            string summary = GenerateAndPackAllAtlases(target, packForPreview: false);
            Debug.Log($"[SpriteAtlasV2Prebuild] OnPreprocessBuild -> {summary}");
        }

        public static string GenerateAndPackAllAtlases(BuildTarget target, bool packForPreview = true)
        {
            // 1. Enable SpritePackerMode.SpriteAtlasV2 and read back to confirm it took.
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            SpritePackerMode readBack = EditorSettings.spritePackerMode;
            if (readBack != SpritePackerMode.SpriteAtlasV2 || readBack == SpritePackerMode.Disabled)
            {
                throw new InvalidOperationException(
                    $"[SpriteAtlasV2Prebuild] Failed to enable SpriteAtlasV2 (read back: {readBack}).");
            }

            EnsureFolder(AtlasesFolder);

            int totalPackables = 0;
            bool anyModified = false;

            totalPackables += GenerateOrUpdateAtlas(
                "Assets/_Project/Art/Tilesets/common",
                AtlasesFolder + "/Tilesets_Common.spriteatlasv2",
                IsTilesetPackable,
                ref anyModified);

            totalPackables += GenerateOrUpdateAtlas(
                "Assets/_Project/Art/Tilesets/t01_outer_wall",
                AtlasesFolder + "/Tilesets_T01.spriteatlasv2",
                IsTilesetPackable,
                ref anyModified);

            totalPackables += GenerateOrUpdateAtlas(
                "Assets/_Project/Art/Tilesets/t02_blood_fortress",
                AtlasesFolder + "/Tilesets_T02.spriteatlasv2",
                IsTilesetPackable,
                ref anyModified);

            totalPackables += GenerateOrUpdateAtlas(
                "Assets/_Project/Art/Tilesets/t03_alchemical_crypt",
                AtlasesFolder + "/Tilesets_T03.spriteatlasv2",
                IsTilesetPackable,
                ref anyModified);

            totalPackables += GenerateOrUpdateAtlas(
                "Assets/_Project/Art/VFX",
                AtlasesFolder + "/VFX_Atlas.spriteatlasv2",
                IsVfxPackable,
                ref anyModified);

            totalPackables += GenerateOrUpdateAtlas(
                "Assets/_Project/Art/UI",
                AtlasesFolder + "/UI_Atlas.spriteatlasv2",
                IsUiPackable,
                ref anyModified);

            if (anyModified)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            int packedSpritesTotal = 0;
            if (packForPreview)
            {
                SpriteAtlas[] runtimeAtlases = AssetDatabase.FindAssets("t:SpriteAtlas", new[] { AtlasesFolder })
                    .Select(g => AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AssetDatabase.GUIDToAssetPath(g)))
                    .Where(a => a != null)
                    .ToArray();

                if (runtimeAtlases.Length > 0)
                {
                    SpriteAtlasUtility.PackAtlases(runtimeAtlases, target, false);
                    for (int i = 0; i < runtimeAtlases.Length; i++)
                    {
                        packedSpritesTotal += runtimeAtlases[i].spriteCount;
                    }
                }
            }

            return $"SpriteAtlasV2 Ready | Packer={readBack} Atlases={ExpectedAtlasPaths.Length} SourceTextures={totalPackables} PackedSprites={packedSpritesTotal}";
        }

        private static bool IsValidProjectSpriteTexture(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return false;
            if (!assetPath.StartsWith("Assets/_Project/", StringComparison.Ordinal)) return false;
            if (assetPath.Contains("/Packages/")) return false;
            if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return false;
            if (assetPath.EndsWith("_normal.png", StringComparison.OrdinalIgnoreCase)) return false;

            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            return ti != null && ti.textureType == TextureImporterType.Sprite;
        }

        private static bool IsTilesetPackable(string assetPath)
        {
            if (!IsValidProjectSpriteTexture(assetPath)) return false;
            string file = Path.GetFileName(assetPath);
            // Keep seamless scrolling 21:9 parallax backdrops outside Tilemap atlases
            return !file.StartsWith("parallax_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsVfxPackable(string assetPath)
        {
            if (!IsValidProjectSpriteTexture(assetPath)) return false;
            string file = Path.GetFileName(assetPath);
            // Keep raw ParticleSystem weather Texture2D outside SpriteRenderer VFX atlas
            return !string.Equals(file, "vfx_weather_particles.png", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsUiPackable(string assetPath)
        {
            if (!IsValidProjectSpriteTexture(assetPath)) return false;
            string file = Path.GetFileName(assetPath);
            return file.StartsWith("ui_", StringComparison.OrdinalIgnoreCase);
        }

        private static int GenerateOrUpdateAtlas(
            string sourceFolder,
            string atlasPath,
            Func<string, bool> pathPredicate,
            ref bool anyModified)
        {
            if (!AssetDatabase.IsValidFolder(sourceFolder))
            {
                throw new DirectoryNotFoundException($"[SpriteAtlasV2Prebuild] Missing sprite folder: {sourceFolder}");
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { sourceFolder });
            var validPaths = new List<string>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string p = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (pathPredicate(p))
                {
                    validPaths.Add(p);
                }
            }
            validPaths.Sort(StringComparer.Ordinal);

            if (validPaths.Count == 0)
            {
                throw new InvalidOperationException(
                    $"[SpriteAtlasV2Prebuild] Found 0 valid sprite textures in '{sourceFolder}' for '{atlasPath}'.");
            }

            var packables = new UnityEngine.Object[validPaths.Count];
            for (int i = 0; i < validPaths.Count; i++)
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(validPaths[i]);
                if (tex == null)
                {
                    throw new InvalidOperationException($"[SpriteAtlasV2Prebuild] Failed to load Texture2D at '{validPaths[i]}'.");
                }
                packables[i] = tex;
            }

            if (IsAtlasAlreadyUpToDate(atlasPath, validPaths))
            {
                return packables.Length;
            }

            // Two-Step V2 Authoring Pattern: SpriteAtlasAsset -> Save -> Import -> SpriteAtlasImporter -> SaveAndReimport
            SpriteAtlasAsset atlasAsset;
            if (File.Exists(atlasPath))
            {
                atlasAsset = SpriteAtlasAsset.Load(atlasPath);
                if (atlasAsset == null)
                {
                    atlasAsset = new SpriteAtlasAsset();
                }
                else
                {
                    SpriteAtlas existingRuntime = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
                    if (existingRuntime != null)
                    {
                        UnityEngine.Object[] existingPackables = existingRuntime.GetPackables();
                        if (existingPackables != null && existingPackables.Length > 0)
                        {
                            atlasAsset.Remove(existingPackables);
                        }
                    }
                }
            }
            else
            {
                atlasAsset = new SpriteAtlasAsset();
                string dir = Path.GetDirectoryName(atlasPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
            }

            atlasAsset.Add(packables);
            SpriteAtlasAsset.Save(atlasAsset, atlasPath);
            AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceUpdate);

            ConfigureAtlasImporter(atlasPath);
            anyModified = true;
            return packables.Length;
        }

        private static bool IsAtlasAlreadyUpToDate(string atlasPath, List<string> desiredPaths)
        {
            if (!File.Exists(atlasPath)) return false;

            SpriteAtlasImporter importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
            if (importer == null) return false;

            if (!importer.includeInBuild) return false;
            var packing = importer.packingSettings;
            if (packing.enableTightPacking || packing.enableRotation || packing.padding < 4 || packing.enableAlphaDilation)
            {
                return false;
            }
            var tex = importer.textureSettings;
            if (tex.filterMode != FilterMode.Point || tex.generateMipMaps || !tex.sRGB || tex.anisoLevel != 0)
            {
                return false;
            }

            var defaultPlatform = importer.GetPlatformSettings("DefaultTexturePlatform");
            if (defaultPlatform.maxTextureSize < 4096 || defaultPlatform.textureCompression != TextureImporterCompression.Uncompressed)
            {
                return false;
            }

            SpriteAtlas runtimeAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (runtimeAtlas == null) return false;
            UnityEngine.Object[] currentPackables = runtimeAtlas.GetPackables();
            if (currentPackables == null || currentPackables.Length != desiredPaths.Count) return false;

            var existingPaths = new List<string>(currentPackables.Length);
            for (int i = 0; i < currentPackables.Length; i++)
            {
                if (currentPackables[i] == null) return false;
                existingPaths.Add(AssetDatabase.GetAssetPath(currentPackables[i]));
            }
            existingPaths.Sort(StringComparer.Ordinal);

            for (int i = 0; i < desiredPaths.Count; i++)
            {
                if (!string.Equals(existingPaths[i], desiredPaths[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static void ConfigureAtlasImporter(string atlasPath)
        {
            SpriteAtlasImporter importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"[SpriteAtlasV2Prebuild] Missing SpriteAtlasImporter at '{atlasPath}'.");
            }

            importer.includeInBuild = true;

            // Pixel-perfect seam-free packing settings (GDD Vol.4 §3.2)
            SpriteAtlasPackingSettings packing = importer.packingSettings;
            packing.blockOffset = 1;
            packing.padding = 4;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.enableAlphaDilation = false;
            importer.packingSettings = packing;

            SpriteAtlasTextureSettings textureSettings = importer.textureSettings;
            textureSettings.readable = false;
            textureSettings.generateMipMaps = false;
            textureSettings.sRGB = true;
            textureSettings.filterMode = FilterMode.Point;
            textureSettings.anisoLevel = 0;
            importer.textureSettings = textureSettings;

            var defaultSettings = new TextureImporterPlatformSettings
            {
                name = "DefaultTexturePlatform",
                overridden = false,
                maxTextureSize = 4096,
                textureCompression = TextureImporterCompression.Uncompressed,
                format = TextureImporterFormat.RGBA32
            };
            importer.SetPlatformSettings(defaultSettings);

            var standaloneSettings = new TextureImporterPlatformSettings
            {
                name = "Standalone",
                overridden = true,
                maxTextureSize = 4096,
                textureCompression = TextureImporterCompression.Uncompressed,
                format = TextureImporterFormat.RGBA32
            };
            importer.SetPlatformSettings(standaloneSettings);

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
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
