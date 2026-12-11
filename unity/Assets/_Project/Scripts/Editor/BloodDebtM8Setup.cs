using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BloodDebt.Editor
{
    /// <summary>
    /// Editor builder helpers for Milestone M8 (Level Overhaul, Hazards, Lore Tablets &amp; 3 Act Bosses):
    /// M8 localization keys, BossEncounterController attachment, BossHealthBarView, and LoreModalView.
    /// </summary>
    public static class BloodDebtM8Setup
    {
        public static IEnumerable<LocalizationEntry> GetM8LocalizationEntries()
        {
            return new[]
            {
                // 3 Named Act Bosses (Act I Crypt -> Act II Outer Wall -> Act III Fortress)
                L("BOSS_T03_TITLE", "禁窖守墓长 · 加文", "GAVIN, WARDEN OF THE CRYPT"),
                L("BOSS_T03_SUBTITLE", "第一幕关底镇守者 · 古王陵血骑士", "Act I Gatekeeper · Knight of the Sealed Tomb"),
                L("BOSS_T03_P2_BARK", "【加文 · 二阶段】「吹响角号，放血仆撕碎擅闯者！」", "[Gavin · Phase II] \"Sound the horn! Release the thralls!\""),

                L("BOSS_T01_TITLE", "大主教 · 瓦莱里乌斯·博尔吉亚", "ARCHBISHOP VALERIUS BORGIA"),
                L("BOSS_T01_SUBTITLE", "第二幕关底镇守者 · 教廷最高枢机与外城锁门者", "Act II Gatekeeper · Supreme Prelate of the Silver Pact"),
                L("BOSS_T01_P2_BARK", "【瓦莱里乌斯 · 圣怒】「以圣银之名净化此夜，铁闸卫队与弩手听令出击！」", "[Valerius · Phase II] \"Purify this night in Silver! Sentinels and Inquisitors, hold the gate!\""),

                L("BOSS_T02_TITLE", "叛主 · 康拉德·冯·德拉肯", "LORD KONRAD VON DRAKEN"),
                L("BOSS_T02_SUBTITLE", "第三幕终局死敌 · 弑后篡位之血翼剑士统帅", "Act III Final Nemesis · Usurper Crimson Swordlord"),
                L("BOSS_T02_P2_BARK", "【康拉德 · 血翼狂暴】「血誓已沸！在这座钟楼的血泊里彻底葬送卡斯坦因！」", "[Konrad · Phase II] \"Blood calls to blood! Bury the last shade of Carstein beneath this belfry!\""),

                L("BOSS_PHASE2_TAG", "狂暴二阶段", "PHASE II"),
                L("BOSS_DEFEATED_FMT", "【首领讨伐】{0} 已伏诛 · 掠获赏金 +{1} 金", "[BOSS SLAIN] {0} defeated · Bounty +{1} Gold"),

                // 3 Environmental Lore Tablets
                L("PROMPT_LORE_READ", "按 [E] 铭读古旧石碑", "Press [E] to Inspect Lore Tablet"),
                L("LORE_MODAL_STAMP", "—— 已永久铭刻入《血债手札》 / Recorded in Codex ——", "-- Recorded in Blood Debt Codex --"),
                L("LORE_MODAL_CLOSE", "合卷继续 [E / Esc]", "Close [E / Esc]"),

                L("LORE_T01_TITLE", "铁闸戒严诏书 · 外城残碑", "Portcullis Edict · Outer Wall Tablet"),
                L("LORE_T01_BODY", "“自今夜起，圣银教团与德拉肯军团联合封锁外城九道铁闸。凡见提青铜灯之叛徒莫德凯，格杀勿论；若其打破提灯化作古王血影，立即焚毁火药拒马以阻其势。”\n\n—— 枢机大主教 瓦莱里乌斯·博尔吉亚 手令",
                    "\"From this dusk onward, the Silver Inquisition and House Draken seal all outer portcullis gates. Slay the lantern-bearer Mordecai on sight; should he shatter his lantern and unleash the Blood Shadow, ignite the blackpowder barricades at all costs.\"\n\n-- Seal of Archbishop Valerius Borgia"),

                L("LORE_T02_TITLE", "伊苏尔德碎裂银簪 · 要塞密札", "Isolde's Shattered Hairpin · Fortress Ledger"),
                L("LORE_T02_BODY", "“王后伊苏尔德·冯·卡斯坦因并非病逝于深宫。康拉德在要塞钟楼之下拦截了她的马车，而圣油祭坛的第一缕火光，正是由她心口抽出的纯银长钉点燃。”\n\n—— 失名守夜人留在火盆灰烬下的字条",
                    "\"Queen Isolde von Carstein never succumbed to illness. Konrad ambushed her carriage beneath the fortress belfry; the very first flame of the Sacred Altars was kindled with the silver spike torn from her heart.\"\n\n-- Unsigned note hidden beside the fortress brazier"),

                L("LORE_T03_TITLE", "地窖银棺密契 · 炼金手记", "Silver Crypt Pact · Alchemist's Ledger"),
                L("LORE_T03_BODY", "“圣油提灯从不是为了拯救猎手，它只是一座微缩炼金炉：把莫德凯饮下的每一滴鲜血提纯为可被收割的‘血债’。当十层血债盈满，古王的灵魂与莫德凯的骸骨将在地窖尽头一并归位。”\n\n—— 大主教私密手稿第柒页",
                    "\"The Bronze Lantern was never forged to save the hunter; it is an alchemical alembic refining spilled gore into harvestable Blood Debt. When ten stacks boil over, both the ancient king's shade and the hunter's marrow belong to the Crypt Pact.\"\n\n-- Archbishop's Secret Codex, Folio VII"),

                // Theme Hazards FCT & Death Causes
                L("FCT_BOOM", "爆轰!", "BOOM!"),
                L("FCT_BURN", "灼烧", "BURN"),
                L("FCT_ACID", "强酸蚀骨", "ACID"),
                L("CAUSE_EXPLOSION", "黑火药爆裂殉爆", "Blackpowder Blast"),
                L("CAUSE_FLAME", "要塞铁火盆烈焰", "Fortress Brazier Flame"),
                L("CAUSE_ACID", "地窖腐蚀强酸池", "Alchemical Acid Vat")
            };
        }

        private static LocalizationEntry L(string key, string zh, string en)
        {
            return new LocalizationEntry { key = key, speaker = BarkSpeaker.None, zh = zh, en = en };
        }

        public static void WireGameplayRunM8Ui(
            GameObject systemsGo,
            GameObject uiCanvasGo,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite barFrameSprite,
            Sprite barFillSprite,
            Sprite btnCrimsonSprite,
            Sprite dividerSprite)
        {
            if (systemsGo != null)
            {
                if (systemsGo.GetComponent<BossEncounterController>() == null)
                {
                    systemsGo.AddComponent<BossEncounterController>();
                }
                EditorUtility.SetDirty(systemsGo);
            }

            if (uiCanvasGo == null) return;

            Color parchment = new Color(0.922f, 0.886f, 0.824f, 1f);
            Color gold = new Color(0.863f, 0.722f, 0.431f, 1f);
            Color crimson = new Color(0.78f, 0.14f, 0.19f, 1f);
            Color shieldTint = new Color(0.96f, 0.82f, 0.46f, 0.88f);

            // 1. Top-center Boss Health Bar (component lives on always-active uiCanvasGo!)
            Transform oldBoss = uiCanvasGo.transform.Find("BossHealthBarPanel");
            if (oldBoss != null) Object.DestroyImmediate(oldBoss.gameObject);

            var bossPanel = CreateSpriteBox(
                uiCanvasGo.transform, "BossHealthBarPanel",
                new Vector2(0.5f, 0.91f), new Vector2(0.5f, 0.91f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 84f),
                panelSprite, Image.Type.Sliced, new Color(0.96f, 0.94f, 0.92f, 0.94f));

            TextMeshProUGUI bTitle = CreateTmpText(
                bossPanel.transform, "BossTitle", "首领", 22,
                new Vector2(0.03f, 0.56f), new Vector2(0.78f, 0.96f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.MidlineLeft, gold, cjkFont);

            TextMeshProUGUI bPhase = CreateTmpText(
                bossPanel.transform, "BossPhaseTag", "狂暴二阶段", 16,
                new Vector2(0.76f, 0.56f), new Vector2(0.97f, 0.96f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.MidlineRight, new Color(1.0f, 0.36f, 0.36f, 1f), cjkFont);

            TextMeshProUGUI bSub = CreateTmpText(
                bossPanel.transform, "BossSubtitle", "", 13,
                new Vector2(0.03f, 0.36f), new Vector2(0.70f, 0.60f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.MidlineLeft, parchment, cjkFont);

            TextMeshProUGUI bVal = CreateTmpText(
                bossPanel.transform, "BossHpValue", "400 / 400", 14,
                new Vector2(0.70f, 0.36f), new Vector2(0.97f, 0.60f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.MidlineRight, parchment, cjkFont);

            var barFrame = CreateSpriteBox(
                bossPanel.transform, "BossBarFrame",
                new Vector2(0.03f, 0.12f), new Vector2(0.97f, 0.34f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                barFrameSprite, Image.Type.Sliced, Color.white);
            var bfRt = barFrame.GetComponent<RectTransform>();
            bfRt.offsetMin = Vector2.zero;
            bfRt.offsetMax = Vector2.zero;

            var hpFillGo = CreateFilledImage(barFrame.transform, "BossHpFill", barFillSprite, crimson);
            var shieldFillGo = CreateFilledImage(barFrame.transform, "BossShieldFill", barFillSprite, shieldTint);
            shieldFillGo.fillAmount = 0f;
            shieldFillGo.gameObject.SetActive(false);

            var bossBar = uiCanvasGo.GetComponent<BossHealthBarView>();
            if (bossBar == null) bossBar = uiCanvasGo.AddComponent<BossHealthBarView>();
            bossBar.WireReferences(bossPanel, bTitle, bSub, bPhase, hpFillGo, shieldFillGo, bVal);

            // 2. Gothic Lore Modal Overlay (component lives on always-active uiCanvasGo!)
            Transform oldModal = uiCanvasGo.transform.Find("LoreModalOverlay");
            if (oldModal != null) Object.DestroyImmediate(oldModal.gameObject);

            var modalOverlay = CreateSolidPanel(
                uiCanvasGo.transform, "LoreModalOverlay",
                new Color(0.01f, 0.01f, 0.015f, 0.82f), raycastTarget: true);

            var modalBox = CreateSpriteBox(
                modalOverlay.transform, "LoreModalBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960f, 540f),
                panelSprite, Image.Type.Sliced, Color.white);

            TextMeshProUGUI lTitle = CreateTmpText(
                modalBox.transform, "LoreTitle", "残碑铭文", 30,
                new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center, gold, cjkFont);

            CreateSpriteBox(
                modalBox.transform, "LoreDivider",
                new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(560f, 14f),
                dividerSprite, Image.Type.Simple, Color.white);

            TextMeshProUGUI lBody = CreateTmpText(
                modalBox.transform, "LoreBody", "", 21,
                new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.74f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center, parchment, cjkFont);

            TextMeshProUGUI lStamp = CreateTmpText(
                modalBox.transform, "LoreStamp", "", 15,
                new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.27f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center, gold, cjkFont);

            Button closeBtn = CreateButton(
                modalBox.transform, "BtnLoreClose", "合卷继续", 20,
                new Vector2(0.5f, 0.10f), new Vector2(300f, 54f),
                btnCrimsonSprite, parchment, cjkFont, out TextMeshProUGUI closeLbl);

            var loreView = uiCanvasGo.GetComponent<LoreModalView>();
            if (loreView == null) loreView = uiCanvasGo.AddComponent<LoreModalView>();
            loreView.WireReferences(modalOverlay, lTitle, lBody, lStamp, closeBtn, closeLbl);

            EditorUtility.SetDirty(uiCanvasGo);
        }

        private static GameObject CreateSolidPanel(Transform parent, string name, Color col, bool raycastTarget)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = raycastTarget;
            return go;
        }

        private static GameObject CreateSpriteBox(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 pos,
            Vector2 size,
            Sprite sprite,
            Image.Type imageType,
            Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? imageType : Image.Type.Simple;
            img.color = tint;
            return go;
        }

        private static Image CreateFilledImage(Transform parent, string name, Sprite sprite, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(4f, 4f);
            rt.offsetMax = new Vector2(-4f, -4f);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            img.color = tint;
            return img;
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
            TMP_FontAsset font)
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
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string labelText,
            float fontSize,
            Vector2 anchorPos,
            Vector2 size,
            Sprite bgSprite,
            Color textColor,
            TMP_FontAsset font,
            out TextMeshProUGUI labelOut)
        {
            var go = CreateSpriteBox(parent, name, anchorPos, anchorPos, new Vector2(0.5f, 0.5f), Vector2.zero, size, bgSprite, Image.Type.Sliced, Color.white);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            labelOut = CreateTmpText(go.transform, "Label", labelText, fontSize, Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f), TextAlignmentOptions.Center, textColor, font);
            return btn;
        }
    }
}
