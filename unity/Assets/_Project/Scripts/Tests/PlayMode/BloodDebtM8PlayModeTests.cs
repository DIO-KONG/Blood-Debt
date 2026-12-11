using System.Collections;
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
    public class BloodDebtM8PlayModeTests
    {
        private DualFormHFSM _player;
        private PlayerController2D _motor;
        private PlayerInputStateMachine _input;
        private RunSessionController _session;
        private BossEncounterController _boss;
        private LoreModalView _loreModal;
        private IntroSequencePresenter _intro;

        private IEnumerator LoadGameplayRun(int seed = 20260801, ThemeId theme = ThemeId.T03_AlchemicalCrypt)
        {
            CutscenePlayerController.SuppressAutoPlayForTests = true;
            SettingsService.SetDiskPersistenceEnabledForTests(false);
            SettingsService.MarkTutorialCompleted(true, save: false);
            MetaSaveService.SetDiskPersistenceEnabledForTests(false);
            MetaSaveService.ResetProfileForTests();
            GameEventBus.SetGamePaused(false);
            GameEventBus.SetLightingComparisonMode(false);
            RunLaunchConfig.ConfigureShowcase(theme, seed);

            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return new WaitForFixedUpdate();

            _player = Object.FindAnyObjectByType<DualFormHFSM>();
            _motor = _player != null ? _player.GetComponent<PlayerController2D>() : null;
            _input = _player != null ? _player.GetComponent<PlayerInputStateMachine>() : null;
            _session = Object.FindAnyObjectByType<RunSessionController>();
            _boss = Object.FindAnyObjectByType<BossEncounterController>();
            _loreModal = Object.FindAnyObjectByType<LoreModalView>(FindObjectsInactive.Include);
            _intro = Object.FindAnyObjectByType<IntroSequencePresenter>();

            Assert.IsNotNull(_player);
            Assert.IsNotNull(_session);
            Assert.IsNotNull(_boss);
            Assert.IsNotNull(_loreModal);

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
        public IEnumerator ThemeHazards_ExplosiveBarrelBrazierAndAlchemyPool_WorkAcrossThreeThemes()
        {
            // 1. Act I (T03_AlchemicalCrypt): AlchemyPoolHazard vial splash damages adjacent enemy + shows puddle visual + omitted from EliteArena
            yield return LoadGameplayRun(20260811, ThemeId.T03_AlchemicalCrypt);
            foreach (GameObject chunk in _session.Stitcher.ActiveChunks)
            {
                ChunkDescriptor cdesc = chunk != null ? chunk.GetComponent<ChunkDescriptor>() : null;
                if (cdesc != null && cdesc.slotType == ChunkSlotType.EliteArena)
                {
                    Assert.IsNull(chunk.GetComponentInChildren<AlchemyPoolHazard>(true), "EliteArena must not spawn active AlchemyPoolHazard.");
                }
            }

            AlchemyPoolHazard alchemy = Object.FindAnyObjectByType<AlchemyPoolHazard>();
            BloodThrallAI thrall3 = Object.FindAnyObjectByType<BloodThrallAI>();
            Assert.IsNotNull(alchemy, "T03 must contain at least one AlchemyPoolHazard.");
            Assert.IsNotNull(alchemy.transform.Find("AcidPuddleVisual"), "AlchemyPoolHazard must create AcidPuddleVisual.");
            Assert.IsNotNull(thrall3);

            thrall3.transform.position = alchemy.transform.position + new Vector3(1.5f, 0f, 0f);
            float hpBeforeAcid = thrall3.Hp;
            _motor.ResetMotor(alchemy.transform.position + new Vector3(-2.2f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.SecondaryAttack);
            yield return new WaitForSeconds(0.20f);

            Assert.IsTrue(alchemy.IsVialSplashed, "Player attack must splash AlchemyPoolHazard vial.");
            Assert.IsTrue(!thrall3.IsAlive || thrall3.Hp < hpBeforeAcid, "Alchemy vial splash must damage adjacent enemy.");

            // 2. Act II (T02_BloodFortress): BrazierFlameHazard active surge damages adjacent enemy + displays telegraph & flame pillar + omitted from EliteArena
            _session.DebugCycleToNextThemeStage();
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(ThemeId.T02_BloodFortress, _session.Stitcher.CurrentThemeId);
            foreach (GameObject chunk in _session.Stitcher.ActiveChunks)
            {
                ChunkDescriptor cdesc = chunk != null ? chunk.GetComponent<ChunkDescriptor>() : null;
                if (cdesc != null && cdesc.slotType == ChunkSlotType.EliteArena)
                {
                    Assert.IsNull(chunk.GetComponentInChildren<BrazierFlameHazard>(true), "EliteArena must not spawn active BrazierFlameHazard.");
                }
            }

            BrazierFlameHazard brazier = Object.FindAnyObjectByType<BrazierFlameHazard>();
            BloodThrallAI thrall2 = Object.FindAnyObjectByType<BloodThrallAI>();
            Assert.IsNotNull(brazier, "T02 must contain at least one BrazierFlameHazard.");
            Assert.IsNotNull(thrall2);

            brazier.ForcePhaseForTest(BrazierPhase.Telegraph);
            yield return null;
            Transform telZone = brazier.transform.Find("BrazierTelegraphZone");
            Assert.IsNotNull(telZone, "BrazierFlameHazard must create BrazierTelegraphZone.");
            Assert.IsTrue(telZone.gameObject.activeSelf, "Telegraph phase must show BrazierTelegraphZone.");

            thrall2.transform.position = brazier.transform.position + new Vector3(0.1f, 0.2f, 0f);
            yield return new WaitForFixedUpdate();
            float hpBeforeFlame = thrall2.Hp;
            brazier.ForcePhaseForTest(BrazierPhase.Active);
            yield return null;
            Transform flamePillar = brazier.transform.Find("BrazierFlamePillar");
            Assert.IsNotNull(flamePillar, "BrazierFlameHazard must create BrazierFlamePillar.");
            Assert.IsTrue(flamePillar.gameObject.activeSelf, "Active phase must show BrazierFlamePillar.");

            Assert.Greater(brazier.FlameDamageTicksDealt, 0, "BrazierFlameHazard Active pulse must hit overlapping target.");
            Assert.Less(thrall2.Hp, hpBeforeFlame, "Brazier flame surge must scorch nearby enemy.");

            // 3. Act III (T01_OuterWall): ExplosiveBarrelHazard detonates on flintlock shot and damages adjacent enemy; Spikes show visual warnings
            _session.DebugCycleToNextThemeStage();
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(ThemeId.T01_OuterWall, _session.Stitcher.CurrentThemeId);
            SpikeHazardZone[] spikes1 = Object.FindObjectsByType<SpikeHazardZone>();
            Assert.Greater(spikes1.Length, 0, "T01 GreedVault should still contain a warned SpikeHazardZone.");
            foreach (SpikeHazardZone sp in spikes1)
            {
                Assert.IsNotNull(sp.transform.Find("_SpikeWarnings"), "SpikeHazardZone must create _SpikeWarnings visual markers.");
            }

            ExplosiveBarrelHazard barrel = Object.FindAnyObjectByType<ExplosiveBarrelHazard>();
            BloodThrallAI thrall1 = Object.FindAnyObjectByType<BloodThrallAI>();
            Assert.IsNotNull(barrel, "T01 must contain at least one ExplosiveBarrelHazard.");
            Assert.IsNotNull(thrall1);

            thrall1.transform.position = barrel.transform.position + new Vector3(1.6f, 0f, 0f);
            float hpBeforeBlast = thrall1.Hp;
            _motor.ResetMotor(barrel.transform.position + new Vector3(-1.8f, 0f, 0f), 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.SecondaryAttack);
            yield return new WaitForSeconds(0.20f);

            Assert.IsTrue(barrel.IsDetonated, "Flintlock shot must detonate ExplosiveBarrelHazard.");
            Assert.IsTrue(!thrall1.IsAlive || thrall1.Hp < hpBeforeBlast, "Barrel detonation must damage nearby enemy.");
        }

        [UnityTest]
        public IEnumerator LoreTabletInteractable_InspectUnlocksMetaSaveAndOpensModal()
        {
            yield return LoadGameplayRun(20260822, ThemeId.T01_OuterWall);

            LoreTabletInteractable tablet = Object.FindAnyObjectByType<LoreTabletInteractable>();
            Assert.IsNotNull(tablet, "StartPorch must spawn LoreTabletInteractable.");
            Assert.AreEqual(0, tablet.TabletIndex);
            Assert.IsFalse(MetaSaveService.IsLoreTabletDiscovered(0));
            Assert.IsFalse(_loreModal.IsOpen);

            _motor.ResetMotor(tablet.transform.position, 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.Interact);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(tablet.HasBeenReadInRun);
            Assert.IsTrue(MetaSaveService.IsLoreTabletDiscovered(0), "Reading tablet 0 must persist discovery in MetaSaveService.");
            Assert.IsTrue(_loreModal.IsOpen, "Inspecting LoreTabletInteractable must open LoreModalView.");
            Assert.AreEqual(0f, Time.timeScale, 0.01f);

            _loreModal.CloseModal();
            yield return null;
            Assert.IsFalse(_loreModal.IsOpen);
            Assert.AreEqual(1.0f, Time.timeScale, 0.01f);
            Assert.IsFalse(GameEventBus.IsGamePaused);
        }

        [UnityTest]
        public IEnumerator BossEncounterController_ActivatesInEliteArenaTriggersPhase2AndAwardsDefeat()
        {
            yield return LoadGameplayRun(20260833, ThemeId.T03_AlchemicalCrypt);

            Assert.IsTrue(_boss.IsConfigured, "BossEncounterController must configure Act I Boss in EliteArena.");
            Assert.AreEqual(1, _boss.TrackedBossCount, "Act I Boss must track Gavin (BloodKnight).");
            Assert.IsFalse(_boss.IsBossDefeated);

            BloodKnightAI gavin = Object.FindAnyObjectByType<BloodKnightAI>();
            Assert.IsNotNull(gavin);

            // Approach Gavin in EliteArena -> activates Boss HUD
            _motor.ResetMotor(gavin.transform.position + new Vector3(-3.0f, 0f, 0f), 1);
            yield return null;
            Assert.IsTrue(_boss.IsEncounterActive, "Approaching EliteArena must activate Boss HUD.");

            // Drop Gavin below 55% HP -> Phase 2 summons 2 reinforcements & adds Blood Shield
            int enemiesBeforeP2 = _session.Stitcher.SpawnedEnemies.Count;
            gavin.ReceiveDamage(new DamageRequest
            {
                Amount = gavin.MaxHp * 0.50f,
                HitPoint = gavin.transform.position,
                HitDirection = Vector2.right,
                Kind = AttackKind.MordecaiFlintlock,
                CanBreakFrontShield = true
            });
            yield return null;

            Assert.IsTrue(_boss.IsPhase2Triggered, "Dropping Act I Boss below 55% HP must trigger Phase II.");
            Assert.Greater(_session.Stitcher.SpawnedEnemies.Count, enemiesBeforeP2, "Act I Phase II must summon Thrall reinforcements.");

            // Finish Gavin -> Boss Defeated + Gold Bounty
            int goldBeforeKill = _player.Gold;
            gavin.ReceiveDamage(new DamageRequest
            {
                Amount = gavin.MaxHp * 2.0f,
                HitPoint = gavin.transform.position,
                HitDirection = Vector2.right,
                Kind = AttackKind.ViegoClaw,
                CanBreakFrontShield = true
            });
            yield return null;

            Assert.IsTrue(_boss.IsBossDefeated, "Slaying all tracked Boss actors must mark Boss defeated.");
            Assert.GreaterOrEqual(_player.Gold, goldBeforeKill + 50, "Defeating Act Boss must grant +50 Gold bounty.");

            // Cycle to Act II -> Twin Wardens tracks 2 Boss actors (BloodKnight + BloodPriest)
            _session.DebugCycleToNextThemeStage();
            yield return null;
            Assert.IsTrue(_boss.IsConfigured);
            Assert.AreEqual(2, _boss.TrackedBossCount, "Act II Twin Wardens must track both BloodKnight and BloodPriest.");
        }

        [UnityTest]
        public IEnumerator EnemiesBlockedByClosedWoodenDoor_And_InquisitorHitCancelsAimLaser()
        {
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(BloodDebtConstants.LayerEnemy, BloodDebtConstants.LayerDestructibleDoor),
                "Physics2D matrix must collide Enemy with DestructibleDoor.");
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(BloodDebtConstants.LayerEnemyHitbox, BloodDebtConstants.LayerDestructibleDoor),
                "Physics2D matrix must collide EnemyHitbox with DestructibleDoor.");

            yield return LoadGameplayRun(20260844, ThemeId.T01_OuterWall);

            // 1. Closed wooden door blocks patrolling/chasing enemy
            DestructibleDoor door = null;
            DestructibleDoor[] allDoors = Object.FindObjectsByType<DestructibleDoor>();
            for (int i = 0; i < allDoors.Length; i++)
            {
                if (allDoors[i] != null && !allDoors[i].IsShattered && allDoors[i].transform.position.x > 100f)
                {
                    door = allDoors[i];
                    break;
                }
            }
            if (door == null && allDoors.Length > 0) door = allDoors[0];
            Assert.IsNotNull(door, "Expected at least one intact DestructibleDoor in T01.");

            BloodThrallAI thrall = Object.FindAnyObjectByType<BloodThrallAI>();
            Assert.IsNotNull(thrall);
            thrall.transform.position = door.transform.position + new Vector3(-2.0f, 0f, 0f);
            _motor.ResetMotor(door.transform.position + new Vector3(2.2f, 0f, 0f), -1);

            for (int i = 0; i < 30; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsFalse(door.IsShattered, "Enemy movement must not shatter closed door.");
            Assert.Less(thrall.transform.position.x, door.transform.position.x - 0.1f,
                "Closed DestructibleDoor must prevent enemy from crossing onto player's side.");

            // 2. Taking non-lethal damage during Inquisitor red aim laser must immediately cancel the shot
            InquisitorAI inq = Object.FindAnyObjectByType<InquisitorAI>();
            Assert.IsNotNull(inq);
            inq.transform.position = new Vector3(11.0f, 4.0f, 0f);
            _motor.ResetMotor(new Vector3(5.0f, 4.0f, 0f), 1);

            bool enteredAim = false;
            for (int i = 0; i < 45; i++)
            {
                yield return new WaitForFixedUpdate();
                if (inq.IsAimingTelegraph && inq.IsAimLineVisible)
                {
                    enteredAim = true;
                    break;
                }
            }
            Assert.IsTrue(enteredAim, "Inquisitor must enter AimTelegraph with visible red laser before interrupt test.");

            float hpBefore = _player.CurrentHp;
            inq.ReceiveDamage(new DamageRequest
            {
                Amount = 10f,
                HitPoint = inq.transform.position,
                HitDirection = Vector2.right,
                Kind = AttackKind.MordecaiSword,
                KnockbackSpeed = 3.0f
            });

            Assert.IsFalse(inq.IsAimingTelegraph, "Non-lethal hit must cancel Inquisitor AimTelegraph immediately.");
            Assert.IsFalse(inq.IsAimLineVisible, "Non-lethal hit must hide Inquisitor aim laser immediately.");

            // Wait ~0.60s (past interrupted aim completion, before new interrupt cooldown finishes) and verify no shot fired
            for (int i = 0; i < 30; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            Assert.AreEqual(0, Object.FindObjectsByType<EnemyProjectile>().Length,
                "Interrupted Inquisitor must NOT still trigger projectile after taking hit.");
            Assert.AreEqual(hpBefore, _player.CurrentHp, 0.5f,
                "Player must not be hit by a canceled Inquisitor shot.");
        }
    }
}
