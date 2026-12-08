using BloodDebt.Core;
using BloodDebt.Editor;
using BloodDebt.Gameplay.Animation;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtM2EditModeTests
    {
        [Test]
        public void BloodDebtFormula_MatchesExactGddMultipliersAndDrain()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<BloodDebtFormulaConfigSO>("Assets/_Project/Configs/BloodDebtFormulaConfig.asset");
            Assert.IsNotNull(cfg, "BloodDebtFormulaConfig.asset missing");

            Assert.AreEqual(0.35f, cfg.EvaluateAttackMultiplier(0), 0.001f);
            Assert.AreEqual(0.77f, cfg.EvaluateAttackMultiplier(7), 0.001f);
            Assert.AreEqual(1.15f, cfg.EvaluateAttackMultiplier(8), 0.001f);
            Assert.AreEqual(1.55f, cfg.EvaluateAttackMultiplier(12), 0.001f);
            Assert.AreEqual(1.85f, cfg.EvaluateAttackMultiplier(15), 0.001f);
            Assert.AreEqual(2.35f, cfg.EvaluateAttackMultiplier(20), 0.001f);

            Assert.AreEqual(1.00f, cfg.EvaluateSpeedMultiplier(0), 0.001f);
            Assert.AreEqual(1.105f, cfg.EvaluateSpeedMultiplier(7), 0.001f);
            Assert.AreEqual(1.20f, cfg.EvaluateSpeedMultiplier(8), 0.001f);
            Assert.AreEqual(1.375f, cfg.EvaluateSpeedMultiplier(15), 0.001f);

            Assert.AreEqual(0.045f, cfg.EvaluateDrainFractionPerSec(0), 0.0005f);
            Assert.AreEqual(0.081f, cfg.EvaluateDrainFractionPerSec(8), 0.0005f);
            Assert.AreEqual(0.1125f, cfg.EvaluateDrainFractionPerSec(15), 0.0005f);
            Assert.AreEqual(0.135f, cfg.EvaluateDrainFractionPerSec(20), 0.0005f);
        }

        [Test]
        public void LocalTimeScaleService_NeverTouchesGlobalUnityTimeScale()
        {
            LocalTimeScaleService.Reset();
            Time.timeScale = 1.0f;

            LocalTimeScaleService.TriggerDilation(0.25f, 0.80f);
            Assert.IsTrue(LocalTimeScaleService.IsDilationActive);
            Assert.AreEqual(0.25f, LocalTimeScaleService.WorldTimeScale, 0.001f);
            Assert.AreEqual(1.0f, Time.timeScale, 0.001f);

            LocalTimeScaleService.Tick(0.40f);
            Assert.IsTrue(LocalTimeScaleService.IsDilationActive);
            Assert.AreEqual(0.25f, LocalTimeScaleService.WorldTimeScale, 0.001f);

            LocalTimeScaleService.Tick(0.45f);
            Assert.IsFalse(LocalTimeScaleService.IsDilationActive);
            Assert.AreEqual(1.0f, LocalTimeScaleService.WorldTimeScale, 0.001f);
            Assert.AreEqual(1.0f, Time.timeScale, 0.001f);
        }

        [Test]
        public void PlayerRootAndEnemies_HaveValidCollidersAndAllAnimationClipsResolved()
        {
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerRoot.prefab");
            Assert.IsNotNull(playerPrefab);

            var cap = playerPrefab.GetComponent<CapsuleCollider2D>();
            Assert.IsNotNull(cap);
            Assert.LessOrEqual(cap.size.y, 1.80f, "Player capsule must clear 1x2u doorways with >=0.20u margin.");
            Assert.IsNotNull(cap.sharedMaterial);
            Assert.AreEqual(0f, cap.sharedMaterial.friction, 0.001f);

            var drivers = playerPrefab.GetComponentsInChildren<ActorAnimatorDriver>(true);
            Assert.AreEqual(2, drivers.Length);
            ActorAnimatorDriver mordDriver = drivers[0];
            ActorAnimatorDriver viegoDriver = drivers[1];

            string[] mordActions = { "idle", "run", "slash_a", "slash_b", "shoot", "roll", "fall_to_roll", "jump", "fall_idle", "land", "hit", "death", "interact", "reload", "transform" };
            foreach (string act in mordActions)
            {
                Assert.IsTrue(mordDriver.HasAction(act), $"Mordecai missing action '{act}'");
            }

            string[] viegoActions = { "idle", "run", "claw_1", "claw_2", "claw_3", "jump", "fall_idle", "land", "hit", "death", "roar", "dash" };
            foreach (string act in viegoActions)
            {
                Assert.IsTrue(viegoDriver.HasAction(act), $"Viego missing action '{act}'");
            }

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/BloodThrall.prefab")?.GetComponent<BloodThrallAI>());
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Inquisitor.prefab")?.GetComponent<InquisitorAI>());
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/SilverSentinel.prefab")?.GetComponent<SilverSentinelAI>());
        }

        [Test]
        public void RuleTilesAndAllChunkPrefabs_RemainValidWithZeroPinkShaders()
        {
            if (string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path))
            {
                EditorSceneManager.OpenScene(BloodDebtProjectSetup.GameplayScenePath, OpenSceneMode.Single);
            }
            string report = BloodDebtProjectSetup.VerifyRuleTilesAndPrefabs();
            Assert.IsTrue(report.Contains("PASSED"), report);
        }
    }
}
