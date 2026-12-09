using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Data-driven physics, movement, animation window, and attack configuration for Mordecai and Viego.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerFormConfig", menuName = "Blood Debt/Configs/Player Form Config")]
    public class PlayerFormConfigSO : ScriptableObject
    {
        [Header("Core Vitals & Capsule (1u = 64px, Doorway = 1x2u)")]
        public float maxHp = 100f;
        public Vector2 capsuleSize = new Vector2(0.68f, 1.72f);
        public Vector2 capsuleOffset = new Vector2(0f, 0.86f);

        [Header("Shared Platforming Feel")]
        public float upwardGravity = 35f;
        public float fallGravityMultiplier = 1.45f;
        public float maxFallSpeed = 22f;
        [Range(0.2f, 0.9f)] public float jumpCutMultiplier = 0.48f;
        public float coyoteTimeSec = 0.10f;
        public float jumpBufferSec = 0.12f;
        public float oneWayDropIgnoreSec = 0.24f;
        public float highFallRollThresholdVelY = -13.5f;
        public float landAnimDurationSec = 0.14f;

        [Header("Mordecai (Lantern Hunter) Movement")]
        public float mordecaiMoveSpeed = 5.8f;
        public float mordecaiJumpHeight = 3.55f;
        public float rollDistance = 3.4f;
        public float rollDurationSec = 0.36f;
        public float rollIFrameSec = 0.28f;
        public float rollCooldownSec = 0.55f;
        public float fallToRollDurationSec = 0.40f;

        [Header("Mordecai Combat & Actions")]
        public int maxSilverBullets = 5;
        public float slashADamage = 14f;
        public float slashADurationSec = 0.46f;
        public float slashAActiveStartSec = 0.12f;
        public float slashAActiveEndSec = 0.26f;
        public float slashACancelSec = 0.32f;
        public float slashBDamage = 18f;
        public float slashBDurationSec = 0.52f;
        public float slashBActiveStartSec = 0.13f;
        public float slashBActiveEndSec = 0.28f;
        public float slashBCancelSec = 0.38f;
        public float mordecaiSlashAFatigueSec = 0.24f;
        public float mordecaiSlashBFatigueSec = 0.42f;
        public Vector2 swordHitboxSize = new Vector2(1.75f, 1.45f);
        public Vector2 swordHitboxOffset = new Vector2(1.05f, 0.95f);

        public float flintlockDamage = 36f;
        public float flintlockRange = 13.5f;
        public float shootDurationSec = 0.46f;
        public float shootFireAtSec = 0.10f;
        public float mordecaiShootFatigueSec = 0.45f;
        public float flintlockRecoilDistance = 0.40f;
        public float flintlockRecoilDurationSec = 0.10f;
        public float muzzleFlashDurationSec = 0.06f;
        public float reloadAnimDurationSec = 0.42f;
        public float interactAnimDurationSec = 0.28f;
        public float transformAnimDurationSec = 0.52f;
        public float mordecaiHitstunSec = 0.22f;
        public float mordecaiPostHitInvulnSec = 0.55f;

        [Header("Viego (Blood King) Movement")]
        public float viegoBaseMoveSpeed = 9.5f;
        public float viegoMaxMoveSpeedCap = 13.2f;
        public float viegoFirstJumpHeight = 3.55f;
        public float viegoDoubleJumpHeight = 2.55f;
        public float dashDistance = 3.9f;
        public float dashDurationSec = 0.16f;
        public float dashCooldownSec = 0.35f;
        public float roarAnimDurationSec = 0.28f;
        public float roarCancelAfterSec = 0.12f;

        [Header("Viego Claw 3-Hit Combo & Defense")]
        public float claw1Damage = 28f;
        public float claw1DurationSec = 0.28f;
        public float claw1ActiveStartSec = 0.06f;
        public float claw1ActiveEndSec = 0.16f;
        public float claw1CancelSec = 0.15f;
        public float claw1LungeSpeed = 4.2f;

        public float claw2Damage = 30f;
        public float claw2DurationSec = 0.28f;
        public float claw2ActiveStartSec = 0.06f;
        public float claw2ActiveEndSec = 0.16f;
        public float claw2CancelSec = 0.15f;
        public float claw2LungeSpeed = 4.2f;

        public float claw3Damage = 42f;
        public float claw3DurationSec = 0.38f;
        public float claw3ActiveStartSec = 0.08f;
        public float claw3ActiveEndSec = 0.22f;
        public float claw3CancelSec = 0.22f;
        public float claw3LungeSpeed = 6.5f;

        public Vector2 clawHitboxSize = new Vector2(2.15f, 1.75f);
        public Vector2 clawHitboxOffset = new Vector2(1.18f, 1.0f);
        public float viegoHitstunSec = 0.18f;
        public float viegoPostHitInvulnSec = 0.45f;
        public float comboChainWindowSec = 0.24f;
        public float deathAnimDurationSec = 0.85f;
    }
}
