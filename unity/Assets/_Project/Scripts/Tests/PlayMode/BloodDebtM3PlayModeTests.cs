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
    public class BloodDebtM3PlayModeTests
    {
        private RunSessionController _session;
        private DualFormHFSM _player;
        private PlayerController2D _motor;
        private PlayerInputStateMachine _input;
        private BloodDebtSystem _debt;
        private PlayerCombat _combat;
        private AltarDraftPresenter _altarUi;

        private IEnumerator LoadGameplaySceneWithRun(int seed, RunGameMode mode, ThemeId showcaseTheme = ThemeId.T03_AlchemicalCrypt)
        {
            CutscenePlayerController.SuppressAutoPlayForTests = true;
            if (mode == RunGameMode.FullThreeThemeRun)
            {
                RunLaunchConfig.ConfigureFullRun(seed);
            }
            else
            {
                RunLaunchConfig.ConfigureShowcase(showcaseTheme, seed);
            }

            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return new WaitForFixedUpdate();

            BindSceneActors();
        }

        private void BindSceneActors()
        {
            _session = Object.FindAnyObjectByType<RunSessionController>();
            _player = Object.FindAnyObjectByType<DualFormHFSM>();
            _altarUi = Object.FindAnyObjectByType<AltarDraftPresenter>();
            Assert.IsNotNull(_session, "RunSessionController missing");
            Assert.IsNotNull(_player, "DualFormHFSM missing");
            Assert.IsNotNull(_altarUi, "AltarDraftPresenter missing");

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
            if (_input != null) _input.ClearSimulatedOverrides();
            RunLaunchConfig.ResetToDefaults();
            LocalTimeScaleService.Reset();
            Time.timeScale = 1.0f;
        }

        [UnityTest]
        public IEnumerator SeedDeterminism_IdenticalSeedProducesIdenticalTopologyEnemiesAndChests()
        {
            yield return LoadGameplaySceneWithRun(777123, RunGameMode.FullThreeThemeRun);

            _session.StartNewRun(777123, RunGameMode.FullThreeThemeRun);
            var chunkIdsA = new List<string>(_session.Stitcher.SelectedChunkIds);
            var enemySignaturesA = CaptureEnemySignatures(_session.Stitcher.SpawnedEnemies);
            var chestSignaturesA = CaptureChestSignatures();

            Assert.AreEqual(7, chunkIdsA.Count);

            // Second consecutive run with identical seed (captured synchronously before any physics patrol tick)
            _session.StartNewRun(777123, RunGameMode.FullThreeThemeRun);

            CollectionAssert.AreEqual(chunkIdsA, _session.Stitcher.SelectedChunkIds, "Identical seed must select identical chunks.");
            CollectionAssert.AreEqual(enemySignaturesA, CaptureEnemySignatures(_session.Stitcher.SpawnedEnemies), "Identical seed must spawn identical enemies & coordinates.");
            CollectionAssert.AreEqual(chestSignaturesA, CaptureChestSignatures(), "Identical seed must place identical chest tiers & seeds.");

            // Check multi-seed variation selects at least one different chunk across seeds
            bool foundDifferentLayout = false;
            for (int probeSeed = 1001; probeSeed <= 1020; probeSeed++)
            {
                _session.StartNewRun(probeSeed, RunGameMode.FullThreeThemeRun);
                yield return null;
                for (int i = 0; i < chunkIdsA.Count; i++)
                {
                    if (chunkIdsA[i] != _session.Stitcher.SelectedChunkIds[i])
                    {
                        foundDifferentLayout = true;
                        break;
                    }
                }
                if (foundDifferentLayout) break;
            }
            Assert.IsTrue(foundDifferentLayout, "Different seeds must draw different v1/v2 chunk variants from the pool.");
        }

        [UnityTest]
        public IEnumerator RemainingThreeEnemies_BatDive_PriestBloodShieldBuff_And_KnightCleaveSuperArmor()
        {
            yield return LoadGameplaySceneWithRun(20260320, RunGameMode.SingleStageShowcase, ThemeId.T01_OuterWall);

            // 1. BloodBat: hovers, stays airborne under hitstun, dives toward player
            BloodBatAI bat = Object.FindAnyObjectByType<BloodBatAI>();
            Assert.IsNotNull(bat, "Expected BloodBatAI in Theme 01");
            float batStartY = bat.transform.position.y;

            _motor.ResetMotor(bat.transform.position + new Vector3(-3.0f, -1.8f, 0f), 1);
            bool observedDive = false;
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                if (bat.CurrentBatState == BloodBatAI.BatState.DiveStrike)
                {
                    observedDive = true;
                    break;
                }
            }
            Assert.IsTrue(observedDive, "BloodBat must transition HoverPatrol -> DiveLock -> DiveStrike when player is in 9u aggro range.");

            // Verify flying Bat never falls onto floor under non-lethal hitstun
            bat.ReceiveDamage(new DamageRequest
            {
                Amount = 10f,
                HitPoint = bat.transform.position,
                HitDirection = Vector2.right,
                Kind = AttackKind.MordecaiSword,
                KnockbackSpeed = 3f
            });
            float yAfterHit = bat.transform.position.y;
            for (int i = 0; i < 12; i++) yield return new WaitForFixedUpdate();
            Assert.Greater(bat.transform.position.y, batStartY - 3.5f, "Flying BloodBat must not fall to floor under hitstun.");
            Assert.LessOrEqual(Mathf.Abs(bat.transform.position.y - yAfterHit), 0.2f);

            // 2. BloodPriest: casts buff granting nearby allies +35% MaxHP blood shield & +25% speed, yields +3 Debt & 20% Viego heal
            BloodPriestAI priest = Object.FindAnyObjectByType<BloodPriestAI>();
            Assert.IsNotNull(priest, "Expected BloodPriestAI in Theme 01");

            BloodThrallAI nearbyAlly = null;
            float bestDist = float.MaxValue;
            foreach (var th in Object.FindObjectsByType<BloodThrallAI>())
            {
                float d = Vector2.Distance(priest.transform.position, th.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    nearbyAlly = th;
                }
            }
            Assert.IsNotNull(nearbyAlly);
            Assert.LessOrEqual(bestDist, 8.0f, "BastionMid BloodPriest must be within 8u of an ally BloodThrall.");

            _motor.ResetMotor(priest.transform.position + new Vector3(-4.0f, -3.0f, 0f), 1);
            for (int i = 0; i < 140 && priest.CastCompletedCount == 0; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            Assert.GreaterOrEqual(priest.CastCompletedCount, 1, "BloodPriest must complete 'cast' chant.");
            Assert.Greater(nearbyAlly.CurrentBloodShield, 0f, "Nearby ally must receive +35% MaxHP Blood Shield from Priest.");
            Assert.IsTrue(nearbyAlly.HasSpeedBuff, "Nearby ally must receive +25% speed buff from Priest.");

            // Verify Blood Shield absorbs damage before HP, then verify Priest kill gives +3 Debt & 20% Viego heal
            float allyShieldBefore = nearbyAlly.CurrentBloodShield;
            float allyHpBefore = nearbyAlly.Hp;
            nearbyAlly.ReceiveDamage(new DamageRequest
            {
                Amount = allyShieldBefore * 0.5f,
                HitPoint = nearbyAlly.transform.position,
                HitDirection = Vector2.right,
                Kind = AttackKind.MordecaiSword
            });
            Assert.AreEqual(allyHpBefore, nearbyAlly.Hp, 0.01f, "Blood Shield must absorb damage before ally HP drops.");

            _player.ForceSetStateForTest(8, 50f);
            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.95f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);

            float viegoHpBeforePriestKill = _player.CurrentHp;
            int debtBeforePriestKill = _debt.CurrentStacks;
            for (int hit = 0; hit < 4 && priest.IsAlive; hit++)
            {
                _motor.ResetMotor(priest.transform.position + new Vector3(-1.05f, 0f, 0f), 1);
                yield return new WaitForFixedUpdate();
                _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
                yield return new WaitForSeconds(0.35f);
            }
            Assert.IsFalse(priest.IsAlive);
            Assert.GreaterOrEqual(_debt.CurrentStacks, debtBeforePriestKill + 3, "BloodPriest kill must award +3 Blood Debt stacks.");
            Assert.Greater(_player.CurrentHp, viegoHpBeforePriestKill + 12f, "BloodPriest kill must grant 20% Viego Kill Grace heal.");

            // 3. BloodKnight: Super Armor ignores normal stagger, heavy cleave (Act I Crypt Boss)
            _session.StartNewRun(20260320, RunGameMode.SingleStageShowcase, ThemeId.T03_AlchemicalCrypt);
            yield return new WaitForFixedUpdate();
            BloodKnightAI knight = Object.FindAnyObjectByType<BloodKnightAI>();
            Assert.IsNotNull(knight, "Expected BloodKnightAI in EliteArena");
            Assert.AreEqual(340f, knight.MaxHp, 0.5f);

            _player.ForceSetStateForTest(10, 95f);
            _motor.ResetMotor(knight.transform.position + new Vector3(-1.9f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();

            //Wait for knight windup + strike (verify 30 cleave damage or windup transition)
            bool knightStartedWindup = false;
            float hpBeforeCleave = _player.CurrentHp;
            for (int i = 0; i < 80; i++)
            {
                yield return new WaitForFixedUpdate();
                if (knight.CurrentKnightState == BloodKnightAI.KnightState.CleaveWindup) knightStartedWindup = true;
                if (_player.CurrentHp < hpBeforeCleave - 20f) break;
            }
            Assert.IsTrue(knightStartedWindup, "BloodKnight must enter CleaveWindup in melee range.");
            Assert.LessOrEqual(_player.CurrentHp, hpBeforeCleave - 20f, "BloodKnight heavy cleave must deal heavy 30 damage.");
        }

        [UnityTest]
        public IEnumerator ThreeRelicsLv1ToLv3AndAltarGoldForge_VerifyMechanismsAndExactGoldCosts()
        {
            yield return LoadGameplaySceneWithRun(20260320, RunGameMode.SingleStageShowcase, ThemeId.T01_OuterWall);

            // --- Part A: Altar 2-choose-1 Draft + Gold Forge (60G Lv.2, 110G Lv.3, 40G Heal) ---
            _player.GrantGoldForTest(400);
            _player.ForceSetStateForTest(5, 65f);
            int goldBeforeForge = _player.Gold;

            SacredAltar altar = Object.FindAnyObjectByType<SacredAltar>();
            _motor.ResetMotor(altar.transform.position, 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.Interact);
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(RunPhase.AltarSanctuary, _player.CurrentRunPhase);
            Assert.AreEqual(AltarFlowStep.DraftUnlock, _altarUi.CurrentStep);
            RelicId drafted = _altarUi.DraftOption0Relic;
            Assert.IsTrue(_altarUi.SelectDraftOption(0));
            Assert.AreEqual(1, _player.RelicInventory.GetLevel(drafted));
            Assert.AreEqual(AltarFlowStep.GoldForge, _altarUi.CurrentStep);

            // Multi-step forge on the same altar: Lv.1 -> Lv.2 (60G) -> Lv.3 (110G) + Heal 100% (40G)
            Assert.IsTrue(_altarUi.TryForgeUpgradeRelic(drafted));
            Assert.AreEqual(2, _player.RelicInventory.GetLevel(drafted));
            Assert.AreEqual(goldBeforeForge - 60, _player.Gold);

            Assert.IsTrue(_altarUi.TryForgeUpgradeRelic(drafted));
            Assert.AreEqual(3, _player.RelicInventory.GetLevel(drafted));
            Assert.AreEqual(goldBeforeForge - 170, _player.Gold);

            Assert.IsTrue(_altarUi.TryPurchaseFullHeal());
            Assert.AreEqual(100f, _player.CurrentHp, 0.5f);
            Assert.AreEqual(goldBeforeForge - 210, _player.Gold);

            // Close altar cleanly & reset run to test combat behavior of all 3 Relics cleanly
            _session.StartNewRun(20260320, RunGameMode.SingleStageShowcase, ThemeId.T01_OuterWall);
            yield return new WaitForFixedUpdate();

            // --- Part B: Overload Shatter Lv.3 shockwave + blood shield + 3.0s drain immunity + burning zone ---
            _player.RelicInventory.ForceSetLevelForTest(RelicId.OverloadShatter, 3);
            ValeriusBossAI valeriusBoss = Object.FindAnyObjectByType<ValeriusBossAI>();
            Assert.IsNotNull(valeriusBoss);
            float bossHpBefore = valeriusBoss.Hp;

            // Place player beside ValeriusBossAI (who guards T01 EliteArena)
            _player.ForceSetStateForTest(8, 80f);
            _motor.ResetMotor(valeriusBoss.transform.position + new Vector3(-2.5f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();

            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.65f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);
            Assert.Greater(_player.CurrentShieldHp, 0f, "Overload Shatter hitting enemies must grant Blood Shield.");
            Assert.IsTrue(_debt.IsDrainFrozen, "Overload Shatter Lv.3 must grant 3.0s post-shatter drain immunity.");
            Assert.Less(valeriusBoss.Hp, bossHpBefore, "Overload Shatter must impact elites in radius.");

            // --- Part C: Piercing Silver Lv.2 (>=2 targets pierced refunds +1 bullet & +2 Blood Debt per enemy) ---
            _session.StartNewRun(20260320, RunGameMode.SingleStageShowcase, ThemeId.T01_OuterWall);
            yield return new WaitForFixedUpdate();
            _player.RelicInventory.ForceSetLevelForTest(RelicId.PiercingSilver, 2);

            // Gather two BloodThralls in line inside t01_02
            BloodThrallAI[] thralls = Object.FindObjectsByType<BloodThrallAI>();
            Assert.GreaterOrEqual(thralls.Length, 2);
            float arenaY = 4.0f;
            thralls[0].transform.position = new Vector3(5.5f, arenaY, 0f);
            thralls[1].transform.position = new Vector3(7.0f, arenaY, 0f);
            thralls[0].ApplyThemeMaxHp(80f);
            thralls[1].ApplyThemeMaxHp(80f);

            _player.ForceSetStateForTest(0, 100f);
            _motor.ResetMotor(new Vector3(2.5f, arenaY, 0f), 1);
            yield return new WaitForFixedUpdate();

            int ammoBeforeShot = _combat.CurrentAmmo;
            _input.SimulatePress(PlayerInputCommand.SecondaryAttack);
            yield return new WaitForSeconds(0.35f);

            Assert.Less(thralls[0].Hp, 80f, "Piercing Silver must hit first enemy in beam.");
            Assert.Less(thralls[1].Hp, 80f, "Piercing Silver must pierce through to second enemy in beam!");
            Assert.AreEqual(7, _debt.CurrentStacks, "Piercing Silver Lv.2 must grant +2/hit plus +3 multi-hit bonus Blood Debt (4+3=7).");
            Assert.AreEqual(ammoBeforeShot - 1, _combat.CurrentAmmo, "Only Inquisitor kills and Chests replenish ammo; Piercing Silver must spend 1 bullet.");

            // --- Part D: Boiling Bloodwave Lv.2 breaks Sentinel shield from afar ---
            _player.RelicInventory.ForceSetLevelForTest(RelicId.BoilingBloodwave, 2);
            SilverSentinelAI sentinel = Object.FindAnyObjectByType<SilverSentinelAI>();
            Assert.IsNotNull(sentinel);
            sentinel.transform.position = new Vector3(11.0f, 4.0f, 0f);
            _player.ForceSetStateForTest(0, 50f); // 50% HP < 65% Lv.2 threshold!
            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.65f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);

            _motor.ResetMotor(new Vector3(6.5f, 4.0f, 0f), 1); // 4.5u away (outside claw melee reach, within 10u wave range)
            yield return new WaitForFixedUpdate();
            float sentHpBeforeWave = sentinel.Hp;
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(sentinel.ShieldPermanentlyShattered, "Boiling Bloodwave Lv.2 must shatter SilverSentinel front shield at range.");
            Assert.Less(sentinel.Hp, sentHpBeforeWave, "Boiling Bloodwave projectile must damage distant enemies.");
        }

        [UnityTest]
        public IEnumerator BootToMainMenuToThreeThemeFullRun_TransitionsCleanlyThroughVictoryAndRestart()
        {
            CutscenePlayerController.SuppressAutoPlayForTests = true;
            // 1. Load Boot -> auto-transitions to MainMenu
            AsyncOperation bootOp = SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            while (!bootOp.isDone) yield return null;

            for (int i = 0; i < 30 && SceneManager.GetActiveScene().name != "MainMenu"; i++)
            {
                yield return null;
            }
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "Boot scene must advance cleanly into MainMenu.");

            MainMenuPresenter menu = Object.FindAnyObjectByType<MainMenuPresenter>();
            Assert.IsNotNull(menu);
            menu.SetMode(RunGameMode.FullThreeThemeRun);
            menu.SetSeed(991188);
            menu.LaunchGameplayRun();

            for (int i = 0; i < 60 && SceneManager.GetActiveScene().name != "Gameplay_Run"; i++)
            {
                yield return null;
            }
            Assert.AreEqual("Gameplay_Run", SceneManager.GetActiveScene().name);
            yield return null;
            yield return new WaitForFixedUpdate();

            BindSceneActors();
            Assert.AreEqual(RunGameMode.FullThreeThemeRun, _session.ActiveMode);
            Assert.AreEqual(0, _session.CurrentStageIndex);
            Assert.AreEqual(ThemeId.T03_AlchemicalCrypt, _session.Stitcher.CurrentThemeId);
            Assert.AreEqual(991188, _session.CurrentRunSeed);

            // Grant gold & spend 2 bullets to verify gold persists AND Altar/Stage transition does NOT refill ammo
            _player.GrantGoldForTest(120);
            Assert.IsTrue(_combat.TrySpendBullet());
            Assert.IsTrue(_combat.TrySpendBullet());
            Assert.AreEqual(3, _combat.CurrentAmmo);
            SacredAltar altar1 = Object.FindAnyObjectByType<SacredAltar>();
            _motor.ResetMotor(altar1.transform.position, 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.Interact);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(RunPhase.AltarSanctuary, _player.CurrentRunPhase);

            Assert.IsTrue(_altarUi.SelectDraftOption(0));
            _altarUi.CompleteAltarAndProceed();
            yield return null;
            yield return new WaitForFixedUpdate();

            // Verify Act II (T01_OuterWall) streamed in-scene with preserved gold, ammo & relics + T01 scaled HP (440 HP knight)
            Assert.AreEqual(1, _session.CurrentStageIndex);
            Assert.AreEqual(ThemeId.T01_OuterWall, _session.Stitcher.CurrentThemeId);
            Assert.AreEqual(RunPhase.Playing, _player.CurrentRunPhase);
            Assert.AreEqual(120, _player.Gold, "Gold must persist into Act II.");
            Assert.AreEqual(3, _combat.CurrentAmmo, "Altar & stage transition must NOT replenish silver bullets.");
            Assert.AreEqual(1, _player.RelicInventory.OwnedCount, "Drafted Relic must persist into Act II.");
            ValeriusBossAI act2Boss = Object.FindAnyObjectByType<ValeriusBossAI>();
            Assert.IsNotNull(act2Boss);
            Assert.AreEqual(430f, act2Boss.MaxHp, 0.5f, "Act II OuterWall Valerius must have 430 HP.");

            // Clear Act II Altar -> Act III Blood Fortress
            SacredAltar altar2 = Object.FindAnyObjectByType<SacredAltar>();
            _motor.ResetMotor(altar2.transform.position, 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.Interact);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(_altarUi.SelectDraftOption(0));
            _altarUi.CompleteAltarAndProceed();
            yield return null;
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(2, _session.CurrentStageIndex);
            Assert.AreEqual(ThemeId.T02_BloodFortress, _session.Stitcher.CurrentThemeId);
            Assert.AreEqual(RunPhase.Playing, _player.CurrentRunPhase);
            Assert.AreEqual(2, _player.RelicInventory.OwnedCount);
            KonradBossAI act3Boss = Object.FindAnyObjectByType<KonradBossAI>();
            Assert.IsNotNull(act3Boss);
            Assert.AreEqual(560f, act3Boss.MaxHp, 0.5f, "Act III BloodFortress Konrad must have 560 HP.");

            // Clear Act III Altar -> Final Victory & clean [R] restart to Act I (Crypt)
            SacredAltar altar3 = Object.FindAnyObjectByType<SacredAltar>();
            _motor.ResetMotor(altar3.transform.position, 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.Interact);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(_altarUi.SelectDraftOption(0));
            _altarUi.CompleteAltarAndProceed();
            yield return null;

            Assert.AreEqual(RunPhase.Victory, _player.CurrentRunPhase);

            // Restart cleanly to Act I (Crypt) with zero gold & zero relics
            _input.SimulatePress(PlayerInputCommand.Restart);
            yield return null;
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(RunPhase.Playing, _player.CurrentRunPhase);
            Assert.AreEqual(0, _session.CurrentStageIndex);
            Assert.AreEqual(ThemeId.T03_AlchemicalCrypt, _session.Stitcher.CurrentThemeId);
            Assert.AreEqual(0, _player.Gold);
            Assert.AreEqual(0, _player.RelicInventory.OwnedCount);
        }

        private static List<string> CaptureEnemySignatures(IReadOnlyList<GameObject> enemies)
        {
            var list = new List<string>(enemies.Count);
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] == null) continue;
                Vector3 p = enemies[i].transform.position;
                list.Add($"{enemies[i].name}@{p.x:F2},{p.y:F2}");
            }
            return list;
        }

        private static List<string> CaptureChestSignatures()
        {
            HunterChest[] chests = Object.FindObjectsByType<HunterChest>();
            var list = new List<string>(chests.Length);
            for (int i = 0; i < chests.Length; i++)
            {
                Vector3 p = chests[i].transform.position;
                list.Add($"{chests[i].IsGreedTier}:{chests[i].ChestSeed}@{p.x:F2},{p.y:F2}");
            }
            list.Sort(System.StringComparer.Ordinal);
            return list;
        }
    }
}
