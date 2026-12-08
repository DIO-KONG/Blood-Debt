using System.Collections.Generic;
using System.Text.RegularExpressions;
using BloodDebt.Core;
using BloodDebt.Editor;
using BloodDebt.Gameplay.Animation;
using BloodDebt.Level;
using BloodDebt.Presentation;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM4EditModeTests
    {
        [Test]
        public void LocalizationTableAndStaticCjkFont_Cover100PercentKeysLockedNamesAndZeroMissingGlyphs()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(BloodDebtM4Setup.LocalizationTableAssetPath);
            Assert.IsNotNull(table, "LocalizationTable.asset missing");
            Assert.IsTrue(table.ValidateCompleteness(out string err), err);

            // Verify all GDD Vol.1 §7 required keys exist
            string[] requiredKeys =
            {
                "INTRO_01", "INTRO_02",
                "STAGE_T01_ENTER", "STAGE_T02_ENTER", "STAGE_T03_ENTER",
                "BARK_DEBT_READY_01", "BARK_DEBT_READY_02",
                "BARK_WEAK_FORM_01", "BARK_WEAK_FORM_02",
                "BARK_SHATTER_HIGH_M", "BARK_SHATTER_HIGH_V",
                "BARK_CHEST_SMASH_01", "BARK_CHEST_SMASH_02",
                "BARK_DOOR_SLOWMO", "BARK_LAST_STAND", "BARK_ALTAR_RECLAIM",
                "ALTAR_NOTE_01", "ALTAR_NOTE_02", "ALTAR_NOTE_03",
                "UI_PROMPT_SHATTER_HINT", "UI_ALTAR_TITLE",
                "PROMPT_PRIEST_BUFF", "PROMPT_SENTINEL_SILVER_BREAK", "PROMPT_SENTINEL_WAVE_SHATTER",
                "PROMPT_SENTINEL_CLAW_SHATTER", "PROMPT_SENTINEL_CLANG", "PROMPT_DEBT_GOLDEN_8",
                "PROMPT_RUN_START_FMT", "HUD_RELICS_ITEM_FMT", "ALTAR_TIER_STEP_FMT", "MENU_SUBTITLE"
            };
            foreach (string k in requiredKeys)
            {
                Assert.IsTrue(table.TryGetEntry(k, out _), $"Missing GDD Vol.1 §7 key: {k}");
            }

            // Verify locked narrative names in ZH and EN
            string combinedZh = string.Empty;
            string combinedEn = string.Empty;
            foreach (var e in table.entries)
            {
                combinedZh += e.zh;
                combinedEn += e.en;
            }
            Assert.IsTrue(combinedZh.Contains("伊苏尔德·冯·卡斯坦因"), "Locked ZH Queen name missing");
            Assert.IsTrue(combinedZh.Contains("瓦莱里乌斯·博尔吉亚"), "Locked ZH Archbishop name missing");
            Assert.IsTrue(combinedZh.Contains("康拉德·冯·德拉肯"), "Locked ZH Rebel Lord name missing");
            Assert.IsTrue(combinedEn.Contains("Isolde von Carstein"), "Locked EN Queen name missing");
            Assert.IsTrue(combinedEn.Contains("Valerius Borgia"), "Locked EN Archbishop name missing");
            Assert.IsTrue(combinedEn.Contains("Konrad von Draken"), "Locked EN Rebel Lord name missing");

            // Verify Static CJK SDF font asset & saved sub-assets
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BloodDebtM4Setup.CjkFontAssetPath);
            Assert.IsNotNull(font, "BloodDebt_CJK_SDF.asset missing");
            Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode);
            Assert.AreEqual(1.0f, font.faceInfo.scale, 0.001f);

            UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(BloodDebtM4Setup.CjkFontAssetPath);
            bool hasMat = false;
            bool hasTex = false;
            foreach (var obj in subs)
            {
                if (obj is Material) hasMat = true;
                if (obj is Texture2D) hasTex = true;
            }
            Assert.IsTrue(hasMat, "Saved CJK TMP_FontAsset missing serialized Material sub-asset");
            Assert.IsTrue(hasTex, "Saved CJK TMP_FontAsset missing serialized Texture2D atlas sub-asset");

            // Verify 100% character coverage (zero Tofu boxes) across all ZH & EN entries
            var missing = new HashSet<char>();
            foreach (var entry in table.entries)
            {
                string zhClean = Regex.Replace(entry.zh, "<[^>]+>", string.Empty);
                string enClean = Regex.Replace(entry.en, "<[^>]+>", string.Empty);
                foreach (char ch in zhClean + enClean)
                {
                    if (!char.IsControl(ch) && !font.HasCharacter(ch))
                    {
                        missing.Add(ch);
                    }
                }
            }
            Assert.AreEqual(0, missing.Count, $"Missing glyphs in BloodDebt_CJK_SDF: {string.Join(",", missing)}");
        }

        [Test]
        public void ProceduralVfxShadersAudioAndVolumeProfile_AreValidWithZeroUnsupportedShaders()
        {
            string[] vfxFiles =
            {
                "vfx_muzzle_flash.png", "vfx_gunsmoke_puff.png", "vfx_sword_slash.png",
                "vfx_blood_claw.png", "vfx_shatter_ring.png", "vfx_piercing_beam.png",
                "vfx_bloodwave_crescent.png", "vfx_hit_spark.png", "vfx_blood_decals.png",
                "vfx_contact_shadow.png", "vfx_weather_particles.png"
            };
            foreach (string file in vfxFiles)
            {
                string path = $"Assets/_Project/Art/VFX/{file}";
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(imp, $"Missing VFX asset {path}");
                Assert.AreEqual(64f, imp.spritePixelsPerUnit, 0.01f, $"{file} PPU must be 64");
                Assert.AreEqual(FilterMode.Point, imp.filterMode, $"{file} must use Point filtering");
            }

            Material actorMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.ActorLitMatPath);
            Material weatherMat = AssetDatabase.LoadAssetAtPath<Material>(BloodDebtProjectSetup.WeatherParticleMatPath);
            Assert.IsNotNull(actorMat);
            Assert.IsNotNull(weatherMat);
            Assert.IsTrue(actorMat.shader.isSupported, "BloodDebt/2D/Sprite-Lit-Actor shader unsupported");
            Assert.IsTrue(weatherMat.shader.isSupported, "BloodDebt/2D/Particle-Unlit shader unsupported");

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerRoot.prefab");
            Assert.IsNotNull(playerPrefab?.GetComponent<ActorContactShadow>(), "PlayerRoot must have ActorContactShadow");

            AudioBankSO bank = AssetDatabase.LoadAssetAtPath<AudioBankSO>(BloodDebtM4Setup.AudioBankAssetPath);
            Assert.IsNotNull(bank, "AudioBank.asset missing");
            Assert.IsNotNull(bank.bgmHunterAmbience);
            Assert.IsNotNull(bank.bgmViegoFrenzy);
            Assert.IsNotNull(bank.sfxFlintlockBlast);
            Assert.IsNotNull(bank.sfxLanternShatter);
            Assert.IsNotNull(bank.sfxDoorBreachSlowmo);
            Assert.Less(bank.sfxDoorBreachSlowmo.length, 2.2f, "Door breach SFX must hit immediately without a slow cinematic riser.");
            Assert.IsNotNull(bank.sfxAltarRekindle);
            Assert.IsNotNull(bank.sfxThunderDistant);
            Assert.IsNotNull(bank.sfxHeartbeatLowHp);

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BloodDebtProjectSetup.DefaultVolumeProfilePath);
            Assert.IsNotNull(profile);
            Assert.IsTrue(profile.TryGet<Tonemapping>(out var tone));
            Assert.AreEqual(TonemappingMode.ACES, tone.mode.value, "Dark gothic profile must use ACES Tonemapping.");
            Assert.IsTrue(profile.TryGet<Bloom>(out _));
            Assert.IsTrue(profile.TryGet<Vignette>(out _));
            Assert.IsTrue(profile.TryGet<ColorAdjustments>(out _));
            Assert.IsTrue(profile.TryGet<ChromaticAberration>(out _));
            Assert.IsTrue(profile.TryGet<FilmGrain>(out var grain) && grain.intensity.overrideState);
            Assert.IsTrue(profile.TryGet<SplitToning>(out var split) && split.shadows.overrideState);
            Assert.IsTrue(profile.TryGet<LiftGammaGain>(out var lgg) && lgg.lift.overrideState);
        }

        [Test]
        public void IndoorThemeChunks_HaveSolidUniformCeilingSlabAndRestrainedAmbientLighting()
        {
            string[] themePaths =
            {
                "Assets/_Project/Configs/Themes/T01_OuterWall.asset",
                "Assets/_Project/Configs/Themes/T02_BloodFortress.asset",
                "Assets/_Project/Configs/Themes/T03_AlchemicalCrypt.asset"
            };
            foreach (string tp in themePaths)
            {
                ThemeConfigSO theme = AssetDatabase.LoadAssetAtPath<ThemeConfigSO>(tp);
                Assert.IsNotNull(theme);
                Assert.GreaterOrEqual(theme.mordecaiAmbientIntensity, 0.08f, $"{theme.name} Mordecai ambient too crushed");
                Assert.LessOrEqual(theme.mordecaiAmbientIntensity, 0.14f, $"{theme.name} Mordecai ambient too bright");
                Assert.GreaterOrEqual(theme.viegoAmbientIntensity, 0.06f, $"{theme.name} Viego ambient too crushed");
                Assert.LessOrEqual(theme.viegoAmbientIntensity, 0.11f, $"{theme.name} Viego ambient too bright");
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerRoot.prefab");
            Assert.IsNotNull(playerPrefab);
            Light2D lantern = playerPrefab.transform.Find("MordecaiVisual/LanternLight2D")?.GetComponent<Light2D>();
            Assert.IsNotNull(lantern, "LanternLight2D missing");
            Assert.GreaterOrEqual(lantern.intensity, 2.10f, "LanternLight2D intensity too dim");
            Assert.GreaterOrEqual(lantern.pointLightOuterRadius, 8.2f, "LanternLight2D radius too small");

            Light2D bloodAura = playerPrefab.transform.Find("ViegoVisual/BloodAuraLight2D")?.GetComponent<Light2D>();
            Assert.IsNotNull(bloodAura, "BloodAuraLight2D missing");
            Assert.GreaterOrEqual(bloodAura.intensity, 0.40f, "BloodAuraLight2D intensity out of range");
            Assert.LessOrEqual(bloodAura.intensity, 0.75f, "BloodAuraLight2D intensity out of range");
            Assert.GreaterOrEqual(bloodAura.pointLightOuterRadius, 2.5f, "BloodAuraLight2D radius out of range");
            Assert.LessOrEqual(bloodAura.pointLightOuterRadius, 4.0f, "BloodAuraLight2D radius out of range");

            GameObject altarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Interactables/SacredAltar.prefab");
            Light2D altarLight = altarPrefab != null ? altarPrefab.transform.Find("AltarFlameLight")?.GetComponent<Light2D>() : null;
            Assert.IsNotNull(altarLight, "SacredAltar AltarFlameLight missing");
            Assert.GreaterOrEqual(altarLight.intensity, 2.10f, "AltarFlameLight intensity too dim");
            Assert.GreaterOrEqual(altarLight.pointLightOuterRadius, 8.0f, "AltarFlameLight radius too small");

            GameObject sampleChunk = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Chunks/t01_outer_wall/t01_01_start_porch_v1.prefab");
            Assert.IsNotNull(sampleChunk);
            Transform lightsNode = sampleChunk.transform.Find("_Lights");
            Assert.IsNotNull(lightsNode, "Chunk _Lights node missing");
            Light2D[] chunkLights = lightsNode.GetComponentsInChildren<Light2D>(true);
            Assert.GreaterOrEqual(chunkLights.Length, 1, "Sample chunk expected baked ChunkLight");
            foreach (Light2D cl in chunkLights)
            {
                Assert.GreaterOrEqual(cl.intensity, 1.65f, $"ChunkLight '{cl.name}' intensity too dim");
                Assert.GreaterOrEqual(cl.pointLightOuterRadius, 7.0f, $"ChunkLight '{cl.name}' radius too small");
            }

            string[] chunkDirs =
            {
                "Assets/_Project/Prefabs/Chunks/t01_outer_wall",
                "Assets/_Project/Prefabs/Chunks/t02_blood_fortress",
                "Assets/_Project/Prefabs/Chunks/t03_alchemical_crypt"
            };
            for (int i = 0; i < chunkDirs.Length; i++)
            {
                bool expectCeiling = i > 0;
                foreach (string g in AssetDatabase.FindAssets("t:Prefab", new[] { chunkDirs[i] }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    var desc = go.GetComponent<ChunkDescriptor>();
                    var tm = go.transform.Find("Terrain_Solid").GetComponent<Tilemap>();
                    bool hasTopTile = tm.HasTile(new Vector3Int(desc.widthCells / 2, 31, 0));
                    Assert.AreEqual(expectCeiling, hasTopTile, $"Chunk {desc.chunkId} top ceiling mismatch at y=31");
                }
            }
        }
    }
}
