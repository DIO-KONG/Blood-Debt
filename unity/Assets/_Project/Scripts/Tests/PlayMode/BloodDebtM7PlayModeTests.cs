using System.Collections;
using BloodDebt.Core;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Gameplay.Input;
using BloodDebt.Gameplay.Player;
using BloodDebt.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BloodDebt.Tests.PlayMode
{
    public class BloodDebtM7PlayModeTests
    {
        private DualFormHFSM _player;
        private PlayerController2D _motor;
        private PlayerCombat _combat;
        private BloodDebtSystem _debt;
        private PlayerInputStateMachine _input;
        private AltarDraftPresenter _altar;
        private IntroSequencePresenter _intro;

        private IEnumerator LoadGameplayRun(int seed = 20260701, int oathTier = 0)
        {
            CutscenePlayerController.SuppressAutoPlayForTests = true;
            SettingsService.SetDiskPersistenceEnabledForTests(false);
            SettingsService.MarkTutorialCompleted(true, save: false);
            GameEventBus.SetGamePaused(false);
            GameEventBus.SetLightingComparisonMode(false);
            RunLaunchConfig.ConfigureFullRun(seed, oathTier);

            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return new WaitForFixedUpdate();

            _player = Object.FindAnyObjectByType<DualFormHFSM>();
            _motor = _player != null ? _player.GetComponent<PlayerController2D>() : null;
            _combat = _player != null ? _player.GetComponent<PlayerCombat>() : null;
            _debt = _player != null ? _player.GetComponent<BloodDebtSystem>() : null;
            _input = _player != null ? _player.GetComponent<PlayerInputStateMachine>() : null;
            _altar = Object.FindAnyObjectByType<AltarDraftPresenter>();
            _intro = Object.FindAnyObjectByType<IntroSequencePresenter>();

            Assert.IsNotNull(_player);
            Assert.IsNotNull(_combat);
            Assert.IsNotNull(_debt);
            Assert.IsNotNull(_altar);

            if (_input != null) _input.ClearSimulatedOverrides();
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
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
            GameEventBus.SetLightingComparisonMode(false);
            LocalTimeScaleService.Reset();
            if (_input != null) _input.ClearSimulatedOverrides();
            MetaSaveService.SetDiskPersistenceEnabledForTests(false);
            MetaSaveService.ResetProfileForTests();
            MetaSaveService.SetDiskPersistenceEnabledForTests(true);
            SettingsService.ResetToDefaults(applyDisplay: false);
            SettingsService.SetDiskPersistenceEnabledForTests(true);
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            RunLaunchConfig.ResetToDefaults();
        }

        [UnityTest]
        public IEnumerator MetaProgressionSanctumAndSettlement_AppliesUpgradesAndUnlocksNextOathOnVictory()
        {
            MetaSaveService.SetDiskPersistenceEnabledForTests(false);
            MetaSaveService.ResetProfileForTests();
            MetaSaveService.GrantRemnants(600);

            Assert.IsTrue(MetaSaveService.TryBuyUpgrade(MetaUpgradeId.LanternCapacity));
            Assert.IsTrue(MetaSaveService.TryBuyUpgrade(MetaUpgradeId.LanternCapacity)); // +30 MaxHP -> 130
            Assert.IsTrue(MetaSaveService.TryBuyUpgrade(MetaUpgradeId.BlackpowderPouch));
            Assert.IsTrue(MetaSaveService.TryBuyUpgrade(MetaUpgradeId.BlackpowderPouch)); // +2 Ammo -> 7
            Assert.IsTrue(MetaSaveService.TryBuyUpgrade(MetaUpgradeId.AncientBloodResonance)); // +2 Starting Debt

            yield return LoadGameplayRun(20260711, oathTier: 0);

            Assert.AreEqual(130f, _player.MaxHp, 0.5f, "LanternCapacity Lv.2 must raise MaxHP to 130.");
            Assert.AreEqual(7, _combat.MaxAmmo, "BlackpowderPouch Lv.2 must expand MaxAmmo to 7.");
            Assert.AreEqual(7, _combat.CurrentAmmo);
            Assert.AreEqual(2, _debt.CurrentStacks, "AncientBloodResonance Lv.1 must grant 2 starting Blood Debt.");

            // Dynamic 7 bullet pips visible, 8th hidden
            GameObject topLeft = GameObject.Find("TopLeftVitals");
            Assert.IsNotNull(topLeft);
            Assert.IsTrue(topLeft.transform.Find("BulletPip_6").gameObject.activeSelf);
            Assert.IsFalse(topLeft.transform.Find("BulletPip_7").gameObject.activeSelf);

            int remBefore = MetaSaveService.BloodRemnants;
            _player.CompleteFinalVictory();
            yield return null;

            Assert.Greater(MetaSaveService.BloodRemnants, remBefore, "Victory must grant Blood Remnants.");
            Assert.GreaterOrEqual(MetaSaveService.HighestUnlockedOath, 1, "Clearing Oath 0 must unlock Oath I.");
            Assert.IsTrue(MetaSaveService.IsRelicUnlockedInPool(RelicId.BlackpowderShrapnel), "Clearing Oath 0 must unlock BlackpowderShrapnel.");
        }

        [UnityTest]
        public IEnumerator BloodOathScalingNewRelicsAndAltarReroll_VerifyOathEnemyHpAndThreeNewRelics()
        {
            MetaSaveService.SetDiskPersistenceEnabledForTests(false);
            MetaSaveService.ResetProfileForTests();
            MetaSaveService.GrantRemnants(800);
            Assert.IsTrue(MetaSaveService.TryUnlockRelicWithRemnants(RelicId.BlackpowderShrapnel));
            Assert.IsTrue(MetaSaveService.TryUnlockRelicWithRemnants(RelicId.CrimsonPhantomSpikes));
            Assert.IsTrue(MetaSaveService.TryUnlockRelicWithRemnants(RelicId.ConsecratedOilAegis));
            Assert.IsTrue(MetaSaveService.TryBuyUpgrade(MetaUpgradeId.SacredOilEcho)); // +15 start shield + 1 Altar Reroll

            // Launch at Blood Oath II (Enemy HP x1.35, Forge Cost +10G -> 70G, Stage Start Shield +15)
            yield return LoadGameplayRun(20260722, oathTier: 2);

            Assert.AreEqual(15f, _player.CurrentShieldHp, 0.5f, "SacredOilEcho Lv.1 must grant 15 start shield.");
            // Simulate Lv.1 unlock then verify Lv.2 Forge cost scales 60 -> 70 under Oath II (+10G penalty)
            _player.RelicInventory.ForceSetLevelForTest(RelicId.OverloadShatter, 1);
            Assert.AreEqual(70, _player.RelicInventory.GetUpgradeCost(RelicId.OverloadShatter), "Oath II must scale Lv.2 Forge cost from 60 to 70.");
            _player.RelicInventory.ResetAll();

            BloodThrallAI thrall = Object.FindAnyObjectByType<BloodThrallAI>();
            Assert.IsNotNull(thrall);
            Assert.AreEqual(Mathf.Round(40f * 1.35f), thrall.MaxHp, 1.0f, "Oath II must scale BloodThrall HP by 1.35x (40 -> 54).");

            // Test Relic #4: BlackpowderShrapnel splash damages nearby enemy
            _player.RelicInventory.ForceSetLevelForTest(RelicId.BlackpowderShrapnel, 2);
            BloodThrallAI[] thralls = Object.FindObjectsByType<BloodThrallAI>();
            Assert.GreaterOrEqual(thralls.Length, 2);
            BloodThrallAI primary = thralls[0];
            BloodThrallAI bystander = thralls[1];
            primary.transform.position = new Vector3(8.5f, 4.0f, 0f);
            bystander.transform.position = new Vector3(10.0f, 4.0f, 0f);
            float bystanderHpBefore = bystander.Hp;
            _motor.ResetMotor(new Vector3(6.0f, 4.0f, 0f), 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.SecondaryAttack);
            yield return new WaitForSeconds(0.25f);
            Assert.Less(bystander.Hp, bystanderHpBefore, "BlackpowderShrapnel splash must damage adjacent enemies on flintlock hit.");

            // Test Relic #5: CrimsonPhantomSpikes impales enemies on Viego Dash
            _player.RelicInventory.ForceSetLevelForTest(RelicId.CrimsonPhantomSpikes, 1);
            _player.ForceSetStateForTest(10, 95f);
            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.62f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);
            float hpBeforeDash = bystander.Hp;
            _motor.ResetMotor(bystander.transform.position + new Vector3(-1.4f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.DodgeDash);
            yield return new WaitForSeconds(0.22f);
            Assert.Less(bystander.Hp, hpBeforeDash, "CrimsonPhantomSpikes must impale enemies along Viego Dash path.");

            // Test Altar Reroll (SacredOilEcho Lv.1)
            _player.RekindleAtAltar(ThemeId.T01_OuterWall);
            yield return null;
            Assert.AreEqual(AltarFlowStep.DraftUnlock, _altar.CurrentStep);
            Assert.AreEqual(1, _altar.RerollsRemaining);
            RelicId firstChoice = _altar.DraftOption0Relic;
            Assert.IsTrue(_altar.TryRerollDraft());
            Assert.AreEqual(0, _altar.RerollsRemaining);
            Assert.AreNotEqual(firstChoice, _altar.DraftOption0Relic, "Altar Reroll must draw distinct relics when pool has >=4 unowned.");
        }
    }
}
