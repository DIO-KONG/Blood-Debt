using UnityEngine;

namespace BloodDebt.Gameplay
{
    [CreateAssetMenu(fileName = "PlayerFormConfig", menuName = "Blood Debt/Configs/Player Form Config")]
    public sealed class PlayerFormConfigSO : ScriptableObject
    {
        [Header("Shared Vitals & Physics")]
        public float maxHealth = 100f;
        public float gravityScale = 4.5f;
        public float fallGravityScale = 5.4f;
        public float maxFallSpeed = 24f;
        public float coyoteTime = 0.10f;
        public float jumpBufferTime = 0.12f;
        public float jumpCutMultiplier = 0.48f;
        public float dropThroughDuration = 0.24f;
        public float hurtInvulnDuration = 0.55f;
        public float spikeDamage = 15f;
        public Vector2 capsuleSize = new Vector2(0.72f, 1.72f);
        public Vector2 capsuleOffset = new Vector2(0f, 0.86f);

        [Header("Mordecai (Hunter) Movement")]
        public float mordecaiMoveSpeed = 5.8f;
        public float mordecaiJumpHeight = 3.55f;
        public float rollDistance = 3.4f;
        public float rollDuration = 0.32f;
        public float rollIFrameDuration = 0.28f;
        public float rollCooldown = 0.55f;

        [Header("Mordecai Combat")]
        public int maxAmmo = 3;
        public float swordSlashADamage = 18f;
        public float swordSlashBDamage = 24f;
        public float swordSlashADuration = 0.30f;
        public float swordSlashBDuration = 0.32f;
        public float swordHitDelay = 0.11f;
        public float swordComboWindow = 0.45f;
        public float swordRange = 1.95f;
        public Vector2 swordBoxSize = new Vector2(1.75f, 1.45f);
        public float swordHitstop = 0.04f;
        public int swordKillAmmoRefund = 1;

        public float flintlockDamage = 48f;
        public float flintlockDuration = 0.34f;
        public float flintlockFireDelay = 0.08f;
        public float flintlockCooldown = 0.42f;
        public float flintlockRange = 15.0f;
        public float flintlockRecoilSpeed = 4.5f;
        public float flintlockRecoilDuration = 0.09f;
        public float flintlockMuzzleLightSec = 0.06f;
        public float flintlockHitstop = 0.05f;
        public float transformDuration = 0.24f;

        [Header("Viego (Vampire) Movement")]
        public float viegoBaseMoveSpeed = 9.5f;
        public float viegoMaxMoveSpeed = 12.2f;
        public float viegoFirstJumpHeight = 3.55f;
        public float viegoDoubleJumpHeight = 2.60f;
        public float dashDistance = 6.5f;
        public float dashDuration = 0.22f;
        public float dashCooldown = 0.45f;
        public int dashAirCharges = 1;

        [Header("Viego Combat")]
        public float claw1BaseDamage = 32f;
        public float claw2BaseDamage = 36f;
        public float claw3BaseDamage = 48f;
        public float claw1Duration = 0.24f;
        public float claw2Duration = 0.24f;
        public float claw3Duration = 0.30f;
        public float clawHitDelay = 0.08f;
        public float clawComboWindow = 0.48f;
        public float clawRange = 2.35f;
        public Vector2 clawBoxSize = new Vector2(2.15f, 1.65f);
        public float clawLungeSpeed = 4.8f;
        public float clawLungeDuration = 0.07f;
        public float clawHitstop1 = 0.04f;
        public float clawHitstop2 = 0.05f;
        public float clawHitstop3 = 0.07f;
    }
}
