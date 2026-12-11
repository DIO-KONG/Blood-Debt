using System.Collections;
using BloodDebt.Core;
using BloodDebt.Gameplay.Input;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using BloodDebt.Presentation;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BloodDebt.Tests.PlayMode
{
    public class BloodDebtM5PlayModeTests
    {
        private RunSessionController _session;
        private DualFormHFSM _player;
        private BloodDebtSystem _debt;
        private PlayerCombat _combat;
        private PlayerInputStateMachine _input;
        private MapLightingDirector _lighting;
        private PersistentBloodPool _bloodPool;
        private ThemeWeatherDirector _weather;
        private DemoDebugOverlay _demoOverlay;
        private IntroSequencePresenter _intro;

        private IEnumerator LoadGameplayRun(int seed = 20260320)
        {
            CutscenePlayerController.SuppressAutoPlayForTests = true;
            GameEventBus.SetLightingComparisonMode(false);
            RunLaunchConfig.ConfigureFullRun(seed);
            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return new WaitForFixedUpdate();

            _session = Object.FindAnyObjectByType<RunSessionController>();
            _player = Object.FindAnyObjectByType<DualFormHFSM>();
            _debt = _player.GetComponent<BloodDebtSystem>();
            _combat = _player.GetComponent<PlayerCombat>();
            _input = _player.GetComponent<PlayerInputStateMachine>();
            _lighting = Object.FindAnyObjectByType<MapLightingDirector>();
            _bloodPool = Object.FindAnyObjectByType<PersistentBloodPool>();
            _weather = Object.FindAnyObjectByType<ThemeWeatherDirector>();
            _demoOverlay = Object.FindAnyObjectByType<DemoDebugOverlay>();
            _intro = Object.FindAnyObjectByType<IntroSequencePresenter>();

            Assert.IsNotNull(_session);
            Assert.IsNotNull(_player);
            Assert.IsNotNull(_lighting);
            Assert.IsNotNull(_bloodPool);
            Assert.IsNotNull(_weather);
            Assert.IsNotNull(_demoOverlay, "DemoDebugOverlay missing in Gameplay_Run");
            _input.ClearSimulatedOverrides();
            if (_intro != null && _intro.IsIntroActive)
            {
                _intro.SkipIntro();
                yield return null;
            }
        }

        [TearDown]
        public void TearDown()
        {
            CutscenePlayerController.SuppressAutoPlayForTests = false;
            if (_input != null) _input.ClearSimulatedOverrides();
            GameEventBus.SetLightingComparisonMode(false);
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            RunLaunchConfig.ResetToDefaults();
            LocalTimeScaleService.Reset();
            Time.timeScale = 1.0f;
        }

        [UnityTest]
        public IEnumerator DemoDebugOverlayF1ToF5_ExercisesAllHotkeysLightingComparisonAndBilingualUi()
        {
            yield return LoadGameplayRun();

            // Verify bilingual ZH/EN UI on DemoDebugOverlay panel has zero Tofu and zero overflow
            GameObject demoPanel = GameObject.Find("DemoDebugOverlayPanel");
            Assert.IsNotNull(demoPanel, "DemoDebugOverlayPanel missing in _UI_OverlayCanvas");
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            yield return null;
            AssertPanelTmpClean(demoPanel, "DemoOverlay ZH");
            LocalizationService.SetLanguage(GameLanguage.En);
            yield return null;
            AssertPanelTmpClean(demoPanel, "DemoOverlay EN");
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            yield return null;

            // F1: +5 Blood Debt twice -> 10 stacks (Awakened)
            Assert.AreEqual(0, _debt.CurrentStacks);
            _demoOverlay.TriggerF1AddBloodDebt();
            Assert.AreEqual(5, _debt.CurrentStacks);
            _demoOverlay.TriggerF1AddBloodDebt();
            Assert.AreEqual(10, _debt.CurrentStacks);
            Assert.IsTrue(_debt.IsAwakened);

            // F2: Toggle Normal-Map Dynamic Lighting vs Flat Comparison View
            Light2D globalLight = GameObject.Find("GlobalLight2D")?.GetComponent<Light2D>();
            Volume postVol = GameObject.Find("PostProcessVolume")?.GetComponent<Volume>();
            Assert.IsNotNull(globalLight);
            Assert.IsNotNull(postVol);
            Assert.IsFalse(_lighting.IsFlatComparisonViewActive);

            _demoOverlay.TriggerF2ToggleLightingComparison();
            yield return null;
            Assert.IsTrue(_lighting.IsFlatComparisonViewActive, "F2 must activate Flat Comparison View.");
            Assert.AreEqual(0f, postVol.weight, 0.01f, "Flat Comparison View must disable post-processing volume.");
            Assert.GreaterOrEqual(globalLight.intensity, 0.95f, "Flat Comparison View must raise global light to fullbright.");

            _demoOverlay.TriggerF2ToggleLightingComparison();
            yield return null;
            Assert.IsFalse(_lighting.IsFlatComparisonViewActive, "Second F2 press must restore URP 2D Normal-Map lighting.");
            Assert.AreEqual(1f, postVol.weight, 0.01f, "Restoring dynamic lighting must re-enable horror volume.");
            Assert.Less(globalLight.intensity, 0.35f, "Restored horror global ambient light must stay restrained.");

            // F3: Shatter to Viego, spend ammo & reduce HP -> F3 resets back to Mordecai + 100% HP + 5/5 bullets
            Assert.IsTrue(_combat.TrySpendBullet());
            Assert.IsTrue(_combat.TrySpendBullet());
            Assert.AreEqual(3, _combat.CurrentAmmo);
            _player.ForceSetStateForTest(10, 42f);
            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.62f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);

            _demoOverlay.TriggerF3ResetLanternAndAmmo();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerForm.Mordecai, _player.CurrentForm, "F3 must restore Mordecai form.");
            Assert.AreEqual(0, _debt.CurrentStacks, "F3 must clear Blood Debt.");
            Assert.AreEqual(_player.MaxHp, _player.CurrentHp, 0.5f, "F3 must restore 100% HP.");
            Assert.AreEqual(5, _combat.CurrentAmmo, "F3 must refill all 5 silver bullets.");

            // F5: Grant & upgrade all 3 Relics Lv.1 -> Lv.2 -> Lv.3 + Gold
            _demoOverlay.TriggerF5GrantOrUpgradeAllRelics();
            Assert.AreEqual(1, _player.RelicInventory.GetLevel(RelicId.OverloadShatter));
            Assert.AreEqual(1, _player.RelicInventory.GetLevel(RelicId.PiercingSilver));
            Assert.AreEqual(1, _player.RelicInventory.GetLevel(RelicId.BoilingBloodwave));
            Assert.GreaterOrEqual(_player.Gold, 200);

            _demoOverlay.TriggerF5GrantOrUpgradeAllRelics();
            Assert.AreEqual(2, _player.RelicInventory.GetLevel(RelicId.OverloadShatter));
            _demoOverlay.TriggerF5GrantOrUpgradeAllRelics();
            Assert.AreEqual(3, _player.RelicInventory.GetLevel(RelicId.BoilingBloodwave));

            // F4: Seamless theme cycle T03 -> T02 -> T01 -> T03
            Assert.AreEqual(ThemeId.T03_AlchemicalCrypt, _session.Stitcher.CurrentThemeId);
            _demoOverlay.TriggerF4JumpNextTheme();
            yield return null;
            Assert.AreEqual(ThemeId.T02_BloodFortress, _session.Stitcher.CurrentThemeId);
            Assert.AreEqual(ThemeId.T02_BloodFortress, _weather.ActiveWeatherTheme);

            _demoOverlay.TriggerF4JumpNextTheme();
            yield return null;
            Assert.AreEqual(ThemeId.T01_OuterWall, _session.Stitcher.CurrentThemeId);
            Assert.AreEqual(ThemeId.T01_OuterWall, _weather.ActiveWeatherTheme);

            _demoOverlay.TriggerF4JumpNextTheme();
            yield return null;
            Assert.AreEqual(ThemeId.T03_AlchemicalCrypt, _session.Stitcher.CurrentThemeId);
            Assert.AreEqual(ThemeId.T03_AlchemicalCrypt, _weather.ActiveWeatherTheme);

            // F9 panel visibility toggle
            Assert.IsTrue(_demoOverlay.IsPanelVisible);
            _demoOverlay.TogglePanelVisibility();
            Assert.IsFalse(_demoOverlay.IsPanelVisible);
            Assert.IsFalse(demoPanel.activeSelf);
            _demoOverlay.TogglePanelVisibility();
            Assert.IsTrue(_demoOverlay.IsPanelVisible);
            Assert.IsTrue(demoPanel.activeSelf);
        }

        [UnityTest]
        public IEnumerator MultiStageAnd500DecalStressTest_SixStageTransitionsAnd300CapPoolZeroErrors()
        {
            yield return LoadGameplayRun(987654);

            ThemeId[] expectedCycle =
            {
                ThemeId.T03_AlchemicalCrypt,
                ThemeId.T02_BloodFortress,
                ThemeId.T01_OuterWall,
                ThemeId.T03_AlchemicalCrypt,
                ThemeId.T02_BloodFortress,
                ThemeId.T01_OuterWall
            };

            for (int cycleStep = 0; cycleStep < expectedCycle.Length; cycleStep++)
            {
                Assert.AreEqual(expectedCycle[cycleStep], _session.Stitcher.CurrentThemeId,
                    $"Stress cycle step {cycleStep} expected theme {expectedCycle[cycleStep]}");
                Assert.AreEqual(0, _bloodPool.ActiveCount,
                    $"Stage start at step {cycleStep} must begin with 0 stale blood decals.");

                // Spawn 550 decals (> 300 cap) + combat VFX hit bursts on every stage
                for (int burst = 0; burst < 110; burst++)
                {
                    Vector2 pt = new Vector2(4.5f + (burst % 25) * 0.65f, 4.1f + (burst % 3) * 0.15f);
                    _bloodPool.SpawnBloodSplatter(pt, Vector2.right, 5);
                }
                Assert.AreEqual(300, _bloodPool.ActiveCount, "PersistentBloodPool must stay strictly capped at 300.");

                // Trigger 20 pooled hit sparks & shatter a wooden door if present
                for (int h = 0; h < 20; h++)
                {
                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = new Vector2(8f + h * 0.5f, 4.5f),
                        Direction = Vector2.right,
                        Kind = AttackKind.ViegoClaw,
                        Outcome = h % 3 == 0 ? DamageOutcome.Killed : DamageOutcome.Hit,
                        IsElite = h % 5 == 0,
                        HitstopSec = 0f,
                        ImpulseForce = 0.25f
                    });
                }

                DestructibleDoor door = Object.FindAnyObjectByType<DestructibleDoor>();
                if (door != null && !door.IsShattered)
                {
                    door.Shatter(1f);
                }

                yield return new WaitForFixedUpdate();
                yield return null;

                // Advance cleanly to next stage (and verify pool reclamation)
                if (cycleStep < expectedCycle.Length - 1)
                {
                    _demoOverlay.TriggerF4JumpNextTheme();
                    yield return null;
                    yield return new WaitForFixedUpdate();
                }
            }

            // Final clean full-run restart resets decals & stage cleanly back to T03 (Act I Crypt)
            _session.StartNewRun(20260320, RunGameMode.FullThreeThemeRun);
            yield return null;
            Assert.AreEqual(ThemeId.T03_AlchemicalCrypt, _session.Stitcher.CurrentThemeId);
            Assert.AreEqual(0, _bloodPool.ActiveCount, "Run restart must cleanly clear all 300 pooled decals.");
        }

        private static void AssertPanelTmpClean(GameObject root, string label)
        {
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(false);
            Assert.GreaterOrEqual(texts.Length, 6, $"[{label}] Expected header + 5 F1-F5 labels.");
            foreach (TMP_Text tmp in texts)
            {
                if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;
                tmp.ForceMeshUpdate(true, true);
                Assert.IsFalse(tmp.isTextOverflowing, $"[{label}] Overflow on '{tmp.name}': '{tmp.text}'");
                Assert.IsFalse(tmp.text.Contains("[MISSING:"), $"[{label}] Missing LocKey on '{tmp.name}': '{tmp.text}'");
                if (tmp.font != null)
                {
                    foreach (char ch in tmp.text)
                    {
                        if (!char.IsControl(ch))
                        {
                            Assert.IsTrue(tmp.font.HasCharacter(ch, true, true),
                                $"[{label}] Missing glyph '{ch}' on '{tmp.name}'");
                        }
                    }
                }
            }
        }
    }
}
