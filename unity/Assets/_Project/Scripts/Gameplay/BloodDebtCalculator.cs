using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// Stateless math helper implementing exact Blood Debt formulas from GDD Vol.2 §3.1.
    /// </summary>
    public static class BloodDebtCalculator
    {
        public static bool IsAwakened(int stacks, BloodDebtFormulaConfigSO cfg)
        {
            int threshold = cfg != null ? cfg.awakeningThreshold : 8;
            return stacks >= threshold;
        }

        public static bool CanBreakShield(int stacks, BloodDebtFormulaConfigSO cfg)
        {
            return IsAwakened(stacks, cfg);
        }

        public static float GetAttackMultiplier(int stacks, BloodDebtFormulaConfigSO cfg)
        {
            int n = Mathf.Max(0, stacks);
            if (cfg == null)
            {
                return n < 8 ? 0.35f + 0.06f * n : 1.15f + 0.10f * (n - 8);
            }

            if (n < cfg.awakeningThreshold)
            {
                return cfg.unawakenedAtkBase + cfg.unawakenedAtkPerStack * n;
            }
            return cfg.awakenedAtkBase + cfg.awakenedAtkPerExtraStack * (n - cfg.awakeningThreshold);
        }

        public static float GetSpeedMultiplier(int stacks, BloodDebtFormulaConfigSO cfg)
        {
            int n = Mathf.Max(0, stacks);
            if (cfg == null)
            {
                return n < 8 ? 1.00f + 0.015f * n : 1.00f + 0.025f * n;
            }

            return n < cfg.awakeningThreshold
                ? 1.00f + cfg.unawakenedSpdPerStack * n
                : 1.00f + cfg.awakenedSpdPerStack * n;
        }

        public static float GetDrainPctPerSec(int stacks, BloodDebtFormulaConfigSO cfg)
        {
            int n = Mathf.Max(0, stacks);
            if (cfg == null)
            {
                return 0.045f + 0.0045f * n;
            }
            return cfg.baseDrainPctPerSec + cfg.drainPctPerStackPerSec * n;
        }
    }
}
