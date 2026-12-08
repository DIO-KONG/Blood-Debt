using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Level;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Legacy 2D platforming physics motor on Rigidbody2D.Interpolate with Coyote Time (0.10s),
    /// variable jump cut, one-way platform drop-through, roll/dash kinematics, and pre-contact door shatter.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CapsuleCollider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [SerializeField] private PlayerFormConfigSO config;
        [SerializeField] private Transform[] visualFlipRoots;

        private Rigidbody2D _rb;
        private CapsuleCollider2D _capsule;
        private PoolManager _poolManager;

        private ContactFilter2D _solidFilter;
        private ContactFilter2D _oneWayFilter;
        private readonly Collider2D[] _groundHits = new Collider2D[8];
        private readonly List<(Collider2D col, float restoreAt)> _ignoredOneWay = new List<(Collider2D, float)>(4);

        private float _coyoteTimerSec;
        private float _recoilTimerSec;
        private float _recoilSpeedX;
        private float _overrideHorizSpeed;
        private bool _hasOverrideHoriz;

        public PlayerFormConfigSO Config => config;
        public Rigidbody2D Rb => _rb;
        public int FacingDirection { get; private set; } = 1;
        public bool IsGrounded { get; private set; }
        public bool IsGroundedOnSolid { get; private set; }
        public bool IsGroundedOnOneWayOnly => IsGrounded && !IsGroundedOnSolid;
        public bool WasGroundedLastStep { get; private set; }
        public float LastAirVelocityY { get; private set; }
        public bool CanUseCoyoteJump => _coyoteTimerSec > 0f;
        public int RemainingAirJumps { get; private set; }
        public bool HasAirDashAvailable { get; private set; }
        public float VerticalVelocity => _rb != null ? _rb.linearVelocity.y : 0f;
        public float HorizontalVelocity => _rb != null ? _rb.linearVelocity.x : 0f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _capsule = GetComponent<CapsuleCollider2D>();
            _poolManager = FindAnyObjectByType<PoolManager>();

            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rb.gravityScale = 0f;

            _solidFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _solidFilter.SetLayerMask(1 << BloodDebtConstants.LayerTerrainSolid);

            _oneWayFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _oneWayFilter.SetLayerMask(1 << BloodDebtConstants.LayerTerrainOneWay);

            if (config != null)
            {
                _capsule.size = config.capsuleSize;
                _capsule.offset = config.capsuleOffset;
            }
        }

        public void SetConfigAndVisuals(PlayerFormConfigSO cfg, Transform[] flipRoots)
        {
            config = cfg;
            visualFlipRoots = flipRoots;
            if (_capsule == null) _capsule = GetComponent<CapsuleCollider2D>();
            if (cfg != null && _capsule != null)
            {
                _capsule.size = cfg.capsuleSize;
                _capsule.offset = cfg.capsuleOffset;
            }
        }

        public void ResetMotor(Vector3 worldPos, int facing = 1)
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            ClearAllIgnoredOneWay();

            transform.position = worldPos;
            _rb.position = worldPos;
            _rb.linearVelocity = Vector2.zero;
            SetFacing(facing);
            SetDodgeLayer(false);
            _coyoteTimerSec = 0f;
            _recoilTimerSec = 0f;
            _hasOverrideHoriz = false;
            RemainingAirJumps = 0;
            HasAirDashAvailable = true;
            IsGrounded = false;
            WasGroundedLastStep = false;
            LastAirVelocityY = 0f;
        }

        public void SetFacing(int dir)
        {
            int clean = dir >= 0 ? 1 : -1;
            FacingDirection = clean;
            if (visualFlipRoots == null) return;
            for (int i = 0; i < visualFlipRoots.Length; i++)
            {
                if (visualFlipRoots[i] != null)
                {
                    Vector3 sc = visualFlipRoots[i].localScale;
                    sc.x = Mathf.Abs(sc.x) * clean;
                    visualFlipRoots[i].localScale = sc;
                }
            }
        }

        public void SetDodgeLayer(bool dodgeInvulnerable)
        {
            int targetLayer = dodgeInvulnerable ? BloodDebtConstants.LayerPlayerDodge : BloodDebtConstants.LayerPlayer;
            if (gameObject.layer != targetLayer)
            {
                gameObject.layer = targetLayer;
            }
        }

        public void ResetAirResources(PlayerForm form)
        {
            RemainingAirJumps = form == PlayerForm.Viego ? 1 : 0;
            HasAirDashAvailable = true;
        }

        public void ConsumeCoyoteTime()
        {
            _coyoteTimerSec = 0f;
        }

        public void ApplyRecoil(float speedX, float durationSec)
        {
            _recoilSpeedX = speedX;
            _recoilTimerSec = Mathf.Max(0f, durationSec);
        }

        public void SetHorizontalOverride(float speedX)
        {
            _hasOverrideHoriz = true;
            _overrideHorizSpeed = speedX;
        }

        public void ClearHorizontalOverride()
        {
            _hasOverrideHoriz = false;
            _overrideHorizSpeed = 0f;
        }

        public void SampleGroundState(PlayerForm currentForm)
        {
            WasGroundedLastStep = IsGrounded;
            if (!WasGroundedLastStep)
            {
                LastAirVelocityY = _rb.linearVelocity.y;
            }

            RestoreExpiredOneWayPlatforms();

            Vector2 feetCenter = (Vector2)transform.position + new Vector2(0f, -0.02f);
            Vector2 probeSize = new Vector2(_capsule.size.x * 0.85f, 0.09f);

            int solidCount = Physics2D.OverlapBox(feetCenter, probeSize, 0f, _solidFilter, _groundHits);
            IsGroundedOnSolid = solidCount > 0;

            bool oneWaySupported = false;
            if (!IsGroundedOnSolid && _rb.linearVelocity.y <= 0.20f)
            {
                int oneWayCount = Physics2D.OverlapBox(feetCenter, probeSize, 0f, _oneWayFilter, _groundHits);
                for (int i = 0; i < oneWayCount; i++)
                {
                    Collider2D col = _groundHits[i];
                    if (col == null || IsColliderIgnored(col)) continue;
                    // Verify player is standing cleanly above/on top surface, not passing upward from underneath.
                    if (_rb.IsTouching(col) || transform.position.y >= col.bounds.max.y - 0.14f)
                    {
                        oneWaySupported = true;
                        break;
                    }
                }
            }

            IsGrounded = IsGroundedOnSolid || oneWaySupported;
            if (IsGrounded)
            {
                _coyoteTimerSec = config != null ? config.coyoteTimeSec : 0.10f;
                ResetAirResources(currentForm);
            }
            else
            {
                _coyoteTimerSec = Mathf.Max(0f, _coyoteTimerSec - Time.fixedDeltaTime);
            }
        }

        public bool ExecuteDropThroughOneWay()
        {
            Vector2 feetCenter = (Vector2)transform.position + new Vector2(0f, -0.03f);
            Vector2 probeSize = new Vector2(_capsule.size.x * 0.9f, 0.14f);
            int count = Physics2D.OverlapBox(feetCenter, probeSize, 0f, _oneWayFilter, _groundHits);
            bool ignoredAny = false;
            float restoreAt = Time.fixedTime + (config != null ? config.oneWayDropIgnoreSec : 0.24f);

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _groundHits[i];
                if (col == null) continue;
                Physics2D.IgnoreCollision(_capsule, col, true);
                _ignoredOneWay.Add((col, restoreAt));
                ignoredAny = true;
            }

            if (ignoredAny)
            {
                IsGrounded = false;
                _coyoteTimerSec = 0f;
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -3.2f);
            }
            return ignoredAny;
        }

        public void ExecuteGroundOrCoyoteJump(float jumpHeight)
        {
            _coyoteTimerSec = 0f;
            IsGrounded = false;
            float g = config != null ? config.upwardGravity : 35f;
            float vy = Mathf.Sqrt(2f * g * Mathf.Max(0.5f, jumpHeight));
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, vy);
        }

        public bool TryExecuteDoubleJump(float doubleJumpHeight)
        {
            if (RemainingAirJumps <= 0)
            {
                return false;
            }

            RemainingAirJumps--;
            float g = config != null ? config.upwardGravity : 35f;
            float vy = Mathf.Sqrt(2f * g * Mathf.Max(0.5f, doubleJumpHeight));
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, vy);
            return true;
        }

        public bool TryConsumeAirDash()
        {
            if (IsGrounded) return true;
            if (!HasAirDashAvailable) return false;
            HasAirDashAvailable = false;
            return true;
        }

        public void ApplyJumpCut()
        {
            if (_rb.linearVelocity.y > 0f)
            {
                float cut = config != null ? config.jumpCutMultiplier : 0.48f;
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * cut);
            }
        }

        public void ZeroVerticalVelocity()
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, 0f);
        }

        public void IntegrateMovementStep(float desiredHorizSpeed, bool suspendGravity)
        {
            float vx = _hasOverrideHoriz ? _overrideHorizSpeed : desiredHorizSpeed;
            if (_recoilTimerSec > 0f)
            {
                vx += _recoilSpeedX;
                _recoilTimerSec = Mathf.Max(0f, _recoilTimerSec - Time.fixedDeltaTime);
            }

            float vy = _rb.linearVelocity.y;
            if (suspendGravity)
            {
                vy = 0f;
            }
            else
            {
                float baseG = config != null ? config.upwardGravity : 35f;
                float fallMult = config != null ? config.fallGravityMultiplier : 1.45f;
                float maxFall = config != null ? config.maxFallSpeed : 22f;
                float grav = vy < 0f ? baseG * fallMult : baseG;
                vy = Mathf.Max(-maxFall, vy - grav * Time.fixedDeltaTime);

                // Prevent downward velocity building up while grounded on solid surfaces.
                if (IsGrounded && vy < -0.5f)
                {
                    vy = -0.5f;
                }
            }

            _rb.linearVelocity = new Vector2(vx, vy);
        }

        /// <summary>
        /// Proactive pre-contact BoxCast during Viego Dash so DestructibleDoor shatters
        /// before Box2D zeroes horizontal velocity on the doorway collider.
        /// </summary>
        public bool SweepForwardDoorBreach(float dashDirX, float dashSpeed)
        {
            if (_capsule == null) return false;
            float lookAhead = Mathf.Abs(dashSpeed) * Time.fixedDeltaTime + 0.45f;
            Vector2 origin = _rb.position + _capsule.offset;
            Vector2 castSize = new Vector2(_capsule.size.x * 0.95f, _capsule.size.y * 0.85f);
            int doorMask = 1 << BloodDebtConstants.LayerDestructibleDoor;

            RaycastHit2D hit = Physics2D.BoxCast(origin, castSize, 0f, new Vector2(dashDirX, 0f), lookAhead, doorMask);
            if (hit.collider != null)
            {
                DestructibleDoor door = hit.collider.GetComponentInParent<DestructibleDoor>();
                if (door != null && !door.IsShattered)
                {
                    door.Shatter(dashDirX, _poolManager);
                    return true;
                }
            }
            return false;
        }

        private bool IsColliderIgnored(Collider2D col)
        {
            for (int i = 0; i < _ignoredOneWay.Count; i++)
            {
                if (_ignoredOneWay[i].col == col) return true;
            }
            return false;
        }

        private void RestoreExpiredOneWayPlatforms()
        {
            if (_ignoredOneWay.Count == 0) return;
            float now = Time.fixedTime;
            for (int i = _ignoredOneWay.Count - 1; i >= 0; i--)
            {
                var item = _ignoredOneWay[i];
                if (item.col == null)
                {
                    _ignoredOneWay.RemoveAt(i);
                    continue;
                }

                if (now >= item.restoreAt && !_capsule.IsTouching(item.col))
                {
                    Physics2D.IgnoreCollision(_capsule, item.col, false);
                    _ignoredOneWay.RemoveAt(i);
                }
            }
        }

        private void ClearAllIgnoredOneWay()
        {
            for (int i = 0; i < _ignoredOneWay.Count; i++)
            {
                if (_ignoredOneWay[i].col != null && _capsule != null)
                {
                    Physics2D.IgnoreCollision(_capsule, _ignoredOneWay[i].col, false);
                }
            }
            _ignoredOneWay.Clear();
        }
    }
}
