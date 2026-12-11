using System;
using UnityEngine;

namespace BloodDebt.Core
{
    [Serializable]
    public struct RelicLevelParams
    {
        public float radiusOrRange;
        public float baseDamage;
        public float stackDamageScale;
        public float damageMultiplier;
        public float hpThreshold;
        public float shieldPerHitFrac;
        public float shieldCapFrac;
        public float eliteStaggerSec;
        public float drainImmunitySec;
        public float zoneDurationSec;
        public float zoneTickDamage;
        public float killGraceOverrideSec;
        public int multiHitRefundThreshold;
        public float shrapnelRadius;
        public int shrapnelBonusStacks;
    }

    /// <summary>
    /// Data-driven Lv.1-Lv.3 relic definition supporting Gold Forging (60G -> Lv.2, 110G -> Lv.3).
    /// </summary>
    [CreateAssetMenu(fileName = "RelicConfig", menuName = "Blood Debt/Configs/Relic Config")]
    public class RelicConfigSO : ScriptableObject
    {
        public RelicId relicId;
        public string displayNameZh;
        public string displayNameEn;
        public Color accentColor = new Color(0.95f, 0.25f, 0.30f, 1f);
        public Sprite icon;
        public int upgradeCostLv2 = 60;
        public int upgradeCostLv3 = 110;

        [TextArea] public string descLv1Zh;
        [TextArea] public string descLv2Zh;
        [TextArea] public string descLv3Zh;

        [TextArea] public string descLv1En;
        [TextArea] public string descLv2En;
        [TextArea] public string descLv3En;
        public string loreFootnoteKey;

        public RelicLevelParams lv1;
        public RelicLevelParams lv2;
        public RelicLevelParams lv3;

        public RelicLevelParams GetParamsForLevel(int level)
        {
            if (level >= 3) return lv3;
            if (level == 2) return lv2;
            return lv1;
        }

        public int GetUpgradeCostToNextLevel(int currentLevel)
        {
            if (currentLevel <= 0) return 0;
            if (currentLevel == 1) return upgradeCostLv2;
            if (currentLevel == 2) return upgradeCostLv3;
            return 0;
        }

        public string GetLevelDescZh(int level)
        {
            if (level >= 3) return descLv3Zh;
            if (level == 2) return descLv2Zh;
            return descLv1Zh;
        }

        public string GetDisplayName(GameLanguage lang)
        {
            if (lang == GameLanguage.En && !string.IsNullOrEmpty(displayNameEn))
            {
                return displayNameEn;
            }
            return string.IsNullOrEmpty(displayNameZh) ? relicId.ToString() : displayNameZh;
        }

        public string GetLevelDesc(int level, GameLanguage lang)
        {
            if (lang == GameLanguage.En)
            {
                string en = level >= 3 ? descLv3En : (level == 2 ? descLv2En : descLv1En);
                if (!string.IsNullOrEmpty(en))
                {
                    return en;
                }
            }
            return GetLevelDescZh(level);
        }
    }
}
