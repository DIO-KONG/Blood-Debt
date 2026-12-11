using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Authoritative 6-tier difficulty escalation ("Blood Oath 0 - V") table governing
    /// enemy HP/damage/windup scaling, Viego bleed acceleration, Altar penalties,
    /// ambient darkness, and Blood Remnants reward multipliers.
    /// </summary>
    public static class BloodOathCatalog
    {
        public const int MaxOathTier = 5;

        public static BloodOathModifiers GetModifiers(int oathTier)
        {
            int tier = Mathf.Clamp(oathTier, 0, MaxOathTier);
            switch (tier)
            {
                case 1:
                    return new BloodOathModifiers
                    {
                        OathTier = 1,
                        EnemyHpMultiplier = 1.20f,
                        EnemyDamageMultiplier = 1.00f,
                        EnemyWindupMultiplier = 0.88f,
                        DrainRateMultiplier = 1.00f,
                        ForgeCostPenaltyGold = 10,
                        AltarHealFloorOverride = -1f,
                        AmbientDarknessMultiplier = 1.00f,
                        RemnantsRewardMultiplier = 1.25f
                    };
                case 2:
                    return new BloodOathModifiers
                    {
                        OathTier = 2,
                        EnemyHpMultiplier = 1.35f,
                        EnemyDamageMultiplier = 1.08f,
                        EnemyWindupMultiplier = 0.84f,
                        DrainRateMultiplier = 1.05f,
                        ForgeCostPenaltyGold = 10,
                        AltarHealFloorOverride = -1f,
                        AmbientDarknessMultiplier = 1.00f,
                        RemnantsRewardMultiplier = 1.50f
                    };
                case 3:
                    return new BloodOathModifiers
                    {
                        OathTier = 3,
                        EnemyHpMultiplier = 1.50f,
                        EnemyDamageMultiplier = 1.15f,
                        EnemyWindupMultiplier = 0.80f,
                        DrainRateMultiplier = 1.20f,
                        ForgeCostPenaltyGold = 15,
                        AltarHealFloorOverride = 0.60f,
                        AmbientDarknessMultiplier = 1.00f,
                        RemnantsRewardMultiplier = 1.75f
                    };
                case 4:
                    return new BloodOathModifiers
                    {
                        OathTier = 4,
                        EnemyHpMultiplier = 1.65f,
                        EnemyDamageMultiplier = 1.22f,
                        EnemyWindupMultiplier = 0.76f,
                        DrainRateMultiplier = 1.25f,
                        ForgeCostPenaltyGold = 20,
                        AltarHealFloorOverride = 0.60f,
                        AmbientDarknessMultiplier = 0.85f,
                        RemnantsRewardMultiplier = 2.00f
                    };
                case 5:
                    return new BloodOathModifiers
                    {
                        OathTier = 5,
                        EnemyHpMultiplier = 1.85f,
                        EnemyDamageMultiplier = 1.35f,
                        EnemyWindupMultiplier = 0.72f,
                        DrainRateMultiplier = 1.30f,
                        ForgeCostPenaltyGold = 25,
                        AltarHealFloorOverride = 0.60f,
                        AmbientDarknessMultiplier = 0.80f,
                        RemnantsRewardMultiplier = 2.50f
                    };
                default:
                    return new BloodOathModifiers
                    {
                        OathTier = 0,
                        EnemyHpMultiplier = 1.00f,
                        EnemyDamageMultiplier = 1.00f,
                        EnemyWindupMultiplier = 1.00f,
                        DrainRateMultiplier = 1.00f,
                        ForgeCostPenaltyGold = 0,
                        AltarHealFloorOverride = -1f,
                        AmbientDarknessMultiplier = 1.00f,
                        RemnantsRewardMultiplier = 1.00f
                    };
            }
        }

        public static string GetTitleKey(int oathTier)
        {
            int tier = Mathf.Clamp(oathTier, 0, MaxOathTier);
            return $"OATH_TITLE_{tier}";
        }

        public static string GetDescKey(int oathTier)
        {
            int tier = Mathf.Clamp(oathTier, 0, MaxOathTier);
            return $"OATH_DESC_{tier}";
        }
    }
}
