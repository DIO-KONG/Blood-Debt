using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Data-driven configuration for each enemy archetype.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "Blood Debt/Configs/Enemy Config")]
    public class EnemyConfigSO : ScriptableObject
    {
        public string entityId = "blood_thrall";
        public string displayName = "血奴杂兵";
        public float maxHp = 40f;
        public float moveSpeed = 3.2f;
        public float patrolSpeed = 1.6f;
        public float patrolRadius = 3.5f;
        public float aggroRange = 8.0f;
        [Tooltip("Require an unobstructed line to the player. Disable to use range checks only.")]
        public bool enableLineOfSight = true;
        public float attackRange = 1.5f;
        public float windupSec = 0.35f;
        public float activeSec = 0.14f;
        [Min(0f), Tooltip("Blood Bat: stationary pause after diving, before pullback.")]
        public float divePauseSec;
        public float recoverySec = 0.35f;
        public float cooldownSec = 0.90f;
        public float attackDamage = 16f;
        public float projectileSpeed = 15.5f;
        public float recoilStepSpeed = 3.2f;
        public int bloodDebtReward = 1;
        public int goldReward = 8;
        public int ammoRewardOnKill = 0;
        public bool isElite;
        public bool isHighArmor;
        public bool grantsMajorKillHeal;
        public bool hasFrontShield;
        public bool hasSuperArmor;
        public Vector2 colliderSize = new Vector2(0.76f, 1.72f);
        public Vector2 colliderOffset = new Vector2(0f, 0.86f);
    }
}
