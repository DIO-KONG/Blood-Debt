using BloodDebt.Core;
using BloodDebt.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BloodDebt.Tests.EditMode
{
    public class BloodDebtFormulaTests
    {
        private BloodDebtFormulaConfigSO _cfg;

        [SetUp]
        public void SetUp()
        {
            _cfg = AssetDatabase.LoadAssetAtPath<BloodDebtFormulaConfigSO>("Assets/_Project/Configs/BloodDebtFormulaConfig.asset");
            Assert.IsNotNull(_cfg, "BloodDebtFormulaConfig.asset must exist.");
        }

        [Test]
        public void AttackAndSpeedMultipliers_MatchGddExactly()
        {
            // Unawakened N < 8
            Assert.AreEqual(0.35f, BloodDebtCalculator.GetAttackMultiplier(0, _cfg), 1e-4f);
            Assert.AreEqual(1.00f, BloodDebtCalculator.GetSpeedMultiplier(0, _cfg), 1e-4f);
            Assert.IsFalse(BloodDebtCalculator.CanBreakShield(0, _cfg));

            Assert.AreEqual(0.77f, BloodDebtCalculator.GetAttackMultiplier(7, _cfg), 1e-4f);
            Assert.AreEqual(1.105f, BloodDebtCalculator.GetSpeedMultiplier(7, _cfg), 1e-4f);
            Assert.IsFalse(BloodDebtCalculator.CanBreakShield(7, _cfg));

            // Awakened N >= 8
            Assert.AreEqual(1.15f, BloodDebtCalculator.GetAttackMultiplier(8, _cfg), 1e-4f);
            Assert.AreEqual(1.20f, BloodDebtCalculator.GetSpeedMultiplier(8, _cfg), 1e-4f);
            Assert.IsTrue(BloodDebtCalculator.CanBreakShield(8, _cfg));

            Assert.AreEqual(1.85f, BloodDebtCalculator.GetAttackMultiplier(15, _cfg), 1e-4f);
            Assert.AreEqual(1.375f, BloodDebtCalculator.GetSpeedMultiplier(15, _cfg), 1e-4f);

            Assert.AreEqual(2.35f, BloodDebtCalculator.GetAttackMultiplier(20, _cfg), 1e-4f);
            Assert.AreEqual(1.50f, BloodDebtCalculator.GetSpeedMultiplier(20, _cfg), 1e-4f);
        }

        [Test]
        public void DrainRates_MatchGddExactly()
        {
            Assert.AreEqual(0.045f, BloodDebtCalculator.GetDrainPctPerSec(0, _cfg), 1e-5f);
            Assert.AreEqual(0.081f, BloodDebtCalculator.GetDrainPctPerSec(8, _cfg), 1e-5f);
            Assert.AreEqual(0.1125f, BloodDebtCalculator.GetDrainPctPerSec(15, _cfg), 1e-5f);
            Assert.AreEqual(0.135f, BloodDebtCalculator.GetDrainPctPerSec(20, _cfg), 1e-5f);
        }

        [Test]
        public void StackCaps_And_SurvivalValves_WorkWithoutStackingBugs()
        {
            var go = new GameObject("TestBloodDebt");
            try
            {
                var sys = go.AddComponent<BloodDebtSystem>();
                sys.SetConfig(_cfg);

                // Normal cap is 20, Last Stand overflow cap is 25
                sys.AddStacks(30, allowOverflow: false);
                Assert.AreEqual(20, sys.CurrentStacks);

                sys.AddStacks(10, allowOverflow: true);
                Assert.AreEqual(25, sys.CurrentStacks);

                // Reset to N=8
                sys.SetStacksForTest(8);
                Assert.AreEqual(8, sys.CurrentStacks);
                Assert.IsTrue(sys.IsAwakened);

                // Kill Grace: +12% / +20%, non-stacking 0.65s freeze
                float healNorm = sys.NotifyViegoKill(false);
                Assert.AreEqual(0.12f, healNorm, 1e-4f);
                Assert.AreEqual(0.65f, sys.DrainFreezeRemaining, 1e-4f);

                float healElite = sys.NotifyViegoKill(true);
                Assert.AreEqual(0.20f, healElite, 1e-4f);
                Assert.AreEqual(0.65f, sys.DrainFreezeRemaining, 1e-4f); // Refreshes, does not stack to 1.30s

                // Frozen drain is 0
                Assert.AreEqual(0f, sys.TickDrain(0.50f, 1.0f, 100f), 1e-4f);
                Assert.AreEqual(0f, sys.TickDrain(0.20f, 1.0f, 100f), 1e-4f);

                // Hit Stanch: 0.30s pause
                sys.NotifyViegoHeavyHit();
                Assert.AreEqual(0.30f, sys.DrainFreezeRemaining, 1e-4f);
                Assert.AreEqual(0f, sys.TickDrain(0.25f, 1.0f, 100f), 1e-4f);

                // Clear freeze and compare 1.0x vs 0.25x Breach Time Dilation drain
                sys.TickDrain(0.20f, 1.0f, 100f);
                float normalDrain = sys.TickDrain(0.80f, 1.0f, 100f);
                float breachDrain = sys.TickDrain(0.80f, 0.25f, 100f);
                Assert.AreEqual(normalDrain * 0.25f, breachDrain, 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                GameEventBus.ResetAllListeners();
            }
        }
    }
}
