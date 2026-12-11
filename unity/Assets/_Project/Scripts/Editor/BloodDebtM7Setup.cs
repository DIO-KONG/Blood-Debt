using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using BloodDebt.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BloodDebt.Editor
{
    /// <summary>
    /// Editor builder helpers for Milestone M7 (True Roguelite Loop):
    /// M7 localization keys, 3 additional RelicConfigSO assets (total 6 relics on PlayerRoot),
    /// MainMenu Blood Oath selector &amp; Blood Pact Sanctum UI,
    /// and Gameplay_Run 8-pip dynamic ammo + Altar Reroll + 6-Relic Gold Forge.
    /// </summary>
    public static class BloodDebtM7Setup
    {
        public static IEnumerable<LocalizationEntry> GetM7LocalizationEntries()
        {
            return new[]
            {
                // MainMenu Sanctum & Blood Oath UI
                L("MENU_SANCTUM_BTN_FMT", "血誓祭台 · 残血 {0}", "Blood Sanctum · {0}"),
                L("MENU_CROWN_TAG", " 【血王冠冕】", " [CROWNED]"),
                L("MENU_OATH_TITLE_FMT", "血誓厄兆：{0}（已解锁最高 {1} 阶）{2}", "Blood Oath: {0} (Unlocked up to {1}){2}"),
                L("OATH_TITLE_0", "凡胎之夜（0阶）", "Oath 0 · Mortal Night"),
                L("OATH_TITLE_1", "腥风骤起（I阶）", "Oath I · Rising Gore"),
                L("OATH_TITLE_2", "圣银重铸（II阶）", "Oath II · Reforged Silver"),
                L("OATH_TITLE_3", "沸血焦渴（III阶）", "Oath III · Boiling Thirst"),
                L("OATH_TITLE_4", "噬灯黑夜（IV阶）", "Oath IV · Devouring Dark"),
                L("OATH_TITLE_5", "血债终偿（V阶）", "Oath V · Final Reckoning"),
                L("OATH_DESC_0", "标准基线难度，残血精华倍率 1.0×。完整通关后解锁 I 阶厄兆与新圣物入池。", "Standard baseline difficulty (1.0x Remnants). Clear full 3 acts to unlock Oath I & new pool Relic."),
                L("OATH_DESC_1", "敌血+20%｜前摇-12%｜锻造+10G｜残血 1.25×。通关解锁 II 阶。", "Enemy HP +20% | Windup -12% | Forge +10G | Remnants 1.25x."),
                L("OATH_DESC_2", "敌血+35%｜敌伤+8%｜前摇-16%｜失血+5%｜残血 1.50×。", "Enemy HP +35% | Dmg +8% | Windup -16% | Bleed +5% | Remnants 1.50x."),
                L("OATH_DESC_3", "敌血+50%｜敌伤+15%｜失血+20%｜祭坛仅回60%｜残血 1.75×。", "Enemy HP +50% | Dmg +15% | Bleed +20% | Altar Floor 60% | Remnants 1.75x."),
                L("OATH_DESC_4", "敌血+65%｜敌伤+22%｜失血+25%｜环境光再降15%｜残血 2.00×。", "Enemy HP +65% | Dmg +22% | Bleed +25% | Dark -15% | Remnants 2.00x."),
                L("OATH_DESC_5", "敌血+85%｜敌伤+35%｜失血+30%｜锻造+25G｜残血 2.50×（通关解锁真结局）", "Enemy HP +85% | Dmg +35% | Bleed +30% | Forge +25G | Remnants 2.50x (Unlocks True Crown)."),

                // Blood Pact Sanctum
                L("SANCTUM_TITLE", "血 誓 祭 台 · 永 恒 契 约", "BLOOD PACT SANCTUM"),
                L("SANCTUM_NONE_CLEARED", "尚未完成三幕讨债", "No Clear Yet"),
                L("SANCTUM_BALANCE_FMT", "持有残血精华：{0}   ｜   最高通关：{1}   ｜   胜利 {2} 次", "Blood Remnants: {0}   |   Best Clear: {1}   |   Victories: {2}"),
                L("SANCTUM_UPG_ROW_FMT", "{0} [{1}/{2}]\n<size=14>{3}</size>", "{0} [{1}/{2}]\n<size=14>{3}</size>"),
                L("SANCTUM_BUY_COST_FMT", "强化（{0} 精华）", "Forge ({0})"),
                L("SANCTUM_MAXED", "已至圆满", "MAXED"),
                L("SANCTUM_REL_OWNED_FMT", "{0}（已入圣物池）", "{0} (Unlocked)"),
                L("SANCTUM_REL_BUY_FMT", "解锁：{0}（{1} 精华）", "Unlock {0} ({1})"),
                L("SANCTUM_REFUND_ALL", "洗点重置（全额返还）", "Respec All (100% Refund)"),

                // 6 Permanent Upgrades
                L("META_UPG_NAME_0", "铸铁提灯增容", "Cast-Iron Lantern Capacity"),
                L("META_UPG_DESC_0", "开局最大生命值 +15/+30/+50，圣油祭坛回血底线额外 +5%/+10%/+15%。", "+15/+30/+50 Max HP and +5%/+10%/+15% Sacred Altar vitality floor."),
                L("META_UPG_NAME_1", "黑火药弹袋", "Blackpowder Pouch"),
                L("META_UPG_DESC_1", "莫德凯圣银弹匣上限由 5 发永久扩充至 6/7/8 发。", "Expands Flintlock ammo cap from 5 to 6 / 7 / 8 Silver Bullets."),
                L("META_UPG_NAME_2", "古血共鸣", "Ancient Blood Resonance"),
                L("META_UPG_DESC_2", "每幕开局自带 2/4/6 层血债，佛耶戈击杀止血锁额外延长 +0.10/0.20/0.35秒。", "Start each act with 2/4/6 Blood Debt and +0.10/0.20/0.35s Kill-Stanch."),
                L("META_UPG_NAME_3", "贪婪猎手", "Greedy Hunter"),
                L("META_UPG_DESC_3", "开启猎人宝箱金币收益 +15%/+30%/+50%；满级每次开箱必额外获赠 +1 精华。", "+15%/+30%/+50% Chest Gold; Lv.3 grants +1 Bonus Remnant per chest."),
                L("META_UPG_NAME_4", "濒死执念", "Last Stand Resolve"),
                L("META_UPG_DESC_4", "濒死强行接管额外获 15% 血盾（Lv.1）、血线下限+10%（Lv.2）、前2秒免疫失血（Lv.3）。", "Last Stand adds 15% Shield (Lv.1), +10% HP floor (Lv.2), 2s bleed immunity (Lv.3)."),
                L("META_UPG_NAME_5", "圣油余韵", "Sacred Oil Echo"),
                L("META_UPG_DESC_5", "每幕开局自带 15/25/35 点护盾，并解锁圣油祭坛圣物抉择 1/1/2 次免费重抽。", "Start each act with 15/25/35 Shield & unlock 1/1/2 Altar Draft Rerolls."),

                // 3 New Unlockable Relics
                L("META_REL_NAME_0", "黑火药爆裂弹", "Blackpowder Shrapnel"),
                L("META_REL_NAME_1", "血影残刺", "Crimson Phantom Spikes"),
                L("META_REL_NAME_2", "圣油庇护", "Consecrated Oil Aegis"),
                L("RELIC_LORE_SHRAPNEL", "<i>“教廷火药库偷出的粗粒黑火药，炸响时连城垛都在颤抖。”</i>", "<i>\"Coarse blackpowder stolen from the Inquisition armory—shatters bones in the blast.\"</i>"),
                L("RELIC_LORE_SPIKES", "<i>“掠过喉咙的猩红残影，在半秒后将叛徒彻底钉穿。”</i>", "<i>\"A crimson shadow slicing past the throat—spikes erupt half a heartbeat later.\"</i>"),
                L("RELIC_LORE_AEGIS", "<i>“提灯内残存的纯正圣油，会替持灯者挡住暗处飞来的冷箭。”</i>", "<i>\"Pure consecrated oil within the lantern deflects blades meant for the hunter.\"</i>"),

                // Altar Reroll, Aegis status & Settlement Ledger
                L("ALTAR_REROLL_FMT", "重抽圣物（剩余 {0} 次）", "Reroll Echoes ({0} Left)"),
                L("FCT_AEGIS_SHIELD", "圣盾", "AEGIS"),
                L("LEDGER_REMNANTS_FMT", "本次残血精华 +{0}（总计 {1}）", "Blood Remnants +{0} (Total {1})"),
                L("LEDGER_UNLOCK_OATH_FMT", "｜ 【新厄兆解锁】{0}", "| [UNLOCKED] {0}"),
                L("LEDGER_UNLOCK_REL_FMT", "｜ 【新圣物入池】{0}", "| [NEW RELIC] {0}"),
                L("LEDGER_TRUE_END", "｜ 【血王冠冕达成】真结局已永恒铭刻！", "| [TRUE CROWN] Final Reckoning Cleared!")
            };
        }

        private static LocalizationEntry L(string key, string zh, string en)
        {
            return new LocalizationEntry { key = key, speaker = BarkSpeaker.None, zh = zh, en = en };
        }

        public static Sprite[] ImportRelicIcons()
        {
            string[] relicFiles =
            {
                "Assets/_Project/Art/Relics/relic_overload_shatter.png",
                "Assets/_Project/Art/Relics/relic_piercing_silver.png",
                "Assets/_Project/Art/Relics/relic_boiling_bloodwave.png",
                "Assets/_Project/Art/Relics/relic_blackpowder_shrapnel.png",
                "Assets/_Project/Art/Relics/relic_crimson_spikes.png",
                "Assets/_Project/Art/Relics/relic_consecrated_aegis.png"
            };

            var result = new Sprite[relicFiles.Length];
            for (int i = 0; i < relicFiles.Length; i++)
            {
                string path = relicFiles[i];
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    imp = AssetImporter.GetAtPath(path) as TextureImporter;
                }
                if (imp != null)
                {
                    bool dirty = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                    if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                    if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; dirty = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                    if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
                    if (imp.maxTextureSize != 512) { imp.maxTextureSize = 512; dirty = true; }
                    if (dirty)
                    {
                        EditorUtility.SetDirty(imp);
                        imp.SaveAndReimport();
                    }
                }
                result[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return result;
        }

        public static void BuildAndWireSixRelicConfigs(string relicsConfigDir, string playerPrefabPath)
        {
            Sprite[] relicIcons = ImportRelicIcons();

            RelicConfigSO r0 = AssetDatabase.LoadAssetAtPath<RelicConfigSO>($"{relicsConfigDir}/OverloadShatter.asset");
            RelicConfigSO r1 = AssetDatabase.LoadAssetAtPath<RelicConfigSO>($"{relicsConfigDir}/PiercingSilver.asset");
            RelicConfigSO r2 = AssetDatabase.LoadAssetAtPath<RelicConfigSO>($"{relicsConfigDir}/BoilingBloodwave.asset");
            RelicConfigSO[] starterRelics = { r0, r1, r2 };
            for (int i = 0; i < starterRelics.Length; i++)
            {
                if (starterRelics[i] != null && relicIcons[i] != null)
                {
                    starterRelics[i].icon = relicIcons[i];
                    EditorUtility.SetDirty(starterRelics[i]);
                }
            }

            RelicConfigSO r3 = CreateOrUpdateRelic($"{relicsConfigDir}/BlackpowderShrapnel.asset", so =>
            {
                so.relicId = RelicId.BlackpowderShrapnel;
                so.displayNameZh = "黑火药爆裂弹";
                so.displayNameEn = "Blackpowder Shrapnel";
                so.accentColor = new Color(1.0f, 0.56f, 0.20f, 1f);
                so.icon = relicIcons[3];
                so.upgradeCostLv2 = 60;
                so.upgradeCostLv3 = 110;
                so.loreFootnoteKey = "RELIC_LORE_SHRAPNEL";
                so.descLv1Zh = "燧发火铳命中敌人引发 2.2 格黑火药范围溅射爆炸（24 伤）。";
                so.descLv2Zh = "溅射半径扩至 2.8 格、伤害升至 36 点。";
                so.descLv3Zh = "半径扩至 3.5 格（52 伤）并附带正面破盾冲击。";
                so.descLv1En = "Flintlock hits detonate a 2.2u blackpowder blast (24 splash dmg).";
                so.descLv2En = "Blast radius grows to 2.8u and deals 36 splash dmg.";
                so.descLv3En = "3.5u blast (52 dmg) that breaks frontal heavy shields.";
                so.lv1 = new RelicLevelParams { radiusOrRange = 2.2f, baseDamage = 24f };
                so.lv2 = new RelicLevelParams { radiusOrRange = 2.8f, baseDamage = 36f };
                so.lv3 = new RelicLevelParams { radiusOrRange = 3.5f, baseDamage = 52f };
            });

            RelicConfigSO r4 = CreateOrUpdateRelic($"{relicsConfigDir}/CrimsonPhantomSpikes.asset", so =>
            {
                so.relicId = RelicId.CrimsonPhantomSpikes;
                so.displayNameZh = "血影残刺";
                so.displayNameEn = "Crimson Phantom Spikes";
                so.accentColor = new Color(0.92f, 0.14f, 0.28f, 1f);
                so.icon = relicIcons[4];
                so.upgradeCostLv2 = 60;
                so.upgradeCostLv3 = 110;
                so.loreFootnoteKey = "RELIC_LORE_SPIKES";
                so.descLv1Zh = "佛耶戈血影冲刺穿怪时引爆 28 伤猩红穿刺（受血债加成）。";
                so.descLv2Zh = "穿刺基础伤害升至 44 并可直接正面撕碎重盾。";
                so.descLv3Zh = "穿刺基础伤害升至 64，冲刺击杀立即缩减 35% 冲刺冷却。";
                so.descLv1En = "Viego Dash impales passed enemies for 28 damage (scales with Debt).";
                so.descLv2En = "Impale damage rises to 44 and pierces heavy shields.";
                so.descLv3En = "64 impale dmg; dash kills reduce Dash cooldown by 35%.";
                so.lv1 = new RelicLevelParams { baseDamage = 28f };
                so.lv2 = new RelicLevelParams { baseDamage = 44f };
                so.lv3 = new RelicLevelParams { baseDamage = 64f };
            });

            RelicConfigSO r5 = CreateOrUpdateRelic($"{relicsConfigDir}/ConsecratedOilAegis.asset", so =>
            {
                so.relicId = RelicId.ConsecratedOilAegis;
                so.displayNameZh = "圣油庇护";
                so.displayNameEn = "Consecrated Oil Aegis";
                so.accentColor = new Color(0.98f, 0.80f, 0.34f, 1f);
                so.icon = relicIcons[5];
                so.upgradeCostLv2 = 60;
                so.upgradeCostLv3 = 110;
                so.loreFootnoteKey = "RELIC_LORE_AEGIS";
                so.descLv1Zh = "持灯期间每隔 18 秒凝结 18 点圣油护盾（上限 45% 生命）。";
                so.descLv2Zh = "充能缩短至 14 秒，每次护盾升至 28 点。";
                so.descLv3Zh = "充能缩短至 10 秒，每次护盾升至 40 点，极大幅提升探索容错。";
                so.descLv1En = "While Mordecai holds the lantern, gain 18 Shield every 18s (45% HP cap).";
                so.descLv2En = "Recharge drops to 14s and Shield rises to 28.";
                so.descLv3En = "Recharge drops to 10s and Shield rises to 40.";
                so.lv1 = new RelicLevelParams { zoneDurationSec = 18f, baseDamage = 18f, shieldCapFrac = 0.45f };
                so.lv2 = new RelicLevelParams { zoneDurationSec = 14f, baseDamage = 28f, shieldCapFrac = 0.45f };
                so.lv3 = new RelicLevelParams { zoneDurationSec = 10f, baseDamage = 40f, shieldCapFrac = 0.45f };
            });

            GameObject pRoot = PrefabUtility.LoadPrefabContents(playerPrefabPath);
            try
            {
                PlayerRelicInventory inv = pRoot.GetComponent<PlayerRelicInventory>();
                if (inv != null)
                {
                    inv.SetConfigs(new[] { r0, r1, r2, r3, r4, r5 });
                }
                PrefabUtility.SaveAsPrefabAsset(pRoot, playerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(pRoot);
            }
        }

        private static RelicConfigSO CreateOrUpdateRelic(string path, System.Action<RelicConfigSO> configure)
        {
            RelicConfigSO so = AssetDatabase.LoadAssetAtPath<RelicConfigSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<RelicConfigSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            configure?.Invoke(so);
            EditorUtility.SetDirty(so);
            return so;
        }

        public static void WireMainMenuM7Ui(
            GameObject canvasGo,
            MainMenuPresenter presenter,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite cardSprite,
            Sprite btnDarkSprite,
            Sprite btnCrimsonSprite,
            Sprite dividerSprite)
        {
            if (canvasGo == null || presenter == null) return;
            Transform menuPanelTf = canvasGo.transform.Find("MenuPanel");
            if (menuPanelTf == null) return;

            Color parchment = new Color(0.922f, 0.886f, 0.824f, 1f);
            Color gold = new Color(0.863f, 0.722f, 0.431f, 1f);
            Color crimson = new Color(0.92f, 0.24f, 0.30f, 1f);

            // 1. Blood Pact Sanctum button top-left beside Settings
            Button sanctumBtn = CreateButton(
                canvasGo.transform, "BtnBloodSanctum", "血誓祭台 · 残血 0", 19,
                new Vector2(0.32f, 0.93f), new Vector2(310f, 54f),
                btnCrimsonSprite, gold, cjkFont, out TextMeshProUGUI sanctumLbl);

            // 2. Blood Oath selector strip inside MenuPanel at y=0.56 (shares slot cleanly with ShowcaseThemeGroup!)
            var oathGroupGo = new GameObject("BloodOathGroup");
            oathGroupGo.transform.SetParent(menuPanelTf, false);
            var ogRt = oathGroupGo.AddComponent<RectTransform>();
            ogRt.anchorMin = new Vector2(0.5f, 0.56f);
            ogRt.anchorMax = new Vector2(0.5f, 0.56f);
            ogRt.pivot = new Vector2(0.5f, 0.5f);
            ogRt.anchoredPosition = Vector2.zero;
            ogRt.sizeDelta = new Vector2(980f, 76f);

            Button prevBtn = CreateButton(oathGroupGo.transform, "BtnOathPrev", "◀", 22, new Vector2(0.06f, 0.5f), new Vector2(72f, 54f), btnDarkSprite, gold, cjkFont, out _);
            TextMeshProUGUI oathTitle = CreateTmpText(oathGroupGo.transform, "OathTitle", "血誓厄兆：凡胎之夜", 20, new Vector2(0.11f, 0.50f), new Vector2(0.89f, 0.98f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, crimson, cjkFont);
            TextMeshProUGUI oathDesc = CreateTmpText(oathGroupGo.transform, "OathDesc", "", 15, new Vector2(0.11f, 0.02f), new Vector2(0.89f, 0.50f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, parchment, cjkFont);
            Button nextBtn = CreateButton(oathGroupGo.transform, "BtnOathNext", "▶", 22, new Vector2(0.94f, 0.5f), new Vector2(72f, 54f), btnDarkSprite, gold, cjkFont, out _);

            // 3. Full Blood Pact Sanctum Overlay Panel
            var dimOverlay = CreateSolidPanel(
                canvasGo.transform, "BloodPactSanctumOverlay",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.01f, 0.015f, 0.84f), raycastTarget: true);

            var box = CreateSpriteBox(
                dimOverlay.transform, "SanctumBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1260f, 820f),
                panelSprite, Image.Type.Sliced, Color.white);

            TextMeshProUGUI sTitle = CreateTmpText(box.transform, "SanctumTitle", "血 誓 祭 台", 32, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -64f), new Vector2(-28f, -18f), TextAlignmentOptions.Center, gold, cjkFont);
            CreateSpriteBox(box.transform, "SanctumDivider", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(620f, 14f), dividerSprite, Image.Type.Simple, Color.white);
            TextMeshProUGUI sBalance = CreateTmpText(box.transform, "SanctumBalance", "持有残血精华：0", 20, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -110f), new Vector2(-28f, -80f), TextAlignmentOptions.Center, parchment, cjkFont);

            var upgInfos = new TextMeshProUGUI[6];
            var upgBtns = new Button[6];
            var upgLbls = new TextMeshProUGUI[6];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float ax = col == 0 ? 0.26f : 0.74f;
                float ay = 0.75f - row * 0.175f;
                var card = CreateSpriteBox(box.transform, $"UpgradeCard_{i}", new Vector2(ax, ay), new Vector2(ax, ay), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(576f, 126f), cardSprite, Image.Type.Sliced, Color.white);
                upgInfos[i] = CreateTmpText(card.transform, "Info", "强化", 17, new Vector2(0f, 0f), new Vector2(0.68f, 1f), new Vector2(16f, 10f), new Vector2(-6f, -10f), TextAlignmentOptions.MidlineLeft, parchment, cjkFont);
                upgBtns[i] = CreateButton(card.transform, "BuyBtn", "强化", 16, new Vector2(0.84f, 0.5f), new Vector2(162f, 58f), btnCrimsonSprite, gold, cjkFont, out upgLbls[i]);
            }

            var relBtns = new Button[3];
            var relLbls = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                float ax = 0.20f + i * 0.30f;
                relBtns[i] = CreateButton(box.transform, $"RelicUnlockBtn_{i}", "解锁圣物", 16, new Vector2(ax, 0.22f), new Vector2(360f, 54f), btnDarkSprite, parchment, cjkFont, out relLbls[i]);
            }

            Button refundBtn = CreateButton(box.transform, "BtnSanctumRefund", "洗点重置", 19, new Vector2(0.32f, 0.09f), new Vector2(320f, 56f), btnDarkSprite, gold, cjkFont, out TextMeshProUGUI refundLbl);
            Button backBtn = CreateButton(box.transform, "BtnSanctumBack", "返回", 21, new Vector2(0.68f, 0.09f), new Vector2(260f, 56f), btnCrimsonSprite, parchment, cjkFont, out TextMeshProUGUI backLbl);

            var sanctumView = dimOverlay.AddComponent<BloodPactSanctumView>();
            sanctumView.WireReferences(
                dimOverlay, sTitle, sBalance,
                upgInfos, upgBtns, upgLbls,
                relBtns, relLbls,
                refundBtn, refundLbl,
                backBtn, backLbl);

            presenter.WireM7MetaAndOath(oathGroupGo, prevBtn, nextBtn, oathTitle, oathDesc, sanctumBtn, sanctumLbl, sanctumView);
        }

        public static void WireGameplayRunM7Ui(
            GameObject canvasGo,
            HudPresenter hud,
            AltarDraftPresenter altarPresenter,
            TMP_FontAsset cjkFont,
            Sprite cardSprite,
            Sprite btnDarkSprite,
            Sprite btnCrimsonSprite,
            Sprite bulletPipSprite)
        {
            if (canvasGo == null) return;

            Color parchment = new Color(0.922f, 0.886f, 0.824f, 1f);
            Color gold = new Color(0.863f, 0.722f, 0.431f, 1f);

            // 1. Expand HUD Bullet Pips from 5 -> 8 (compact 24px step, pips 5..7 start hidden unless BlackpowderPouch upgraded)
            Transform topLeftTf = canvasGo.transform.Find("TopLeftVitals");
            if (topLeftTf != null && hud != null)
            {
                var pips = new Image[8];
                for (int i = 0; i < 8; i++)
                {
                    Transform existing = topLeftTf.Find($"BulletPip_{i}");
                    GameObject pipGo;
                    if (existing != null)
                    {
                        pipGo = existing.gameObject;
                        var rt = pipGo.GetComponent<RectTransform>();
                        rt.anchoredPosition = new Vector2(22f + i * 24f, 52f);
                        rt.sizeDelta = new Vector2(18f, 28f);
                    }
                    else
                    {
                        pipGo = new GameObject($"BulletPip_{i}");
                        pipGo.transform.SetParent(topLeftTf, false);
                        var rt = pipGo.AddComponent<RectTransform>();
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.zero;
                        rt.pivot = Vector2.zero;
                        rt.anchoredPosition = new Vector2(22f + i * 24f, 52f);
                        rt.sizeDelta = new Vector2(18f, 28f);
                        var img = pipGo.AddComponent<Image>();
                        img.sprite = bulletPipSprite;
                        img.type = Image.Type.Simple;
                        img.preserveAspect = true;
                        img.color = new Color(0.92f, 0.95f, 1.0f, 1f);
                        img.raycastTarget = false;
                        pipGo.SetActive(false);
                    }
                    pips[i] = pipGo.GetComponent<Image>();
                }

                // Shift GoldText left edge to 235px so 8 pips never overlap GoldText
                Transform goldTf = topLeftTf.Find("GoldText");
                if (goldTf != null)
                {
                    var gRt = goldTf.GetComponent<RectTransform>();
                    gRt.offsetMin = new Vector2(235f, 50f);
                }

                // Update serialized bulletPips array cleanly via SerializedObject
                SerializedObject so = new SerializedObject(hud);
                SerializedProperty pipsProp = so.FindProperty("bulletPips");
                if (pipsProp != null)
                {
                    pipsProp.arraySize = 8;
                    for (int i = 0; i < 8; i++)
                    {
                        pipsProp.GetArrayElementAtIndex(i).objectReferenceValue = pips[i];
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 2. Expand AltarDraftPresenter with Reroll button + 6-Relic 2x3 Forge Grid
            Transform altarTf = canvasGo.transform.Find("AltarOverlayPanel");
            if (altarTf != null && altarPresenter != null)
            {
                Transform draftTf = altarTf.Find("DraftStepContainer");
                Button rerollBtn = null;
                TextMeshProUGUI rerollLbl = null;
                if (draftTf != null)
                {
                    rerollBtn = CreateButton(draftTf, "BtnAltarReroll", "重抽圣物", 18, new Vector2(0.5f, 0.06f), new Vector2(320f, 50f), btnDarkSprite, gold, cjkFont, out rerollLbl);
                    rerollBtn.gameObject.SetActive(false);
                }

                Transform forgeTf = altarTf.Find("ForgeStepContainer");
                if (forgeTf != null)
                {
                    var rowObjs = new GameObject[6];
                    var allBtns = new Button[6];
                    var allIcons = new Image[6];
                    var allLabels = new TextMeshProUGUI[6];
                    var allCosts = new TextMeshProUGUI[6];

                    for (int i = 0; i < 6; i++)
                    {
                        int col = i / 3; // col 0: relics 0..2, col 1: relics 3..5
                        int row = i % 3;
                        float ax = col == 0 ? 0.255f : 0.745f;
                        float ay = 0.80f - row * 0.23f;

                        Transform existingRow = forgeTf.Find($"ForgeRow_{i}");
                        GameObject rowGo;
                        if (existingRow != null)
                        {
                            rowGo = existingRow.gameObject;
                            var rt = rowGo.GetComponent<RectTransform>();
                            rt.anchorMin = new Vector2(ax, ay);
                            rt.anchorMax = new Vector2(ax, ay);
                            rt.anchoredPosition = Vector2.zero;
                            rt.sizeDelta = new Vector2(582f, 118f);

                            allIcons[i] = EnsureForgeRowIcon(rowGo.transform);

                            Transform infoTf = existingRow.Find("RelicInfo");
                            allLabels[i] = infoTf != null ? infoTf.GetComponent<TextMeshProUGUI>() : null;
                            if (allLabels[i] != null)
                            {
                                allLabels[i].fontSize = 15f;
                                var lRt = allLabels[i].GetComponent<RectTransform>();
                                lRt.anchorMin = new Vector2(0f, 0f);
                                lRt.anchorMax = new Vector2(0.67f, 1f);
                                lRt.offsetMin = new Vector2(86f, 8f);
                                lRt.offsetMax = new Vector2(-6f, -8f);
                            }

                            Transform uBtnTf = existingRow.Find("UpgradeBtn");
                            if (uBtnTf != null)
                            {
                                allBtns[i] = uBtnTf.GetComponent<Button>();
                                var bRt = uBtnTf.GetComponent<RectTransform>();
                                bRt.anchorMin = new Vector2(0.835f, 0.5f);
                                bRt.anchorMax = new Vector2(0.835f, 0.5f);
                                bRt.sizeDelta = new Vector2(166f, 62f);
                                Transform lblTf = uBtnTf.Find("Label");
                                allCosts[i] = lblTf != null ? lblTf.GetComponent<TextMeshProUGUI>() : null;
                                if (allCosts[i] != null) allCosts[i].fontSize = 15f;
                            }
                        }
                        else
                        {
                            rowGo = CreateSpriteBox(forgeTf, $"ForgeRow_{i}", new Vector2(ax, ay), new Vector2(ax, ay), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(582f, 118f), cardSprite, Image.Type.Sliced, Color.white);
                            allIcons[i] = EnsureForgeRowIcon(rowGo.transform);
                            allLabels[i] = CreateTmpText(rowGo.transform, "RelicInfo", "圣物", 15, new Vector2(0f, 0f), new Vector2(0.67f, 1f), new Vector2(86f, 8f), new Vector2(-6f, -8f), TextAlignmentOptions.Left, parchment, cjkFont);
                            allBtns[i] = CreateButton(rowGo.transform, "UpgradeBtn", "锻造", 15, new Vector2(0.835f, 0.5f), new Vector2(166f, 62f), btnCrimsonSprite, parchment, cjkFont, out allCosts[i]);
                            rowGo.SetActive(false);
                        }
                        rowObjs[i] = rowGo;
                    }

                    altarPresenter.WireM7Altar(rerollBtn, rerollLbl, rowObjs, allBtns, allLabels, allCosts);

                    Transform dIconTf0 = draftTf != null ? draftTf.Find("DraftCard0/RelicIcon") : null;
                    Transform dIconTf1 = draftTf != null ? draftTf.Find("DraftCard1/RelicIcon") : null;
                    Image dIcon0 = dIconTf0 != null ? dIconTf0.GetComponent<Image>() : null;
                    Image dIcon1 = dIconTf1 != null ? dIconTf1.GetComponent<Image>() : null;
                    altarPresenter.WireRelicIcons(dIcon0, dIcon1, allIcons);
                }
            }
        }

        private static Image EnsureForgeRowIcon(Transform rowTransform)
        {
            Transform existing = rowTransform.Find("RelicIcon");
            GameObject iconGo = existing != null ? existing.gameObject : new GameObject("RelicIcon");
            iconGo.transform.SetParent(rowTransform, false);
            var rt = iconGo.GetComponent<RectTransform>();
            if (rt == null) rt = iconGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.075f, 0.5f);
            rt.anchorMax = new Vector2(0.075f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(68f, 68f);

            var img = iconGo.GetComponent<Image>();
            if (img == null) img = iconGo.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = Color.white;
            return img;
        }

        private static GameObject CreateSolidPanel(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta,
            Color color, bool raycastTarget)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return go;
        }

        private static GameObject CreateSpriteBox(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta,
            Sprite sprite, Image.Type imgType, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = imgType;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static TextMeshProUGUI CreateTmpText(
            Transform parent, string name, string text, float fontSize,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            TextAlignmentOptions align, Color color, TMP_FontAsset fontAsset)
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

        private static Button CreateButton(
            Transform parent, string name, string label, float fontSize,
            Vector2 anchorCenter, Vector2 size, Sprite frameSprite,
            Color textColor, TMP_FontAsset fontAsset, out TextMeshProUGUI labelOut)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorCenter;
            rt.anchorMax = anchorCenter;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = frameSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<Button>();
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

            labelOut = CreateTmpText(go.transform, "Label", label, fontSize, Vector2.zero, Vector2.one, new Vector2(14f, 6f), new Vector2(-14f, -6f), TextAlignmentOptions.Center, textColor, fontAsset);
            return btn;
        }
    }
}
