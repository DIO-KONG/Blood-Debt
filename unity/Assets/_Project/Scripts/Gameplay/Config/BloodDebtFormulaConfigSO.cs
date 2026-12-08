using UnityEngine;

namespace BloodDebt.Gameplay
{
    [CreateAssetMenu(fileName = "BloodDebtFormulaConfig", menuName = "Blood Debt/Configs/Blood Debt Formula Config")]
    public sealed class BloodDebtFormulaConfigSO : ScriptableObject
    {
        [Header("Stack Caps & Threshold")]
        public int awakeningThreshold = 8;
        public int normalMaxStacks = 20;
        public int overflowMaxStacks = 25;

        [Header("Unawakened Tier (0 <= N < 8)")]
        public float unawakenedAtkBase = 0.35f;
        public float unawakenedAtkPerStack = 0.06f;
        public float unawakenedSpdPerStack = 0.015f;

        [Header("Awakened Tier (N >= 8)")]
        public float awakenedAtkBase = 1.15f;
        public float awakenedAtkPerExtraStack = 0.10f;
        public float awakenedSpdPerStack = 0.025f;

        [Header("Berserk Health Drain")]
        public float baseDrainPctPerSec = 0.045f;
        public float drainPctPerStackPerSec = 0.0045f;

        [Header("Survival Valves")]
        public float killHealPctNormal = 0.12f;
        public float killHealPctElite = 0.20f;
        public float killGraceDuration = 0.65f;
        public float eliteHitStanchDuration = 0.30f;
        public float breachDilationDuration = 0.80f;
        public float breachWorldTimeScale = 0.25f;
        public float lastStandMinHpPct = 0.20f;
        public int lastStandBonusDebt = 5;
        public float lastStandInvulnDuration = 0.55f;
    }
}
