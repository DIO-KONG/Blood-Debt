using System;
using System.Collections.Generic;
using System.IO;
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

            // 1. Refresh & Import generated procedural VFX + Audio clips
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Dictionary<string, Sprite[]> vfxSprites = ImportAllVfxSheets();
            ConfigureAllAudioClips();

            // 2. Materials & VolumeProfile
            Material actorLitMat = CreateOrUpdateMaterial(
                BloodDebtProjectSetup.ActorLitMatPath,
                "BloodDebt/2D/Sprite-Lit-Actor",
                m => m.SetColor("_OutlineColor", new Color(1.50f, 0.14f, 0.24f, 1f)));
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

            // 3. Bilingual LocalizationTableSO + Relic EN Descriptions
            LocalizationTableSO locTable = BuildLocalizationTable();
            UpdateRelicEnglishTextsAndLore();

            // 4. Static Subset CJK TMP_FontAsset (Zero Tofu, Zero built-in Fallback dirtied)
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
            UpgradeMainMenuScene(locTable, cjkFont);
            UpgradeGameplayRunScene(locTable, cjkFont, audioBank, pixelVfxPrefab, ghostPrefab, weatherMat, litMat, vfxSprites);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene($"{ScenesDir}/Gameplay_Run.unity", OpenSceneMode.Single);

            return $"M4 Polish Built | VFX={vfxSprites.Count} Audio=19 LocKeys={locTable.entries.Length} Font={cjkFont.name}";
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
                s.quality = 0.75f;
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
                s.compressionFormat = AudioCompressionFormat.PCM;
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

            EnsureComp<Tonemapping>(t => { t.mode.overrideState = true; t.mode.value = TonemappingMode.Neutral; });
            EnsureComp<Bloom>(b =>
            {
                b.threshold.overrideState = true; b.threshold.value = 0.95f;
                b.intensity.overrideState = true; b.intensity.value = 0.40f;
                b.scatter.overrideState = true; b.scatter.value = 0.65f;
            });
            EnsureComp<Vignette>(v =>
            {
                v.intensity.overrideState = true; v.intensity.value = 0.28f;
                v.smoothness.overrideState = true; v.smoothness.value = 0.35f;
                v.color.overrideState = true; v.color.value = Color.black;
            });
            EnsureComp<ColorAdjustments>(c =>
            {
                c.contrast.overrideState = true; c.contrast.value = 6f;
                c.saturation.overrideState = true; c.saturation.value = -6f;
            });
            EnsureComp<ChromaticAberration>(ca =>
            {
                ca.intensity.overrideState = true; ca.intensity.value = 0f;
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
                E("STAGE_T01_ENTER", BarkSpeaker.Mordecai,
                    "「铁闸当年落在这里。今晚，我来讨账。」",
                    "\"The iron gate dropped right here. Tonight, I collect.\""),
                E("STAGE_T02_ENTER", BarkSpeaker.Viego,
                    "「真怀念这座回廊的石味……可那群叛徒，竟把我的王座擦得这么脏。」",
                    "\"How I missed the stone of these cloisters... yet those traitors have sullied my throne.\""),
                E("STAGE_T03_ENTER", BarkSpeaker.Mordecai,
                    "「你被钉死的地方就在下面。别急，他们一个都逃不掉。」",
                    "\"The vault where they nailed you down lies below. Patience—none of them leave alive.\""),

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
                    "「圣油提灯束缚未解——按 [F] 摔碎提灯并 [Shift/L] 冲刺破门」",
                    "\"Lantern seal intact — Press [F] to shatter lantern & [Shift/L] to breach\""),
                E("UI_ALTAR_TITLE", BarkSpeaker.None,
                    "「圣油重燃 · 抉择残响」",
                    "\"Sacred Oil Relit · Choose Your Echo\""),
                E("UI_ALTAR_FORGE_TITLE", BarkSpeaker.None,
                    "「圣油祭坛 · 金币锻造强化」",
                    "\"Sacred Oil Altar · Gold Relic Forge\""),
                E("UI_INTRO_SKIP", BarkSpeaker.None,
                    "任意操作或点击 [跳过演出]",
                    "Move / Attack or Click [Skip]"),

                // Speaker Tags
                E("SPEAKER_MORDECAI", BarkSpeaker.Mordecai, "莫德凯", "MORDECAI"),
                E("SPEAKER_VIEGO", BarkSpeaker.Viego, "佛耶戈", "VIEGO"),
                E("SPEAKER_MIRROR", BarkSpeaker.Mirror, "双魂共鸣", "DUAL ECHO"),

                // MainMenu
                E("MENU_TITLE", BarkSpeaker.None, "血  债    BLOOD DEBT", "BLOOD DEBT"),
                E("MENU_MODE_FULL", BarkSpeaker.None, "完整三主题肉鸽征途 (T01 → T02 → T03)", "Full Three-Theme Run (T01 → T02 → T03)"),
                E("MENU_MODE_SHOWCASE", BarkSpeaker.None, "单关速通演示模式 (Showcase)", "Single-Stage Showcase Mode"),
                E("MENU_THEME_01", BarkSpeaker.None, "Theme 01 · 雨夜外城", "Act I · Outer Wall"),
                E("MENU_THEME_02", BarkSpeaker.None, "Theme 02 · 血染要塞", "Act II · Blood Fortress"),
                E("MENU_THEME_03", BarkSpeaker.None, "Theme 03 · 炼金地窖", "Act III · Alchemical Crypt"),
                E("MENU_SEED_LABEL", BarkSpeaker.None, "随机种子 (Seed):", "Run Seed:"),
                E("MENU_SEED_PLACEHOLDER", BarkSpeaker.None, "输入数字种子...", "Enter Seed..."),
                E("MENU_RANDOM_SEED", BarkSpeaker.None, "随机", "Roll"),
                E("MENU_START_GAME", BarkSpeaker.None, "踏入血夜 · 开始游戏", "Enter the Blood Night"),
                E("MENU_QUIT_GAME", BarkSpeaker.None, "退出游戏", "Quit"),
                E("MENU_LANG_BTN", BarkSpeaker.None, "语言: 中文 (切至 EN)", "Language: English (Switch ZH)"),
                E("MENU_SUMMARY_FULL", BarkSpeaker.None, "模式：完整三主题征途（外城 → 要塞 → 地窖） | 种子: {0}", "Mode: Full 3-Theme Run (Ramparts → Cloister → Crypt) | Seed: {0}"),
                E("MENU_SUMMARY_SHOWCASE", BarkSpeaker.None, "模式：单关演示（{0}） | 种子: {1}", "Mode: Single-Stage Showcase ({0}) | Seed: {1}"),

                // HUD
                E("HUD_LANG_BTN", BarkSpeaker.None, "中 / EN", "EN / 中"),
                E("HUD_ACT_01", BarkSpeaker.None, "雨夜外城", "Outer Wall"),
                E("HUD_ACT_02", BarkSpeaker.None, "血染要塞", "Blood Fortress"),
                E("HUD_ACT_03", BarkSpeaker.None, "炼金地窖", "Alchemical Crypt"),
                E("HUD_STAGE_SEED_FMT", BarkSpeaker.None, "第 {0}/{1} 幕 · {2} | Seed: {3}", "Act {0}/{1} · {2} | Seed: {3}"),
                E("HUD_FORM_MORDECAI", BarkSpeaker.None, "莫德凯 · 持灯压制", "MORDECAI · Lantern Seal"),
                E("HUD_FORM_VIEGO_AWAKENED", BarkSpeaker.None, "佛耶戈 · 狂暴苏醒 ({0}层)", "VIEGO · Awakened ({0})"),
                E("HUD_FORM_VIEGO_WEAK", BarkSpeaker.None, "佛耶戈 · 残魂羸弱 ({0}层)", "VIEGO · Weakened ({0})"),
                E("HUD_SHIELD_SUFFIX", BarkSpeaker.None, " (+护盾{0})", " (+{0} Shield)"),
                E("HUD_HP_FROZEN", BarkSpeaker.None, " [止血锁]", " [Stanched]"),
                E("HUD_HP_BLEED", BarkSpeaker.None, " [失血中]", " [Bleeding]"),
                E("HUD_DEBT_AWAKENED", BarkSpeaker.None, "【已苏醒·可破盾】", "[AWAKENED · Pierce]"),
                E("HUD_DEBT_LOCKED", BarkSpeaker.None, "(需>=8层)", "(Need >=8)"),
                E("HUD_DEBT_FMT", BarkSpeaker.None, "血债 {0}/{1} {2}", "Blood Debt {0}/{1} {2}"),
                E("HUD_GOLD_FMT", BarkSpeaker.None, "金币: {0} G", "Gold: {0} G"),
                E("HUD_RELICS_NONE", BarkSpeaker.None, "圣物: 无", "Relics: None"),
                E("HUD_RELICS_EMPTY", BarkSpeaker.None, "圣物: 未解锁（探索宝箱或祭坛）", "Relics: None (Seek Chests or Altar)"),
                E("HUD_RELICS_PREFIX", BarkSpeaker.None, "圣物: ", "Relics: "),
                E("HUD_ALTAR_PULSE", BarkSpeaker.None, "圣油祭坛 {0}m {1}", "SACRED ALTAR {0}m {1}"),
                E("HUD_VICTORY_TITLE", BarkSpeaker.None, "圣油重燃 · 征途胜利", "Sacred Oil Relit · Victory"),
                E("HUD_DEFEAT_TITLE", BarkSpeaker.None, "血竭而亡 · 重陷长夜", "Bled Dry · Consumed by Night"),
                E("HUD_VICTORY_SUB", BarkSpeaker.None, "种子 {0} 通关成功！按 [R] 再战或点击下方按钮", "Seed {0} Cleared! Press [R] or choose below"),
                E("HUD_DEFEAT_SUB", BarkSpeaker.None, "种子 {0} 征途中断 — 按 [R] 立即重置", "Seed {0} Fallen — Press [R] to Retry"),
                E("HUD_BTN_RESTART", BarkSpeaker.None, "再战一局 [R]", "Play Again [R]"),
                E("HUD_BTN_MENU", BarkSpeaker.None, "返回主菜单", "Main Menu"),

                // Altar Draft & Forge
                E("ALTAR_VITALS_FMT", BarkSpeaker.None, "当前金币: {0} G   |   当前生命: {1} / {2}", "Gold: {0} G   |   HP: {1} / {2}"),
                E("ALTAR_TIER_LOCKED", BarkSpeaker.None, "未解锁", "Locked"),
                E("ALTAR_TIER_MAX", BarkSpeaker.None, "Lv.3 [满级]", "Lv.3 [MAX]"),
                E("ALTAR_COST_UNOWNED", BarkSpeaker.None, "未拥有", "Unowned"),
                E("ALTAR_COST_MAXED", BarkSpeaker.None, "已满级", "Maxed"),
                E("ALTAR_COST_FORGE", BarkSpeaker.None, "锻造 ({0} G)", "Forge ({0} G)"),
                E("ALTAR_HEAL_FULL", BarkSpeaker.None, "生命已满 (100%)", "HP Full (100%)"),
                E("ALTAR_HEAL_BUY", BarkSpeaker.None, "圣油愈合至 100% ({0} G)", "Restore 100% HP ({0} G)"),
                E("ALTAR_PROCEED_NEXT", BarkSpeaker.None, "踏入雾门 · 进入第 {0} 幕", "Enter Mist Gate · Act {0}"),
                E("ALTAR_PROCEED_FINAL", BarkSpeaker.None, "完成最终净化 · 进入凯旋结算", "Complete Final Purge · Victory"),
                E("ALTAR_DRAFT_UNLOCK_FMT", BarkSpeaker.None, "{0} [Lv.1 解锁]", "{0} [Unlock Lv.1]"),
                E("ALTAR_DRAFT_FREE_UP_FMT", BarkSpeaker.None, "{0} [免费升至 Lv.{1}]", "{0} [Free -> Lv.{1}]"),
                E("ALTAR_DRAFT_GOLD_TITLE", BarkSpeaker.None, "圣油赏金 [+60 金币]", "Sacred Bounty [+60 Gold]"),
                E("ALTAR_DRAFT_GOLD_DESC", BarkSpeaker.None, "立即获得 60 金币，可在下一步圣火锻造中强化主力圣物。", "Gain 60 Gold immediately to forge your equipped Relics."),

                // Runtime Prompts
                E("MODE_FULL_SHORT", BarkSpeaker.None, "完整三幕肉鸽", "Full 3-Act Run"),
                E("MODE_SHOWCASE_SHORT", BarkSpeaker.None, "单关速通演示", "Showcase"),
                E("ACT_01_NAME", BarkSpeaker.None, "第一幕 · 雨夜外城", "Act I · Outer Wall"),
                E("PROMPT_STAGE_ENTER", BarkSpeaker.None, "踏入雾门 · 进入 {0}（{1}/{2}）", "Crossed Mist Gate · {0} ({1}/{2})"),
                E("PROMPT_VICTORY", BarkSpeaker.None, "圣油重燃 · 终结血债征途！按 [R] 开启新一轮征战", "Sacred Oil Relit · Blood Debt Settled! Press [R] to Restart"),
                E("PROMPT_DEFEAT", BarkSpeaker.None, "鲜血流尽或陨落 — 按 [R] 重新开始本局", "Exsanguinated — Press [R] to Retry"),
                E("PROMPT_NO_AMMO", BarkSpeaker.None, "银弹耗尽！用短剑 [LMB/J] 击杀敌人可回复 +1 银弹", "Out of Silver Bullets! Sword [LMB/J] kills refund +1"),
                E("PROMPT_BULLET_REFUND", BarkSpeaker.None, "短剑处决：+1 银弹已回填", "Sword Execution: +1 Silver Bullet"),
                E("PROMPT_PIERCE_REFUND", BarkSpeaker.None, "贯通银弹连穿 {0} 敌：+1 银弹立即返还！", "Piercing Silver x{0}: +1 Bullet Refunded!"),
                E("PROMPT_LAST_STAND", BarkSpeaker.None, "【濒死强制接管】提灯碎裂！+5 血债 · 血量锁底 20%！", "[LAST STAND] Lantern Shattered! +5 Blood Debt · 20% HP Floor"),
                E("PROMPT_SHATTER_AWAKENED", BarkSpeaker.None, "提灯碎裂！{0} 层血债苏醒 — 全速破门撕碎防线！", "Lantern Shattered! {0} Blood Debt Awakened — Tear Through!"),
                E("PROMPT_SHATTER_WEAK", BarkSpeaker.None, "【过早变身警告】当前仅 {0} 层血债 (<8)，伤害打折且极难续航！", "[WARNING] Only {0} Blood Debt (<8) — Weakened & Rapid Bleed!"),
                E("PROMPT_GREED_RELIC", BarkSpeaker.None, "【贪婪宝库】开启高危宝箱：解锁 Lv.1 圣物 [{0}] · 银弹补满！", "[GREED VAULT] Unlocked Lv.1 [{0}] · Ammo Refilled!"),
                E("PROMPT_GREED_GOLD", BarkSpeaker.None, "【贪婪宝库】额外收获 +{0} 金币（用于圣坛锻造）！", "[GREED VAULT] Bonus +{0} Gold for Altar Forge!"),
                E("PROMPT_ALTAR_REKINDLE", BarkSpeaker.None, "圣油重燃！请在祭坛完成【圣火抉择与金币锻造】", "Sacred Oil Relit! Complete Echo Draft & Gold Forge"),
                E("PROMPT_DOOR_BREACHED", BarkSpeaker.None, "血影破门！局部时间缓流激活 (0.25x)", "Blood-Dash Breach! Local Time Dilation (0.25x)"),
                E("PROMPT_CHEST_OPEN", BarkSpeaker.None, "[E] 开启猎人宝箱 (金币 / +25%生命 / 补满银弹)", "[E] Open Hunter Chest (Gold / +25% HP / Refill Ammo)"),
                E("PROMPT_CHEST_SMASH_WARN", BarkSpeaker.None, "狂暴态无法精细开箱：碰触将直接撞毁！", "Frenzy form smashes chests on contact!"),
                E("PROMPT_CHEST_OPENED", BarkSpeaker.None, "开启宝箱：+{0} 金币 · +25% 生命 · 银弹补满", "Chest Opened: +{0} Gold · +25% HP · Ammo Full"),
                E("PROMPT_CHEST_SMASHED", BarkSpeaker.None, "狂暴佛耶戈撞毁了未开启的猎人宝箱！（颗粒无收）", "Frenzied Viego smashed the chest to splinters! (0 Loot)"),
                E("PROMPT_ALTAR_VIEGO", BarkSpeaker.None, "扑入圣油祭坛重燃提灯！", "Touch Sacred Altar to Relight Lantern!"),
                E("PROMPT_ALTAR_MORDECAI", BarkSpeaker.None, "[E] 重燃圣油祭坛（开启圣火抉择与金币锻造）", "[E] Relight Sacred Altar (Draft & Gold Forge)"),
                E("PROMPT_GOLD_NEEDED_UPGRADE", BarkSpeaker.None, "金币不足：升级需要 {0} G（当前 {1} G）", "Need {0} G to upgrade (Current: {1} G)"),
                E("PROMPT_GOLD_NEEDED_HEAL", BarkSpeaker.None, "金币不足：完全恢复需要 {0} G", "Need {0} G for full restore")
            };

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
                "Piercing shot damage +25%; hitting >=2 targets immediately refunds +1 Silver Bullet.",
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

            var chars = new HashSet<char>();
            // Printable ASCII
            for (int c = 0x20; c <= 0x7E; c++) chars.Add((char)c);
            // Common UI/narrative symbols & CJK punctuation
            string symbols = "「」『』·—…→←↑↓▶◀【】（）《》“”‘’！？，。：；、≥≤×+−%™";
            foreach (char ch in symbols) chars.Add(ch);

            // All characters from LocalizationTableSO
            if (locTable != null && locTable.entries != null)
            {
                for (int i = 0; i < locTable.entries.Length; i++)
                {
                    AddStringChars(chars, locTable.entries[i].zh);
                    AddStringChars(chars, locTable.entries[i].en);
                }
            }

            // All characters from Relics, Themes, Enemies SOs
            foreach (string g in AssetDatabase.FindAssets("t:RelicConfigSO t:ThemeConfigSO t:EnemyConfigSO", new[] { ConfigsDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var relic = AssetDatabase.LoadAssetAtPath<RelicConfigSO>(p);
                if (relic != null)
                {
                    AddStringChars(chars, relic.displayNameZh);
                    AddStringChars(chars, relic.displayNameEn);
                    AddStringChars(chars, relic.descLv1Zh);
                    AddStringChars(chars, relic.descLv2Zh);
                    AddStringChars(chars, relic.descLv3Zh);
                    AddStringChars(chars, relic.descLv1En);
                    AddStringChars(chars, relic.descLv2En);
                    AddStringChars(chars, relic.descLv3En);
                }
                var theme = AssetDatabase.LoadAssetAtPath<ThemeConfigSO>(p);
                if (theme != null)
                {
                    AddStringChars(chars, theme.displayNameZh);
                    AddStringChars(chars, theme.displayNameEn);
                }
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(p);
                if (enemy != null)
                {
                    AddStringChars(chars, enemy.displayName);
                }
            }

            // Common Simplified Chinese subset supplement for dynamic text & runtime formatting
            string extraCjk = "一二三四五六七八九十百千万零层幕第关胜利败亡重开始退出继续选择确定取消金币生命护盾弹药银弹提灯血债圣物锻造升级满级未解锁点击按空格移动跳跃冲刺攻击射击重燃开启撞毁敌人精英守卫重甲祭司血蝠杂兵火铳";
            AddStringChars(chars, extraCjk);

            char[] sorted = new char[chars.Count];
            chars.CopyTo(sorted);
            Array.Sort(sorted);
            string charset = new string(sorted);

            // Recreate clean asset so sub-assets (atlas Texture2D + Material) are always owned cleanly inside CjkFontAssetPath
            if (AssetDatabase.LoadMainAssetAtPath(CjkFontAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(CjkFontAssetPath);
            }

            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(fontPath, 0, 36, 4, GlyphRenderMode.SDFAA, 2048, 2048);
            if (fa == null)
            {
                throw new Exception($"TMP_FontAsset.CreateFontAsset failed for {fontPath}");
            }
            fa.name = "BloodDebt_CJK_SDF";
            fa.isMultiAtlasTexturesEnabled = true;

            bool addedAll = fa.TryAddCharacters(charset, out string missing);
            if (!addedAll || !string.IsNullOrEmpty(missing))
            {
                throw new Exception($"BloodDebt_CJK_SDF missing {missing?.Length ?? 0} glyphs: '{missing}'");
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

            // Verify on-disk sub-assets per cjk-fonts checklist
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
            AudioClip LoadClip(string relPath)
            {
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{relPath}");
                if (c == null) throw new Exception($"Missing AudioClip at {AudioDir}/{relPath}");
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
            bank.bgmHunterAmbience = LoadClip("BGM/BGM_Hunter_Ambience.wav");
            bank.bgmViegoFrenzy = LoadClip("BGM/BGM_Viego_Frenzy.wav");

            bank.sfxFlintlockCock = LoadClip("SFX/sfx_flintlock_cock.wav");
            bank.sfxFlintlockBlast = LoadClip("SFX/sfx_flintlock_blast.wav");
            bank.sfxPiercingSilver = LoadClip("SFX/sfx_piercing_silver.wav");
            bank.sfxSwordSlash = LoadClip("SFX/sfx_sword_slash.wav");
            bank.sfxShieldClang = LoadClip("SFX/sfx_shield_clang.wav");
            bank.sfxBloodClaw = LoadClip("SFX/sfx_blood_claw.wav");
            bank.sfxBloodwaveCast = LoadClip("SFX/sfx_bloodwave_cast.wav");
            bank.sfxLanternShatter = LoadClip("SFX/sfx_lantern_shatter.wav");

            bank.sfxHitFlesh = LoadClip("SFX/sfx_hit_flesh.wav");
            bank.sfxKillBurst = LoadClip("SFX/sfx_kill_burst.wav");
            bank.sfxDoorBreachSlowmo = LoadClip("SFX/sfx_door_breach_slowmo.wav");
            bank.sfxChestOpen = LoadClip("SFX/sfx_chest_open.wav");
            bank.sfxChestSmash = LoadClip("SFX/sfx_chest_smash.wav");
            bank.sfxAltarRekindle = LoadClip("SFX/sfx_altar_rekindle.wav");

            bank.sfxThunderDistant = LoadClip("SFX/sfx_thunder_distant.wav");
            bank.sfxHeartbeatLowHp = LoadClip("SFX/sfx_heartbeat_lowhp.wav");
            bank.sfxUiClick = LoadClip("SFX/sfx_ui_click.wav");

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

            // 2. All 6 Enemy Prefabs
            string[] enemyNames = { "BloodThrall", "Inquisitor", "SilverSentinel", "BloodBat", "BloodPriest", "BloodKnight" };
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
                        : (enemyNames[i] == "BloodBat" ? new Vector2(0.85f, 0.72f) : new Vector2(1.00f, 0.85f));
                    float rayOff = enemyNames[i] == "BloodBat" ? 0.0f : 0.25f;
                    AttachContactShadow(eRoot, shadowSprite, shadowScale, rayOff);
                    PrefabUtility.SaveAsPrefabAsset(eRoot, ePath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(eRoot);
                }
            }

            // 3. DestructibleDoor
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

        private static void UpgradeMainMenuScene(LocalizationTableSO locTable, TMP_FontAsset cjkFont)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesDir}/MainMenu.unity", OpenSceneMode.Single);

            GameObject oldSys = GameObject.Find("_MenuSystems");
            if (oldSys != null) UnityEngine.Object.DestroyImmediate(oldSys);
            var menuSys = new GameObject("_MenuSystems");
            menuSys.AddComponent<LocalizationBootstrap>().Configure(locTable);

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

            CreateUiPanel(canvasGo.transform, "BgBackdrop", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.07f, 1f));
            var panel = CreateUiPanel(canvasGo.transform, "MenuPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 760f), new Color(0.08f, 0.08f, 0.12f, 0.94f));

            UnityEngine.UI.Button langBtn = CreateUiButton(canvasGo.transform, "BtnLangToggle", "语言: 中文 (切至 EN)", 20, new Vector2(0.87f, 0.93f), new Vector2(340f, 54f), new Color(0.16f, 0.18f, 0.24f, 0.95f), cjkFont, out TextMeshProUGUI langLbl);

            TextMeshProUGUI titleTxt = CreateTmpText(panel.transform, "Title", "血  债    BLOOD DEBT", 56, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -104f), new Vector2(-30f, -24f), TextAlignmentOptions.Center, new Color(0.95f, 0.24f, 0.30f, 1f), cjkFont);
            TextMeshProUGUI summaryTxt = CreateTmpText(panel.transform, "ModeSummary", "模式：完整三主题征途", 22, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -162f), new Vector2(-30f, -112f), TextAlignmentOptions.Center, new Color(0.92f, 0.84f, 0.65f, 1f), cjkFont);

            UnityEngine.UI.Button fullBtn = CreateUiButton(panel.transform, "BtnFullRun", "完整三主题肉鸽征途 (T01 → T02 → T03)", 22, new Vector2(0.27f, 0.71f), new Vector2(450f, 68f), new Color(0.76f, 0.20f, 0.26f, 1f), cjkFont, out TextMeshProUGUI fullLbl);
            UnityEngine.UI.Button showcaseBtn = CreateUiButton(panel.transform, "BtnShowcase", "单关速通演示模式 (Showcase)", 22, new Vector2(0.73f, 0.71f), new Vector2(450f, 68f), new Color(0.18f, 0.20f, 0.26f, 0.92f), cjkFont, out TextMeshProUGUI showcaseLbl);

            var themeGroup = CreateUiPanel(panel.transform, "ShowcaseThemeGroup", new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 68f), new Color(0f, 0f, 0f, 0f));
            var themeBtns = new UnityEngine.UI.Button[3];
            var themeLbls = new TextMeshProUGUI[3];
            string[] themeNames = { "Theme 01 · 雨夜外城", "Theme 02 · 血染要塞", "Theme 03 · 炼金地窖" };
            for (int i = 0; i < 3; i++)
            {
                float ax = 0.17f + i * 0.33f;
                themeBtns[i] = CreateUiButton(themeGroup.transform, $"BtnTheme_{i}", themeNames[i], 20, new Vector2(ax, 0.5f), new Vector2(290f, 56f), new Color(0.18f, 0.20f, 0.26f, 0.92f), cjkFont, out themeLbls[i]);
            }

            TextMeshProUGUI seedLbl = CreateTmpText(panel.transform, "SeedLabel", "随机种子 (Seed):", 22, new Vector2(0.08f, 0.41f), new Vector2(0.36f, 0.49f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Right, Color.white, cjkFont);
            TMP_InputField seedInput = CreateTmpInputField(panel.transform, "SeedInputField", RunLaunchConfig.DefaultSeed.ToString(), new Vector2(0.52f, 0.45f), new Vector2(260f, 54f), cjkFont, out TextMeshProUGUI seedPlaceholder);
            UnityEngine.UI.Button randBtn = CreateUiButton(panel.transform, "BtnRandSeed", "随机", 22, new Vector2(0.75f, 0.45f), new Vector2(140f, 54f), new Color(0.24f, 0.26f, 0.32f, 1f), cjkFont, out TextMeshProUGUI randLbl);

            UnityEngine.UI.Button startBtn = CreateUiButton(panel.transform, "BtnStartGame", "踏入血夜 · 开始游戏", 30, new Vector2(0.5f, 0.26f), new Vector2(520f, 84f), new Color(0.80f, 0.18f, 0.24f, 1f), cjkFont, out TextMeshProUGUI startLbl);
            UnityEngine.UI.Button quitBtn = CreateUiButton(panel.transform, "BtnQuit", "退出游戏", 22, new Vector2(0.5f, 0.11f), new Vector2(280f, 54f), new Color(0.18f, 0.18f, 0.22f, 0.90f), cjkFont, out TextMeshProUGUI quitLbl);

            var presenter = canvasGo.AddComponent<MainMenuPresenter>();
            presenter.WireReferences(
                fullBtn, showcaseBtn, themeGroup, themeBtns, seedInput, randBtn, startBtn, quitBtn, summaryTxt,
                titleTxt, fullLbl, showcaseLbl, themeLbls, seedLbl, seedPlaceholder, randLbl, startLbl, quitLbl, langBtn, langLbl);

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
            Dictionary<string, Sprite[]> vfxSprites)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesDir}/Gameplay_Run.unity", OpenSceneMode.Single);

            GameObject systemsGo = GameObject.Find("_Systems");
            GameObject vfxPoolsGo = GameObject.Find("_VFX_Pools");
            GameObject camLightingRoot = GameObject.Find("_CameraAndLighting");
            GameObject uiCanvasGo = GameObject.Find("_UI_OverlayCanvas");
            GameObject playerGo = GameObject.Find("_Actors/PlayerRoot");

            if (systemsGo == null || vfxPoolsGo == null || camLightingRoot == null || uiCanvasGo == null || playerGo == null)
            {
                throw new Exception("Gameplay_Run missing expected M3 hierarchy.");
            }

            DualFormHFSM playerHfsm = playerGo.GetComponent<DualFormHFSM>();
            PoolManager poolMgr = systemsGo.GetComponent<PoolManager>();
            Light2D globalLight = GameObject.Find("GlobalLight2D")?.GetComponent<Light2D>();
            Volume postVol = GameObject.Find("PostProcessVolume")?.GetComponent<Volume>();
            Camera mainCam = Camera.main;

            // 1. LocalizationBootstrap + MapLightingDirector + CombatVfxDirector + AfterimageSpawner + AudioDirector
            var locBoot = GetOrAddComponent<LocalizationBootstrap>(systemsGo);
            locBoot.Configure(locTable);

            var lightingDir = GetOrAddComponent<MapLightingDirector>(systemsGo);
            lightingDir.Configure(globalLight, postVol, playerHfsm);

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

            // 3. ThemeWeatherRig (T01 Rain, T02 Embers, T03 Mist) inside _CameraAndLighting
            Transform oldWeather = camLightingRoot.transform.Find("ThemeWeatherRig");
            if (oldWeather != null) UnityEngine.Object.DestroyImmediate(oldWeather.gameObject);

            var weatherRigGo = new GameObject("ThemeWeatherRig");
            weatherRigGo.transform.SetParent(camLightingRoot.transform, false);
            ParticleSystem psRain = CreateWeatherParticleSystem(weatherRigGo.transform, "Weather_T01_Rain", weatherMat, 0,
                new Color(0.75f, 0.86f, 1.0f, 0.68f), 0.36f, 0.48f, 1.1f, new Vector3(24f, 1f, 1f), new Vector3(-5.5f, -15.5f, 0f), 95f, 240);
            ParticleSystem psEmbers = CreateWeatherParticleSystem(weatherRigGo.transform, "Weather_T02_Embers", weatherMat, 1,
                new Color(1.0f, 0.56f, 0.20f, 0.88f), 0.24f, 0.44f, 3.2f, new Vector3(24f, 1.2f, 1f), new Vector3(0.45f, 2.8f, 0f), 45f, 160);
            ParticleSystem psMist = CreateWeatherParticleSystem(weatherRigGo.transform, "Weather_T03_Mist", weatherMat, 2,
                new Color(0.42f, 0.94f, 0.62f, 0.32f), 1.60f, 2.60f, 4.0f, new Vector3(24f, 2.2f, 1f), new Vector3(-1.1f, 0.25f, 0f), 24f, 100);

            var weatherDir = weatherRigGo.AddComponent<ThemeWeatherDirector>();
            weatherDir.Configure(mainCam, psRain, psEmbers, psMist);

            // 4. Rebuild _UI_OverlayCanvas cleanly with full M4 bilingual HUD + Altar + MicroBarks + IntroCurtain
            for (int i = uiCanvasGo.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(uiCanvasGo.transform.GetChild(i).gameObject);
            }
            BuildM4OverlayUI(uiCanvasGo, cjkFont);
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

        private static void BuildM4OverlayUI(GameObject canvasGo, TMP_FontAsset cjkFont)
        {
            var canvas = GetOrAddComponent<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = GetOrAddComponent<CanvasScaler>(canvasGo);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            GetOrAddComponent<GraphicRaycaster>(canvasGo);

            // 1. Top-Left Vitals Panel (widened to fit bilingual EN + ZH with zero overflow)
            var topLeft = CreateUiPanel(canvasGo.transform, "TopLeftVitals", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(560f, 232f), new Color(0.05f, 0.06f, 0.09f, 0.82f));
            var hpAlertObj = CreateUiPanel(topLeft.transform, "HpAlertOutline", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f), new Color(0.96f, 0.14f, 0.22f, 0f));
            hpAlertObj.transform.SetAsFirstSibling();
            UnityEngine.UI.Image hpAlertImg = hpAlertObj.GetComponent<UnityEngine.UI.Image>();

            TextMeshProUGUI stageSeedTxt = CreateTmpText(topLeft.transform, "StageSeedText", "Act 1/3", 16, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -30f), new Vector2(-16f, -6f), TextAlignmentOptions.Left, new Color(0.75f, 0.82f, 0.92f, 1f), cjkFont);
            TextMeshProUGUI formTxt = CreateTmpText(topLeft.transform, "FormBadge", "Mordecai", 24, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -64f), new Vector2(-16f, -32f), TextAlignmentOptions.Left, new Color(1.0f, 0.78f, 0.42f, 1f), cjkFont);

            var hpBg = CreateUiPanel(topLeft.transform, "HpBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(-32f, 28f), new Color(0.14f, 0.06f, 0.08f, 0.95f));
            CreateStretchFill(hpBg.transform, "HpFill", new Color(0.84f, 0.24f, 0.26f, 1f), out RectTransform hpFillRect, out UnityEngine.UI.Image hpFillImg);
            TextMeshProUGUI hpValTxt = CreateTmpText(hpBg.transform, "HpValue", "100 / 100", 17, Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f), TextAlignmentOptions.Center, Color.white, cjkFont);

            var debtBg = CreateUiPanel(topLeft.transform, "DebtBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(-32f, 26f), new Color(0.10f, 0.05f, 0.08f, 0.95f));
            CreateStretchFill(debtBg.transform, "DebtFill", new Color(0.55f, 0.22f, 0.28f, 1f), out RectTransform debtFillRect, out UnityEngine.UI.Image debtFillImg);
            debtFillRect.anchorMax = new Vector2(0f, 1f);
            TextMeshProUGUI debtTxt = CreateTmpText(debtBg.transform, "DebtValue", "Debt 0/20", 16, Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f), TextAlignmentOptions.Center, Color.white, cjkFont);

            var bulletPips = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                var pip = CreateUiPanel(topLeft.transform, $"BulletPip_{i}", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f + i * 34f, 54f), new Vector2(22f, 22f), new Color(0.92f, 0.95f, 1f, 1f));
                bulletPips[i] = pip.GetComponent<UnityEngine.UI.Image>();
            }
            TextMeshProUGUI goldTxt = CreateTmpText(topLeft.transform, "GoldText", "Gold: 0 G", 21, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(140f, 48f), new Vector2(-16f, 80f), TextAlignmentOptions.Right, new Color(1.0f, 0.84f, 0.32f, 1f), cjkFont);
            TextMeshProUGUI relicsTxt = CreateTmpText(topLeft.transform, "RelicsText", "Relics: None", 15, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 10f), new Vector2(-16f, 44f), TextAlignmentOptions.Left, new Color(0.92f, 0.72f, 0.76f, 1f), cjkFont);

            // Top-Right Language Switch & Right-Edge Altar Direction Pulse Arrow
            UnityEngine.UI.Button hudLangBtn = CreateUiButton(canvasGo.transform, "BtnHudLangToggle", "中 / EN", 18, new Vector2(0.93f, 0.95f), new Vector2(140f, 44f), new Color(0.14f, 0.16f, 0.22f, 0.88f), cjkFont, out TextMeshProUGUI hudLangLbl);

            var altarPulseObj = CreateUiPanel(canvasGo.transform, "AltarPulsePanel", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(280f, 54f), new Color(0.12f, 0.04f, 0.06f, 0.82f));
            TextMeshProUGUI altarPulseTxt = CreateTmpText(altarPulseObj.transform, "AltarPulseText", "SACRED ALTAR ▶▶", 20, Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f), TextAlignmentOptions.Center, new Color(1.0f, 0.30f, 0.38f, 1f), cjkFont);
            altarPulseObj.SetActive(false);

            // 2. Micro-Bark Dual-Color Subtitle Bar (just above prompt banner, strictly non-blocking)
            var barkPanel = CreateUiPanel(canvasGo.transform, "MicroBarkPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 102f), new Vector2(1180f, 92f), new Color(0.03f, 0.03f, 0.05f, 0.86f));
            var barkGroup = barkPanel.AddComponent<CanvasGroup>();
            barkGroup.blocksRaycasts = false;
            barkGroup.interactable = false;
            TextMeshProUGUI barkSpeaker = CreateTmpText(barkPanel.transform, "SpeakerTag", "MORDECAI", 18, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -28f), new Vector2(-20f, -4f), TextAlignmentOptions.Center, new Color(0.902f, 0.925f, 0.961f, 1f), cjkFont);
            TextMeshProUGUI barkBody = CreateTmpText(barkPanel.transform, "BarkBody", "", 22, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 6f), new Vector2(-24f, -28f), TextAlignmentOptions.Center, Color.white, cjkFont);
            barkPanel.SetActive(false);

            // 3. Bottom Prompt Banner
            var promptBox = CreateUiPanel(canvasGo.transform, "PromptBanner", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1160f, 62f), new Color(0.05f, 0.06f, 0.09f, 0.86f));
            TextMeshProUGUI promptTxt = CreateTmpText(promptBox.transform, "PromptText", "", 21, Vector2.zero, Vector2.one, new Vector2(18f, 4f), new Vector2(-18f, -4f), TextAlignmentOptions.Center, Color.white, cjkFont);

            // 4. Center Victory / Defeat Banner
            var endPanel = CreateUiPanel(canvasGo.transform, "EndBannerPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 320f), new Color(0.04f, 0.04f, 0.06f, 0.95f));
            TextMeshProUGUI endTitle = CreateTmpText(endPanel.transform, "EndTitle", "Victory", 44, new Vector2(0f, 0.62f), new Vector2(1f, 0.96f), new Vector2(20f, 0f), new Vector2(-20f, 0f), TextAlignmentOptions.Center, new Color(1.0f, 0.80f, 0.36f, 1f), cjkFont);
            TextMeshProUGUI endSub = CreateTmpText(endPanel.transform, "EndSub", "Press [R]", 22, new Vector2(0f, 0.34f), new Vector2(1f, 0.60f), new Vector2(20f, 0f), new Vector2(-20f, 0f), TextAlignmentOptions.Center, Color.white, cjkFont);
            UnityEngine.UI.Button restartBtn = CreateUiButton(endPanel.transform, "BtnEndRestart", "再战一局 [R]", 22, new Vector2(0.30f, 0.16f), new Vector2(260f, 58f), new Color(0.76f, 0.20f, 0.26f, 1f), cjkFont, out TextMeshProUGUI restartLbl);
            UnityEngine.UI.Button menuBtn = CreateUiButton(endPanel.transform, "BtnEndMenu", "返回主菜单", 22, new Vector2(0.70f, 0.16f), new Vector2(260f, 58f), new Color(0.20f, 0.22f, 0.28f, 1f), cjkFont, out TextMeshProUGUI menuLbl);
            endPanel.SetActive(false);

            var hud = GetOrAddComponent<HudPresenter>(canvasGo);
            hud.WireReferences(
                hpFillRect, hpFillImg, hpValTxt, formTxt, debtFillRect, debtFillImg, debtTxt, bulletPips, goldTxt,
                promptBox, promptTxt, endPanel, endTitle, endSub, stageSeedTxt, relicsTxt, restartBtn, menuBtn,
                hpAlertImg, altarPulseObj, altarPulseTxt, hudLangBtn, hudLangLbl, restartLbl, menuLbl);

            // 5. Sacred Oil Altar Overlay (with italic lore footnotes)
            var altarRoot = CreateUiPanel(canvasGo.transform, "AltarOverlayPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260f, 760f), new Color(0.05f, 0.05f, 0.08f, 0.96f));
            TextMeshProUGUI altarHeader = CreateTmpText(altarRoot.transform, "AltarHeader", "Sacred Oil Altar", 32, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -62f), new Vector2(-24f, -14f), TextAlignmentOptions.Center, new Color(1.0f, 0.78f, 0.36f, 1f), cjkFont);
            TextMeshProUGUI altarVitals = CreateTmpText(altarRoot.transform, "AltarVitals", "Gold: 0 G", 21, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -102f), new Vector2(-24f, -66f), TextAlignmentOptions.Center, Color.white, cjkFont);
            TextMeshProUGUI altarQuote = CreateTmpText(altarRoot.transform, "AltarQuote", "", 18, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -146f), new Vector2(-40f, -104f), TextAlignmentOptions.Center, new Color(0.88f, 0.78f, 0.62f, 0.95f), cjkFont);

            var draftStep = CreateUiPanel(altarRoot.transform, "DraftStepContainer", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            draftStep.GetComponent<RectTransform>().offsetMin = new Vector2(24f, 24f);
            draftStep.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -152f);

            UnityEngine.UI.Button dBtn0 = CreateUiButton(draftStep.transform, "DraftCard0", "", 20, new Vector2(0.26f, 0.52f), new Vector2(540f, 470f), new Color(0.14f, 0.12f, 0.18f, 0.96f), cjkFont, out _);
            TextMeshProUGUI dTitle0 = CreateTmpText(dBtn0.transform, "Title", "Relic 1", 26, new Vector2(0f, 0.76f), new Vector2(1f, 0.96f), new Vector2(20f, 0f), new Vector2(-20f, 0f), TextAlignmentOptions.Center, new Color(1.0f, 0.78f, 0.38f, 1f), cjkFont);
            TextMeshProUGUI dDesc0 = CreateTmpText(dBtn0.transform, "Desc", "Desc", 20, new Vector2(0f, 0.32f), new Vector2(1f, 0.74f), new Vector2(24f, 0f), new Vector2(-24f, 0f), TextAlignmentOptions.TopLeft, Color.white, cjkFont);
            TextMeshProUGUI dFoot0 = CreateTmpText(dBtn0.transform, "Footnote", "", 17, new Vector2(0f, 0.05f), new Vector2(1f, 0.30f), new Vector2(24f, 0f), new Vector2(-24f, 0f), TextAlignmentOptions.BottomLeft, new Color(0.82f, 0.68f, 0.64f, 0.95f), cjkFont);

            UnityEngine.UI.Button dBtn1 = CreateUiButton(draftStep.transform, "DraftCard1", "", 20, new Vector2(0.74f, 0.52f), new Vector2(540f, 470f), new Color(0.14f, 0.12f, 0.18f, 0.96f), cjkFont, out _);
            TextMeshProUGUI dTitle1 = CreateTmpText(dBtn1.transform, "Title", "Relic 2", 26, new Vector2(0f, 0.76f), new Vector2(1f, 0.96f), new Vector2(20f, 0f), new Vector2(-20f, 0f), TextAlignmentOptions.Center, new Color(1.0f, 0.78f, 0.38f, 1f), cjkFont);
            TextMeshProUGUI dDesc1 = CreateTmpText(dBtn1.transform, "Desc", "Desc", 20, new Vector2(0f, 0.32f), new Vector2(1f, 0.74f), new Vector2(24f, 0f), new Vector2(-24f, 0f), TextAlignmentOptions.TopLeft, Color.white, cjkFont);
            TextMeshProUGUI dFoot1 = CreateTmpText(dBtn1.transform, "Footnote", "", 17, new Vector2(0f, 0.05f), new Vector2(1f, 0.30f), new Vector2(24f, 0f), new Vector2(-24f, 0f), TextAlignmentOptions.BottomLeft, new Color(0.82f, 0.68f, 0.64f, 0.95f), cjkFont);

            var forgeStep = CreateUiPanel(altarRoot.transform, "ForgeStepContainer", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            forgeStep.GetComponent<RectTransform>().offsetMin = new Vector2(24f, 24f);
            forgeStep.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -152f);

            var fBtns = new UnityEngine.UI.Button[3];
            var fLabels = new TextMeshProUGUI[3];
            var fCosts = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                float ay = 0.80f - i * 0.22f;
                var row = CreateUiPanel(forgeStep.transform, $"ForgeRow_{i}", new Vector2(0.5f, ay), new Vector2(0.5f, ay), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1140f, 108f), new Color(0.12f, 0.12f, 0.17f, 0.94f));
                fLabels[i] = CreateTmpText(row.transform, "RelicInfo", $"Relic {i}", 20, new Vector2(0f, 0f), new Vector2(0.75f, 1f), new Vector2(18f, 8f), new Vector2(-10f, -8f), TextAlignmentOptions.Left, Color.white, cjkFont);
                fBtns[i] = CreateUiButton(row.transform, "UpgradeBtn", "Forge", 19, new Vector2(0.875f, 0.5f), new Vector2(240f, 68f), new Color(0.68f, 0.24f, 0.26f, 1f), cjkFont, out fCosts[i]);
            }

            UnityEngine.UI.Button healBtn = CreateUiButton(forgeStep.transform, "BtnHealFull", "Heal 100%", 21, new Vector2(0.27f, 0.10f), new Vector2(400f, 68f), new Color(0.22f, 0.46f, 0.34f, 1f), cjkFont, out TextMeshProUGUI healLbl);
            UnityEngine.UI.Button proceedBtn = CreateUiButton(forgeStep.transform, "BtnProceedNext", "Proceed", 22, new Vector2(0.73f, 0.10f), new Vector2(440f, 68f), new Color(0.82f, 0.56f, 0.18f, 1f), cjkFont, out TextMeshProUGUI proceedLbl);

            var altarPresenter = GetOrAddComponent<AltarDraftPresenter>(canvasGo);
            altarPresenter.WireReferences(
                altarRoot, altarHeader, altarVitals, draftStep, forgeStep,
                dBtn0, dTitle0, dDesc0, dBtn1, dTitle1, dDesc1,
                fBtns, fLabels, fCosts, healBtn, healLbl, proceedBtn, proceedLbl,
                dFoot0, dFoot1, altarQuote);

            // 6. 5-Second Non-Blocking Black-Screen Intro Curtain (topmost layer)
            var introPanel = CreateUiPanel(canvasGo.transform, "IntroCurtainPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.015f, 0.015f, 0.025f, 0.94f));
            var introCg = introPanel.AddComponent<CanvasGroup>();
            introCg.blocksRaycasts = false;
            introCg.interactable = false;
            TextMeshProUGUI introL1 = CreateTmpText(introPanel.transform, "IntroLine1", "", 34, new Vector2(0.12f, 0.54f), new Vector2(0.88f, 0.72f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.902f, 0.925f, 0.961f, 1f), cjkFont);
            TextMeshProUGUI introL2 = CreateTmpText(introPanel.transform, "IntroLine2", "", 30, new Vector2(0.10f, 0.30f), new Vector2(0.90f, 0.52f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.898f, 0.141f, 0.231f, 1f), cjkFont);
            UnityEngine.UI.Button introSkipBtn = CreateUiButton(introPanel.transform, "BtnSkipIntro", "Skip", 19, new Vector2(0.84f, 0.10f), new Vector2(360f, 48f), new Color(0.14f, 0.14f, 0.18f, 0.85f), cjkFont, out TextMeshProUGUI introSkipLbl);

            var introPresenter = GetOrAddComponent<IntroSequencePresenter>(canvasGo);
            introPresenter.WireReferences(introPanel, introCg, introL1, introL2, introSkipLbl, introSkipBtn);

            var barkPresenter = GetOrAddComponent<MicroBarkPresenter>(canvasGo);
            barkPresenter.WireReferences(barkPanel, barkGroup, barkSpeaker, barkBody, introPresenter);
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

        private static UnityEngine.UI.Button CreateUiButton(
            Transform parent,
            string name,
            string label,
            float fontSize,
            Vector2 anchorCenter,
            Vector2 size,
            Color bgColor,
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
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            labelOut = CreateTmpText(go.transform, "Label", label, fontSize, Vector2.zero, Vector2.one, new Vector2(14f, 6f), new Vector2(-14f, -6f), TextAlignmentOptions.Center, Color.white, fontAsset);
            return btn;
        }

        private static TMP_InputField CreateTmpInputField(
            Transform parent,
            string name,
            string initialValue,
            Vector2 anchorCenter,
            Vector2 size,
            TMP_FontAsset fontAsset,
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

            placeholderOut = CreateTmpText(areaGo.transform, "Placeholder", "Seed...", 20, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.6f, 0.6f, 0.65f, 0.6f), fontAsset);
            TextMeshProUGUI textComp = CreateTmpText(areaGo.transform, "Text", initialValue, 22, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, Color.white, fontAsset);

            var field = go.AddComponent<TMP_InputField>();
            field.textViewport = areaRt;
            field.textComponent = textComp;
            field.placeholder = placeholderOut;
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
