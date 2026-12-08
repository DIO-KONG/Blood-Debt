using System.Collections;
using BloodDebt.Core;
using BloodDebt.Gameplay;
using BloodDebt.Level;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BloodDebt.Tests.PlayMode
{
    public class M2VerticalSliceTests
    {
        private ChunkStitcher _stitcher;
        private DualFormHFSM _hfsm;
        private PlayerController2D _ctrl;
        private PlayerInputHandler _input;
        private PlayerHealthAndResources _vitals;
        private Rigidbody2D _playerRb;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;

            yield return new WaitForFixedUpdate();
            yield return null;

            _stitcher = Object.FindAnyObjectByType<ChunkStitcher>();
            _hfsm = Object.FindAnyObjectByType<DualFormHFSM>();
            _ctrl = Object.FindAnyObjectByType<PlayerController2D>();
            _input = Object.FindAnyObjectByType<PlayerInputHandler>();
            _vitals = Object.FindAnyObjectByType<PlayerHealthAndResources>();
            _playerRb = _ctrl.GetComponent<Rigidbody2D>();
            _input.UseSimulatedInput = true;
            _input.ClearAllBuffers();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (LocalTimeScaleService.Instance != null)
            {
                LocalTimeScaleService.Instance.ResetTimeScale();
            }
            Time.timeScale = 1f;
            yield return null;
        }

        private void TeleportPlayer(Vector2 pos)
        {
            _playerRb.position = pos;
            _ctrl.transform.position = pos;
            _playerRb.linearVelocity = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator Stage01_Stitches7Chunks_And_PlacesPlayerAtStart()
        {
            Assert.IsNotNull(_stitcher);
            Assert.AreEqual(7, _stitcher.SpawnedChunks.Count);
            Assert.AreEqual(196f, _stitcher.TotalStageWidth, 0.01f);
            Assert.AreEqual(4.5f, _ctrl.transform.position.x, 0.25f);
            Assert.AreEqual(PlayerForm.Mordecai, _hfsm.CurrentForm);
            Assert.IsTrue(_ctrl.IsGrounded);
            Assert.Greater(Object.FindObjectsByType<DestructibleDoor>().Length, 0);
            Assert.Greater(Object.FindObjectsByType<HunterChest>().Length, 0);
            Assert.IsNotNull(Object.FindAnyObjectByType<SacredAltar>());
            Assert.Greater(Object.FindObjectsByType<BloodThrallAI>().Length, 0);
            Assert.IsNotNull(Object.FindAnyObjectByType<SilverSentinelAI>());
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mordecai_Movement_Jump_OneWayDropThrough_And_RollIFrames()
        {
            // Horizontal run speed ~5.8 u/s
            _input.SimMove = Vector2.right;
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(5.8f, _ctrl.Velocity.x, 0.35f);
            _input.SimMove = Vector2.zero;
            yield return new WaitForFixedUpdate();

            // Single jump reaches ~3.5u above y=4.0 -> peak >= 7.2
            float startY = _ctrl.transform.position.y;
            float peakY = startY;
            _input.TriggerSimJump(hold: true);
            for (int i = 0; i < 45; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_ctrl.transform.position.y > peakY) peakY = _ctrl.transform.position.y;
            }
            _input.SimJumpHeld = false;
            Assert.GreaterOrEqual(peakY - startY, 3.2f, "Mordecai single jump must clear 3u platforms.");

            // S+Space drops cleanly through Terrain_OneWay platform in t01_02 (x=22..26, platform y=6, feet y=7)
            TeleportPlayer(new Vector2(23.5f, 7.10f));
            yield return new WaitForSeconds(0.15f);
            Assert.IsTrue(_ctrl.IsGrounded, "Must land on one-way platform.");
            _input.TriggerSimDropThrough();
            yield return new WaitForSeconds(0.30f);
            _input.ClearAllBuffers();
            Assert.Less(_ctrl.transform.position.y, 6.2f, "S+Space must drop through one-way platform.");

            // Roll switches Layer to PlayerDodge (11) then restores to Player (10)
            TeleportPlayer(new Vector2(4.5f, 4.05f));
            yield return new WaitForSeconds(0.15f);
            _input.TriggerSimDodgeDash(1f);
            yield return new WaitForSeconds(0.08f);
            Assert.AreEqual(BloodDebtConstants.LayerPlayerDodge, _ctrl.gameObject.layer);
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(BloodDebtConstants.LayerPlayer, _ctrl.gameObject.layer);
        }

        [UnityTest]
        public IEnumerator Mordecai_SwordKillRefundsAmmo_And_LastStandTriggersAtLethalDamage()
        {
            var thrall = Object.FindAnyObjectByType<BloodThrallAI>();
            Assert.IsNotNull(thrall);

            _vitals.SetAmmoForTest(2);
            TeleportPlayer(new Vector2(thrall.transform.position.x - 1.1f, thrall.transform.position.y + 0.05f));
            _ctrl.SetFacing(1);
            yield return new WaitForFixedUpdate();

            int debtBefore = BloodDebtSystem.Instance.CurrentStacks;
            for (int swing = 0; swing < 4 && thrall.IsAlive; swing++)
            {
                _input.TriggerSimPrimaryAttack();
                yield return new WaitForSeconds(0.36f);
            }

            Assert.IsFalse(thrall.IsAlive, "Mordecai sword combo must kill BloodThrall.");
            Assert.AreEqual(3, _vitals.CurrentAmmo, "Sword kill must refund +1 bullet up to 3.");
            Assert.Greater(BloodDebtSystem.Instance.CurrentStacks, debtBefore, "Kill must grant Blood Debt.");

            // Verify Flintlock shot consumes 1 ammo and breaks SilverSentinel front shield
            SilverSentinelAI sentinel = null;
            foreach (var s in Object.FindObjectsByType<SilverSentinelAI>())
            {
                if (!s.IsElite) { sentinel = s; break; }
            }
            Assert.IsNotNull(sentinel);
            sentinel.InitializeStats();
            sentinel.transform.position = new Vector3(sentinel.transform.position.x, 4.02f, 0f);
            TeleportPlayer(new Vector2(sentinel.transform.position.x - 4.0f, 4.02f));
            _ctrl.SetFacing(1);
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(sentinel.HasActiveShield);
            _input.TriggerSimSecondaryAttack();
            yield return new WaitForSeconds(0.25f);

            Assert.AreEqual(2, _vitals.CurrentAmmo, "Flintlock must consume 1 Silver Bullet.");
            Assert.IsFalse(sentinel.HasActiveShield, "Mordecai flintlock must break SilverSentinel front shield.");
            Assert.Less(sentinel.CurrentHealth, sentinel.MaxHealth, "Flintlock must deal damage on shield break.");

            // Test Valve #4: Last Stand Shatter on lethal incoming damage while Mordecai
            int stacksBeforeLastStand = BloodDebtSystem.Instance.CurrentStacks;
            _vitals.ApplyDamage(new DamageInfo
            {
                Amount = 500f,
                HitPoint = _ctrl.transform.position,
                HitDirection = Vector2.left,
                Kind = AttackKind.EnemyMelee
            });
            yield return null;

            Assert.AreEqual(PlayerForm.Viego, _hfsm.CurrentForm);
            Assert.AreEqual(20f, _vitals.CurrentHealth, 0.1f);
            Assert.AreEqual(stacksBeforeLastStand + 5, BloodDebtSystem.Instance.CurrentStacks);
        }

        [UnityTest]
        public IEnumerator DoubleDeadlock_N0_Blocked_Vs_N8_ShieldBreak_And_KillGraceHeal()
        {
            SilverSentinelAI sentinel = null;
            foreach (var s in Object.FindObjectsByType<SilverSentinelAI>())
            {
                if (!s.IsElite) { sentinel = s; break; }
            }
            Assert.IsNotNull(sentinel);

            // Force Viego with N=0 facing Sentinel's front shield
            _hfsm.TriggerShatterForTest();
            BloodDebtSystem.Instance.SetStacksForTest(0);
            sentinel.InitializeStats();
            sentinel.transform.position = new Vector3(11.0f, 4.02f, 0f);
            TeleportPlayer(new Vector2(9.4f, 4.02f));
            _ctrl.SetFacing(1);
            yield return new WaitForFixedUpdate();

            float hpBeforeDrain = _vitals.CurrentHealth;
            _input.TriggerSimPrimaryAttack(); // Claw 1 at N=0
            yield return new WaitForSeconds(0.28f);

            Assert.IsTrue(sentinel.HasActiveShield, "N=0 claw must NOT break Silver Sentinel front shield.");
            Assert.AreEqual(sentinel.MaxHealth, sentinel.CurrentHealth, 0.1f, "Front shield at N=0 must block damage.");
            Assert.Less(_vitals.CurrentHealth, hpBeforeDrain, "Viego must continuously drain HP.");

            // Now set N=8 (Awakened) + lower HP to 50 to prove shield break, Hit Stanch, and Kill Grace heal
            BloodDebtSystem.Instance.SetStacksForTest(8);
            _vitals.SetHealthForTest(50f);
            sentinel.transform.position = new Vector3(11.0f, 4.02f, 0f);
            TeleportPlayer(new Vector2(9.5f, 4.02f));
            _ctrl.SetFacing(1);
            yield return new WaitForFixedUpdate();

            _input.TriggerSimPrimaryAttack(); // Claw 1 at N=8 breaks shield + triggers Hit Stanch
            yield return new WaitForSeconds(0.16f);
            Assert.IsFalse(sentinel.HasActiveShield, "N >= 8 claw must shatter Silver Sentinel front shield.");
            Assert.Less(sentinel.CurrentHealth, sentinel.MaxHealth);
            Assert.Greater(BloodDebtSystem.Instance.DrainFreezeRemaining, 0f, "Hitting HeavyArmor must trigger Hit Stanch.");

            // Finish killing sentinel to verify Kill Grace (+12% heal + 0.65s freeze)
            for (int i = 0; i < 6 && sentinel.IsAlive; i++)
            {
                TeleportPlayer(new Vector2(sentinel.transform.position.x - 1.35f, sentinel.transform.position.y + 0.02f));
                _ctrl.SetFacing(1);
                _input.TriggerSimPrimaryAttack();
                yield return new WaitForSeconds(0.28f);
            }

            Assert.IsFalse(sentinel.IsAlive);
            Assert.Greater(_vitals.CurrentHealth, 55f, "Kill Grace must heal +12% MaxHP on kill.");
            Assert.Greater(BloodDebtSystem.Instance.DrainFreezeRemaining, 0.30f);
        }

        [UnityTest]
        public IEnumerator DestructibleDoor_BlocksMordecai_ViegoDashBreachesWithLocalSlowMo_NoWallTunneling()
        {
            DestructibleDoor door = Object.FindAnyObjectByType<DestructibleDoor>();
            Assert.IsNotNull(door);

            bool blockedPromptFired = false;
            void OnBlocked(Vector2 _) => blockedPromptFired = true;
            GameEventBus.OnDoorBlockedPrompt += OnBlocked;

            try
            {
                // 1. Mordecai runs into door -> blocked & prompt fires
                TeleportPlayer(new Vector2(door.transform.position.x - 1.4f, door.transform.position.y + 0.05f));
                _input.SimMove = Vector2.right;
                yield return new WaitForSeconds(0.45f);
                _input.SimMove = Vector2.zero;

                Assert.IsFalse(door.IsBroken, "Mordecai must NOT break DestructibleDoor.");
                Assert.Less(_ctrl.transform.position.x, door.transform.position.x);
                Assert.IsTrue(blockedPromptFired, "Touching DestructibleDoor as Mordecai must emit blocked prompt.");

                // 2. Viego Dash shatters door, spawns 8 debris, triggers 0.25x WorldTimeScale while Time.timeScale == 1.0f
                _hfsm.TriggerShatterForTest();
                BloodDebtSystem.Instance.SetStacksForTest(8);
                TeleportPlayer(new Vector2(door.transform.position.x - 1.6f, door.transform.position.y + 0.05f));
                yield return new WaitForFixedUpdate();

                _input.TriggerSimDodgeDash(1f);
                yield return new WaitForSeconds(0.12f);

                Assert.IsTrue(door.IsBroken, "Viego Dash must shatter DestructibleDoor.");
                Assert.AreEqual(8, door.SpawnedDebrisCount);
                Assert.AreEqual(1.0f, Time.timeScale, 0.001f, "Global Time.timeScale must remain 1.0f!");
                Assert.AreEqual(0.25f, LocalTimeScaleService.Instance.WorldTimeScale, 0.01f);
                Assert.Greater(_ctrl.Velocity.x, 18f, "Player Dash horizontal speed must stay 1.0x during Breach Time Dilation.");

                // Wait for 0.80s dilation to expire
                yield return new WaitForSeconds(0.82f);
                Assert.AreEqual(1.0f, LocalTimeScaleService.Instance.WorldTimeScale, 0.01f);

                // 3. Anti-tunneling test against LeftWall (x = -0.5, solid surface x = 0.0)
                TeleportPlayer(new Vector2(0.8f, 4.05f));
                _ctrl.SetFacing(-1);
                yield return new WaitForFixedUpdate();
                _input.TriggerSimDodgeDash(-1f);
                yield return new WaitForSeconds(0.30f);
                Assert.GreaterOrEqual(_ctrl.transform.position.x, -0.15f, "Viego Dash must NOT tunnel through solid walls.");
            }
            finally
            {
                GameEventBus.OnDoorBlockedPrompt -= OnBlocked;
            }
        }

        [UnityTest]
        public IEnumerator HunterChest_OpenVsSmash_And_SacredAltar_ClearsStage()
        {
            HunterChest[] chests = Object.FindObjectsByType<HunterChest>();
            Assert.GreaterOrEqual(chests.Length, 2);

            HunterChest chest1 = chests[0];
            HunterChest chest2 = chests[1];

            // 1. Mordecai opens chest1 cleanly
            _vitals.SetHealthForTest(60f);
            _vitals.SetAmmoForTest(1);
            TeleportPlayer(new Vector2(chest1.transform.position.x, chest1.transform.position.y + 0.05f));
            yield return new WaitForFixedUpdate();
            _input.TriggerSimInteract();
            yield return new WaitForSeconds(0.20f);

            Assert.AreEqual(HunterChest.ChestState.Opened, chest1.CurrentState);
            Assert.Greater(_vitals.Gold, 0);
            Assert.AreEqual(85f, _vitals.CurrentHealth, 0.5f);
            Assert.AreEqual(3, _vitals.CurrentAmmo);

            // 2. Viego smashes chest2 with zero reward
            int goldBeforeSmash = _vitals.Gold;
            _hfsm.TriggerShatterForTest();
            BloodDebtSystem.Instance.SetStacksForTest(10);
            TeleportPlayer(new Vector2(chest2.transform.position.x, chest2.transform.position.y + 0.05f));
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(HunterChest.ChestState.Smashed, chest2.CurrentState);
            Assert.AreEqual(goldBeforeSmash, _vitals.Gold);

            // 3. Viego activates SacredAltar -> Mordecai restored, Debt cleared, HP >= 70%, StageCleared
            SacredAltar altar = Object.FindAnyObjectByType<SacredAltar>();
            Assert.IsNotNull(altar);
            _vitals.SetHealthForTest(35f);
            TeleportPlayer(new Vector2(altar.transform.position.x, altar.transform.position.y + 0.05f));
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(altar.IsActivated);
            Assert.AreEqual(PlayerForm.Mordecai, _hfsm.CurrentForm);
            Assert.AreEqual(0, BloodDebtSystem.Instance.CurrentStacks);
            Assert.GreaterOrEqual(_vitals.CurrentHealth, 70f);
            Assert.AreEqual(RunState.StageCleared, RunManager.Instance.State);
        }
    }
}
