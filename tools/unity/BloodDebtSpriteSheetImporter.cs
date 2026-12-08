// Blood Debt — Unity 6 URP 2D Sprite Atlas, Normal Map, AnimationClip & AnimatorController Importer
// Canonical source in tools/unity/BloodDebtSpriteSheetImporter.cs (synced to Assets/_Project/Scripts/Editor/).

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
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
        public static void MenuImportAllAtlases()
        {
            Debug.Log(ImportAllAtlases());
        }

        public static string ImportAllAtlases()
        {
            if (!AssetDatabase.IsValidFolder(DefaultSearchRoot))
            {
                throw new DirectoryNotFoundException($"[BloodDebtImporter] Folder not found: {DefaultSearchRoot}");
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            string absRoot = Path.GetFullPath(DefaultSearchRoot);
            string[] jsonFiles = Directory.GetFiles(absRoot, "*_atlas_pixel.json", SearchOption.AllDirectories);
            Array.Sort(jsonFiles, StringComparer.Ordinal);

            int importedEntities = 0;
            int totalSprites = 0;
            int totalClips = 0;

            foreach (string absJson in jsonFiles)
            {
                var (sprites, clips) = ImportSingleAtlas(absJson);
                importedEntities++;
                totalSprites += sprites;
                totalClips += clips;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"[BloodDebtImporter] Imported {importedEntities} entities, {totalSprites} sprites, {totalClips} clips + AnimatorControllers.";
        }

        public static (int spriteCount, int clipCount) ImportSingleAtlas(string absJsonPath)
        {
            string jsonText = File.ReadAllText(absJsonPath);
            AtlasMetadata meta = JsonUtility.FromJson<AtlasMetadata>(jsonText);
            if (meta == null || meta.rects == null || meta.rects.Length == 0)
            {
                throw new Exception($"[BloodDebtImporter] Invalid or empty atlas JSON: {absJsonPath}");
            }

            string pngPath = absJsonPath.Replace("_atlas_pixel.json", "_atlas_pixel.png");
            string normalPath = absJsonPath.Replace("_atlas_pixel.json", "_atlas_pixel_normal.png");

            string assetPng = ToUnityAssetPath(pngPath);
            string assetNormal = ToUnityAssetPath(normalPath);

            // 1. Configure companion normal map first (No compression, NormalMap, Point filter, maxTextureSize=8192)
            Texture2D normalTex = null;
            if (File.Exists(normalPath))
            {
                TextureImporter normImp = AssetImporter.GetAtPath(assetNormal) as TextureImporter;
                if (normImp == null)
                {
                    throw new Exception($"[BloodDebtImporter] Normal map TextureImporter missing: {assetNormal}");
                }
                normImp.textureType = TextureImporterType.NormalMap;
                normImp.filterMode = FilterMode.Point;
                normImp.mipmapEnabled = false;
                normImp.textureCompression = TextureImporterCompression.Uncompressed;
                normImp.npotScale = TextureImporterNPOTScale.None;
                normImp.maxTextureSize = 8192;
                EditorUtility.SetDirty(normImp);
                normImp.SaveAndReimport();
                normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetNormal);
            }

            // 2. Configure Albedo atlas TextureImporter
            TextureImporter imp = AssetImporter.GetAtPath(assetPng) as TextureImporter;
            if (imp == null)
            {
                throw new Exception($"[BloodDebtImporter] TextureImporter not found: {assetPng}");
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = meta.ppu > 0 ? meta.ppu : 64;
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

            // 3. Slice exact SpriteRects via ISpriteEditorDataProvider with mandatory capability check
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(imp);
            if (dataProvider == null)
            {
                throw new Exception($"[BloodDebtImporter] ISpriteEditorDataProvider unavailable for {assetPng}");
            }

            dataProvider.InitSpriteEditorDataProvider();

            var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
            if (editCapability == null)
            {
                throw new Exception($"[BloodDebtImporter] ISpriteFrameEditCapability unavailable for {assetPng}. Aborted.");
            }
            EditCapability cap = editCapability.GetEditCapability();
            if (!cap.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
                !cap.HasCapability(EEditCapability.EditSpriteName) ||
                !cap.HasCapability(EEditCapability.EditSpriteRect) ||
                !cap.HasCapability(EEditCapability.EditPivot))
            {
                throw new Exception($"[BloodDebtImporter] Required sprite edit capability missing on {assetPng}. Aborted.");
            }

            // Preserve existing GUIDs for idempotency
            SpriteRect[] existingRects = dataProvider.GetSpriteRects();
            var existingIdByName = new Dictionary<string, GUID>(StringComparer.Ordinal);
            if (existingRects != null)
            {
                foreach (SpriteRect ex in existingRects)
                {
                    if (!string.IsNullOrEmpty(ex.name) && !existingIdByName.ContainsKey(ex.name))
                    {
                        existingIdByName[ex.name] = ex.spriteID;
                    }
                }
            }

            var spriteRects = new List<SpriteRect>(meta.rects.Length);
            var pairs = new List<SpriteNameFileIdPair>(meta.rects.Length);
            foreach (SpriteRectMeta r in meta.rects)
            {
                GUID sid = existingIdByName.TryGetValue(r.name, out GUID prevId) ? prevId : GUID.Generate();
                var sr = new SpriteRect
                {
                    name = r.name,
                    spriteID = sid,
                    rect = new Rect(r.rect_unity[0], r.rect_unity[1], r.rect_unity[2], r.rect_unity[3]),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(r.pivot_norm[0], r.pivot_norm[1]),
                    border = Vector4.zero,
                };
                spriteRects.Add(sr);
                pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
            }

            dataProvider.SetSpriteRects(spriteRects.ToArray());
            var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null)
            {
                nameFileIdProvider.SetNameFileIdPairs(pairs);
            }
            dataProvider.Apply();
            imp.SaveAndReimport();

            // 4. Build lookup of sliced Sub-Asset Sprites
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPng);
            var spriteByName = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (UnityEngine.Object obj in subAssets)
            {
                if (obj is Sprite sp)
                {
                    spriteByName[sp.name] = sp;
                }
            }

            if (spriteByName.Count != meta.rects.Length)
            {
                throw new Exception($"[BloodDebtImporter] Expected {meta.rects.Length} sprites on {assetPng}, got {spriteByName.Count}");
            }

            // 5. Generate AnimationClips preserving non-uniform restored durations (ms)
            string animFolder = $"{DefaultAnimOutRoot}/{meta.entity_id}";
            EnsureFolderHierarchy(animFolder);

            var clipsByAction = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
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
                    else
                    {
                        throw new Exception($"[BloodDebtImporter] Missing sprite '{anim.sprites[i]}' for clip '{anim.clip_id}'");
                    }
                    float durSec = (i < anim.frame_durations_ms.Length ? anim.frame_durations_ms[i] : 100f) / 1000f;
                    tSec += Mathf.Max(0.016f, durSec);
                }

                if (keyframes.Count > 0 && anim.sprites.Length > 0 && spriteByName.TryGetValue(anim.sprites[anim.sprites.Length - 1], out Sprite lastSp))
                {
                    keyframes.Add(new ObjectReferenceKeyframe
                    {
                        time = Mathf.Max(tSec - 0.016f, keyframes[keyframes.Count - 1].time),
                        value = lastSp
                    });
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
                clipsByAction[anim.action] = clip;
            }

            // 6. Generate/Update AnimatorController
            BuildAnimatorController(meta.entity_id, animFolder, clipsByAction);

            return (spriteByName.Count, meta.animations.Length);
        }

        private static void BuildAnimatorController(string entityId, string animFolder, Dictionary<string, AnimationClip> clipsByAction)
        {
            string ctrlPath = $"{animFolder}/{entityId}_Controller.controller";
            if (File.Exists(ctrlPath))
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            var statesByAction = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            AnimatorState defaultState = null;

            int idx = 0;
            foreach (var kv in clipsByAction)
            {
                Vector3 pos = new Vector3(260 + (idx % 4) * 240, 40 + (idx / 4) * 70, 0);
                AnimatorState st = sm.AddState(kv.Value.name, pos);
                st.motion = kv.Value;
                statesByAction[kv.Key] = st;

                if (kv.Key == "idle" || (defaultState == null && kv.Key == "hover"))
                {
                    defaultState = st;
                }
                idx++;
            }

            if (defaultState == null && statesByAction.Count > 0)
            {
                foreach (var st in statesByAction.Values)
                {
                    defaultState = st;
                    break;
                }
            }
            if (defaultState != null)
            {
                sm.defaultState = defaultState;
            }

            // Add clean locomotion transitions when idle + (run | walk) exist
            if (statesByAction.TryGetValue("idle", out AnimatorState idleState))
            {
                AnimatorState moveState = null;
                if (!statesByAction.TryGetValue("run", out moveState))
                {
                    statesByAction.TryGetValue("walk", out moveState);
                }

                if (moveState != null)
                {
                    var toRun = idleState.AddTransition(moveState);
                    toRun.hasExitTime = false;
                    toRun.duration = 0f;
                    toRun.canTransitionToSelf = false;
                    toRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

                    var toIdle = moveState.AddTransition(idleState);
                    toIdle.hasExitTime = false;
                    toIdle.duration = 0f;
                    toIdle.canTransitionToSelf = false;
                    toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");
                }
            }

            EditorUtility.SetDirty(ctrl);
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
