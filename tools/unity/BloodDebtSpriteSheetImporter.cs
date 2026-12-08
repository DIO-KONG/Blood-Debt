// Blood Debt — Unity 6 URP 2D Sprite Atlas, Normal Map & AnimationClip Importer
// Drop into Assets/_Project/Scripts/Editor/ inside your Unity 6 project, copy or symlink
// design/spritesheets/<entity_id>/ into Assets/_Project/Art/Spritesheets/<entity_id>/,
// and run: Tools -> Blood Debt -> Import All Sprite Atlases (or -executeMethod).

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace BloodDebt.Editor
{
    public static class BloodDebtSpriteSheetImporter
    {
        private const string DefaultSearchRoot = "Assets/_Project/Art/Spritesheets";
        private const string DefaultAnimOutRoot = "Assets/_Project/Art/Animations";

        [Serializable]
        private class AtlasMetadata
        {
            public string entity_id;
            public int atlas_w;
            public int atlas_h;
            public int cell_w;
            public int cell_h;
            public int ppu;
            public float[] pivot_norm;
            public AnimationMeta[] animations;
            public SpriteRectMeta[] rects;
        }

        [Serializable]
        private class AnimationMeta
        {
            public string clip_id;
            public string action;
            public int row_index;
            public int frame_count;
            public bool is_loop;
            public float[] frame_durations_ms;
            public float total_duration_sec;
            public string[] sprites;
        }

        [Serializable]
        private class SpriteRectMeta
        {
            public string name;
            public string clip_id;
            public string action;
            public int frame_index;
            public float duration_ms;
            public int[] rect_unity; // [x, y_bottom_up, w, h]
            public float[] pivot_norm;
        }

        [MenuItem("Blood Debt/Sprites/Import All Sprite Atlases")]
        public static void ImportAllAtlases()
        {
            if (!AssetDatabase.IsValidFolder(DefaultSearchRoot))
            {
                Debug.LogWarning($"[BloodDebtImporter] Folder not found: {DefaultSearchRoot}");
                return;
            }

            string absRoot = Path.GetFullPath(DefaultSearchRoot);
            string[] jsonFiles = Directory.GetFiles(absRoot, "*_atlas_pixel.json", SearchOption.AllDirectories);
            int importedCount = 0;

            foreach (string absJson in jsonFiles)
            {
                ImportSingleAtlas(absJson);
                importedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BloodDebtImporter] Completed import for {importedCount} entity atlases.");
        }

        public static void ImportSingleAtlas(string absJsonPath)
        {
            string jsonText = File.ReadAllText(absJsonPath);
            AtlasMetadata meta = JsonUtility.FromJson<AtlasMetadata>(jsonText);
            if (meta == null || meta.rects == null || meta.rects.Length == 0)
            {
                Debug.LogError($"[BloodDebtImporter] Invalid or empty atlas JSON: {absJsonPath}");
                return;
            }

            string pngPath = absJsonPath.Replace("_atlas_pixel.json", "_atlas_pixel.png");
            string normalPath = absJsonPath.Replace("_atlas_pixel.json", "_atlas_pixel_normal.png");

            string assetPng = ToUnityAssetPath(pngPath);
            string assetNormal = ToUnityAssetPath(normalPath);

            // 1. Configure companion normal map first (No compression, Linear/Normal, Point filter)
            Texture2D normalTex = null;
            if (File.Exists(normalPath))
            {
                TextureImporter normImp = AssetImporter.GetAtPath(assetNormal) as TextureImporter;
                if (normImp != null)
                {
                    normImp.textureType = TextureImporterType.NormalMap;
                    normImp.filterMode = FilterMode.Point;
                    normImp.mipmapEnabled = false;
                    normImp.textureCompression = TextureImporterCompression.Uncompressed;
                    normImp.npotScale = TextureImporterNPOTScale.None;
                    normImp.maxTextureSize = 8192;
                    normImp.SaveAndReimport();
                    normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetNormal);
                }
            }

            // 2. Configure Albedo atlas TextureImporter
            TextureImporter imp = AssetImporter.GetAtPath(assetPng) as TextureImporter;
            if (imp == null)
            {
                Debug.LogError($"[BloodDebtImporter] TextureImporter not found: {assetPng}");
                return;
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = meta.ppu > 0 ? meta.ppu : 32;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 8192;

            if (normalTex != null)
            {
                imp.secondarySpriteTextures = new[]
                {
                    new SecondarySpriteTexture { name = "_NormalMap", texture = normalTex }
                };
            }
            EditorUtility.SetDirty(imp);
            imp.SaveAndReimport();

            // 3. Slice exact SpriteRects via ISpriteEditorDataProvider
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(imp);
            if (dataProvider == null)
            {
                Debug.LogError($"[BloodDebtImporter] ISpriteEditorDataProvider unavailable for {assetPng}");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();
            var spriteRects = new List<SpriteRect>(meta.rects.Length);
            foreach (SpriteRectMeta r in meta.rects)
            {
                var sr = new SpriteRect
                {
                    name = r.name,
                    spriteID = GUID.Generate(),
                    rect = new Rect(r.rect_unity[0], r.rect_unity[1], r.rect_unity[2], r.rect_unity[3]),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(r.pivot_norm[0], r.pivot_norm[1]),
                    border = Vector4.zero,
                };
                spriteRects.Add(sr);
            }

            dataProvider.SetSpriteRects(spriteRects.ToArray());
            dataProvider.Apply();
            AssetDatabase.ImportAsset(assetPng, ImportAssetOptions.ForceUpdate);

            // 4. Build lookup of sliced Sub-Asset Sprites
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPng);
            var spriteByName = new Dictionary<string, Sprite>();
            foreach (UnityEngine.Object obj in subAssets)
            {
                if (obj is Sprite sp)
                {
                    spriteByName[sp.name] = sp;
                }
            }

            // 5. Generate AnimationClips preserving non-uniform restored durations (ms)
            string animFolder = $"{DefaultAnimOutRoot}/{meta.entity_id}";
            EnsureFolderHierarchy(animFolder);

            foreach (AnimationMeta anim in meta.animations)
            {
                string clipAssetPath = $"{animFolder}/{anim.clip_id}.anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipAssetPath);
                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, clipAssetPath);
                }

                clip.frameRate = 60f;
                var keyframes = new List<ObjectReferenceKeyframe>(anim.frame_count + 1);
                float tSec = 0f;

                for (int i = 0; i < anim.sprites.Length; i++)
                {
                    if (spriteByName.TryGetValue(anim.sprites[i], out Sprite sp))
                    {
                        keyframes.Add(new ObjectReferenceKeyframe { time = tSec, value = sp });
                    }
                    float durSec = (i < anim.frame_durations_ms.Length ? anim.frame_durations_ms[i] : 100f) / 1000f;
                    tSec += Mathf.Max(0.016f, durSec);
                }

                // Extend last keyframe hold cleanly using repeat or final boundary
                if (keyframes.Count > 0 && anim.sprites.Length > 0 && spriteByName.TryGetValue(anim.sprites[anim.sprites.Length - 1], out Sprite lastSp))
                {
                    keyframes.Add(new ObjectReferenceKeyframe { time = Mathf.Max(tSec - 0.016f, keyframes[keyframes.Count - 1].time), value = lastSp });
                }

                EditorCurveBinding binding = new EditorCurveBinding
                {
                    type = typeof(SpriteRenderer),
                    path = "",
                    propertyName = "m_Sprite"
                };
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes.ToArray());

                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = anim.is_loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                EditorUtility.SetDirty(clip);
            }
        }

        private static string ToUnityAssetPath(string absPath)
        {
            string norm = absPath.Replace('\\', '/');
            int idx = norm.IndexOf("/Assets/", StringComparison.Ordinal);
            return idx >= 0 ? norm.Substring(idx + 1) : norm;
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
