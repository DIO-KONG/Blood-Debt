using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Exact Blood Debt numerical formulas and all 4 survival valve constants per GDD Vol.2 Section 3.
    /// </summary>
    [CreateAssetMenu(fileName = "BloodDebtFormulaConfig", menuName = "Blood Debt/Configs/Blood Debt Formula Config")]
    public class BloodDebtFormulaConfigSO : ScriptableObject
    {
        [Header("Stack Thresholds & Caps")]
        public int awakeningThreshold = 8;
        public int normalMaxStacks = 20;
        public int overflowMaxStacks = 25;

        [Header("Below Awakening (0 <= N < 8)")]
        public float lowBaseAtkMultiplier = 0.35f;
        public float lowAtkPerStack = 0.06f;
        public float lowSpeedPerStack = 0.015f;

        [Header("Awakened Frenzy (N >= 8)")]
        public float awakenedBaseAtkMultiplier = 1.15f;
        public float awakenedAtkPerExtraStack = 0.10f;
        public float awakenedSpeedPerStack = 0.025f;

        [Header("Viego Health Drain (Fraction of MaxHP per second)")]
        public float baseDrainFractionPerSec = 0.045f;
        public float drainFractionPerStackPerSec = 0.0045f;

        [Header("Four Anti-Frustration Survival Valves")]
        public float killHealNormalFraction = 0.12f;
        public float killHealEliteFraction = 0.20f;
        public float killGraceFreezeSec = 0.65f;
        public float eliteHitStanchSec = 0.30f;
        public float breachDilationScale = 0.25f;
        public float breachDilationDurationSec = 0.80f;
        public float lastStandHpFloorFraction = 0.20f;
        public int lastStandBonusStacks = 5;
        public float altarRekindleHpFloorFraction = 0.70f;

        public bool IsAwakened(int stacks) => stacks >= awakeningThreshold;

        public float EvaluateAttackMultiplier(int stacks)
        {
            int n = Mathf.Clamp(stacks, 0, overflowMaxStacks);
            if (n < awakeningThreshold)
            {
                return lowBaseAtkMultiplier + lowAtkPerStack * n;
            }
            return awakenedBaseAtkMultiplier + awakenedAtkPerExtraStack * (n - awakeningThreshold);
        }

        public float EvaluateSpeedMultiplier(int stacks)
        {
            int n = Mathf.Clamp(stacks, 0, overflowMaxStacks);
            return n < awakeningThreshold
                ? 1.0f + lowSpeedPerStack * n
                : 1.0f + awakenedSpeedPerStack * n;
        }

        public float EvaluateDrainFractionPerSec(int stacks)
        {
            int n = Mathf.Clamp(stacks, 0, overflowMaxStacks);
            return baseDrainFractionPerSec + drainFractionPerStackPerSec * n;
        }
    }
}
