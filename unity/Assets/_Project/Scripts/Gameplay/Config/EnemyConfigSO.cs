using UnityEngine;

namespace BloodDebt.Gameplay
{
    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "Blood Debt/Configs/Enemy Config")]
    public sealed class EnemyConfigSO : ScriptableObject
    {
        [Header("Identity & Tier")]
        public string enemyId = "blood_thrall";
        public string displayName = "Blood Thrall";
        public float maxHealth = 40f;
        public bool isElite;
        public bool isHeavyArmor;
        public bool hasFrontShield;
        public int bloodDebtReward = 1;

        [Header("Locomotion & AI Ranges")]
        public float moveSpeed = 4.2f;
        public float aggroRange = 8.0f;
        public float attackRange = 1.5f;
        public float patrolRadius = 3.0f;

        [Header("Attack Timing & Damage")]
        public float attackWindup = 0.35f;
        public float attackActive = 0.12f;
        public float attackRecovery = 0.30f;
        public float attackCooldown = 1.10f;
        public float attackDamage = 15f;
        public float contactDamage = 0f;
        public float knockbackResistance = 0.15f;
        public float projectileSpeed = 16.0f;
        public float recoilDistance = 1.1f;

        [Header("Collider & Visual")]
        public Vector2 colliderSize = new Vector2(0.8f, 1.65f);
        public Vector2 colliderOffset = new Vector2(0f, 0.825f);
        public float visualScale = 1.0f;
    }
}
