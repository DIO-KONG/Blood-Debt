using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Authoritative Blood Debt stack tracker, multiplier evaluator, and 4-valve survival protector.
    /// </summary>
    public class BloodDebtSystem : MonoBehaviour
    {
        [SerializeField] private BloodDebtFormulaConfigSO formulaConfig;

        public BloodDebtFormulaConfigSO Config => formulaConfig;
        public int CurrentStacks { get; private set; }
        public int MaxStacks => formulaConfig != null ? formulaConfig.normalMaxStacks : 20;
        public int OverflowMaxStacks => formulaConfig != null ? formulaConfig.overflowMaxStacks : 25;
        public bool IsAwakened => formulaConfig != null ? formulaConfig.IsAwakened(CurrentStacks) : CurrentStacks >= 8;
        public float DrainFreezeRemainingSec { get; private set; }
        public bool IsDrainFrozen => DrainFreezeRemainingSec > 0f;

        public float AttackMultiplier => formulaConfig != null
            ? formulaConfig.EvaluateAttackMultiplier(CurrentStacks)
            : (CurrentStacks < 8 ? 0.35f + 0.06f * CurrentStacks : 1.15f + 0.10f * (CurrentStacks - 8));

        public float SpeedMultiplier => formulaConfig != null
            ? formulaConfig.EvaluateSpeedMultiplier(CurrentStacks)
            : (CurrentStacks < 8 ? 1f + 0.015f * CurrentStacks : 1f + 0.025f * CurrentStacks);

        public float DrainFractionPerSec
        {
            get
            {
                float baseRate = formulaConfig != null
                    ? formulaConfig.EvaluateDrainFractionPerSec(CurrentStacks)
                    : 0.045f + 0.0045f * CurrentStacks;
                return baseRate * BloodOathCatalog.GetModifiers(RunLaunchConfig.OathTier).DrainRateMultiplier;
            }
        }

        public void SetConfig(BloodDebtFormulaConfigSO cfg)
        {
            formulaConfig = cfg;
        }

        public void ResetDebt()
        {
            CurrentStacks = 0;
            DrainFreezeRemainingSec = 0f;
            GameEventBus.RaiseBloodDebtChanged(CurrentStacks, MaxStacks, IsAwakened);
        }

        public void AddStacks(int delta, bool allowOverflow = false)
        {
            if (delta <= 0)
            {
                return;
            }

            int cap = allowOverflow ? OverflowMaxStacks : MaxStacks;
            int next = Mathf.Min(cap, CurrentStacks + delta);
            if (next != CurrentStacks)
            {
                bool wasAwakened = IsAwakened;
                CurrentStacks = next;
                GameEventBus.RaiseBloodDebtChanged(CurrentStacks, MaxStacks, IsAwakened);

                if (!wasAwakened && IsAwakened)
                {
                    GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_DEBT_GOLDEN_8"), 3.0f);
                }
            }
        }

        public void ClearStacks()
        {
            CurrentStacks = 0;
            DrainFreezeRemainingSec = 0f;
            GameEventBus.RaiseBloodDebtChanged(CurrentStacks, MaxStacks, IsAwakened);
        }

        /// <summary>
        /// Ticks Viego's continuous bleed drain using world-scaled delta time (so 0.25x door breach slows bleed by 75%)
        /// while ticking Freeze Grace timers in real delta time.
        /// </summary>
        public float TickDrain(float realDeltaTime, float worldDeltaTime, float currentHp, float maxHp)
        {
            if (DrainFreezeRemainingSec > 0f)
            {
                DrainFreezeRemainingSec = Mathf.Max(0f, DrainFreezeRemainingSec - Mathf.Max(0f, realDeltaTime));
                return currentHp;
            }

            float loss = maxHp * DrainFractionPerSec * Mathf.Max(0f, worldDeltaTime);
            return Mathf.Max(0f, currentHp - loss);
        }

        public void GrantDrainImmunity(float durationSec)
        {
            if (durationSec <= 0f) return;
            DrainFreezeRemainingSec = Mathf.Max(DrainFreezeRemainingSec, durationSec);
        }

        /// <summary>
        /// Valve #2: Hit Stanch — hitting an elite or high-armor enemy pauses drain for 0.30s without healing.
        /// </summary>
        public void NotifyMeleeHit(bool isViego, bool targetIsEliteOrHighArmor)
        {
            if (!isViego || !targetIsEliteOrHighArmor)
            {
                return;
            }

            float stanch = formulaConfig != null ? formulaConfig.eliteHitStanchSec : 0.30f;
            DrainFreezeRemainingSec = Mathf.Max(DrainFreezeRemainingSec, stanch);
        }

        /// <summary>
        /// Valve #1: Kill Grace Period — Viego kills heal 12% MaxHP (20% Elite/Priest) and freeze drain for 0.65s
        /// (or optional relic override e.g. 0.90s), refreshing without stacking.
        /// </summary>
        public float NotifyEnemyKilled(
            bool isViego,
            bool grantsMajorKillHeal,
            int bloodDebtReward,
            float currentHp,
            float maxHp,
            float killGraceOverrideSec = -1f,
            bool addBloodDebtStacks = true)
        {
            if (addBloodDebtStacks)
            {
                AddStacks(Mathf.Max(1, bloodDebtReward), allowOverflow: false);
            }

            if (!isViego)
            {
                return currentHp;
            }

            float healFrac = formulaConfig != null
                ? (grantsMajorKillHeal ? formulaConfig.killHealEliteFraction : formulaConfig.killHealNormalFraction)
                : (grantsMajorKillHeal ? 0.20f : 0.12f);
            float baseFreeze = (formulaConfig != null ? formulaConfig.killGraceFreezeSec : 0.65f) + MetaSaveService.BonusKillGraceSec;
            float freezeSec = killGraceOverrideSec > 0f ? Mathf.Max(baseFreeze, killGraceOverrideSec) : baseFreeze;

            // Refresh freeze duration without stacking cumulatively.
            DrainFreezeRemainingSec = Mathf.Max(DrainFreezeRemainingSec, freezeSec);
            return Mathf.Min(maxHp, currentHp + maxHp * healFrac);
        }

        /// <summary>
        /// Valve #4: Last Stand Shatter — lethal hit in Mordecai form clamps HP to 20% MaxHP and adds +5 Blood Debt.
        /// </summary>
        public float ApplyLastStandShatter(float maxHp)
        {
            int bonus = formulaConfig != null ? formulaConfig.lastStandBonusStacks : 5;
            float baseFloor = formulaConfig != null ? formulaConfig.lastStandHpFloorFraction : 0.20f;
            float floorFrac = Mathf.Min(0.75f, baseFloor + MetaSaveService.LastStandBonusFloorFrac);
            AddStacks(bonus, allowOverflow: true);
            float immunity = 0.45f + MetaSaveService.LastStandPostShatterImmunitySec;
            DrainFreezeRemainingSec = Mathf.Max(DrainFreezeRemainingSec, immunity);
            return maxHp * floorFrac;
        }
    }
}
