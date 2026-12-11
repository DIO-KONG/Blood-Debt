using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using BloodDebt.Presentation;
using BloodDebt.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BloodDebt.Editor
{
    /// <summary>
    /// Editor builder helpers for Milestone M6:
    /// bilingual localization entries, EnemyWorldStatusBar attachment,
    /// reusable Gothic SettingsPanelView construction, MainMenu Settings wiring,
    /// and Gameplay_Run Pause / Tutorial / FCT / KillStreak / Ledger wiring.
    /// </summary>
    public static class BloodDebtM6Setup
    {
        public static IEnumerable<LocalizationEntry> GetM6LocalizationEntries()
        {
            return new[]
            {
                // MainMenu & Shared Settings
                L("MENU_SETTINGS_BTN", "系统设置", "Settings"),
                L("SET_TITLE", "系 统 设 置", "SETTINGS"),
                L("SET_MASTER_VOL", "主音量", "Master Volume"),
                L("SET_BGM_VOL", "背景音乐", "Music Volume"),
                L("SET_SFX_VOL", "战斗音效", "SFX Volume"),
                L("SET_BRIGHTNESS", "画面亮度", "Brightness"),
                L("SET_DISP_FULLSCREEN", "显示模式：无边框全屏", "Display: Borderless Fullscreen"),
                L("SET_DISP_WINDOWED_FMT", "显示模式：窗口 {0}×{1}", "Display: Windowed {0}×{1}"),
                L("SET_SHAKE_ON", "打击震屏：开启", "Screen Shake: ON"),
                L("SET_SHAKE_OFF", "打击震屏：关闭", "Screen Shake: OFF"),
                L("SET_TUTORIAL_REPLAY", "新手引导：点击重新开启", "Tutorial: Click to Re-Enable"),
                L("SET_TUTORIAL_ARMED", "新手引导：已就绪（首局触发）", "Tutorial: Armed for Next Run"),
                L("SET_RESET", "恢复默认", "Reset Defaults"),
                L("SET_BACK", "返回", "Back"),

                // Pause Menu & Controls
                L("PAUSE_TITLE", "夜 幕 暂 歇", "PAUSED"),
                L("PAUSE_RESUME", "继续讨债", "Resume"),
                L("PAUSE_RESTART", "重铸本局", "Restart Run"),
                L("PAUSE_SETTINGS", "系统设置", "Settings"),
                L("PAUSE_CONTROLS", "操作指南", "Controls"),
                L("PAUSE_MAINMENU", "返回主菜单", "Main Menu"),
                L("CTRL_TITLE", "契 约 与 操 作 指 南", "CONTROLS & PACT GUIDE"),
                L("CTRL_BODY",
                    "【A / D】或【方向键】移动    ｜    【W / 空格】跳跃（狂暴态二段跳）    ｜    【S + 空格】穿透落台\n" +
                    "【鼠标左键 / J】近战连斩（莫德凯两段短剑 · 佛耶戈三段血爪，8层血债可正面撕碎重盾）\n" +
                    "【鼠标右键 / K】圣银火铳（5发上限 · 击杀火铳手与开启木匣补弹 · 可正面击碎重盾）\n" +
                    "【左 Shift / L】翻滚（持灯无敌）/ 血影冲刺（狂暴穿怪并撞碎封路木门触发慢放）\n" +
                    "【F】摔碎圣油提灯化身佛耶戈    ｜    【E】开启宝箱 / 重燃祭坛（狂暴触箱会撞碎）\n" +
                    "【Esc / Start】暂停设置    ｜    【R】局终重开    ｜    【F9】折叠课堂演示台",
                    "[A / D] or [Arrows] Move   |   [W / Space] Jump (Viego Double-Jump)   |   [S + Space] Drop Through\n" +
                    "[LMB / J] Melee Combo (2-hit Silver Sword · 3-hit Blood Claws; breaks shields at 8+ Debt)\n" +
                    "[RMB / K] Silver Flintlock (5-shot cap · Inquisitors & Chests refill · shatters heavy shields)\n" +
                    "[L-Shift / L] Tactical Roll (i-frames) / Blood Dash (phase foes & breach cracked doors in slow-mo)\n" +
                    "[F] Shatter Lantern into Viego   |   [E] Open Chest / Relight Altar (Frenzy smashes chests)\n" +
                    "[Esc / Start] Pause & Settings   |   [R] Quick Retry   |   [F9] Toggle Showcase Console"),

                // Diegetic Tutorial
                L("TUT_BADGE_FMT", "启示 {0}/{1}", "GUIDE {0}/{1}"),
                L("TUT_STEP_0_KBM",
                    "【A / D】移动，【空格】跳跃；【左键 / J】挥砍，【右键 / K】用圣银火铳远程点杀高台火铳手（仅火铳手与宝箱补弹）。",
                    "Move with [A / D] & jump [Space]; [LMB / J] slashes while [RMB / K] snipes high-ground Inquisitors (Inquisitors & Chests refill ammo)."),
                L("TUT_STEP_0_PAD",
                    "【左摇杆】移动，【A】跳跃；【X】挥砍，【RT / RB】射出圣银火铳点杀高台敌人，【LB】开启木匣。",
                    "Move with [Left Stick], jump [A]; [X] slashes, [RT / RB] fires Flintlock, [LB] opens Chests."),
                L("TUT_STEP_1_KBM",
                    "击杀敌人积攒【血债】至 8 层以上（黄金转折点）！未满 8 层过早摔灯会导致伤害刮痧并迅速流血暴毙。",
                    "Slay foes to build 8+ Blood Debt before shattering! Transforming below 8 Debt deals weak damage and bleeds fast."),
                L("TUT_STEP_1_PAD",
                    "继续清敌积攒【血债】至 8 层以上；重盾卫兵正面格挡短剑，可用火铳破防或【B】翻滚绕背。",
                    "Build 8+ Blood Debt! Heavy shields block swords—break them with Flintlock or [B] Roll behind."),
                L("TUT_STEP_2_KBM",
                    "血债已足！按【F】摔碎提灯释放佛耶戈，用【左 Shift / L】血影冲刺撞碎木门；注意狂暴时会直接撞毁未开宝箱！",
                    "Debt ready! Press [F] to shatter lantern, then [Shift / L] Dash through cracked doors (careful: Viego smashes unopened chests!)."),
                L("TUT_STEP_2_PAD",
                    "血债已足！按【Y】摔碎提灯释放佛耶戈，用【B / LT】血影冲刺撞碎封路木门；狂暴态碰触宝箱将直接撞碎！",
                    "Debt ready! Press [Y] to shatter lantern and [B / LT] Dash through cracked doors (Viego smashes unopened chests!)."),
                L("TUT_STEP_3_KBM",
                    "狂暴态持续失血：保持连杀触发【止血锁】回血，沿血红指示一路冲至终点【圣油祭坛】按【E】或触碰夺回控制权！",
                    "Frenzy drains vitality: keep slaying to trigger Kill-Stanch heals, then reach the Sacred Altar at the far right!"),
                L("TUT_STEP_3_PAD",
                    "狂暴态持续失血：保持连杀触发【止血锁】续航，冲往右侧【圣油祭坛】重燃圣火夺回肉身与强化圣物！",
                    "Frenzy drains vitality: chain kills to stanch bleed, then push right to the Sacred Altar!"),

                // Floating Combat Text & Kill Streak
                L("FCT_BLOCKED", "格挡", "BLOCKED"),
                L("FCT_SHIELD_BREAK_FMT", "破盾 -{0}!", "BREAK -{0}!"),
                L("FCT_DEBT_GAIN_FMT", "+{0} 血债", "+{0} DEBT"),
                L("FCT_STANCHED", "止血", "STANCHED"),
                L("HUD_STREAK_FMT", "×{0} 血宴连杀", "×{0} BLOOD FEAST"),

                // Blood Debt Ledger & Cause of Death
                L("LEDGER_BODY_FMT",
                    "耗时 {0}   ｜   斩敌 {1}（精英 {2}）   ｜   最高连杀 ×{3}   ｜   巅峰血债 {4}\n" +
                    "破门 {5}   ｜   开启/撞毁宝箱 {6} / {7}   ｜   累计金币 {8}",
                    "Time {0}   |   Slain {1} (Elites {2})   |   Best Feast ×{3}   |   Peak Debt {4}\n" +
                    "Breached {5}   |   Chests Opened/Smashed {6}/{7}   |   Gold Earned {8}"),
                L("LEDGER_CAUSE_FMT", "陨落因果：{0}", "Cause of Fall: {0}"),
                L("CAUSE_BLOOD_DRAIN", "血债反噬 · 躯壳失血竭尽", "Consumed by Blood Drain"),
                L("CAUSE_SPIKES", "地窖铁刺贯穿", "Impaled on Crypt Spikes"),
                L("CAUSE_ENEMY_SHOT", "教廷铅弹贯胸", "Gunned Down by Church Shot"),
                L("CAUSE_ENEMY_MELEE", "堡垒守军利刃绝杀", "Struck Down in Melee")
            };
        }

        private static LocalizationEntry L(string key, string zh, string en)
        {
            return new LocalizationEntry { key = key, speaker = BarkSpeaker.None, zh = zh, en = en };
        }

        public static void AttachEnemyOverheadBars(string enemiesPrefabDir)
        {
            string[] enemyNames = { "BloodThrall", "Inquisitor", "SilverSentinel", "BloodBat", "BloodPriest", "BloodKnight", "BossValerius", "BossKonrad" };
            for (int i = 0; i < enemyNames.Length; i++)
            {
                string ePath = $"{enemiesPrefabDir}/{enemyNames[i]}.prefab";
                GameObject eRoot = PrefabUtility.LoadPrefabContents(ePath);
                try
                {
                    if (eRoot.GetComponent<EnemyWorldStatusBar>() == null)
                    {
                        eRoot.AddComponent<EnemyWorldStatusBar>();
                    }
                    PrefabUtility.SaveAsPrefabAsset(eRoot, ePath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(eRoot);
                }
            }
        }

        public static void WireMainMenuM6Ui(
            GameObject canvasGo,
            MainMenuPresenter presenter,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite btnDarkSprite,
            Sprite btnCrimsonSprite,
            Sprite barFrameSprite,
            Sprite barFillSprite,
            Sprite dividerSprite)
        {
            if (canvasGo == null || presenter == null) return;

            Color parchment = new Color(0.922f, 0.886f, 0.824f, 1f);
            Color gold = new Color(0.863f, 0.722f, 0.431f, 1f);

            Button settingsBtn = CreateButton(
                canvasGo.transform, "BtnMenuSettings", "系统设置", 20,
                new Vector2(0.11f, 0.93f), new Vector2(230f, 54f),
                btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI settingsLbl);

            SettingsPanelView settingsView = BuildSettingsPanel(
                canvasGo.transform, "MenuSettingsOverlay",
                cjkFont, panelSprite, btnDarkSprite, btnCrimsonSprite, barFrameSprite, barFillSprite, dividerSprite,
                parchment, gold);

            presenter.WireSettings(settingsBtn, settingsLbl, settingsView);
        }

        public static void WireGameplayRunM6Ui(
            GameObject systemsGo,
            GameObject canvasGo,
            HudPresenter hud,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite cardSprite,
            Sprite btnDarkSprite,
            Sprite btnCrimsonSprite,
            Sprite barFrameSprite,
            Sprite barFillSprite,
            Sprite dividerSprite)
        {
            if (systemsGo == null || canvasGo == null || hud == null) return;

            if (systemsGo.GetComponent<RunStatsTracker>() == null)
            {
                systemsGo.AddComponent<RunStatsTracker>();
            }

            Color parchment = new Color(0.922f, 0.886f, 0.824f, 1f);
            Color gold = new Color(0.863f, 0.722f, 0.431f, 1f);
            Color boneMuted = new Color(0.84f, 0.79f, 0.71f, 1f);

            // 1. Floating Combat Text Layer (sibling 0 so numbers stay behind modals cleanly)
            var fctGo = new GameObject("FloatingCombatTextLayer");
            fctGo.transform.SetParent(canvasGo.transform, false);
            fctGo.transform.SetAsFirstSibling();
            var fctRt = fctGo.AddComponent<RectTransform>();
            fctRt.anchorMin = Vector2.zero;
            fctRt.anchorMax = Vector2.one;
            fctRt.offsetMin = Vector2.zero;
            fctRt.offsetMax = Vector2.zero;
            var fctMgr = fctGo.AddComponent<FloatingCombatTextManager>();
            fctMgr.Configure(fctRt, cjkFont);

            // 2. Kill Streak Badge below TopLeftVitals
            var streakPanel = CreateSpriteBox(
                canvasGo.transform, "KillStreakPanel",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -278f), new Vector2(280f, 48f),
                panelSprite, Image.Type.Sliced, new Color(0.95f, 0.86f, 0.86f, 0.94f));
            TextMeshProUGUI streakTxt = CreateTmpText(
                streakPanel.transform, "KillStreakText", "×2 血宴连杀", 20,
                Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f),
                TextAlignmentOptions.Center, new Color(0.98f, 0.24f, 0.34f, 1f), cjkFont);
            streakPanel.SetActive(false);

            // 3. Upgrade EndBannerPanel -> Blood Debt Ledger
            Transform endTf = canvasGo.transform.Find("EndBannerPanel");
            TextMeshProUGUI endLedgerTxt = null;
            if (endTf != null)
            {
                var endRt = endTf.GetComponent<RectTransform>();
                if (endRt != null) endRt.sizeDelta = new Vector2(980f, 500f);

                RepositionRect(endTf.Find("EndTitle"), new Vector2(0f, 0.77f), new Vector2(1f, 0.95f), new Vector2(28f, 0f), new Vector2(-28f, 0f));
                Transform divTf = endTf.Find("EndDivider");
                if (divTf != null)
                {
                    var divRt = divTf.GetComponent<RectTransform>();
                    divRt.anchorMin = new Vector2(0.5f, 0.74f);
                    divRt.anchorMax = new Vector2(0.5f, 0.74f);
                    divRt.anchoredPosition = Vector2.zero;
                }
                RepositionRect(endTf.Find("EndSub"), new Vector2(0f, 0.61f), new Vector2(1f, 0.71f), new Vector2(28f, 0f), new Vector2(-28f, 0f));

                endLedgerTxt = CreateTmpText(
                    endTf, "EndLedgerStats", "", 20,
                    new Vector2(0f, 0.23f), new Vector2(1f, 0.60f), new Vector2(36f, 0f), new Vector2(-36f, 0f),
                    TextAlignmentOptions.Center, gold, cjkFont);

                Transform restartTf = endTf.Find("BtnEndRestart");
                if (restartTf != null)
                {
                    var rRt = restartTf.GetComponent<RectTransform>();
                    rRt.anchorMin = new Vector2(0.30f, 0.12f);
                    rRt.anchorMax = new Vector2(0.30f, 0.12f);
                }
                Transform menuTf = endTf.Find("BtnEndMenu");
                if (menuTf != null)
                {
                    var mRt = menuTf.GetComponent<RectTransform>();
                    mRt.anchorMin = new Vector2(0.70f, 0.12f);
                    mRt.anchorMax = new Vector2(0.70f, 0.12f);
                }
            }
            hud.WireM6LedgerAndStreak(streakPanel, streakTxt, endLedgerTxt);

            // 4. Diegetic Tutorial Ribbon (above MicroBarkPanel, strictly non-blocking)
            var tutPanel = CreateSpriteBox(
                canvasGo.transform, "DiegeticTutorialPanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 218f), new Vector2(1140f, 76f),
                cardSprite, Image.Type.Sliced, new Color(0.96f, 0.94f, 0.92f, 0.94f));
            var tutCg = tutPanel.AddComponent<CanvasGroup>();
            tutCg.blocksRaycasts = false;
            tutCg.interactable = false;
            TextMeshProUGUI tutBadge = CreateTmpText(
                tutPanel.transform, "TutorialBadge", "启示 1/4", 18,
                new Vector2(0f, 0f), new Vector2(0.14f, 1f), new Vector2(16f, 8f), new Vector2(-4f, -8f),
                TextAlignmentOptions.Center, gold, cjkFont);
            TextMeshProUGUI tutBody = CreateTmpText(
                tutPanel.transform, "TutorialBody", "", 18,
                new Vector2(0.14f, 0f), new Vector2(1f, 1f), new Vector2(6f, 8f), new Vector2(-20f, -8f),
                TextAlignmentOptions.Left, boneMuted, cjkFont);
            tutPanel.SetActive(false);

            var tutCtrl = canvasGo.GetComponent<DiegeticTutorialController>();
            if (tutCtrl == null) tutCtrl = canvasGo.AddComponent<DiegeticTutorialController>();
            tutCtrl.WireReferences(tutPanel, tutCg, tutBadge, tutBody);

            // 5. [Esc] Pause Menu + Nested SettingsPanelView + Controls Panel (placed above Altar/HUD, under DemoOverlay/Intro)
            var pauseRoot = CreateSolidPanel(
                canvasGo.transform, "PauseOverlayPanel",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.01f, 0.015f, 0.80f), raycastTarget: true);

            var pauseMain = CreateSpriteBox(
                pauseRoot.transform, "PauseMainBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(560f, 590f),
                panelSprite, Image.Type.Sliced, Color.white);

            TextMeshProUGUI pauseTitle = CreateTmpText(
                pauseMain.transform, "PauseTitle", "夜 幕 暂 歇", 34,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -72f), new Vector2(-24f, -20f),
                TextAlignmentOptions.Center, gold, cjkFont);
            CreateSpriteBox(
                pauseMain.transform, "PauseDivider",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -82f), new Vector2(360f, 14f),
                dividerSprite, Image.Type.Simple, Color.white);

            Button resumeBtn = CreateButton(pauseMain.transform, "BtnPauseResume", "继续讨债", 22, new Vector2(0.5f, 0.72f), new Vector2(390f, 58f), btnCrimsonSprite, parchment, cjkFont, out TextMeshProUGUI resumeLbl);
            Button restartBtn = CreateButton(pauseMain.transform, "BtnPauseRestart", "重铸本局", 21, new Vector2(0.5f, 0.58f), new Vector2(390f, 56f), btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI restartLbl);
            Button settingsBtn = CreateButton(pauseMain.transform, "BtnPauseSettings", "系统设置", 21, new Vector2(0.5f, 0.44f), new Vector2(390f, 56f), btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI settingsLbl);
            Button controlsBtn = CreateButton(pauseMain.transform, "BtnPauseControls", "操作指南", 21, new Vector2(0.5f, 0.30f), new Vector2(390f, 56f), btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI controlsLbl);
            Button mainMenuBtn = CreateButton(pauseMain.transform, "BtnPauseMainMenu", "返回主菜单", 21, new Vector2(0.5f, 0.16f), new Vector2(390f, 56f), btnDarkSprite, boneMuted, cjkFont, out TextMeshProUGUI mainMenuLbl);

            SettingsPanelView pauseSettings = BuildSettingsPanel(
                pauseRoot.transform, "PauseSettingsOverlay",
                cjkFont, panelSprite, btnDarkSprite, btnCrimsonSprite, barFrameSprite, barFillSprite, dividerSprite,
                parchment, gold);

            var controlsSub = CreateSpriteBox(
                pauseRoot.transform, "PauseControlsSubPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1060f, 560f),
                panelSprite, Image.Type.Sliced, Color.white);
            TextMeshProUGUI ctrlTitle = CreateTmpText(
                controlsSub.transform, "ControlsTitle", "契 约 与 操 作 指 南", 30,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -66f), new Vector2(-24f, -18f),
                TextAlignmentOptions.Center, gold, cjkFont);
            CreateSpriteBox(
                controlsSub.transform, "ControlsDivider",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -74f), new Vector2(560f, 14f),
                dividerSprite, Image.Type.Simple, Color.white);
            TextMeshProUGUI ctrlBody = CreateTmpText(
                controlsSub.transform, "ControlsBody", "", 19,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(38f, 102f), new Vector2(-38f, -92f),
                TextAlignmentOptions.MidlineLeft, parchment, cjkFont);
            Button ctrlBackBtn = CreateButton(
                controlsSub.transform, "BtnControlsBack", "返回", 21,
                new Vector2(0.5f, 0.11f), new Vector2(260f, 56f),
                btnCrimsonSprite, parchment, cjkFont, out TextMeshProUGUI ctrlBackLbl);
            controlsSub.SetActive(false);

            Transform introTf = canvasGo.transform.Find("IntroCurtainPanel");
            if (introTf != null)
            {
                pauseRoot.transform.SetSiblingIndex(introTf.GetSiblingIndex());
            }

            var pausePresenter = canvasGo.GetComponent<PauseMenuPresenter>();
            if (pausePresenter == null) pausePresenter = canvasGo.AddComponent<PauseMenuPresenter>();
            pausePresenter.WireReferences(
                pauseRoot, pauseMain, controlsSub, pauseSettings,
                pauseTitle,
                resumeBtn, resumeLbl,
                restartBtn, restartLbl,
                settingsBtn, settingsLbl,
                controlsBtn, controlsLbl,
                mainMenuBtn, mainMenuLbl,
                ctrlTitle, ctrlBody,
                ctrlBackBtn, ctrlBackLbl);
        }

        public static SettingsPanelView BuildSettingsPanel(
            Transform parent,
            string name,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite btnDarkSprite,
            Sprite btnCrimsonSprite,
            Sprite barFrameSprite,
            Sprite barFillSprite,
            Sprite dividerSprite,
            Color parchment,
            Color gold)
        {
            var dimOverlay = CreateSolidPanel(
                parent, name,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.01f, 0.015f, 0.78f), raycastTarget: true);

            var panel = CreateSpriteBox(
                dimOverlay.transform, "SettingsBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(920f, 700f),
                panelSprite, Image.Type.Sliced, Color.white);

            TextMeshProUGUI titleTxt = CreateTmpText(
                panel.transform, "SettingsTitle", "系 统 设 置", 32,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -66f), new Vector2(-24f, -18f),
                TextAlignmentOptions.Center, gold, cjkFont);
            CreateSpriteBox(
                panel.transform, "SettingsDivider",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -74f), new Vector2(520f, 14f),
                dividerSprite, Image.Type.Simple, Color.white);

            Slider mSlider = CreateSliderRow(panel.transform, "RowMaster", 0.80f, "主音量", 0f, 1f, 1f, barFrameSprite, barFillSprite, btnCrimsonSprite, cjkFont, parchment, gold, out TextMeshProUGUI mLbl, out TextMeshProUGUI mVal);
            Slider bSlider = CreateSliderRow(panel.transform, "RowBgm", 0.70f, "背景音乐", 0f, 1f, 1f, barFrameSprite, barFillSprite, btnCrimsonSprite, cjkFont, parchment, gold, out TextMeshProUGUI bLbl, out TextMeshProUGUI bVal);
            Slider sSlider = CreateSliderRow(panel.transform, "RowSfx", 0.60f, "战斗音效", 0f, 1f, 1f, barFrameSprite, barFillSprite, btnCrimsonSprite, cjkFont, parchment, gold, out TextMeshProUGUI sLbl, out TextMeshProUGUI sVal);
            Slider brSlider = CreateSliderRow(panel.transform, "RowBrightness", 0.50f, "画面亮度", -0.5f, 1.0f, 0f, barFrameSprite, barFillSprite, btnCrimsonSprite, cjkFont, parchment, gold, out TextMeshProUGUI brLbl, out TextMeshProUGUI brVal);

            Button dispBtn = CreateButton(panel.transform, "BtnDisplayMode", "显示模式", 19, new Vector2(0.28f, 0.36f), new Vector2(390f, 54f), btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI dispLbl);
            Button shakeBtn = CreateButton(panel.transform, "BtnScreenShake", "打击震屏", 19, new Vector2(0.72f, 0.36f), new Vector2(390f, 54f), btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI shakeLbl);
            Button langBtn = CreateButton(panel.transform, "BtnSettingsLang", "界面语言", 19, new Vector2(0.28f, 0.25f), new Vector2(390f, 54f), btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI langLbl);
            Button tutBtn = CreateButton(panel.transform, "BtnReplayTutorial", "新手引导", 19, new Vector2(0.72f, 0.25f), new Vector2(390f, 54f), btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI tutLbl);

            Button resetBtn = CreateButton(panel.transform, "BtnResetSettings", "恢复默认", 20, new Vector2(0.32f, 0.11f), new Vector2(260f, 56f), btnDarkSprite, gold, cjkFont, out TextMeshProUGUI resetLbl);
            Button backBtn = CreateButton(panel.transform, "BtnBackSettings", "返回", 22, new Vector2(0.68f, 0.11f), new Vector2(280f, 56f), btnCrimsonSprite, parchment, cjkFont, out TextMeshProUGUI backLbl);

            var view = dimOverlay.AddComponent<SettingsPanelView>();
            view.WireReferences(
                dimOverlay, titleTxt,
                mLbl, mSlider, mVal,
                bLbl, bSlider, bVal,
                sLbl, sSlider, sVal,
                brLbl, brSlider, brVal,
                dispBtn, dispLbl,
                shakeBtn, shakeLbl,
                langBtn, langLbl,
                tutBtn, tutLbl,
                resetBtn, resetLbl,
                backBtn, backLbl);

            return view;
        }

        private static Slider CreateSliderRow(
            Transform parent,
            string name,
            float anchorY,
            string labelText,
            float minVal,
            float maxVal,
            float initVal,
            Sprite barFrame,
            Sprite barFill,
            Sprite handleSprite,
            TMP_FontAsset font,
            Color parchment,
            Color gold,
            out TextMeshProUGUI labelOut,
            out TextMeshProUGUI valueOut)
        {
            var row = new GameObject(name);
            row.transform.SetParent(parent, false);
            var rowRt = row.AddComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.06f, anchorY - 0.04f);
            rowRt.anchorMax = new Vector2(0.94f, anchorY + 0.04f);
            rowRt.offsetMin = Vector2.zero;
            rowRt.offsetMax = Vector2.zero;

            labelOut = CreateTmpText(row.transform, "Label", labelText, 20, new Vector2(0f, 0f), new Vector2(0.28f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Right, parchment, font);
            valueOut = CreateTmpText(row.transform, "Value", "100%", 20, new Vector2(0.84f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, gold, font);

            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            var sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.31f, 0.20f);
            sRt.anchorMax = new Vector2(0.81f, 0.80f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            var bg = sliderGo.AddComponent<Image>();
            bg.sprite = barFrame;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = true;

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(6f, 6f);
            faRt.offsetMax = new Vector2(-6f, -6f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            var fImg = fill.AddComponent<Image>();
            fImg.sprite = barFill;
            fImg.type = Image.Type.Simple;
            fImg.color = new Color(0.82f, 0.16f, 0.24f, 1f);
            fImg.raycastTarget = false;

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(10f, 0f);
            haRt.offsetMax = new Vector2(-10f, 0f);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(22f, 36f);
            var hImg = handle.AddComponent<Image>();
            hImg.sprite = handleSprite;
            hImg.type = Image.Type.Sliced;
            hImg.color = Color.white;
            hImg.raycastTarget = true;

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.value = initVal;
            return slider;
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

            labelOut = CreateTmpText(go.transform, "Label", label, fontSize, Vector2.zero, Vector2.one, new Vector2(18f, 6f), new Vector2(-18f, -6f), TextAlignmentOptions.Center, textColor, fontAsset);
            return btn;
        }

        private static void RepositionRect(Transform tf, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            if (tf == null) return;
            var rt = tf.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }
    }
}
