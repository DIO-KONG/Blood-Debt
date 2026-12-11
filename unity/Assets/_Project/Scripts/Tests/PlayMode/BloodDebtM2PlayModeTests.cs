using System.Collections;
using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Gameplay.Input;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using BloodDebt.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BloodDebt.Tests.PlayMode
{
    public class BloodDebtM2PlayModeTests
    {
        private RunSessionController _session;
        private DualFormHFSM _player;
        private PlayerController2D _motor;
        private PlayerInputStateMachine _input;
        private BloodDebtSystem _debt;
        private PlayerCombat _combat;

        private IEnumerator LoadCleanGameplayScene()
        {
            CutscenePlayerController.SuppressAutoPlayForTests = true;
            RunLaunchConfig.ConfigureShowcase(ThemeId.T01_OuterWall, RunLaunchConfig.DefaultSeed);
            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return new WaitForFixedUpdate();

            _session = Object.FindAnyObjectByType<RunSessionController>();
            _player = Object.FindAnyObjectByType<DualFormHFSM>();
            Assert.IsNotNull(_session, "RunSessionController missing in Gameplay_Run");
            Assert.IsNotNull(_player, "DualFormHFSM missing in Gameplay_Run");

            _motor = _player.GetComponent<PlayerController2D>();
            _input = _player.GetComponent<PlayerInputStateMachine>();
            _debt = _player.GetComponent<BloodDebtSystem>();
            _combat = _player.GetComponent<PlayerCombat>();
            _input.ClearSimulatedOverrides();
        }

        [TearDown]
        public void TearDown()
        {
            CutscenePlayerController.SuppressAutoPlayForTests = false;
            if (_input != null)
            {
                _input.ClearSimulatedOverrides();
            }
            RunLaunchConfig.ResetToDefaults();
            LocalTimeScaleService.Reset();
            Time.timeScale = 1.0f;
        }

        [UnityTest]
        public IEnumerator InputAndAnimationStateMachines_HandleBufferDropThroughComboAndShatterInterrupt()
        {
            yield return LoadCleanGameplayScene();

            Assert.AreEqual(PlayerForm.Mordecai, _player.CurrentForm);
            Assert.IsTrue(_motor.IsGrounded);
            Assert.AreEqual("idle", _player.ActiveAnimator.CurrentAction);

            // 1. Pre-land Jump Buffer test + S+Space OneWay Drop-Through test
            // Place player cleanly above t01_02 y=6 one-way platform away from the thrall at x=25.5
            _motor.ResetMotor(new Vector3(23.0f, 7.25f, 0f), 1);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            for (int i = 0; i < 15 && !_motor.IsGrounded; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(_motor.IsGroundedOnOneWayOnly, "Player should be standing cleanly on OneWay platform.");

            _input.SetSimulatedMove(new Vector2(0f, -1f), false);
            _input.SimulatePress(PlayerInputCommand.Jump, explicitUpKey: false); // S + Space
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Less(_motor.VerticalVelocity, 0f, "S+Space on OneWay must drop downward, never jump upward.");

            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            _input.ClearSimulatedOverrides();
            Assert.Less(_player.transform.position.y, 6.2f, "Player must pass cleanly underneath OneWay platform.");

            // Land back on y=4 solid floor
            for (int i = 0; i < 30 && !_motor.IsGrounded; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(_motor.IsGroundedOnSolid);

            // 2. Pre-land jump buffer (0.16u drop = ~0.07s < 0.12s buffer window)
            _motor.ResetMotor(new Vector3(6.0f, 4.16f, 0f), 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.Jump, explicitUpKey: true);
            for (int i = 0; i < 14; i++) yield return new WaitForFixedUpdate();
            Assert.Greater(_player.transform.position.y, 4.8f, "Jump buffer pressed just before landing must fire immediately upon landing.");

            // Land cleanly at safe porch
            _motor.ResetMotor(new Vector3(4.5f, 4.0f, 0f), 1);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            // 3. Mordecai SlashA -> SlashB combo animation speed, inter-attack fatigue, & clean recovery to Idle
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerActionState.SlashA, _player.CurrentState);
            Assert.AreEqual("mordecai_anim_slash_a", _player.ActiveAnimator.CurrentClipName);
            Assert.Greater(_player.ActiveAnimator.CurrentBaseSpeed, 1.8f, "Long raw slash clip must play sped-up to fit combat window.");

            // Wait into cancel window (>= 0.32s) then buffer SlashB
            yield return new WaitForSeconds(0.35f);
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerActionState.SlashB, _player.CurrentState);
            Assert.AreEqual("mordecai_anim_slash_b", _player.ActiveAnimator.CurrentClipName);

            yield return new WaitForSeconds(0.58f);
            Assert.AreEqual(PlayerActionState.Idle, _player.CurrentState, "Combo must recover cleanly back to Idle without locking Animator.");
            Assert.AreEqual("idle", _player.ActiveAnimator.CurrentAction);
            Assert.Greater(_player.MordecaiMeleeFatigueRemainingSec, 0.10f, "Mordecai must enter inter-attack fatigue after SlashB.");

            // Pressing attack immediately during fatigue must not trigger SlashA yet
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerActionState.Idle, _player.CurrentState, "Mordecai fatigue must delay immediate follow-up swing.");

            // Wait for fatigue to expire cleanly before proceeding
            yield return new WaitForSeconds(0.48f);
            _input.FlushAllBuffers();

            // 4. Universal [F] Shatter interrupt mid-attack -> Transform -> Viego Roar -> Claw 3-hit & Double Jump
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerActionState.SlashA, _player.CurrentState);

            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerActionState.Transform, _player.CurrentState);
            Assert.AreEqual("mordecai_anim_transform", _player.ActiveAnimator.CurrentClipName);

            yield return new WaitForSeconds(0.60f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);
            Assert.AreEqual("roar", _player.ActiveAnimator.CurrentAction);

            // Wait for Roar to settle and test Viego 3-hit claw + double jump
            yield return new WaitForSeconds(0.32f);
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerActionState.Claw1, _player.CurrentState);
            yield return new WaitForSeconds(0.17f);
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerActionState.Claw2, _player.CurrentState);
            yield return new WaitForSeconds(0.17f);
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(PlayerActionState.Claw3, _player.CurrentState);
            yield return new WaitForSeconds(0.45f);

            // Viego double jump reaches >= 5.5u above y=4 floor
            float maxY = _player.transform.position.y;
            _input.SimulatePress(PlayerInputCommand.Jump);
            for (int i = 0; i < 18; i++)
            {
                maxY = Mathf.Max(maxY, _player.transform.position.y);
                yield return new WaitForFixedUpdate();
            }
            _input.SimulatePress(PlayerInputCommand.Jump);
            for (int i = 0; i < 24; i++)
            {
                maxY = Mathf.Max(maxY, _player.transform.position.y);
                yield return new WaitForFixedUpdate();
            }
            Assert.GreaterOrEqual(maxY - 4.0f, 5.0f, "Viego double jump must clear >= 5u shortcuts.");
        }

        [UnityTest]
        public IEnumerator DoubleDeadlockAndSurvivalValves_VerifyPrematureDeathVsAwakenedVictory()
        {
            yield return LoadCleanGameplayScene();

            // Locate Sentinel in t01_04
            SilverSentinelAI sentinel = null;
            foreach (var s in Object.FindObjectsByType<SilverSentinelAI>())
            {
                if (!s.Config.isElite) { sentinel = s; break; }
            }
            Assert.IsNotNull(sentinel, "Standard SilverSentinel not found in Theme 01");

            // --- Part A: Premature N=0 Shatter -> Blocked frontal attacks + HP drain to Defeat ---
            _player.ForceSetStateForTest(0, 14f);
            _motor.ResetMotor(sentinel.transform.position + new Vector3(-3.5f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();

            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.85f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);
            Assert.IsFalse(_debt.IsAwakened);

            _motor.ResetMotor(sentinel.transform.position + new Vector3(-1.35f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(-1, sentinel.Facing, "Sentinel faces Left toward player on its left.");

            float hpBefore = sentinel.Hp;
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(hpBefore, sentinel.Hp, 0.01f, "N=0 frontal Viego claw must be blocked by SilverSentinel front shield!");
            Assert.IsTrue(sentinel.IsGuardActive);

            // Wait for Viego drain to reach 0 and trigger Defeat
            for (int i = 0; i < 90 && _player.CurrentRunPhase == RunPhase.Playing; i++)
            {
                yield return new WaitForSeconds(0.08f);
            }
            Assert.AreEqual(RunPhase.Defeat, _player.CurrentRunPhase);

            // --- Part B: Restart, Last Stand Shatter (Valve #4), Sword Bullet Refund, Flintlock + N>=8 Shield Break ---
            _session.StartOrRestartRun();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(RunPhase.Playing, _player.CurrentRunPhase);
            Assert.AreEqual(PlayerForm.Mordecai, _player.CurrentForm);

            // Verify MaxAmmo == 5, BloodThrall kill does NOT refund ammo, Inquisitor kill DOES refund +1 ammo
            Assert.AreEqual(5, _combat.MaxAmmo, "Mordecai max silver bullets must be 5.");
            Assert.AreEqual(5, _combat.CurrentAmmo);
            Assert.IsTrue(_combat.TrySpendBullet());
            Assert.IsTrue(_combat.TrySpendBullet());
            Assert.AreEqual(3, _combat.CurrentAmmo);

            BloodThrallAI thrall = Object.FindAnyObjectByType<BloodThrallAI>();
            Assert.IsNotNull(thrall);
            thrall.ReceiveDamage(new DamageRequest
            {
                Amount = Mathf.Max(1f, thrall.MaxHp - 10f),
                HitPoint = thrall.transform.position,
                HitDirection = Vector2.right,
                Kind = AttackKind.MordecaiSword
            });
            _motor.ResetMotor(thrall.transform.position + new Vector3(-1.1f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.50f);
            Assert.IsFalse(thrall.IsAlive);
            Assert.AreEqual(3, _combat.CurrentAmmo, "Killing non-Inquisitor enemies (BloodThrall) must NOT replenish ammo.");
            Assert.GreaterOrEqual(_debt.CurrentStacks, 1);

            // Kill Inquisitor -> replenishes +1 silver bullet (3 -> 4)
            yield return new WaitForSeconds(0.32f);
            InquisitorAI inquisitor = Object.FindAnyObjectByType<InquisitorAI>();
            Assert.IsNotNull(inquisitor, "Expected InquisitorAI in Theme 01");
            inquisitor.ReceiveDamage(new DamageRequest
            {
                Amount = Mathf.Max(1f, inquisitor.MaxHp - 10f),
                HitPoint = inquisitor.transform.position,
                HitDirection = Vector2.right,
                Kind = AttackKind.MordecaiSword
            });
            _motor.ResetMotor(inquisitor.transform.position + new Vector3(-1.1f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.50f);
            Assert.IsFalse(inquisitor.IsAlive);
            Assert.AreEqual(4, _combat.CurrentAmmo, "Killing Inquisitor must replenish +1 silver bullet.");

            // Valve #4: Last Stand Shatter in Mordecai form
            _player.ForceSetStateForTest(3, 15f);
            DamageReport lastStandRep = _player.ReceiveDamage(new DamageRequest
            {
                Amount = 99f,
                HitPoint = _player.transform.position,
                HitDirection = Vector2.left,
                Kind = AttackKind.EnemyMelee
            });
            Assert.AreEqual(DamageOutcome.Hit, lastStandRep.Outcome, "Lethal hit must trigger Last Stand Shatter (not IgnoredInvulnerable).");
            Assert.AreEqual(20f, _player.CurrentHp, 0.5f, "Last Stand Shatter must clamp HP to 20% MaxHP.");
            Assert.AreEqual(8, _debt.CurrentStacks, "Last Stand Shatter must add +5 stacks (3 + 5 = 8).");
            yield return new WaitForSeconds(0.60f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);

            // Find fresh SilverSentinel and verify N>=8 breaks front shield + Hit Stanch + Kill Grace
            sentinel = null;
            foreach (var s in Object.FindObjectsByType<SilverSentinelAI>())
            {
                if (!s.Config.isElite && s.IsAlive) { sentinel = s; break; }
            }
            Assert.IsNotNull(sentinel);
            _player.ForceSetStateForTest(8, 50f);
            _motor.ResetMotor(sentinel.transform.position + new Vector3(-1.35f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();

            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.22f);
            Assert.IsTrue(sentinel.ShieldPermanentlyShattered, "N >= 8 Viego claw must permanently shatter SilverSentinel shield.");
            Assert.Less(sentinel.Hp, sentinel.MaxHp);
            Assert.IsTrue(_debt.IsDrainFrozen, "Hitting HighArmor target must trigger 0.30s Hit Stanch drain freeze.");
        }

        [UnityTest]
        public IEnumerator DoorBreachSlowMo_PreservesPlayerDashVelocityAndSlowsWorldToQuarter()
        {
            yield return LoadCleanGameplayScene();

            // 1. Test HunterChest Open (Mordecai [E]) vs Smash (Viego contact)
            HunterChest[] chests = Object.FindObjectsByType<HunterChest>();
            Assert.GreaterOrEqual(chests.Length, 2);
            HunterChest chestA = chests[0];
            HunterChest chestB = chests[1];

            _player.ForceSetStateForTest(8, 50f);
            Assert.IsTrue(_combat.TrySpendBullet());
            _motor.ResetMotor(chestA.transform.position, 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.Interact);
            yield return new WaitForFixedUpdate();
            yield return new WaitForSeconds(0.32f);
            Assert.AreEqual(HunterChestState.Opened, chestA.State);
            Assert.Greater(_player.Gold, 0);
            Assert.AreEqual(5, _combat.CurrentAmmo, "Opening HunterChest must replenish silver bullets to full (5/5).");
            Assert.Greater(_player.CurrentHp, 65f);

            // Shatter to Viego and touch chestB -> Smash
            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.62f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);

            int goldBeforeSmash = _player.Gold;
            _motor.ResetMotor(chestB.transform.position, 1);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(HunterChestState.Smashed, chestB.State);
            Assert.AreEqual(goldBeforeSmash, _player.Gold, "Viego smashing chest yields 0 loot.");

            // 2. Test DestructibleDoor breach inside t01_05_blood_highway_v1 (1x2u under y=6 solid lintel)
            DestructibleDoor highwayDoor = null;
            foreach (var d in Object.FindObjectsByType<DestructibleDoor>())
            {
                if (d.transform.position.x > 105f) { highwayDoor = d; break; }
            }
            Assert.IsNotNull(highwayDoor, "Expected DestructibleDoor inside t01_05_blood_highway_v1.");

            _player.ForceSetStateForTest(8, 90f);
            _motor.ResetMotor(new Vector3(highwayDoor.transform.position.x - 1.5f, 4.0f, 0f), 1);
            yield return new WaitForFixedUpdate();

            float dashCfgDist = _player.GetComponent<PlayerController2D>().Config.dashDistance;
            float dashCfgDur = _player.GetComponent<PlayerController2D>().Config.dashDurationSec;
            Assert.AreEqual(3.9f, dashCfgDist, 0.05f, "Viego dash distance must be shortened to 60% of 6.5u (3.9u).");
            float expectedDashSpeed = dashCfgDist / dashCfgDur;
            float startDashX = _player.transform.position.x;

            _input.SimulatePress(PlayerInputCommand.DodgeDash);
            float minVelWhileCrossing = float.MaxValue;
            bool observedQuarterWorldScale = false;

            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_player.IsViegoDashing)
                {
                    minVelWhileCrossing = Mathf.Min(minVelWhileCrossing, _motor.HorizontalVelocity);
                }
                if (Mathf.Abs(LocalTimeScaleService.WorldTimeScale - 0.25f) < 0.01f)
                {
                    observedQuarterWorldScale = true;
                }
            }

            Assert.IsTrue(highwayDoor.IsShattered, "Viego Dash must shatter DestructibleDoor cleanly.");
            Assert.IsTrue(observedQuarterWorldScale, "Door breach must activate 0.25x LocalTimeScaleService.");
            Assert.AreEqual(1.0f, Time.timeScale, 0.001f, "Global Time.timeScale must remain 1.0f!");
            Assert.GreaterOrEqual(minVelWhileCrossing, expectedDashSpeed * 0.95f,
                "Player horizontal dash velocity must NOT drop when breaching DestructibleDoor!");
            Assert.Greater(_player.transform.position.x, highwayDoor.transform.position.x + 1.5f,
                "Viego must pass cleanly through the 1x2u doorway without colliding with lintel.");
            Assert.LessOrEqual(_player.transform.position.x - startDashX, 4.45f,
                "Shortened Viego dash must travel ~3.9u (60% of original 6.5u).");
            Assert.GreaterOrEqual(_player.transform.position.y, 3.9f, "Zero floor tunneling.");

            DoorDebrisShard[] shards = Object.FindObjectsByType<DoorDebrisShard>();
            Assert.AreEqual(8, shards.Length, "Exact 8 DoorDebrisShard instances must spawn on breach.");
        }

        [UnityTest]
        public IEnumerator Theme01StitcherAndAltarRekindle_CompleteVerticalSliceAndRestart()
        {
            RunLaunchConfig.ConfigureShowcase(ThemeId.T01_OuterWall, RunLaunchConfig.DefaultSeed);
            yield return LoadCleanGameplayScene();

            Assert.AreEqual(7, _session.Stitcher.ActiveChunks.Count);
            Assert.AreEqual(196f, _session.Stitcher.StageMaxX, 0.1f);

            SacredAltar altar = Object.FindAnyObjectByType<SacredAltar>();
            Assert.IsNotNull(altar);

            // Transform to Viego with 10 stacks & 30 HP, then enter Altar Sanctuary
            _player.ForceSetStateForTest(10, 30f);
            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.62f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);

            _motor.ResetMotor(altar.transform.position, 1);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(altar.IsActivated);
            Assert.AreEqual(PlayerForm.Mordecai, _player.CurrentForm);
            Assert.AreEqual(0, _debt.CurrentStacks);
            Assert.GreaterOrEqual(_player.CurrentHp, 70f);
            Assert.AreEqual(RunPhase.AltarSanctuary, _player.CurrentRunPhase);

            AltarDraftPresenter altarUi = Object.FindAnyObjectByType<AltarDraftPresenter>();
            Assert.IsNotNull(altarUi, "AltarDraftPresenter missing in Gameplay_Run");
            Assert.AreEqual(AltarFlowStep.DraftUnlock, altarUi.CurrentStep);
            Assert.IsTrue(altarUi.SelectDraftOption(0));
            Assert.AreEqual(AltarFlowStep.GoldForge, altarUi.CurrentStep);
            altarUi.CompleteAltarAndProceed();
            yield return null;

            Assert.AreEqual(RunPhase.Victory, _player.CurrentRunPhase);

            // Restart via [R] input buffer
            _input.SimulatePress(PlayerInputCommand.Restart);
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(RunPhase.Playing, _player.CurrentRunPhase);
            Assert.Less(_player.transform.position.x, 10f);
        }
    }
}
