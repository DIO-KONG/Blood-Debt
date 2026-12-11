using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using BloodDebt.Core;
using BloodDebt.Gameplay.Animation;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using BloodDebt.Presentation;
using BloodDebt.UI;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BloodDebt.Editor
{
    public static class BloodDebtM4Setup
    {
        private const string VfxArtDir = "Assets/_Project/Art/VFX";
        private const string VfxManifestPath = VfxArtDir + "/vfx_manifest.json";
        private const string UiArtDir = "Assets/_Project/Art/UI";
        private const string UiManifestPath = UiArtDir + "/ui_manifest.json";
        private const string ShadersDir = "Assets/_Project/Art/Shaders";
        private const string AudioDir = "Assets/_Project/Audio";
        private const string ConfigsDir = "Assets/_Project/Configs";
        private const string AudioConfigDir = ConfigsDir + "/Audio";
        private const string LocConfigDir = ConfigsDir + "/Localization";
        private const string RelicsConfigDir = ConfigsDir + "/Relics";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string VfxPrefabDir = PrefabsDir + "/VFX";
        private const string PlayerPrefabDir = PrefabsDir + "/Player";
        private const string EnemiesPrefabDir = PrefabsDir + "/Enemies";
        private const string InteractablesDir = PrefabsDir + "/Interactables";
        private const string ScenesDir = "Assets/_Project/Scenes";

        public const string CjkFontAssetPath = UiArtDir + "/BloodDebt_CJK_SDF.asset";
        public const string AudioBankAssetPath = AudioConfigDir + "/AudioBank.asset";
        public const string LocalizationTableAssetPath = LocConfigDir + "/LocalizationTable.asset";

        private class UiSpriteKit
        {
            public Sprite Panel;
            public Sprite Card;
            public Sprite BtnDark;
            public Sprite BtnCrimson;
            public Sprite BarFrame;
            public Sprite BarFill;
            public Sprite BulletPip;
            public Sprite CoinEmblem;
            public Sprite Divider;
        }

        [MenuItem("Blood Debt/Setup/Build M4 Polish")]
        public static void MenuBuildAll()
        {
            Debug.Log(BuildAll());
        }

        public static string BuildAll()
        {
            EnsureFolder(UiArtDir);
            EnsureFolder(ShadersDir);
            EnsureFolder(AudioConfigDir);
            EnsureFolder(LocConfigDir);
            EnsureFolder(VfxPrefabDir);

            // 1. Refresh & Import generated procedural VFX, Gothic UI Kit + CC0 Audio clips + App Icon
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Dictionary<string, Sprite[]> vfxSprites = ImportAllVfxSheets();
            UiSpriteKit uiKit = ImportAllUiSprites();
            ConfigureAppIcon();
            ConfigureAllAudioClips();

            // 2. Materials & Dark Gothic Horror VolumeProfile
            Material actorLitMat = CreateOrUpdateMaterial(
                BloodDebtProjectSetup.ActorLitMatPath,
                "BloodDebt/2D/Sprite-Lit-Actor",
                m => m.SetColor("_OutlineColor", new Color(0.95f, 0.10f, 0.18f, 1f)));
            Texture2D weatherTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{VfxArtDir}/vfx_weather_particles.png");
            Material weatherMat = CreateOrUpdateMaterial(
                BloodDebtProjectSetup.WeatherParticleMatPath,
                "BloodDebt/2D/Particle-Unlit",
                m =>
                {
                    if (weatherTex != null) m.SetTexture("_MainTex", weatherTex);
                    m.SetColor("_Color", Color.white);
                });
            Material unlitMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteUnlitMatPath);
            Material litMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.SpriteLitMatPath);

            EnsureM4VolumeProfile(BloodDebtProjectSetup.DefaultVolumeProfilePath);

            // 3. Bilingual LocalizationTableSO + 6 RelicConfigs + M9 Codex Art & Cutscenes (so all M6-M9 texts bake into CJK SDF!)
            Dictionary<string, Sprite> codexArt = BloodDebtM9Setup.ImportCodexConceptArt();
            CutsceneScriptSO[] cutscenes = BloodDebtM9Setup.BuildCutsceneScriptAssets(codexArt);
            BloodDebtM7Setup.BuildAndWireSixRelicConfigs(RelicsConfigDir, $"{PlayerPrefabDir}/PlayerRoot.prefab");
            LocalizationTableSO locTable = BuildLocalizationTable();
            UpdateRelicEnglishTextsAndLore();

            // 4. Static Subset CJK TMP_FontAsset (4096x4096 SDFAA, 0 missing glyphs, 0 built-in Fallback dirtied)
            TMP_FontAsset cjkFont = BuildStaticCjkFontAsset(locTable);

            // 5. AudioBankSO + Pooled VFX Prefabs + Contact Shadows & Custom Shader Assignment
            AudioBankSO audioBank = BuildAudioBank();
            PixelVfxInstance pixelVfxPrefab = BuildPixelVfxPrefab(unlitMat);
            AfterimageGhost ghostPrefab = BuildAfterimageGhostPrefab(unlitMat);
            UpgradeBloodwaveProjectilePrefab(vfxSprites["vfx_bloodwave_crescent"]);

            Sprite contactShadowSp = vfxSprites["vfx_contact_shadow"][0];
            UpgradeActorsAndInteractables(actorLitMat, contactShadowSp);

            // 6. Upgrade Boot, MainMenu & Gameplay_Run
            UpgradeBootScene(locTable);
            UpgradeMainMenuScene(locTable, cjkFont, audioBank, uiKit, cutscenes, codexArt);
            UpgradeGameplayRunScene(locTable, cjkFont, audioBank, pixelVfxPrefab, ghostPrefab, weatherMat, litMat, vfxSprites, uiKit, cutscenes);

            // 7. Generate & pack all 6 Built-in SpriteAtlas V2 atlases (anti-seam pixel settings)
            string atlasSummary = SpriteAtlasV2Prebuild.GenerateAndPackAllAtlases(EditorUserBuildSettings.activeBuildTarget, packForPreview: true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene($"{ScenesDir}/Gameplay_Run.unity", OpenSceneMode.Single);

            return $"M4+M5 Built | VFX={vfxSprites.Count} UI=9 Audio=19 LocKeys={locTable.entries.Length} Font={cjkFont.name} | {atlasSummary}";
        }

        private static UiSpriteKit ImportAllUiSprites()
        {
            if (!File.Exists(UiManifestPath))
            {
                throw new Exception($"Missing UI manifest at {UiManifestPath}. Run tools/build_ui_art.py first.");
            }

            JObject manifest = JObject.Parse(File.ReadAllText(UiManifestPath));
            JArray assets = (JArray)manifest["assets"];
            var byName = new Dictionary<string, Sprite>(StringComparer.Ordinal);

            foreach (JObject entry in assets)
            {
                string file = (string)entry["file"];
                string spName = (string)entry["name"];
                JArray bArr = (JArray)entry["border"];
                Vector4 border = new Vector4((float)bArr[0], (float)bArr[1], (float)bArr[2], (float)bArr[3]);
                string path = $"{UiArtDir}/{file}";
                byName[spName] = ImportSingleUiSprite(path, spName, border);
            }

            return new UiSpriteKit
            {
                Panel = byName["ui_gothic_panel_9s"],
                Card = byName["ui_gothic_card_9s"],
                BtnDark = byName["ui_gothic_btn_9s"],
                BtnCrimson = byName["ui_gothic_btn_crimson_9s"],
                BarFrame = byName["ui_bar_frame_9s"],
                BarFill = byName["ui_bar_fill"],
                BulletPip = byName["ui_silver_bullet_pip"],
                CoinEmblem = byName["ui_emblem_coin"],
                Divider = byName["ui_divider_ornament"]
            };
        }

        private static Sprite ImportSingleUiSprite(string assetPath, string spriteName, Vector4 border)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                throw new Exception($"Missing UI TextureImporter at {assetPath}");
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = BloodDebtConstants.PixelsPerUnit;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.alphaIsTransparency = true;
            imp.spriteBorder = border;

            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            settings.spriteBorder = border;
            imp.SetTextureSettings(settings);

            EditorUtility.SetDirty(imp);
            imp.SaveAndReimport();

            // Also ensure SpriteDataProvider reflects exact border in SpriteMetaData
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(imp);
            if (dataProvider != null)
            {
                dataProvider.InitSpriteEditorDataProvider();
                var rects = dataProvider.GetSpriteRects();
                if (rects != null && rects.Length > 0)
                {
                    rects[0].name = spriteName;
                    rects[0].border = border;
                    rects[0].alignment = SpriteAlignment.Center;
                    rects[0].pivot = new Vector2(0.5f, 0.5f);
                    dataProvider.SetSpriteRects(rects);
                    dataProvider.Apply();
                    imp.SaveAndReimport();
                }
            }

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp == null)
            {
                throw new Exception($"Failed to load UI Sprite at {assetPath}");
            }
            return sp;
        }

        private static Dictionary<string, Sprite[]> ImportAllVfxSheets()
        {
            if (!File.Exists(VfxManifestPath))
            {
                throw new Exception($"Missing VFX manifest at {VfxManifestPath}. Run tools/build_vfx.py first.");
            }

            JObject manifest = JObject.Parse(File.ReadAllText(VfxManifestPath));
            JArray assets = (JArray)manifest["assets"];
            var result = new Dictionary<string, Sprite[]>(StringComparer.Ordinal);

            foreach (JObject entry in assets)
            {
                string file = (string)entry["file"];
                string prefix = (string)entry["prefix"];
                int cols = (int)entry["cols"];
                int rows = (int)entry["rows"];
                int cw = (int)entry["cell_w"];
                int ch = (int)entry["cell_h"];
                JArray pivArr = (JArray)entry["pivot"];
                var pivot = new Vector2((float)pivArr[0], (float)pivArr[1]);

                string path = $"{VfxArtDir}/{file}";
                Sprite[] sprites = ImportVfxGridSheet(path, cols, rows, cw, ch, prefix, pivot);
                result[prefix] = sprites;
            }
            return result;
        }

        private static Sprite[] ImportVfxGridSheet(string assetPath, int cols, int rows, int cellW, int cellH, string prefix, Vector2 pivot)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                throw new Exception($"Missing VFX TextureImporter at {assetPath}");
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
            EditorUtility.SetDirty(imp);
            imp.SaveAndReimport();

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(imp);
            if (dataProvider == null)
            {
                throw new Exception($"ISpriteEditorDataProvider unavailable for {assetPath}");
            }
            dataProvider.InitSpriteEditorDataProvider();

            var existing = dataProvider.GetSpriteRects();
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
                    string spName = $"{prefix}_{idx:00}";
                    GUID spId = existingIds.TryGetValue(spName, out GUID prev) ? prev : GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = spName,
                        spriteID = spId,
                        rect = new Rect(c * cellW, unityY, cellW, cellH),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        border = Vector4.zero
                    });
                    pairs.Add(new SpriteNameFileIdPair(spName, spId));
                    orderedNames.Add(spName);
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            var nameFileProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileProvider != null)
            {
                nameFileProvider.SetNameFileIdPairs(pairs);
            }
            dataProvider.Apply();
            imp.SaveAndReimport();

            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var byName = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp) byName[sp.name] = sp;
            }
            var outArr = new Sprite[orderedNames.Count];
            for (int i = 0; i < orderedNames.Count; i++)
            {
                if (!byName.TryGetValue(orderedNames[i], out outArr[i]))
                {
                    throw new Exception($"Sliced VFX sprite '{orderedNames[i]}' missing in {assetPath}");
                }
            }
            return outArr;
        }

        private static void ConfigureAllAudioClips()
        {
            string[] bgmGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { $"{AudioDir}/BGM" });
            foreach (string g in bgmGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                imp.forceToMono = false;
                imp.loadInBackground = false;
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.78f;
                imp.defaultSampleSettings = s;
                EditorUtility.SetDirty(imp);
                imp.SaveAndReimport();
            }

            string[] sfxGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { $"{AudioDir}/SFX" });
            foreach (string g in sfxGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                imp.forceToMono = true;
                imp.loadInBackground = false;
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                bool isOgg = path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase);
                s.compressionFormat = isOgg ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                if (isOgg) s.quality = 0.85f;
                imp.defaultSampleSettings = s;
                EditorUtility.SetDirty(imp);
                imp.SaveAndReimport();
            }
        }

        private static Material CreateOrUpdateMaterial(string assetPath, string shaderName, Action<Material> configure)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null || !shader.isSupported)
            {
                throw new Exception($"Shader '{shaderName}' not found or not supported.");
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
            configure?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureM4VolumeProfile(string assetPath)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(assetPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, assetPath);
            }

            void EnsureComp<T>(Action<T> init) where T : VolumeComponent
            {
                if (!profile.TryGet<T>(out var comp))
                {
                    comp = profile.Add<T>(true);
                }
                init(comp);
                comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                if (!AssetDatabase.Contains(comp))
                {
                    AssetDatabase.AddObjectToAsset(comp, profile);
                }
                EditorUtility.SetDirty(comp);
            }

            EnsureComp<Tonemapping>(t =>
            {
                t.mode.overrideState = true;
                t.mode.value = TonemappingMode.ACES;
            });
            EnsureComp<Bloom>(b =>
            {
                b.threshold.overrideState = true; b.threshold.value = 1.04f;
                b.intensity.overrideState = true; b.intensity.value = 0.25f;
                b.scatter.overrideState = true; b.scatter.value = 0.58f;
                b.tint.overrideState = true; b.tint.value = new Color(1.0f, 0.82f, 0.78f, 1f);
            });
            EnsureComp<Vignette>(v =>
            {
                v.intensity.overrideState = true; v.intensity.value = 0.38f;
                v.smoothness.overrideState = true; v.smoothness.value = 0.44f;
                v.color.overrideState = true; v.color.value = new Color(0.02f, 0.01f, 0.03f, 1f);
            });
            EnsureComp<ColorAdjustments>(c =>
            {
                c.postExposure.overrideState = true; c.postExposure.value = 0.02f;
                c.contrast.overrideState = true; c.contrast.value = 17f;
                c.saturation.overrideState = true; c.saturation.value = -25f;
                c.colorFilter.overrideState = true; c.colorFilter.value = new Color(0.94f, 0.96f, 1.0f, 1f);
            });
            EnsureComp<FilmGrain>(g =>
            {
                g.type.overrideState = true; g.type.value = FilmGrainLookup.Medium3;
                g.intensity.overrideState = true; g.intensity.value = 0.30f;
                g.response.overrideState = true; g.response.value = 0.80f;
            });
            EnsureComp<SplitToning>(st =>
            {
                st.shadows.overrideState = true; st.shadows.value = new Color(0.34f, 0.40f, 0.52f, 1f);
                st.highlights.overrideState = true; st.highlights.value = new Color(0.62f, 0.50f, 0.44f, 1f);
                st.balance.overrideState = true; st.balance.value = -18f;
            });
            EnsureComp<LiftGammaGain>(lgg =>
            {
                lgg.lift.overrideState = true; lgg.lift.value = new Vector4(0.97f, 0.98f, 1.02f, 0.004f);
                lgg.gamma.overrideState = true; lgg.gamma.value = new Vector4(1.00f, 0.99f, 1.01f, 0.010f);
                lgg.gain.overrideState = true; lgg.gain.value = new Vector4(1.04f, 1.00f, 0.96f, 0.03f);
            });
            EnsureComp<ChromaticAberration>(ca =>
            {
                ca.intensity.overrideState = true; ca.intensity.value = 0.035f;
            });

            EditorUtility.SetDirty(profile);
        }

        private static LocalizationTableSO BuildLocalizationTable()
        {
            var list = new List<LocalizationEntry>
            {
                // GDD Vol.1 §7.1 Intro & Stage Entry Monologues
                E("INTRO_01", BarkSpeaker.Mordecai,
                    "「所有人，都得死。」",
                    "\"Every last one of them dies tonight.\""),
                E("INTRO_02", BarkSpeaker.Viego,
                    "「多美妙的恨意……带我走进那座回廊吧，猎人，我的王后<b>伊苏尔德</b>还等在血泊里。」",
                    "\"What exquisite hatred... Carry me into those halls, hunter. My queen, <b>Isolde</b>, still waits in the blood.\""),
                E("STAGE_T03_ENTER", BarkSpeaker.Mordecai,
                    "「古王被圣银钉死在这里。放血醒王，讨第一笔账。」",
                    "\"The old king lay nailed beneath these vaults. Spill blood, awaken the pact.\""),
                E("STAGE_T02_ENTER", BarkSpeaker.Viego,
                    "「真怀念这座钟楼要塞……康拉德与大主教的血账，就在伊苏尔德倒下的地方算清。」",
                    "\"How I remember this belfry fortress... Konrad and Valerius pay right where Isolde fell.\""),
                E("STAGE_T01_ENTER", BarkSpeaker.Mordecai,
                    "「外城铁闸就在眼前。当年锁门见死不救的血账，先从这里讨起。」",
                    "\"The outer iron portcullis stands ahead. First we collect on the gate they barred.\""),

                // GDD Vol.1 §7.2 Micro-Barks (12s cooldown)
                E("BARK_DEBT_READY_01", BarkSpeaker.Viego,
                    "「哦……多浓稠、多滚烫的血气。我的指尖已经在发抖了。」",
                    "\"Oh... how thick and warm the slaughter smells. My fingers are trembling.\""),
                E("BARK_DEBT_READY_02", BarkSpeaker.Viego,
                    "「摔碎那盏碍眼的破灯吧，莫德凯——我快听见<b>伊苏尔德</b>的声音了。」",
                    "\"Shatter that wretched lantern, Mordecai—I can almost hear <b>Isolde</b> calling.\""),
                E("BARK_WEAK_FORM_01", BarkSpeaker.Viego,
                    "「干瘪得像教会地窖里的陈年死水……你就拿这点残渣打发卡斯坦因？」",
                    "\"Dry as stagnant cellar water... You dare feed scraps like this to a von Carstein?\""),
                E("BARK_WEAK_FORM_02", BarkSpeaker.Viego,
                    "「连润湿喉咙都不够，真是寒酸的款待啊，凡人。」",
                    "\"Not even enough to wet my throat. A pathetic offering, mortal.\""),
                E("BARK_SHATTER_HIGH_M", BarkSpeaker.Mordecai,
                    "「出来。把他们撕碎。」",
                    "\"Come out. Tear them apart.\""),
                E("BARK_SHATTER_HIGH_V", BarkSpeaker.Viego,
                    "「呵，这才像话……把这具皮囊借我跳完这支舞吧！」",
                    "\"Ha, now you speak sense... Lend me this flesh to finish the dance!\""),
                E("BARK_CHEST_SMASH_01", BarkSpeaker.Viego,
                    "「凡人总爱抱着这些发霉的铁片当宝贝。」",
                    "\"Mortals and their moldering iron trinkets. Worthless.\""),
                E("BARK_CHEST_SMASH_02", BarkSpeaker.Viego,
                    "「滚开——凡是挡路的，全都该碎成木渣！」",
                    "\"Out of my way—all obstacles crumble to splinters!\""),
                E("BARK_DOOR_SLOWMO", BarkSpeaker.Viego,
                    "「多悦耳的木裂声……连时间都在为冯·卡斯坦因驻足。」",
                    "\"What a sweet crack of timber... Even time bows before a von Carstein.\""),
                E("BARK_LAST_STAND", BarkSpeaker.Viego,
                    "「你就打算这么窝囊地烂在泥地里？给我起来杀光他们！」",
                    "\"Dying like a dog in the mud? Get up and slaughter them all!\""),
                E("BARK_ALTAR_RECLAIM", BarkSpeaker.Mordecai,
                    "「到此为止，退回暗处去。」",
                    "\"Enough. Back into the dark.\""),

                // GDD Vol.1 §7.3 Altar Notes & Locked Narrative Footnotes
                E("ALTAR_NOTE_01", BarkSpeaker.Mordecai,
                    "“铁闸落下那夜，瓦莱里乌斯·博尔吉亚锁死城门，门外的哭喊比暴雨还响。”",
                    "\"The night Valerius Borgia locked the portcullis, the screams outside drowned out the storm.\""),
                E("ALTAR_NOTE_02", BarkSpeaker.Viego,
                    "“我快忘了她的眉眼，却永远记得伊苏尔德·冯·卡斯坦因流干血时的温度。”",
                    "\"Her face fades from memory, yet I still feel Isolde von Carstein's cooling blood.\""),
                E("ALTAR_NOTE_03", BarkSpeaker.Mirror,
                    "“康拉德·冯·德拉肯与博尔吉亚用背叛换来王座——我们天生就是讨债的疯子。”",
                    "\"Konrad von Draken and Borgia bought a throne with betrayal—we are cut from the same madness.\""),
                E("RELIC_LORE_OVERLOAD", BarkSpeaker.Viego,
                    "<i>“当圣银火灯炸碎，瓦莱里乌斯·博尔吉亚的虚伪祷文也一并烧成灰烬。”</i>",
                    "<i>\"When the sacred lantern shatters, Valerius Borgia's hollow prayers turn to ash.\"</i>"),
                E("RELIC_LORE_SILVER", BarkSpeaker.Mordecai,
                    "<i>“每颗穿甲银弹都刻着康拉德·冯·德拉肯的叛名——绝不偏靶。”</i>",
                    "<i>\"Every silver slug bears Konrad von Draken's traitor name—none miss their mark.\"</i>"),
                E("RELIC_LORE_BLOODWAVE", BarkSpeaker.Viego,
                    "<i>“沸腾血潮里，伊苏尔德·冯·卡斯坦因的手仍朝我伸出。”</i>",
                    "<i>\"Within the boiling crimson tide, Isolde von Carstein still reaches for my hand.\"</i>"),
                E("UI_PROMPT_SHATTER_HINT", BarkSpeaker.None,
                    "「圣油提灯封印未解——按【F】摔碎提灯，再以【左Shift / L】血影破门」",
                    "\"Lantern seal intact — Press [F] to shatter & [Shift / L] to breach\""),
                E("UI_ALTAR_TITLE", BarkSpeaker.None,
                    "「圣油重燃 · 抉择残响」",
                    "\"Sacred Oil Relit · Choose Your Echo\""),
                E("UI_ALTAR_FORGE_TITLE", BarkSpeaker.None,
                    "「圣油祭坛 · 金币锻造强化」",
                    "\"Sacred Oil Altar · Gold Relic Forge\""),
                E("UI_INTRO_SKIP", BarkSpeaker.None,
                    "任意操作或点击【跳过演出】",
                    "Move / Attack or Click [Skip]"),

                // Speaker Tags
                E("SPEAKER_MORDECAI", BarkSpeaker.Mordecai, "莫德凯", "MORDECAI"),
                E("SPEAKER_VIEGO", BarkSpeaker.Viego, "佛耶戈", "VIEGO"),
                E("SPEAKER_MIRROR", BarkSpeaker.Mirror, "双魂共鸣", "DUAL ECHO"),

                // MainMenu (100% Pure Chinese / Pure English)
                E("MENU_TITLE", BarkSpeaker.None, "血   债", "BLOOD DEBT"),
                E("MENU_SUBTITLE", BarkSpeaker.None, "—— 卡斯坦因血夜讨债录 ——", "— VENGEANCE OF HOUSE VON CARSTEIN —"),
                E("MENU_MODE_FULL", BarkSpeaker.None, "完整三幕征途（地窖 → 外城 → 要塞）", "Full Three-Act Pilgrimage (Crypt → Outer Wall → Fortress)"),
                E("MENU_MODE_SHOWCASE", BarkSpeaker.None, "单幕试炼模式", "Single-Act Trial Mode"),
                E("MENU_THEME_01", BarkSpeaker.None, "第一幕 · 炼金地窖", "Act I · Alchemical Crypt"),
                E("MENU_THEME_02", BarkSpeaker.None, "第二幕 · 雨夜外城", "Act II · Rain-Swept Outer Wall"),
                E("MENU_THEME_03", BarkSpeaker.None, "第三幕 · 血染要塞", "Act III · Crimson Fortress"),
                E("MENU_SEED_LABEL", BarkSpeaker.None, "命定火印：", "Fate Seed:"),
                E("MENU_SEED_PLACEHOLDER", BarkSpeaker.None, "输入数字火印…", "Enter numeric seed..."),
                E("MENU_RANDOM_SEED", BarkSpeaker.None, "重铸", "Roll"),
                E("MENU_START_GAME", BarkSpeaker.None, "踏入血夜 · 开启征途", "Enter the Blood Night"),
                E("MENU_QUIT_GAME", BarkSpeaker.None, "暂离尘世", "Quit"),
                E("MENU_LANG_BTN", BarkSpeaker.None, "界面语言：简体中文", "Language: English"),
                E("MENU_SUMMARY_FULL", BarkSpeaker.None, "当前征途：完整三幕（炼金地窖 → 雨夜外城 → 血染要塞）  ｜  火印：{0}", "Pilgrimage: Full Three-Act Run (Crypt → Outer Wall → Fortress)  |  Seed: {0}"),
                E("MENU_SUMMARY_SHOWCASE", BarkSpeaker.None, "当前征途：单幕试炼（{0}）  ｜  火印：{1}", "Pilgrimage: Single-Act Trial ({0})  |  Seed: {1}"),

                // HUD (100% Pure Chinese / Pure English)
                E("HUD_LANG_BTN", BarkSpeaker.None, "切换英文", "中文界面"),
                E("HUD_ACT_01", BarkSpeaker.None, "雨夜外城", "Outer Wall"),
                E("HUD_ACT_02", BarkSpeaker.None, "血染要塞", "Blood Fortress"),
                E("HUD_ACT_03", BarkSpeaker.None, "炼金地窖", "Alchemical Crypt"),
                E("HUD_STAGE_SEED_FMT", BarkSpeaker.None, "第 {0}/{1} 幕 · {2}  ｜  火印 {3}", "Act {0}/{1} · {2}  |  Seed {3}"),
                E("HUD_FORM_MORDECAI", BarkSpeaker.None, "莫德凯 · 持灯压制", "MORDECAI · Lantern Seal"),
                E("HUD_FORM_VIEGO_AWAKENED", BarkSpeaker.None, "佛耶戈 · 狂暴苏醒（{0}层）", "VIEGO · Awakened ({0})"),
                E("HUD_FORM_VIEGO_WEAK", BarkSpeaker.None, "佛耶戈 · 残魂羸弱（{0}层）", "VIEGO · Weakened ({0})"),
                E("HUD_SHIELD_SUFFIX", BarkSpeaker.None, "（+{0} 血盾）", " (+{0} Shield)"),
                E("HUD_HP_FROZEN", BarkSpeaker.None, " 【止血锁】", " [Stanched]"),
                E("HUD_HP_BLEED", BarkSpeaker.None, " 【失血中】", " [Bleeding]"),
                E("HUD_DEBT_AWAKENED", BarkSpeaker.None, "【已苏醒 · 可破盾】", "[AWAKENED · Pierce]"),
                E("HUD_DEBT_LOCKED", BarkSpeaker.None, "（满八层苏醒）", "(Awakens at 8)"),
                E("HUD_DEBT_FMT", BarkSpeaker.None, "血债 {0}/{1} {2}", "Blood Debt {0}/{1} {2}"),
                E("HUD_GOLD_FMT", BarkSpeaker.None, "金币：{0}", "Gold: {0}"),
                E("HUD_RELICS_NONE", BarkSpeaker.None, "圣物：无", "Relics: None"),
                E("HUD_RELICS_EMPTY", BarkSpeaker.None, "圣物：未解锁（搜寻秘匣或祭坛）", "Relics: None (Seek Chests or Altar)"),
                E("HUD_RELICS_PREFIX", BarkSpeaker.None, "圣物：", "Relics: "),
                E("HUD_RELICS_ITEM_FMT", BarkSpeaker.None, "{0}·{1}阶", "{0} Lv.{1}"),
                E("HUD_ALTAR_PULSE", BarkSpeaker.None, "圣油祭坛 {0}米 {1}", "SACRED ALTAR {0}m {1}"),
                E("HUD_VICTORY_TITLE", BarkSpeaker.None, "圣油重燃 · 征途凯旋", "Sacred Oil Relit · Victory"),
                E("HUD_DEFEAT_TITLE", BarkSpeaker.None, "血竭而亡 · 重陷长夜", "Bled Dry · Consumed by Night"),
                E("HUD_VICTORY_SUB", BarkSpeaker.None, "火印 {0} 净化完成！按【R】再战或点击下方按钮", "Seed {0} Cleared! Press [R] or choose below"),
                E("HUD_DEFEAT_SUB", BarkSpeaker.None, "火印 {0} 征途中断——按【R】立即重铸再战", "Seed {0} Fallen — Press [R] to Retry"),
                E("HUD_BTN_RESTART", BarkSpeaker.None, "再战一局【R】", "Play Again [R]"),
                E("HUD_BTN_MENU", BarkSpeaker.None, "返回主菜单", "Main Menu"),

                // Altar Draft & Forge
                E("ALTAR_VITALS_FMT", BarkSpeaker.None, "持有金币：{0}   ｜   当前血气：{1} / {2}", "Gold: {0}   |   Vitality: {1} / {2}"),
                E("ALTAR_TIER_LOCKED", BarkSpeaker.None, "未解锁", "Locked"),
                E("ALTAR_TIER_MAX", BarkSpeaker.None, "三阶【登峰】", "Lv.3 [MAX]"),
                E("ALTAR_TIER_STEP_FMT", BarkSpeaker.None, "{0}阶 → {1}阶", "Lv.{0} -> Lv.{1}"),
                E("ALTAR_COST_UNOWNED", BarkSpeaker.None, "未持有", "Unowned"),
                E("ALTAR_COST_MAXED", BarkSpeaker.None, "已登峰", "Maxed"),
                E("ALTAR_COST_FORGE", BarkSpeaker.None, "锻造升阶（{0} 金币）", "Forge ({0} Gold)"),
                E("ALTAR_HEAL_FULL", BarkSpeaker.None, "血气已盈满", "Vitality Full"),
                E("ALTAR_HEAL_BUY", BarkSpeaker.None, "圣油沐血 · 痊愈（{0} 金币）", "Anoint Wounds · Full Heal ({0} Gold)"),
                E("ALTAR_PROCEED_NEXT", BarkSpeaker.None, "踏入雾门 · 前往第 {0} 幕", "Enter Mist Gate · Act {0}"),
                E("ALTAR_PROCEED_FINAL", BarkSpeaker.None, "完成最终净化 · 血夜终结", "Complete Final Purge · Victory"),
                E("ALTAR_DRAFT_UNLOCK_FMT", BarkSpeaker.None, "【初阶赐福】{0}", "{0} [Unlock Lv.1]"),
                E("ALTAR_DRAFT_FREE_UP_FMT", BarkSpeaker.None, "【升阶赐福】{0}（升至{1}阶）", "{0} [Ascend -> Lv.{1}]"),
                E("ALTAR_DRAFT_GOLD_TITLE", BarkSpeaker.None, "圣油赏金【金币 +60】", "Sacred Bounty [+60 Gold]"),
                E("ALTAR_DRAFT_GOLD_DESC", BarkSpeaker.None, "立即获得 60 枚金币，可在随后的圣火锻造中强化主力圣物。", "Gain 60 Gold immediately to forge your equipped Relics."),

                // Runtime Prompts
                E("MODE_FULL_SHORT", BarkSpeaker.None, "完整三幕征途", "Full 3-Act Run"),
                E("MODE_SHOWCASE_SHORT", BarkSpeaker.None, "单幕试炼", "Trial Showcase"),
                E("ACT_01_NAME", BarkSpeaker.None, "第一幕 · 炼金地窖", "Act I · Alchemical Crypt"),
                E("PROMPT_RUN_START_FMT", BarkSpeaker.None, "{0} · {1}（火印 {2}）", "{0} · {1} (Seed {2})"),
                E("PROMPT_STAGE_ENTER", BarkSpeaker.None, "踏入雾门 · 进入 {0}（第 {1}/{2} 幕）", "Crossed Mist Gate · {0} ({1}/{2})"),
                E("PROMPT_VICTORY", BarkSpeaker.None, "圣油重燃 · 终结血债征途！按【R】开启新一轮征战", "Sacred Oil Relit · Blood Debt Settled! Press [R] to Restart"),
                E("PROMPT_DEFEAT", BarkSpeaker.None, "鲜血流尽或陨落——按【R】重新开始本局", "Exsanguinated — Press [R] to Retry"),
                E("PROMPT_NO_AMMO", BarkSpeaker.None, "银弹告罄！击杀教廷火铳手或开启猎人木匣可补充银弹", "Out of Silver Bullets! Kill Inquisitors or open Hunter Chests to replenish"),
                E("PROMPT_BULLET_REFUND", BarkSpeaker.None, "击杀教廷火铳手：缴获 1 枚银弹", "Inquisitor Slain: Salvaged +1 Silver Bullet"),
                E("PROMPT_PIERCE_REFUND", BarkSpeaker.None, "贯通银弹连穿 {0} 敌：血债激增 +3 层！", "Piercing Silver x{0}: +3 Bonus Blood Debt!"),
                E("PROMPT_LAST_STAND", BarkSpeaker.None, "【濒死强行接管】提灯炸裂！血债 +5 · 血气锁底两成！", "[LAST STAND] Lantern Shattered! +5 Blood Debt · 20% Vitality Floor!"),
                E("PROMPT_SHATTER_AWAKENED", BarkSpeaker.None, "提灯碎裂！{0} 层血债苏醒——全速破门撕碎防线！", "Lantern Shattered! {0} Blood Debt Awakened — Tear Through!"),
                E("PROMPT_SHATTER_WEAK", BarkSpeaker.None, "【过早破封警告】当前仅 {0} 层血债（未满八层），伤害骤降且急速失血！", "[WARNING] Only {0} Blood Debt (<8) — Weakened Claws & Rapid Bleed!"),
                E("PROMPT_GREED_RELIC", BarkSpeaker.None, "【贪婪秘匣】夺得初阶圣物【{0}】· 银弹已满装！", "[GREED VAULT] Claimed Relic [{0}] · Silver Bullets Refilled!"),
                E("PROMPT_GREED_GOLD", BarkSpeaker.None, "【贪婪秘匣】额外收获 {0} 枚金币（可用于圣坛锻造）！", "[GREED VAULT] Bonus +{0} Gold for Altar Forge!"),
                E("PROMPT_ALTAR_REKINDLE", BarkSpeaker.None, "圣油重燃！请在祭坛完成【圣火抉择与金币锻造】", "Sacred Oil Relit! Complete Echo Draft & Gold Forge"),
                E("PROMPT_DOOR_BREACHED", BarkSpeaker.None, "血影破门！猎杀缓流降临", "Blood-Dash Breach! Time Dilation Active"),
                E("PROMPT_CHEST_OPEN", BarkSpeaker.None, "按【E】开启猎人木匣（金币 / 恢复血气 / 补满银弹）", "[E] Open Hunter Chest (Gold / Restore Vitality / Refill Ammo)"),
                E("PROMPT_CHEST_SMASH_WARN", BarkSpeaker.None, "狂暴态无法精细开匣：碰触将直接撞碎！", "Frenzy form smashes chests on contact!"),
                E("PROMPT_CHEST_OPENED", BarkSpeaker.None, "开启猎人木匣：金币 +{0} · 血气恢复 · 银弹满装", "Chest Opened: +{0} Gold · Vitality Restored · Ammo Full"),
                E("PROMPT_CHEST_SMASHED", BarkSpeaker.None, "狂暴佛耶戈撞碎了未开启的猎人木匣！（颗粒无收）", "Frenzied Viego smashed the chest to splinters! (0 Loot)"),
                E("PROMPT_ALTAR_VIEGO", BarkSpeaker.None, "扑入圣油祭坛重燃提灯！", "Touch Sacred Altar to Relight Lantern!"),
                E("PROMPT_ALTAR_MORDECAI", BarkSpeaker.None, "按【E】重燃圣油祭坛（抉择残响与圣火锻造）", "[E] Relight Sacred Altar (Echo Draft & Sacred Forge)"),
                E("PROMPT_GOLD_NEEDED_UPGRADE", BarkSpeaker.None, "金币不足：锻造需 {0} 金币（当前 {1}）", "Insufficient Gold: need {0} (current {1})"),
                E("PROMPT_GOLD_NEEDED_HEAL", BarkSpeaker.None, "金币不足：沐血痊愈需 {0} 金币", "Insufficient Gold: need {0} for full heal"),
                E("PROMPT_PRIEST_BUFF", BarkSpeaker.None, "猩红血祭司吟唱献祭：周边敌军获得 35% 血盾与移速加成！", "Blood Priest sacrificial chant: nearby foes gain +35% Blood Shield & Haste!"),
                E("PROMPT_SENTINEL_SILVER_BREAK", BarkSpeaker.None, "圣银弹击碎重盾防御！（开启 3 秒破防窗口）", "Silver slug shattered heavy guard! (3s vulnerability window)"),
                E("PROMPT_SENTINEL_WAVE_SHATTER", BarkSpeaker.None, "沸血剑气正面劈碎圣银重盾！", "Boiling Bloodwave cleaved the Silver Shield apart!"),
                E("PROMPT_SENTINEL_CLAW_SHATTER", BarkSpeaker.None, "狂暴血爪正面撕碎圣银重盾！", "Awakened Blood Claws tore the Silver Shield to pieces!"),
                E("PROMPT_SENTINEL_CLANG", BarkSpeaker.None, "圣银重盾正面弹刀！用【右键 / K】火铳破防、翻滚绕背，或攒满 8 层血债狂暴撕碎！", "Frontal shield deflection! Break guard with Flintlock [RMB / K], roll behind, or awaken 8+ Blood Debt!"),
                E("PROMPT_DEBT_GOLDEN_8", BarkSpeaker.None, "血债已满八层！黄金转折点达成——按【F】摔灯破防碾碎防线！", "8 Blood Debt Reached! Golden Turning Point — Press [F] to shatter lantern & tear through!"),

                // M5 Classroom / Showcase DemoDebugOverlay (F1-F5 & F9)
                E("DEMO_PANEL_TITLE", BarkSpeaker.None, "课堂演示控制台【F9 折叠】", "Showcase Console [F9]"),
                E("DEMO_F1_BTN", BarkSpeaker.None, "【F1】血债 +5 层", "[F1] +5 Blood Debt"),
                E("DEMO_F2_LIT", BarkSpeaker.None, "【F2】法线光影：已开启", "[F2] Normal Light: ON"),
                E("DEMO_F2_FLAT", BarkSpeaker.None, "【F2】法线光影：平光对比", "[F2] Normal Light: FLAT"),
                E("DEMO_F3_BTN", BarkSpeaker.None, "【F3】重燃提灯与满弹", "[F3] Relight & Refill"),
                E("DEMO_F4_BTN", BarkSpeaker.None, "【F4】切换下一幕关卡", "[F4] Next Theme Act"),
                E("DEMO_F5_BTN", BarkSpeaker.None, "【F5】全圣物升阶 +200金", "[F5] All Relics +200G"),
                E("DEMO_PROMPT_F1", BarkSpeaker.None, "【演示】已注入 +5 层血债（当前 {0} 层）", "[Demo] Added +5 Blood Debt ({0} total)"),
                E("DEMO_PROMPT_F2_FLAT", BarkSpeaker.None, "【演示】已切至平光无后处理对比视图（再次按 F2 恢复法线动态光影）", "[Demo] Flat Comparison View ON (Press F2 to restore 2D Normal Lighting)"),
                E("DEMO_PROMPT_F2_LIT", BarkSpeaker.None, "【演示】已恢复 URP 2D 法线动态光影与暗黑后处理", "[Demo] Restored URP 2D Normal-Map Lighting & Horror Post-FX"),
                E("DEMO_PROMPT_F3", BarkSpeaker.None, "【演示】圣油提灯已重燃 · 血气与 5 枚银弹全满", "[Demo] Lantern Relit · Full Vitality & 5/5 Silver Bullets"),
                E("DEMO_PROMPT_F4", BarkSpeaker.None, "【演示】已无缝切入：{0}", "[Demo] Jumped to: {0}"),
                E("DEMO_PROMPT_F5", BarkSpeaker.None, "【演示】全部三枚圣物已升至 {0} 阶 · 另赠 200 金币", "[Demo] All 3 Relics upgraded to Lv.{0} · +200 Gold")
            };

            list.AddRange(BloodDebtM6Setup.GetM6LocalizationEntries());
            list.AddRange(BloodDebtM7Setup.GetM7LocalizationEntries());
            list.AddRange(BloodDebtM8Setup.GetM8LocalizationEntries());
            list.AddRange(BloodDebtM9Setup.GetM9LocalizationEntries());

            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(LocalizationTableAssetPath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<LocalizationTableSO>();
                AssetDatabase.CreateAsset(table, LocalizationTableAssetPath);
            }
            table.entries = list.ToArray();
            table.RebuildLookup();
            if (!table.ValidateCompleteness(out string report))
            {
                throw new Exception($"LocalizationTable validation failed: {report}");
            }
            EditorUtility.SetDirty(table);
            return table;
        }

        private static LocalizationEntry E(string key, BarkSpeaker speaker, string zh, string en)
        {
            return new LocalizationEntry { key = key, speaker = speaker, zh = zh, en = en };
        }

        private static void UpdateRelicEnglishTextsAndLore()
        {
            UpdateRelic($"{RelicsConfigDir}/OverloadShatter.asset", "RELIC_LORE_OVERLOAD",
                "Active Lantern Shatter [F] erupts a 14u blood-flame blast (80+18xN dmg), granting 8% MaxHP Shield per hit (40% cap).",
                "Radius grows to 18u (110+24xN dmg), applies 1.0s stagger to elites, Shield cap rises to 55%.",
                "Leaves a 4.0s burning zone, grants 3.0s bleed immunity after transform, Shield cap rises to 70%.");

            UpdateRelic($"{RelicsConfigDir}/PiercingSilver.asset", "RELIC_LORE_SILVER",
                "Flintlock fires piercing silver slugs striking all enemies in line, doubling Blood Debt (+2 stacks/hit).",
                "Piercing shot damage +35%; hitting >=2 targets grants +3 bonus Blood Debt stacks.",
                "Shot leaves a 1.5s scorching silver trail; kills detonate 2.5u shrapnel (+3 Blood Debt).");

            UpdateRelic($"{RelicsConfigDir}/BoilingBloodwave.asset", "RELIC_LORE_BLOODWAVE",
                "While Viego HP < 50%, blood claws launch 7.5u crimson waves (65% dmg, triggers 0.30s elite Hit Stanch).",
                "Threshold relaxes to < 65%; range expands to 10.0u (85% dmg) with frontal shield-break.",
                "Threshold relaxes to < 80%; wave kills extend Kill Grace to 0.90s and leave a 2.0s burning trail.");
        }

        private static void UpdateRelic(string path, string loreKey, string en1, string en2, string en3)
        {
            RelicConfigSO cfg = AssetDatabase.LoadAssetAtPath<RelicConfigSO>(path);
            if (cfg == null) throw new Exception($"Missing RelicConfigSO at {path}");
            cfg.loreFootnoteKey = loreKey;
            cfg.descLv1En = en1;
            cfg.descLv2En = en2;
            cfg.descLv3En = en3;
            EditorUtility.SetDirty(cfg);
        }

        private static TMP_FontAsset BuildStaticCjkFontAsset(LocalizationTableSO locTable)
        {
            string[] candidateFontFiles =
            {
                "/System/Library/Fonts/STHeiti Medium.ttc",
                "/System/Library/Fonts/Hiragino Sans GB.ttc",
                "/System/Library/Fonts/Supplemental/Arial Unicode.ttf",
                "/Library/Fonts/Arial Unicode.ttf"
            };

            string fontPath = null;
            for (int i = 0; i < candidateFontFiles.Length; i++)
            {
                if (File.Exists(candidateFontFiles[i]))
                {
                    fontPath = candidateFontFiles[i];
                    break;
                }
            }
            if (string.IsNullOrEmpty(fontPath))
            {
                throw new Exception("No system CJK TrueType/TTC font found to bake BloodDebt_CJK_SDF.");
            }

            var requiredChars = new HashSet<char>();
            // 1. Printable ASCII
            for (int c = 0x20; c <= 0x7E; c++) requiredChars.Add((char)c);
            // 2. Verified UI/narrative symbols & CJK punctuation
            string symbols = "「」『』·—…→←↑↓▶◀【】（）《》“”‘’！？，。：；、×+%｜";
            AddStringChars(requiredChars, symbols);

            // 3. All characters from LocalizationTableSO
            if (locTable != null && locTable.entries != null)
            {
                for (int i = 0; i < locTable.entries.Length; i++)
                {
                    AddStringChars(requiredChars, locTable.entries[i].zh);
                    AddStringChars(requiredChars, locTable.entries[i].en);
                }
            }

            // 4. All characters from Relics, Themes, Enemies SOs
            foreach (string g in AssetDatabase.FindAssets("t:RelicConfigSO t:ThemeConfigSO t:EnemyConfigSO", new[] { ConfigsDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var relic = AssetDatabase.LoadAssetAtPath<RelicConfigSO>(p);
                if (relic != null)
                {
                    AddStringChars(requiredChars, relic.displayNameZh);
                    AddStringChars(requiredChars, relic.displayNameEn);
                    AddStringChars(requiredChars, relic.descLv1Zh);
                    AddStringChars(requiredChars, relic.descLv2Zh);
                    AddStringChars(requiredChars, relic.descLv3Zh);
                    AddStringChars(requiredChars, relic.descLv1En);
                    AddStringChars(requiredChars, relic.descLv2En);
                    AddStringChars(requiredChars, relic.descLv3En);
                }
                var theme = AssetDatabase.LoadAssetAtPath<ThemeConfigSO>(p);
                if (theme != null)
                {
                    AddStringChars(requiredChars, theme.displayNameZh);
                    AddStringChars(requiredChars, theme.displayNameEn);
                }
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(p);
                if (enemy != null)
                {
                    AddStringChars(requiredChars, enemy.displayName);
                }
            }

            // 5. Scan all runtime C# scripts (Core/Level/Gameplay/Presentation/UI) for literal characters
            string runtimeScriptsRoot = Path.Combine(Application.dataPath, "_Project", "Scripts");
            if (Directory.Exists(runtimeScriptsRoot))
            {
                Regex strLitRx = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Compiled);
                foreach (string csFile in Directory.GetFiles(runtimeScriptsRoot, "*.cs", SearchOption.AllDirectories))
                {
                    string normPath = csFile.Replace('\\', '/');
                    if (normPath.Contains("/Editor/") || normPath.Contains("/Tests/")) continue;
                    string src = File.ReadAllText(csFile);
                    foreach (Match m in strLitRx.Matches(src))
                    {
                        AddStringChars(requiredChars, m.Groups[1].Value);
                    }
                }
            }

            char[] sortedReq = new char[requiredChars.Count];
            requiredChars.CopyTo(sortedReq);
            Array.Sort(sortedReq);
            string requiredCharset = new string(sortedReq);

            // Recreate clean 4096x4096 Static CJK asset so sub-assets (Texture2D + Material) are serialized cleanly inside CjkFontAssetPath
            if (AssetDatabase.LoadMainAssetAtPath(CjkFontAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(CjkFontAssetPath);
            }

            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(fontPath, 0, 34, 4, GlyphRenderMode.SDFAA, 4096, 4096);
            if (fa == null)
            {
                throw new Exception($"TMP_FontAsset.CreateFontAsset failed for {fontPath}");
            }
            fa.name = "BloodDebt_CJK_SDF";
            fa.isMultiAtlasTexturesEnabled = true;

            bool addedAllReq = fa.TryAddCharacters(requiredCharset, out string missingReq);
            if (!addedAllReq || !string.IsNullOrEmpty(missingReq))
            {
                throw new Exception($"BloodDebt_CJK_SDF missing {missingReq?.Length ?? 0} required glyphs: '{missingReq}'");
            }

            // Extended common Simplified Chinese dark-fantasy / UI supplement so future/dynamic text never shows Tofu boxes
            string extendedSupplement =
                "的一是在不了有和人这中大为上个国我以要他时来用们生到作地于出就分对成会可主发年动同工也能下过子说产种面而方后多定行学法所民得经十三之进着等部度家电力里如水化高自二理起小物现实加量都两体制机当使点从业本去把性好应开它合还因由其些然前外天政四日那社义事平形相全表间样与关各重新线内数正心反你明看原又么利比或但质气第向道命此变条只没结解问意建月公无系军很情者最立代想已通并提直题党程展五果料象员革位入常文总次品式活设及管特件长求老头基资边流路级少图山统接知较将组见计别她手角期根论运农指几九区强放决西被干做必战先回则任取据处队南给色光门即保治北造百规热领七海口东导器压志世金增争济阶油思术极交受联什认六共权收证改清己美再采转更单风切打白教速花带安场身车例真务具万每目至达走积示议声报斗完类八离华名确才科张信马节话米整空元况今集温传土许步群广石记需段研界拉林律叫且究观越织装影算低持音众书布复容儿须际商非验连断深难近矿千周委素技备半办青省列习响约支般史感劳便团往酸历市克何除消构府称太准精值号率族维划选标写存候毛亲快效斯院查江型眼王按格养易置派层片始却专状育厂京识适属圆包火住调满县局照参红细引听该铁价严" +
                "血债暗黑哥特夜雨城墙堡垒地窖祭坛圣油提灯火铳银弹短剑血爪狂暴觉醒苏醒残魂碎裂破防破盾护盾弹刀反击闪避翻滚冲刺跳跃二段跳击杀处决止血锁失血濒死狂热贪婪秘匣宝箱金币锻造升级初阶二阶三阶登峰圣物过载爆裂贯通沸血剑气波纹伤害暴击生命上限速度移速冷却时间持续领域灼烧银屑爆散敌军杂兵审讯官重盾守卫斥候血蝠祭司血骑精英头目王后伯爵主教叛徒背叛讨债复仇回廊石室棺椁铁闸钟楼火盆战旗绞刑架齿轮尸骨炼金药水微光幽暗恐怖压迫喘息心跳雷鸣闪电暴雨灰烬余烬毒雾";

            var suppChars = new HashSet<char>();
            AddStringChars(suppChars, extendedSupplement);
            suppChars.ExceptWith(requiredChars);
            if (suppChars.Count > 0)
            {
                char[] suppArr = new char[suppChars.Count];
                suppChars.CopyTo(suppArr);
                Array.Sort(suppArr);
                fa.TryAddCharacters(new string(suppArr), out _);
            }

            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            var faceInfo = fa.faceInfo;
            faceInfo.scale = 1.0f;
            fa.faceInfo = faceInfo;

            AssetDatabase.CreateAsset(fa, CjkFontAssetPath);

            if (fa.atlasTextures != null)
            {
                for (int i = 0; i < fa.atlasTextures.Length; i++)
                {
                    Texture2D tex = fa.atlasTextures[i];
                    if (tex == null) continue;
                    tex.name = $"BloodDebt_CJK_SDF_Atlas_{i}";
                    AssetDatabase.AddObjectToAsset(tex, fa);
                    EditorUtility.SetDirty(tex);
                }
            }
            if (fa.material != null)
            {
                fa.material.name = "BloodDebt_CJK_SDF_Material";
                fa.material.mainTexture = fa.atlasTexture;
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                EditorUtility.SetDirty(fa.material);
            }

            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();

            UnityEngine.Object[] savedSubs = AssetDatabase.LoadAllAssetsAtPath(CjkFontAssetPath);
            bool hasMat = false;
            bool hasTex = false;
            foreach (var obj in savedSubs)
            {
                if (obj is Material) hasMat = true;
                if (obj is Texture2D) hasTex = true;
            }
            if (!hasMat || !hasTex)
            {
                throw new Exception($"Saved CJK font asset missing Material ({hasMat}) or Texture2D ({hasTex}) sub-asset.");
            }

            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CjkFontAssetPath);
        }

        private static void AddStringChars(HashSet<char> set, string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            for (int i = 0; i < s.Length; i++)
            {
                if (!char.IsControl(s[i])) set.Add(s[i]);
            }
        }

        private static AudioBankSO BuildAudioBank()
        {
            AudioClip LoadClip(string relPathOrBase)
            {
                string stem = relPathOrBase;
                if (stem.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) || stem.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
                {
                    stem = stem.Substring(0, stem.Length - 4);
                }
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{stem}.ogg");
                if (c == null) c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{stem}.wav");
                if (c == null) throw new Exception($"Missing AudioClip at {AudioDir}/{stem}.(ogg|wav)");
                return c;
            }

            AudioMixer optionalMixer = null;
            string[] mixerGuids = AssetDatabase.FindAssets("t:AudioMixer", new[] { "Assets" });
            if (mixerGuids.Length > 0)
            {
                optionalMixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetDatabase.GUIDToAssetPath(mixerGuids[0]));
            }

            AudioBankSO bank = AssetDatabase.LoadAssetAtPath<AudioBankSO>(AudioBankAssetPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<AudioBankSO>();
                AssetDatabase.CreateAsset(bank, AudioBankAssetPath);
            }

            bank.optionalMixer = optionalMixer;
            bank.bgmHunterAmbience = LoadClip("BGM/BGM_Hunter_Ambience");
            bank.bgmViegoFrenzy = LoadClip("BGM/BGM_Viego_Frenzy");

            bank.sfxFlintlockCock = LoadClip("SFX/sfx_flintlock_cock");
            bank.sfxFlintlockBlast = LoadClip("SFX/sfx_flintlock_blast");
            bank.sfxPiercingSilver = LoadClip("SFX/sfx_piercing_silver");
            bank.sfxSwordSlash = LoadClip("SFX/sfx_sword_slash");
            bank.sfxShieldClang = LoadClip("SFX/sfx_shield_clang");
            bank.sfxBloodClaw = LoadClip("SFX/sfx_blood_claw");
            bank.sfxBloodwaveCast = LoadClip("SFX/sfx_bloodwave_cast");
            bank.sfxLanternShatter = LoadClip("SFX/sfx_lantern_shatter");

            bank.sfxHitFlesh = LoadClip("SFX/sfx_hit_flesh");
            bank.sfxKillBurst = LoadClip("SFX/sfx_kill_burst");
            bank.sfxDoorBreachSlowmo = LoadClip("SFX/sfx_door_breach_slowmo");
            bank.sfxChestOpen = LoadClip("SFX/sfx_chest_open");
            bank.sfxChestSmash = LoadClip("SFX/sfx_chest_smash");
            bank.sfxAltarRekindle = LoadClip("SFX/sfx_altar_rekindle");

            bank.sfxThunderDistant = LoadClip("SFX/sfx_thunder_distant");
            bank.sfxHeartbeatLowHp = LoadClip("SFX/sfx_heartbeat_lowhp");
            bank.sfxUiClick = LoadClip("SFX/sfx_ui_click");

            EditorUtility.SetDirty(bank);
            return bank;
        }

        private static PixelVfxInstance BuildPixelVfxPrefab(Material unlitMat)
        {
            string path = $"{VfxPrefabDir}/PixelVfxInstance.prefab";
            var go = new GameObject("PixelVfxInstance");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = unlitMat;
                sr.sortingLayerName = "Fg_Weather_VFX";
                sr.sortingOrder = 5;
                go.AddComponent<PixelVfxInstance>();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                return saved.GetComponent<PixelVfxInstance>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static AfterimageGhost BuildAfterimageGhostPrefab(Material unlitMat)
        {
            string path = $"{VfxPrefabDir}/AfterimageGhost.prefab";
            var go = new GameObject("AfterimageGhost");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = unlitMat;
                sr.sortingLayerName = "Gameplay_Actors";
                sr.sortingOrder = 1;
                go.AddComponent<AfterimageGhost>();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                return saved.GetComponent<AfterimageGhost>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void UpgradeBloodwaveProjectilePrefab(Sprite[] crescentFrames)
        {
            string path = $"{VfxPrefabDir}/BloodwaveProjectile.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var sr = root.GetComponent<SpriteRenderer>();
                if (sr != null && crescentFrames != null && crescentFrames.Length > 0)
                {
                    sr.sprite = crescentFrames[0];
                }
                var bw = root.GetComponent<BloodwaveProjectile>();
                if (bw != null)
                {
                    bw.SetAnimationFrames(crescentFrames);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeActorsAndInteractables(Material actorLitMat, Sprite shadowSprite)
        {
            // 1. PlayerRoot
            string playerPath = $"{PlayerPrefabDir}/PlayerRoot.prefab";
            GameObject pRoot = PrefabUtility.LoadPrefabContents(playerPath);
            try
            {
                AssignMaterialOnChild(pRoot, "MordecaiVisual", actorLitMat);
                AssignMaterialOnChild(pRoot, "ViegoVisual", actorLitMat);
                AttachContactShadow(pRoot, shadowSprite, new Vector2(1.10f, 0.90f), 0.28f);
                PrefabUtility.SaveAsPrefabAsset(pRoot, playerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(pRoot);
            }

            // 2. All 6 Enemy Prefabs + 2 Dedicated Boss Prefabs
            string[] enemyNames = { "BloodThrall", "Inquisitor", "SilverSentinel", "BloodBat", "BloodPriest", "BloodKnight", "BossValerius", "BossKonrad" };
            for (int i = 0; i < enemyNames.Length; i++)
            {
                string ePath = $"{EnemiesPrefabDir}/{enemyNames[i]}.prefab";
                GameObject eRoot = PrefabUtility.LoadPrefabContents(ePath);
                try
                {
                    var sr = eRoot.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.sharedMaterial = actorLitMat;

                    Vector2 shadowScale = enemyNames[i] == "BloodKnight"
                        ? new Vector2(1.60f, 1.15f)
                        : ((enemyNames[i] == "BossValerius" || enemyNames[i] == "BossKonrad")
                            ? new Vector2(1.45f, 1.05f)
                            : (enemyNames[i] == "BloodBat" ? new Vector2(0.85f, 0.72f) : new Vector2(1.00f, 0.85f)));
                    float rayOff = enemyNames[i] == "BloodBat" ? 0.0f : 0.25f;
                    AttachContactShadow(eRoot, shadowSprite, shadowScale, rayOff);
                    PrefabUtility.SaveAsPrefabAsset(eRoot, ePath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(eRoot);
                }
            }

            // 3. Attach M6 EnemyWorldStatusBar onto all 6 enemy prefabs
            BloodDebtM6Setup.AttachEnemyOverheadBars(EnemiesPrefabDir);

            // 4. DestructibleDoor
            string doorPath = $"{InteractablesDir}/DestructibleDoor.prefab";
            GameObject dRoot = PrefabUtility.LoadPrefabContents(doorPath);
            try
            {
                var sr = dRoot.GetComponent<SpriteRenderer>();
                if (sr != null) sr.sharedMaterial = actorLitMat;
                PrefabUtility.SaveAsPrefabAsset(dRoot, doorPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(dRoot);
            }
        }

        private static void AssignMaterialOnChild(GameObject root, string childName, Material mat)
        {
            Transform tf = root.transform.Find(childName);
            if (tf == null) return;
            var sr = tf.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sharedMaterial = mat;
        }

        private static void AttachContactShadow(GameObject actorRoot, Sprite shadowSprite, Vector2 shadowScale, float rayOriginOffsetY)
        {
            Transform existing = actorRoot.transform.Find("ContactShadow");
            GameObject shadowGo = existing != null ? existing.gameObject : new GameObject("ContactShadow");
            shadowGo.transform.SetParent(actorRoot.transform, false);
            shadowGo.transform.localPosition = Vector3.zero;
            var sr = GetOrAddComponent<SpriteRenderer>(shadowGo);
            sr.sprite = shadowSprite;
            sr.sortingLayerName = "Gameplay_Actors";
            sr.sortingOrder = 0;
            sr.color = new Color(1f, 1f, 1f, 0.58f);

            var shadowComp = GetOrAddComponent<ActorContactShadow>(actorRoot);
            shadowComp.Configure(sr, shadowScale, rayOriginOffsetY);
        }

        private static void UpgradeBootScene(LocalizationTableSO locTable)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesDir}/Boot.unity", OpenSceneMode.Single);
            GameObject sys = GameObject.Find("_BootSystems") ?? new GameObject("_BootSystems");
            var locBoot = GetOrAddComponent<LocalizationBootstrap>(sys);
            locBoot.Configure(locTable);
            EditorUtility.SetDirty(sys);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Boot.unity");
        }

        private static void UpgradeMainMenuScene(
            LocalizationTableSO locTable,
            TMP_FontAsset cjkFont,
            AudioBankSO audioBank,
            UiSpriteKit uiKit,
            CutsceneScriptSO[] cutscenes,
            Dictionary<string, Sprite> codexArt)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesDir}/MainMenu.unity", OpenSceneMode.Single);

            // Configure Main Camera HDR + URP PostFX + Global Horror Volume
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.backgroundColor = new Color(0.012f, 0.012f, 0.020f, 1f);
                mainCam.allowHDR = true;
                var camData = GetOrAddComponent<UniversalAdditionalCameraData>(mainCam.gameObject);
                camData.renderPostProcessing = true;
                camData.volumeLayerMask = -1;
            }

            GameObject oldVol = GameObject.Find("MenuPostProcessVolume");
            if (oldVol != null) UnityEngine.Object.DestroyImmediate(oldVol);
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BloodDebtProjectSetup.DefaultVolumeProfilePath);
            if (volumeProfile != null)
            {
                var volGo = new GameObject("MenuPostProcessVolume");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = volumeProfile;
            }

            GameObject oldSys = GameObject.Find("_MenuSystems");
            if (oldSys != null) UnityEngine.Object.DestroyImmediate(oldSys);
            var menuSys = new GameObject("_MenuSystems");
            menuSys.AddComponent<LocalizationBootstrap>().Configure(locTable);
            menuSys.AddComponent<AudioDirector>().Configure(audioBank, null, null);

            GameObject oldCanvas = GameObject.Find("_UI_MainMenuCanvas");
            if (oldCanvas != null) UnityEngine.Object.DestroyImmediate(oldCanvas);

            var canvasGo = new GameObject("_UI_MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Gothic CG Backdrop from MenuLoop artwork + subtle dark veil so CG stands out clearly
            CreateUiPanel(canvasGo.transform, "BgBackdrop", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.020f, 0.016f, 0.024f, 1f));
            Sprite farBgSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/CutsceneSlides/menu.jpg");
            if (farBgSp == null) farBgSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tilesets/t01_outer_wall/parallax_far.png");
            if (farBgSp != null)
            {
                var artBg = CreateUiSpriteBox(canvasGo.transform, "BackdropArtwork", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, farBgSp, UnityEngine.UI.Image.Type.Simple, new Color(0.92f, 0.90f, 0.94f, 1f));
                artBg.GetComponent<UnityEngine.UI.Image>().preserveAspect = false;
            }
            CreateUiPanel(canvasGo.transform, "BgVeil", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.02f, 0.22f));

            // Center Reliquary Panel (9-sliced wrought iron & tarnished brass)
            var panel = CreateUiSpriteBox(canvasGo.transform, "MenuPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1140f, 790f), uiKit.Panel, UnityEngine.UI.Image.Type.Sliced, new Color(0.96f, 0.94f, 0.92f, 0.80f));

            UnityEngine.UI.Button langBtn = CreateGothicButton(canvasGo.transform, "BtnLangToggle", "界面语言：简体中文", 20, new Vector2(0.87f, 0.93f), new Vector2(310f, 54f), uiKit.BtnDark, new Color(0.92f, 0.88f, 0.80f, 1f), cjkFont, out TextMeshProUGUI langLbl);

            Color parchmentColor = new Color(0.922f, 0.886f, 0.824f, 1f);
            Color goldColor = new Color(0.847f, 0.698f, 0.408f, 1f);
            Color bloodTitleColor = new Color(0.860f, 0.165f, 0.220f, 1f);

            TextMeshProUGUI titleTxt = CreateTmpText(panel.transform, "Title", "血   债", 62, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -106f), new Vector2(-40f, -24f), TextAlignmentOptions.Center, bloodTitleColor, cjkFont);
            TextMeshProUGUI subtitleTxt = CreateTmpText(panel.transform, "Subtitle", "—— 卡斯坦因血夜讨债录 ——", 20, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -138f), new Vector2(-40f, -104f), TextAlignmentOptions.Center, goldColor, cjkFont);

            CreateUiSpriteBox(panel.transform, "TitleDivider", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(620f, 18f), uiKit.Divider, UnityEngine.UI.Image.Type.Simple, new Color(1f, 0.95f, 0.90f, 0.95f));

            TextMeshProUGUI summaryTxt = CreateTmpText(panel.transform, "ModeSummary", "当前征途：完整三幕（炼金地窖 → 血染要塞 → 雨夜外城）", 21, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -206f), new Vector2(-40f, -162f), TextAlignmentOptions.Center, parchmentColor, cjkFont);

            UnityEngine.UI.Button fullBtn = CreateGothicButton(panel.transform, "BtnFullRun", "完整三幕征途（地窖 → 要塞 → 外城）", 21, new Vector2(0.28f, 0.68f), new Vector2(460f, 68f), uiKit.BtnCrimson, parchmentColor, cjkFont, out TextMeshProUGUI fullLbl);
            UnityEngine.UI.Button showcaseBtn = CreateGothicButton(panel.transform, "BtnShowcase", "单幕试炼模式", 21, new Vector2(0.72f, 0.68f), new Vector2(460f, 68f), uiKit.BtnDark, parchmentColor, cjkFont, out TextMeshProUGUI showcaseLbl);

            var themeGroup = CreateUiPanel(panel.transform, "ShowcaseThemeGroup", new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 68f), new Color(0f, 0f, 0f, 0f));
            var themeBtns = new UnityEngine.UI.Button[3];
            var themeLbls = new TextMeshProUGUI[3];
            string[] themeNames = { "第一幕 · 炼金地窖", "第二幕 · 血染要塞", "第三幕 · 雨夜外城" };
            for (int i = 0; i < 3; i++)
            {
                float ax = 0.17f + i * 0.33f;
                themeBtns[i] = CreateGothicButton(themeGroup.transform, $"BtnTheme_{i}", themeNames[i], 19, new Vector2(ax, 0.5f), new Vector2(300f, 56f), uiKit.BtnDark, parchmentColor, cjkFont, out themeLbls[i]);
            }

            TextMeshProUGUI seedLbl = CreateTmpText(panel.transform, "SeedLabel", "命定火印：", 22, new Vector2(0.10f, 0.40f), new Vector2(0.36f, 0.48f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Right, goldColor, cjkFont);
            TMP_InputField seedInput = CreateGothicInputField(panel.transform, "SeedInputField", RunLaunchConfig.DefaultSeed.ToString(), new Vector2(0.51f, 0.44f), new Vector2(270f, 56f), uiKit.BarFrame, cjkFont, parchmentColor, out TextMeshProUGUI seedPlaceholder);
            UnityEngine.UI.Button randBtn = CreateGothicButton(panel.transform, "BtnRandSeed", "重铸", 21, new Vector2(0.73f, 0.44f), new Vector2(150f, 56f), uiKit.BtnDark, goldColor, cjkFont, out TextMeshProUGUI randLbl);

            UnityEngine.UI.Button startBtn = CreateGothicButton(panel.transform, "BtnStartGame", "踏入血夜 · 开启征途", 29, new Vector2(0.5f, 0.26f), new Vector2(540f, 86f), uiKit.BtnCrimson, new Color(0.98f, 0.93f, 0.84f, 1f), cjkFont, out TextMeshProUGUI startLbl);
            UnityEngine.UI.Button quitBtn = CreateGothicButton(panel.transform, "BtnQuit", "暂离尘世", 21, new Vector2(0.5f, 0.11f), new Vector2(290f, 54f), uiKit.BtnDark, new Color(0.78f, 0.72f, 0.68f, 1f), cjkFont, out TextMeshProUGUI quitLbl);

            var presenter = canvasGo.AddComponent<MainMenuPresenter>();
            presenter.WireReferences(
                fullBtn, showcaseBtn, themeGroup, themeBtns, seedInput, randBtn, startBtn, quitBtn, summaryTxt,
                titleTxt, fullLbl, showcaseLbl, themeLbls, seedLbl, seedPlaceholder, randLbl, startLbl, quitLbl,
                langBtn, langLbl, subtitleTxt, uiKit.BtnCrimson, uiKit.BtnDark);

            BloodDebtM6Setup.WireMainMenuM6Ui(
                canvasGo, presenter, cjkFont,
                uiKit.Panel, uiKit.BtnDark, uiKit.BtnCrimson, uiKit.BarFrame, uiKit.BarFill, uiKit.Divider);

            BloodDebtM7Setup.WireMainMenuM7Ui(
                canvasGo, presenter, cjkFont,
                uiKit.Panel, uiKit.Card, uiKit.BtnDark, uiKit.BtnCrimson, uiKit.Divider);

            BloodDebtM9Setup.WireMainMenuM9Ui(
                canvasGo, presenter, cutscenes, codexArt, cjkFont,
                uiKit.Panel, uiKit.Card, uiKit.BtnDark, uiKit.BtnCrimson, uiKit.BarFill, uiKit.Divider);

            EnsureEventSystem();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/MainMenu.unity");
        }

        private static void UpgradeGameplayRunScene(
            LocalizationTableSO locTable,
            TMP_FontAsset cjkFont,
            AudioBankSO audioBank,
            PixelVfxInstance pixelVfxPrefab,
            AfterimageGhost ghostPrefab,
            Material weatherMat,
            Material litMat,
            Dictionary<string, Sprite[]> vfxSprites,
            UiSpriteKit uiKit,
            CutsceneScriptSO[] cutscenes)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesDir}/Gameplay_Run.unity", OpenSceneMode.Single);

            GameObject systemsGo = GameObject.Find("_Systems");
            GameObject vfxPoolsGo = GameObject.Find("_VFX_Pools");
            GameObject camLightingRoot = GameObject.Find("_CameraAndLighting");
            GameObject uiCanvasGo = GameObject.Find("_UI_OverlayCanvas");
            GameObject playerGo = GameObject.Find("_Actors/PlayerRoot");
            GameObject parallaxRigGo = GameObject.Find("_WorldRoot/ParallaxRig");

            if (systemsGo == null || vfxPoolsGo == null || camLightingRoot == null || uiCanvasGo == null || playerGo == null)
            {
                throw new Exception("Gameplay_Run missing expected M3 hierarchy.");
            }

            DualFormHFSM playerHfsm = playerGo.GetComponent<DualFormHFSM>();
            PoolManager poolMgr = systemsGo.GetComponent<PoolManager>();
            ParallaxController parallaxCtrl = parallaxRigGo != null ? parallaxRigGo.GetComponent<ParallaxController>() : null;
            Light2D globalLight = GameObject.Find("GlobalLight2D")?.GetComponent<Light2D>();
            Volume postVol = GameObject.Find("PostProcessVolume")?.GetComponent<Volume>();
            Camera mainCam = Camera.main;

            // 1. LocalizationBootstrap + MapLightingDirector + CombatVfxDirector + AfterimageSpawner + AudioDirector
            var locBoot = GetOrAddComponent<LocalizationBootstrap>(systemsGo);
            locBoot.Configure(locTable);

            var lightingDir = GetOrAddComponent<MapLightingDirector>(systemsGo);
            lightingDir.Configure(globalLight, postVol, playerHfsm, parallaxCtrl);

            var vfxDir = GetOrAddComponent<CombatVfxDirector>(systemsGo);
            vfxDir.Configure(
                poolMgr,
                playerHfsm,
                pixelVfxPrefab,
                vfxSprites["vfx_muzzle_flash"],
                vfxSprites["vfx_gunsmoke_puff"],
                vfxSprites["vfx_sword_slash"],
                vfxSprites["vfx_blood_claw"],
                vfxSprites["vfx_shatter_ring"],
                vfxSprites["vfx_piercing_beam"],
                vfxSprites["vfx_hit_spark"]);

            var afterimage = GetOrAddComponent<AfterimageSpawner>(systemsGo);
            afterimage.Configure(playerHfsm, poolMgr, ghostPrefab);

            var audioDir = GetOrAddComponent<AudioDirector>(systemsGo);
            audioDir.Configure(audioBank, playerHfsm, lightingDir);

            // 2. PersistentBloodPool (300-cap RingBuffer) inside _VFX_Pools
            Transform bloodPoolTf = vfxPoolsGo.transform.Find("PersistentBloodPool");
            GameObject bloodPoolGo = bloodPoolTf != null ? bloodPoolTf.gameObject : new GameObject("PersistentBloodPool");
            bloodPoolGo.transform.SetParent(vfxPoolsGo.transform, false);
            var bloodPool = GetOrAddComponent<PersistentBloodPool>(bloodPoolGo);
            bloodPool.Configure(vfxSprites["vfx_blood_decals"], litMat);

            // 3. Restrained Gothic ThemeWeatherRig (T01 Rain, T02 Embers, T03 Mist) inside _CameraAndLighting
            Transform oldWeather = camLightingRoot.transform.Find("ThemeWeatherRig");
            if (oldWeather != null) UnityEngine.Object.DestroyImmediate(oldWeather.gameObject);

            var weatherRigGo = new GameObject("ThemeWeatherRig");
            weatherRigGo.transform.SetParent(camLightingRoot.transform, false);
            ParticleSystem psRain = CreateWeatherParticleSystem(weatherRigGo.transform, "Weather_T01_Rain", weatherMat, 0,
                new Color(0.55f, 0.65f, 0.78f, 0.22f), 0.18f, 0.28f, 1.1f, new Vector3(24f, 1f, 1f), new Vector3(-5.5f, -15.5f, 0f), 38f, 96);
            ParticleSystem psEmbers = CreateWeatherParticleSystem(weatherRigGo.transform, "Weather_T02_Embers", weatherMat, 1,
                new Color(0.88f, 0.38f, 0.14f, 0.32f), 0.08f, 0.15f, 3.4f, new Vector3(24f, 1.2f, 1f), new Vector3(0.45f, 2.4f, 0f), 13f, 48);
            ParticleSystem psMist = CreateWeatherParticleSystem(weatherRigGo.transform, "Weather_T03_Mist", weatherMat, 2,
                new Color(0.26f, 0.54f, 0.38f, 0.10f), 1.10f, 1.75f, 4.2f, new Vector3(24f, 2.2f, 1f), new Vector3(-0.9f, 0.22f, 0f), 7f, 32);

            var weatherDir = weatherRigGo.AddComponent<ThemeWeatherDirector>();
            weatherDir.Configure(mainCam, psRain, psEmbers, psMist);

            // 4. Rebuild _UI_OverlayCanvas cleanly with full Gothic Reliquary UI Kit + 100% localized defaults
            for (int i = uiCanvasGo.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(uiCanvasGo.transform.GetChild(i).gameObject);
            }
            BuildM4OverlayUI(uiCanvasGo, cjkFont, uiKit);
            HudPresenter hud = uiCanvasGo.GetComponent<HudPresenter>();
            BloodDebtM6Setup.WireGameplayRunM6Ui(
                systemsGo, uiCanvasGo, hud, cjkFont,
                uiKit.Panel, uiKit.Card, uiKit.BtnDark, uiKit.BtnCrimson, uiKit.BarFrame, uiKit.BarFill, uiKit.Divider);
            BloodDebtM7Setup.WireGameplayRunM7Ui(
                uiCanvasGo, hud, uiCanvasGo.GetComponent<AltarDraftPresenter>(), cjkFont,
                uiKit.Card, uiKit.BtnDark, uiKit.BtnCrimson, uiKit.BulletPip);
            BloodDebtM8Setup.WireGameplayRunM8Ui(
                systemsGo, uiCanvasGo, cjkFont,
                uiKit.Panel, uiKit.BarFrame, uiKit.BarFill, uiKit.BtnCrimson, uiKit.Divider);
            BloodDebtM9Setup.WireGameplayRunM9Ui(
                uiCanvasGo, cutscenes, cjkFont,
                uiKit.Panel, uiKit.BtnCrimson, uiKit.BarFill);
            EnsureEventSystem();

            EditorUtility.SetDirty(systemsGo);
            EditorUtility.SetDirty(vfxPoolsGo);
            EditorUtility.SetDirty(camLightingRoot);
            EditorUtility.SetDirty(uiCanvasGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Gameplay_Run.unity");
        }

        private static ParticleSystem CreateWeatherParticleSystem(
            Transform parent,
            string name,
            Material mat,
            int tileIndex,
            Color startColor,
            float sizeMin,
            float sizeMax,
            float lifetime,
            Vector3 boxSize,
            Vector3 velocity,
            float rateOverTime,
            int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = startColor;
            main.maxParticles = maxParticles;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rateOverTime;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(velocity.x * 0.85f, velocity.x * 1.15f);
            vel.y = new ParticleSystem.MinMaxCurve(velocity.y * 0.85f, velocity.y * 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.20f),
                    new GradientAlphaKey(1f, 0.80f),
                    new GradientAlphaKey(0f, 1f)
                });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = 3;
            tsa.numTilesY = 1;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            tsa.startFrame = new ParticleSystem.MinMaxCurve(Mathf.Clamp01((tileIndex + 0.1f) / 3f));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.sortingLayerName = "Fg_Weather_VFX";
            psr.sortingOrder = 2;

            return ps;
        }

        private static void BuildM4OverlayUI(GameObject canvasGo, TMP_FontAsset cjkFont, UiSpriteKit uiKit)
        {
            var canvas = GetOrAddComponent<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = GetOrAddComponent<CanvasScaler>(canvasGo);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            GetOrAddComponent<GraphicRaycaster>(canvasGo);

            Color parchmentColor = new Color(0.922f, 0.886f, 0.824f, 1f);
            Color goldColor = new Color(0.863f, 0.722f, 0.431f, 1f);
            Color mutedBone = new Color(0.76f, 0.71f, 0.64f, 1f);

            // 1. Top-Left Gothic Vitals Reliquary Panel
            var topLeft = CreateUiSpriteBox(canvasGo.transform, "TopLeftVitals", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -22f), new Vector2(580f, 246f), uiKit.Panel, UnityEngine.UI.Image.Type.Sliced, new Color(0.95f, 0.93f, 0.91f, 0.94f));
            var hpAlertObj = CreateUiPanel(topLeft.transform, "HpAlertOutline", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), new Color(0.96f, 0.14f, 0.22f, 0f));
            hpAlertObj.transform.SetAsFirstSibling();
            UnityEngine.UI.Image hpAlertImg = hpAlertObj.GetComponent<UnityEngine.UI.Image>();

            TextMeshProUGUI stageSeedTxt = CreateTmpText(topLeft.transform, "StageSeedText", "第 1/3 幕 · 雨夜外城", 16, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -34f), new Vector2(-20f, -10f), TextAlignmentOptions.Left, mutedBone, cjkFont);
            TextMeshProUGUI formTxt = CreateTmpText(topLeft.transform, "FormBadge", "莫德凯 · 持灯压制", 23, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -68f), new Vector2(-20f, -35f), TextAlignmentOptions.Left, goldColor, cjkFont);

            // HP Bar with sculpted liquid fill & brass frame
            var hpBg = CreateUiSpriteBox(topLeft.transform, "HpBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(-40f, 30f), uiKit.BarFrame, UnityEngine.UI.Image.Type.Sliced, Color.white);
            var hpFillContainer = CreateUiPanel(hpBg.transform, "HpFillMask", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f), new Color(0f, 0f, 0f, 0f));
            CreateStretchSpriteFill(hpFillContainer.transform, "HpFill", uiKit.BarFill, new Color(0.84f, 0.24f, 0.26f, 1f), out RectTransform hpFillRect, out UnityEngine.UI.Image hpFillImg);
            TextMeshProUGUI hpValTxt = CreateTmpText(hpBg.transform, "HpValue", "100 / 100", 16, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f), TextAlignmentOptions.Center, parchmentColor, cjkFont);

            // Blood Debt Bar
            var debtBg = CreateUiSpriteBox(topLeft.transform, "DebtBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(-40f, 28f), uiKit.BarFrame, UnityEngine.UI.Image.Type.Sliced, Color.white);
            var debtFillContainer = CreateUiPanel(debtBg.transform, "DebtFillMask", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f), new Color(0f, 0f, 0f, 0f));
            CreateStretchSpriteFill(debtFillContainer.transform, "DebtFill", uiKit.BarFill, new Color(0.55f, 0.22f, 0.28f, 1f), out RectTransform debtFillRect, out UnityEngine.UI.Image debtFillImg);
            debtFillRect.anchorMax = new Vector2(0f, 1f);
            TextMeshProUGUI debtTxt = CreateTmpText(debtBg.transform, "DebtValue", "血债 0/20 （满八层苏醒）", 15, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f), TextAlignmentOptions.Center, parchmentColor, cjkFont);

            // Silver Bullet Cartridges (5 max) + Florin Coin Emblem + Gold + Relics
            var bulletPips = new UnityEngine.UI.Image[5];
            for (int i = 0; i < 5; i++)
            {
                var pipGo = CreateUiSpriteBox(topLeft.transform, $"BulletPip_{i}", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f + i * 30f, 52f), new Vector2(22f, 30f), uiKit.BulletPip, UnityEngine.UI.Image.Type.Simple, new Color(0.92f, 0.95f, 1.0f, 1f));
                var pipImg = pipGo.GetComponent<UnityEngine.UI.Image>();
                pipImg.preserveAspect = true;
                bulletPips[i] = pipImg;
            }

            var coinGo = CreateUiSpriteBox(topLeft.transform, "CoinEmblem", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-176f, 55f), new Vector2(24f, 24f), uiKit.CoinEmblem, UnityEngine.UI.Image.Type.Simple, Color.white);
            coinGo.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            TextMeshProUGUI goldTxt = CreateTmpText(topLeft.transform, "GoldText", "金币：0", 20, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(185f, 50f), new Vector2(-22f, 82f), TextAlignmentOptions.Right, goldColor, cjkFont);
            TextMeshProUGUI relicsTxt = CreateTmpText(topLeft.transform, "RelicsText", "圣物：未解锁（搜寻秘匣或祭坛）", 15, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 12f), new Vector2(-20f, 44f), TextAlignmentOptions.Left, new Color(0.88f, 0.72f, 0.72f, 1f), cjkFont);

            // Top-Right Language Switch & Right-Edge Altar Direction Pulse Arrow
            UnityEngine.UI.Button hudLangBtn = CreateGothicButton(canvasGo.transform, "BtnHudLangToggle", "切换英文", 17, new Vector2(0.92f, 0.95f), new Vector2(164f, 46f), uiKit.BtnDark, parchmentColor, cjkFont, out TextMeshProUGUI hudLangLbl);

            var altarPulseObj = CreateUiSpriteBox(canvasGo.transform, "AltarPulsePanel", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(300f, 60f), uiKit.Panel, UnityEngine.UI.Image.Type.Sliced, new Color(0.95f, 0.90f, 0.88f, 0.94f));
            TextMeshProUGUI altarPulseTxt = CreateTmpText(altarPulseObj.transform, "AltarPulseText", "圣油祭坛 0米 ▶▶", 20, Vector2.zero, Vector2.one, new Vector2(14f, 6f), new Vector2(-14f, -6f), TextAlignmentOptions.Center, new Color(1.0f, 0.34f, 0.40f, 1f), cjkFont);
            altarPulseObj.SetActive(false);

            // 2. Micro-Bark Dual-Color Subtitle Bar (strictly non-blocking)
            var barkPanel = CreateUiSpriteBox(canvasGo.transform, "MicroBarkPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(1200f, 100f), uiKit.Panel, UnityEngine.UI.Image.Type.Sliced, new Color(0.96f, 0.94f, 0.92f, 0.95f));
            var barkGroup = barkPanel.AddComponent<CanvasGroup>();
            barkGroup.blocksRaycasts = false;
            barkGroup.interactable = false;
            TextMeshProUGUI barkSpeaker = CreateTmpText(barkPanel.transform, "SpeakerTag", "莫德凯", 18, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -32f), new Vector2(-26f, -6f), TextAlignmentOptions.Center, new Color(0.902f, 0.925f, 0.961f, 1f), cjkFont);
            TextMeshProUGUI barkBody = CreateTmpText(barkPanel.transform, "BarkBody", "", 21, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 10f), new Vector2(-28f, -32f), TextAlignmentOptions.Center, parchmentColor, cjkFont);
            barkPanel.SetActive(false);

            // 3. Bottom Prompt Banner
            var promptBox = CreateUiSpriteBox(canvasGo.transform, "PromptBanner", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1180f, 68f), uiKit.Panel, UnityEngine.UI.Image.Type.Sliced, new Color(0.96f, 0.94f, 0.92f, 0.95f));
            TextMeshProUGUI promptTxt = CreateTmpText(promptBox.transform, "PromptText", "", 20, Vector2.zero, Vector2.one, new Vector2(26f, 8f), new Vector2(-26f, -8f), TextAlignmentOptions.Center, parchmentColor, cjkFont);

            // 4. Center Victory / Defeat Banner
            var endPanel = CreateUiSpriteBox(canvasGo.transform, "EndBannerPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 350f), uiKit.Panel, UnityEngine.UI.Image.Type.Sliced, Color.white);
            TextMeshProUGUI endTitle = CreateTmpText(endPanel.transform, "EndTitle", "圣油重燃 · 征途凯旋", 44, new Vector2(0f, 0.66f), new Vector2(1f, 0.94f), new Vector2(28f, 0f), new Vector2(-28f, 0f), TextAlignmentOptions.Center, goldColor, cjkFont);
            CreateUiSpriteBox(endPanel.transform, "EndDivider", new Vector2(0.5f, 0.63f), new Vector2(0.5f, 0.63f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 16f), uiKit.Divider, UnityEngine.UI.Image.Type.Simple, Color.white);
            TextMeshProUGUI endSub = CreateTmpText(endPanel.transform, "EndSub", "按【R】再次开启征战", 21, new Vector2(0f, 0.36f), new Vector2(1f, 0.58f), new Vector2(28f, 0f), new Vector2(-28f, 0f), TextAlignmentOptions.Center, parchmentColor, cjkFont);
            UnityEngine.UI.Button restartBtn = CreateGothicButton(endPanel.transform, "BtnEndRestart", "再战一局【R】", 21, new Vector2(0.30f, 0.18f), new Vector2(270f, 60f), uiKit.BtnCrimson, parchmentColor, cjkFont, out TextMeshProUGUI restartLbl);
            UnityEngine.UI.Button menuBtn = CreateGothicButton(endPanel.transform, "BtnEndMenu", "返回主菜单", 21, new Vector2(0.70f, 0.18f), new Vector2(270f, 60f), uiKit.BtnDark, parchmentColor, cjkFont, out TextMeshProUGUI menuLbl);
            endPanel.SetActive(false);

            var hud = GetOrAddComponent<HudPresenter>(canvasGo);
            hud.WireReferences(
                hpFillRect, hpFillImg, hpValTxt, formTxt, debtFillRect, debtFillImg, debtTxt, bulletPips, goldTxt,
                promptBox, promptTxt, endPanel, endTitle, endSub, stageSeedTxt, relicsTxt, restartBtn, menuBtn,
                hpAlertImg, altarPulseObj, altarPulseTxt, hudLangBtn, hudLangLbl, restartLbl, menuLbl);

            // 5. Sacred Oil Altar Overlay (Reliquary Draft Cards + Tarnished Brass Gold Forge)
            var altarRoot = CreateUiSpriteBox(canvasGo.transform, "AltarOverlayPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1290f, 790f), uiKit.Panel, UnityEngine.UI.Image.Type.Sliced, Color.white);
            TextMeshProUGUI altarHeader = CreateTmpText(altarRoot.transform, "AltarHeader", "「圣油重燃 · 抉择残响」", 32, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -66f), new Vector2(-30f, -18f), TextAlignmentOptions.Center, goldColor, cjkFont);
            CreateUiSpriteBox(altarRoot.transform, "AltarDivider", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -74f), new Vector2(640f, 16f), uiKit.Divider, UnityEngine.UI.Image.Type.Simple, Color.white);
            TextMeshProUGUI altarVitals = CreateTmpText(altarRoot.transform, "AltarVitals", "持有金币：0", 20, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -114f), new Vector2(-30f, -82f), TextAlignmentOptions.Center, parchmentColor, cjkFont);
            TextMeshProUGUI altarQuote = CreateTmpText(altarRoot.transform, "AltarQuote", "", 18, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(48f, -158f), new Vector2(-48f, -116f), TextAlignmentOptions.Center, new Color(0.84f, 0.72f, 0.56f, 0.96f), cjkFont);

            var draftStep = CreateUiPanel(altarRoot.transform, "DraftStepContainer", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            draftStep.GetComponent<RectTransform>().offsetMin = new Vector2(28f, 28f);
            draftStep.GetComponent<RectTransform>().offsetMax = new Vector2(-28f, -164f);

            UnityEngine.UI.Button dBtn0 = CreateGothicButton(draftStep.transform, "DraftCard0", "", 20, new Vector2(0.26f, 0.52f), new Vector2(548f, 470f), uiKit.Card, parchmentColor, cjkFont, out _);
            TextMeshProUGUI dTitle0 = CreateTmpText(dBtn0.transform, "Title", "圣物赐福", 25, new Vector2(0f, 0.80f), new Vector2(1f, 0.95f), new Vector2(26f, 0f), new Vector2(-26f, 0f), TextAlignmentOptions.Center, goldColor, cjkFont);
            CreateDraftRelicIcon(dBtn0.transform);
            TextMeshProUGUI dDesc0 = CreateTmpText(dBtn0.transform, "Desc", "", 19, new Vector2(0f, 0.26f), new Vector2(1f, 0.54f), new Vector2(28f, 0f), new Vector2(-28f, 0f), TextAlignmentOptions.TopLeft, parchmentColor, cjkFont);
            TextMeshProUGUI dFoot0 = CreateTmpText(dBtn0.transform, "Footnote", "", 16, new Vector2(0f, 0.05f), new Vector2(1f, 0.24f), new Vector2(28f, 0f), new Vector2(-28f, 0f), TextAlignmentOptions.BottomLeft, new Color(0.82f, 0.64f, 0.58f, 0.95f), cjkFont);

            UnityEngine.UI.Button dBtn1 = CreateGothicButton(draftStep.transform, "DraftCard1", "", 20, new Vector2(0.74f, 0.52f), new Vector2(548f, 470f), uiKit.Card, parchmentColor, cjkFont, out _);
            TextMeshProUGUI dTitle1 = CreateTmpText(dBtn1.transform, "Title", "圣物赐福", 25, new Vector2(0f, 0.80f), new Vector2(1f, 0.95f), new Vector2(26f, 0f), new Vector2(-26f, 0f), TextAlignmentOptions.Center, goldColor, cjkFont);
            CreateDraftRelicIcon(dBtn1.transform);
            TextMeshProUGUI dDesc1 = CreateTmpText(dBtn1.transform, "Desc", "", 19, new Vector2(0f, 0.26f), new Vector2(1f, 0.54f), new Vector2(28f, 0f), new Vector2(-28f, 0f), TextAlignmentOptions.TopLeft, parchmentColor, cjkFont);
            TextMeshProUGUI dFoot1 = CreateTmpText(dBtn1.transform, "Footnote", "", 16, new Vector2(0f, 0.05f), new Vector2(1f, 0.24f), new Vector2(28f, 0f), new Vector2(-28f, 0f), TextAlignmentOptions.BottomLeft, new Color(0.82f, 0.64f, 0.58f, 0.95f), cjkFont);

            var forgeStep = CreateUiPanel(altarRoot.transform, "ForgeStepContainer", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            forgeStep.GetComponent<RectTransform>().offsetMin = new Vector2(28f, 28f);
            forgeStep.GetComponent<RectTransform>().offsetMax = new Vector2(-28f, -164f);

            var fBtns = new UnityEngine.UI.Button[3];
            var fLabels = new TextMeshProUGUI[3];
            var fCosts = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                float ay = 0.80f - i * 0.22f;
                var row = CreateUiSpriteBox(forgeStep.transform, $"ForgeRow_{i}", new Vector2(0.5f, ay), new Vector2(0.5f, ay), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1150f, 112f), uiKit.Card, UnityEngine.UI.Image.Type.Sliced, Color.white);
                fLabels[i] = CreateTmpText(row.transform, "RelicInfo", "圣物", 19, new Vector2(0f, 0f), new Vector2(0.73f, 1f), new Vector2(24f, 10f), new Vector2(-12f, -10f), TextAlignmentOptions.Left, parchmentColor, cjkFont);
                fBtns[i] = CreateGothicButton(row.transform, "UpgradeBtn", "锻造", 18, new Vector2(0.865f, 0.5f), new Vector2(258f, 68f), uiKit.BtnCrimson, parchmentColor, cjkFont, out fCosts[i]);
            }

            UnityEngine.UI.Button healBtn = CreateGothicButton(forgeStep.transform, "BtnHealFull", "圣油沐血", 20, new Vector2(0.27f, 0.10f), new Vector2(420f, 68f), uiKit.BtnDark, new Color(0.76f, 0.88f, 0.74f, 1f), cjkFont, out TextMeshProUGUI healLbl);
            UnityEngine.UI.Button proceedBtn = CreateGothicButton(forgeStep.transform, "BtnProceedNext", "踏入雾门", 21, new Vector2(0.73f, 0.10f), new Vector2(450f, 68f), uiKit.BtnCrimson, goldColor, cjkFont, out TextMeshProUGUI proceedLbl);

            var altarPresenter = GetOrAddComponent<AltarDraftPresenter>(canvasGo);
            altarPresenter.WireReferences(
                altarRoot, altarHeader, altarVitals, draftStep, forgeStep,
                dBtn0, dTitle0, dDesc0, dBtn1, dTitle1, dDesc1,
                fBtns, fLabels, fCosts, healBtn, healLbl, proceedBtn, proceedLbl,
                dFoot0, dFoot1, altarQuote);

            // 6. M5 Classroom / Showcase DemoDebugOverlay (Top-Right compact panel below Language Toggle, F1-F5 & F9)
            var demoPanel = CreateUiSpriteBox(canvasGo.transform, "DemoDebugOverlayPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -86f), new Vector2(336f, 240f), uiKit.Panel, UnityEngine.UI.Image.Type.Sliced, new Color(0.94f, 0.92f, 0.90f, 0.90f));
            TextMeshProUGUI demoHeader = CreateTmpText(demoPanel.transform, "DemoHeader", "课堂演示控制台【F9 折叠】", 15, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -34f), new Vector2(-14f, -10f), TextAlignmentOptions.Center, goldColor, cjkFont);

            UnityEngine.UI.Button f1Btn = CreateGothicButton(demoPanel.transform, "BtnDemoF1", "【F1】血债 +5 层", 14, new Vector2(0.5f, 0.77f), new Vector2(300f, 34f), uiKit.BtnDark, parchmentColor, cjkFont, out TextMeshProUGUI f1Lbl);
            UnityEngine.UI.Button f2Btn = CreateGothicButton(demoPanel.transform, "BtnDemoF2", "【F2】法线光影：已开启", 14, new Vector2(0.5f, 0.61f), new Vector2(300f, 34f), uiKit.BtnDark, parchmentColor, cjkFont, out TextMeshProUGUI f2Lbl);
            UnityEngine.UI.Button f3Btn = CreateGothicButton(demoPanel.transform, "BtnDemoF3", "【F3】重燃提灯与满弹", 14, new Vector2(0.5f, 0.45f), new Vector2(300f, 34f), uiKit.BtnDark, parchmentColor, cjkFont, out TextMeshProUGUI f3Lbl);
            UnityEngine.UI.Button f4Btn = CreateGothicButton(demoPanel.transform, "BtnDemoF4", "【F4】切换下一幕关卡", 14, new Vector2(0.5f, 0.29f), new Vector2(300f, 34f), uiKit.BtnDark, parchmentColor, cjkFont, out TextMeshProUGUI f4Lbl);
            UnityEngine.UI.Button f5Btn = CreateGothicButton(demoPanel.transform, "BtnDemoF5", "【F5】全圣物升阶 +200金", 14, new Vector2(0.5f, 0.13f), new Vector2(300f, 34f), uiKit.BtnCrimson, parchmentColor, cjkFont, out TextMeshProUGUI f5Lbl);

            var demoOverlay = GetOrAddComponent<DemoDebugOverlay>(canvasGo);
            demoOverlay.WireReferences(demoPanel, demoHeader, f1Btn, f1Lbl, f2Btn, f2Lbl, f3Btn, f3Lbl, f4Btn, f4Lbl, f5Btn, f5Lbl);

            // 7. 5-Second Non-Blocking Black-Screen Intro Curtain (topmost layer)
            var introPanel = CreateUiPanel(canvasGo.transform, "IntroCurtainPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.012f, 0.010f, 0.016f, 0.95f));
            var introCg = introPanel.AddComponent<CanvasGroup>();
            introCg.blocksRaycasts = false;
            introCg.interactable = false;
            TextMeshProUGUI introL1 = CreateTmpText(introPanel.transform, "IntroLine1", "", 34, new Vector2(0.12f, 0.54f), new Vector2(0.88f, 0.72f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.902f, 0.925f, 0.961f, 1f), cjkFont);
            TextMeshProUGUI introL2 = CreateTmpText(introPanel.transform, "IntroLine2", "", 30, new Vector2(0.10f, 0.30f), new Vector2(0.90f, 0.52f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.898f, 0.141f, 0.231f, 1f), cjkFont);
            UnityEngine.UI.Button introSkipBtn = CreateGothicButton(introPanel.transform, "BtnSkipIntro", "跳过演出", 19, new Vector2(0.84f, 0.10f), new Vector2(360f, 50f), uiKit.BtnDark, mutedBone, cjkFont, out TextMeshProUGUI introSkipLbl);

            var introPresenter = GetOrAddComponent<IntroSequencePresenter>(canvasGo);
            introPresenter.WireReferences(introPanel, introCg, introL1, introL2, introSkipLbl, introSkipBtn);

            var barkPresenter = GetOrAddComponent<MicroBarkPresenter>(canvasGo);
            barkPresenter.WireReferences(barkPanel, barkGroup, barkSpeaker, barkBody, introPresenter);
        }

        private static void ConfigureAppIcon()
        {
            const string iconAssetPath = UiArtDir + "/app_icon.png";
            TextureImporter imp = AssetImporter.GetAtPath(iconAssetPath) as TextureImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(iconAssetPath, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(iconAssetPath) as TextureImporter;
            }
            if (imp != null)
            {
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
                if (!imp.isReadable) { imp.isReadable = true; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
                if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; dirty = true; }
                if (dirty)
                {
                    EditorUtility.SetDirty(imp);
                    imp.SaveAndReimport();
                }
            }

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconAssetPath);
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                int[] standaloneSizes = PlayerSettings.GetIconSizes(UnityEditor.Build.NamedBuildTarget.Standalone, IconKind.Application);
                if (standaloneSizes != null && standaloneSizes.Length > 0)
                {
                    var standaloneIcons = new Texture2D[standaloneSizes.Length];
                    for (int i = 0; i < standaloneIcons.Length; i++) standaloneIcons[i] = iconTex;
                    PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Standalone, standaloneIcons, IconKind.Application);
                }
            }
        }

        private static UnityEngine.UI.Image CreateDraftRelicIcon(Transform cardTransform)
        {
            var go = new GameObject("RelicIcon");
            go.transform.SetParent(cardTransform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.67f);
            rt.anchorMax = new Vector2(0.5f, 0.67f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(104f, 104f);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = Color.white;
            return img;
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

        private static GameObject CreateUiSpriteBox(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Sprite sprite,
            UnityEngine.UI.Image.Type imgType,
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
            img.sprite = sprite;
            img.type = imgType;
            img.pixelsPerUnitMultiplier = 1.0f;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static GameObject CreateStretchSpriteFill(
            Transform parent,
            string name,
            Sprite sprite,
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
            image.sprite = sprite;
            image.type = UnityEngine.UI.Image.Type.Simple;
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
            Color color,
            TMP_FontAsset fontAsset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) tmp.font = fontAsset;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateGothicButton(
            Transform parent,
            string name,
            string label,
            float fontSize,
            Vector2 anchorCenter,
            Vector2 size,
            Sprite frameSprite,
            Color textColor,
            TMP_FontAsset fontAsset,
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
            img.sprite = frameSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            btn.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.18f, 1.08f, 0.96f, 1f),
                pressedColor = new Color(0.75f, 0.68f, 0.65f, 1f),
                selectedColor = new Color(1.12f, 1.04f, 0.94f, 1f),
                disabledColor = new Color(0.45f, 0.42f, 0.42f, 0.65f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };

            labelOut = CreateTmpText(go.transform, "Label", label, fontSize, Vector2.zero, Vector2.one, new Vector2(18f, 8f), new Vector2(-18f, -8f), TextAlignmentOptions.Center, textColor, fontAsset);
            return btn;
        }

        private static TMP_InputField CreateGothicInputField(
            Transform parent,
            string name,
            string initialValue,
            Vector2 anchorCenter,
            Vector2 size,
            Sprite frameSprite,
            TMP_FontAsset fontAsset,
            Color textColor,
            out TextMeshProUGUI placeholderOut)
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
            bg.sprite = frameSprite;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = true;

            var areaGo = new GameObject("Text Area");
            areaGo.transform.SetParent(go.transform, false);
            var areaRt = areaGo.AddComponent<RectTransform>();
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(14f, 6f);
            areaRt.offsetMax = new Vector2(-14f, -6f);
            areaGo.AddComponent<RectMask2D>();

            placeholderOut = CreateTmpText(areaGo.transform, "Placeholder", "输入数字火印…", 19, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.66f, 0.60f, 0.54f, 0.65f), fontAsset);
            TextMeshProUGUI textComp = CreateTmpText(areaGo.transform, "Text", initialValue, 22, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, textColor, fontAsset);

            var field = go.AddComponent<TMP_InputField>();
            field.textViewport = areaRt;
            field.textComponent = textComp;
            field.placeholder = placeholderOut;
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.characterValidation = TMP_InputField.CharacterValidation.Integer;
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
