using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// Legacy 2D Physics platformer controller with Interpolate, Coyote Time (0.10s), variable jump,
    /// S+Space one-way drop-through, Mordecai Roll i-frames, and Viego zero-stutter door-breaching Dash.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public sealed class PlayerController2D : MonoBehaviour
    {
        [SerializeField] private PlayerFormConfigSO formConfig;
        [SerializeField] private Transform visualRoot;

        private Rigidbody2D _rb;
        private CapsuleCollider2D _capsule;
        private PlayerInputHandler _input;
        private DualFormHFSM _hfsm;
        private PlayerHealthAndResources _vitals;

        private ContactFilter2D _groundFilter;
        private ContactFilter2D _doorFilter;
        private ContactFilter2D _interactableFilter;
        private ContactFilter2D _solidFilter;

        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[8];
        private readonly RaycastHit2D[] _doorHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] _wallHits = new RaycastHit2D[4];
        private readonly List<Collider2D> _interactableOverlaps = new List<Collider2D>(8);

        private Collider2D _currentOneWayCollider;
        private Collider2D _ignoredOneWayCollider;
        private float _dropThroughTimer;

        private float _coyoteTimer;
        private bool _wasGrounded;
        private bool _jumpCutApplied;
        private int _airJumpsRemaining;
        private int _airDashesRemaining;

        private bool _isRolling;
        private float _rollTimer;
        private float _rollCooldownTimer;
        private int _rollDir;

        private bool _isDashing;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private int _dashDir;

        private float _overrideVxTimer;
        private float _overrideVx;

        private float _actionSpeedMultiplier = 1f;
        private float _spikeTickTimer;

        public int FacingDir { get; private set; } = 1;
        public bool IsGrounded { get; private set; }
        public bool JustLanded { get; private set; }
        public bool IsRolling => _isRolling;
        public bool IsDashing => _isDashing;
        public bool IsRunning => Mathf.Abs(_rb.linearVelocity.x) > 0.35f && IsGrounded && !_isRolling && !_isDashing;
        public Vector2 Velocity => _rb != null ? _rb.linearVelocity : Vector2.zero;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _capsule = GetComponent<CapsuleCollider2D>();
            _input = GetComponent<PlayerInputHandler>();
            _hfsm = GetComponent<DualFormHFSM>();
            _vitals = GetComponent<PlayerHealthAndResources>();

            ConfigurePhysicsBody();
            ConfigureFilters();
        }

        public void SetConfigs(PlayerFormConfigSO cfg, Transform visRoot)
        {
            formConfig = cfg;
            if (visRoot != null) visualRoot = visRoot;
            ConfigurePhysicsBody();
        }

        private void ConfigurePhysicsBody()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_capsule == null) _capsule = GetComponent<CapsuleCollider2D>();

            if (_rb != null)
            {
                _rb.bodyType = RigidbodyType2D.Dynamic;
                _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                _rb.freezeRotation = true;
                _rb.gravityScale = formConfig != null ? formConfig.gravityScale : 4.5f;
            }

            if (_capsule != null && formConfig != null)
            {
                _capsule.size = formConfig.capsuleSize;
                _capsule.offset = formConfig.capsuleOffset;
            }
        }

        private void ConfigureFilters()
        {
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = (1 << BloodDebtConstants.LayerTerrainSolid) | (1 << BloodDebtConstants.LayerTerrainOneWay),
                useTriggers = false
            };

            _solidFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << BloodDebtConstants.LayerTerrainSolid,
                useTriggers = false
            };

            _doorFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << BloodDebtConstants.LayerDestructibleDoor,
                useTriggers = false
            };

            _interactableFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << BloodDebtConstants.LayerInteractable,
                useTriggers = true
            };
        }

        public void ResetMovementState(PlayerForm form)
        {
            _isRolling = false;
            _rollTimer = 0f;
            _rollCooldownTimer = 0f;
            _isDashing = false;
            _dashTimer = 0f;
            _dashCooldownTimer = 0f;
            _overrideVxTimer = 0f;
            _actionSpeedMultiplier = 1f;
            _coyoteTimer = 0f;
            _airJumpsRemaining = form == PlayerForm.Viego ? 1 : 0;
            _airDashesRemaining = form == PlayerForm.Viego ? (formConfig != null ? formConfig.dashAirCharges : 1) : 0;

            if (_ignoredOneWayCollider != null && _capsule != null)
            {
                Physics2D.IgnoreCollision(_capsule, _ignoredOneWayCollider, false);
                _ignoredOneWayCollider = null;
            }
            _dropThroughTimer = 0f;
            gameObject.layer = BloodDebtConstants.LayerPlayer;

            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.gravityScale = formConfig != null ? formConfig.gravityScale : 4.5f;
            }
        }

        public void SetActionSpeedMultiplier(float multiplier)
        {
            _actionSpeedMultiplier = Mathf.Clamp(multiplier, 0f, 1.5f);
        }

        public void ApplyHorizontalImpulseOverride(float speedX, float duration)
        {
            _overrideVx = speedX;
            _overrideVxTimer = Mathf.Max(0f, duration);
        }

        public void ApplyExternalKnockback(Vector2 impulse)
        {
            if (_rb == null || _isDashing) return;
            _rb.linearVelocity = new Vector2(impulse.x, Mathf.Max(_rb.linearVelocity.y, impulse.y));
            ApplyHorizontalImpulseOverride(impulse.x, 0.14f);
        }

        public void RefillViegoAirCharges()
        {
            _airJumpsRemaining = 1;
            _airDashesRemaining = formConfig != null ? formConfig.dashAirCharges : 1;
        }

        public bool CanStartRoll()
        {
            return !_isRolling && !_isDashing && _rollCooldownTimer <= 0f && (IsGrounded || _coyoteTimer > 0f);
        }

        public bool CanStartDash()
        {
            if (_isDashing || _isRolling || _dashCooldownTimer > 0f) return false;
            return IsGrounded || _coyoteTimer > 0f || _airDashesRemaining > 0;
        }

        public void BeginRoll(int direction)
        {
            _rollDir = direction >= 0 ? 1 : -1;
            SetFacing(_rollDir);
            _isRolling = true;
            _rollTimer = formConfig != null ? formConfig.rollDuration : 0.32f;
            _rollCooldownTimer = formConfig != null ? formConfig.rollCooldown : 0.55f;
            gameObject.layer = BloodDebtConstants.LayerPlayerDodge;
        }

        public void BeginDash(int direction)
        {
            if (!IsGrounded && _coyoteTimer <= 0f && _airDashesRemaining > 0)
            {
                _airDashesRemaining--;
            }

            _dashDir = direction >= 0 ? 1 : -1;
            SetFacing(_dashDir);
            _isDashing = true;
            _dashTimer = formConfig != null ? formConfig.dashDuration : 0.22f;
            _dashCooldownTimer = formConfig != null ? formConfig.dashCooldown : 0.45f;
            gameObject.layer = BloodDebtConstants.LayerPlayerDodge;
            _rb.gravityScale = 0f;

            float dashSpeed = GetDashSpeed();
            SweepBreakableDoors(_dashDir, dashSpeed * Time.fixedDeltaTime * 2f + 0.65f);
            _rb.linearVelocity = new Vector2(_dashDir * dashSpeed, 0f);
        }

        public float GetDashSpeed()
        {
            float dist = formConfig != null ? formConfig.dashDistance : 6.5f;
            float dur = formConfig != null ? Mathf.Max(0.05f, formConfig.dashDuration) : 0.22f;
            return dist / dur;
        }

        public float GetCurrentRunSpeed(PlayerForm form)
        {
            if (form == PlayerForm.Mordecai)
            {
                return formConfig != null ? formConfig.mordecaiMoveSpeed : 5.8f;
            }

            float baseViego = formConfig != null ? formConfig.viegoBaseMoveSpeed : 9.5f;
            float maxViego = formConfig != null ? formConfig.viegoMaxMoveSpeed : 12.2f;
            float mult = BloodDebtSystem.Instance != null ? BloodDebtSystem.Instance.GetSpeedMultiplier() : 1f;
            return Mathf.Min(maxViego, baseViego * mult);
        }

        public void SetFacing(int dir)
        {
            if (dir == 0) return;
            FacingDir = dir > 0 ? 1 : -1;
            if (visualRoot != null)
            {
                visualRoot.localScale = new Vector3(FacingDir, 1f, 1f);
            }
        }

        public void TryDropThroughOrJump(PlayerForm form)
        {
            if (_input == null || !_input.HasBufferedJump) return;

            // S + Space drops cleanly through Terrain_OneWay
            if (_input.DownHeld && _currentOneWayCollider != null && IsGrounded)
            {
                _input.ConsumeJumpBuffer();
                _ignoredOneWayCollider = _currentOneWayCollider;
                _dropThroughTimer = formConfig != null ? formConfig.dropThroughDuration : 0.24f;
                Physics2D.IgnoreCollision(_capsule, _ignoredOneWayCollider, true);
                IsGrounded = false;
                _coyoteTimer = 0f;
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -3.5f);
                return;
            }

            // Ground / Coyote jump
            if (IsGrounded || _coyoteTimer > 0f)
            {
                _input.ConsumeJumpBuffer();
                _coyoteTimer = 0f;
                IsGrounded = false;
                _jumpCutApplied = false;
                float h = form == PlayerForm.Mordecai
                    ? (formConfig != null ? formConfig.mordecaiJumpHeight : 3.55f)
                    : (formConfig != null ? formConfig.viegoFirstJumpHeight : 3.55f);
                LaunchVerticalJump(h);
                _hfsm?.OnJumpExecuted(isDoubleJump: false);
                return;
            }

            // Viego air double jump
            if (form == PlayerForm.Viego && _airJumpsRemaining > 0)
            {
                _input.ConsumeJumpBuffer();
                _airJumpsRemaining--;
                _jumpCutApplied = false;
                float h2 = formConfig != null ? formConfig.viegoDoubleJumpHeight : 2.60f;
                LaunchVerticalJump(h2);
                _hfsm?.OnJumpExecuted(isDoubleJump: true);
            }
        }

        private void LaunchVerticalJump(float targetHeight)
        {
            float grav = Mathf.Abs(Physics2D.gravity.y) * (formConfig != null ? formConfig.gravityScale : 4.5f);
            // Add tiny 4% compensation for discrete fixed-step integration
            float vY = Mathf.Sqrt(2f * grav * Mathf.Max(0.2f, targetHeight * 1.04f));
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, vY);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (_rollCooldownTimer > 0f) _rollCooldownTimer = Mathf.Max(0f, _rollCooldownTimer - dt);
            if (_dashCooldownTimer > 0f) _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);
            if (_overrideVxTimer > 0f) _overrideVxTimer = Mathf.Max(0f, _overrideVxTimer - dt);
            if (_spikeTickTimer > 0f) _spikeTickTimer = Mathf.Max(0f, _spikeTickTimer - dt);

            UpdateDropThroughTimer(dt);
            UpdateGroundCheck(dt);

            PlayerForm form = _hfsm != null ? _hfsm.CurrentForm : PlayerForm.Mordecai;

            if (_isDashing)
            {
                StepDash(dt);
                SmashTouchedChestsIfViego(form);
                return;
            }

            if (_isRolling)
            {
                StepRoll(dt);
                return;
            }

            if (_vitals != null && !_vitals.IsAlive)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                return;
            }

            float moveX = _input != null ? _input.MoveInput.x : 0f;
            if (Mathf.Abs(moveX) > 0.1f && _actionSpeedMultiplier > 0.25f)
            {
                SetFacing(moveX > 0f ? 1 : -1);
            }

            float targetVx;
            if (_overrideVxTimer > 0f)
            {
                targetVx = _overrideVx;
            }
            else
            {
                float speed = GetCurrentRunSpeed(form);
                targetVx = Mathf.Abs(moveX) > 0.1f ? Mathf.Sign(moveX) * speed * _actionSpeedMultiplier : 0f;
            }

            float vY = _rb.linearVelocity.y;

            // Variable jump cut when player releases jump key ascending
            if (_input != null && !_input.JumpHeld && vY > 1.5f && !_jumpCutApplied)
            {
                float cut = formConfig != null ? formConfig.jumpCutMultiplier : 0.48f;
                vY *= cut;
                _jumpCutApplied = true;
            }

            float baseG = formConfig != null ? formConfig.gravityScale : 4.5f;
            float fallG = formConfig != null ? formConfig.fallGravityScale : 5.4f;
            _rb.gravityScale = vY < -0.1f ? fallG : baseG;

            float maxFall = formConfig != null ? formConfig.maxFallSpeed : 24f;
            if (vY < -maxFall) vY = -maxFall;

            _rb.linearVelocity = new Vector2(targetVx, vY);

            if (form == PlayerForm.Viego)
            {
                SmashTouchedChestsIfViego(form);
            }
        }

        private void UpdateDropThroughTimer(float dt)
        {
            if (_dropThroughTimer <= 0f) return;
            _dropThroughTimer -= dt;
            if (_dropThroughTimer <= 0f && _ignoredOneWayCollider != null && _capsule != null)
            {
                Physics2D.IgnoreCollision(_capsule, _ignoredOneWayCollider, false);
                _ignoredOneWayCollider = null;
            }
        }

        private void UpdateGroundCheck(float dt)
        {
            _wasGrounded = IsGrounded;
            _currentOneWayCollider = null;
            JustLanded = false;

            Bounds b = _capsule.bounds;
            Vector2 boxOrigin = new Vector2(b.center.x, b.min.y + 0.08f);
            Vector2 boxSize = new Vector2(b.size.x * 0.85f, 0.10f);

            int hitCount = Physics2D.BoxCast(boxOrigin, boxSize, 0f, Vector2.down, _groundFilter, _groundHits, 0.12f);
            bool groundedNow = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D h = _groundHits[i];
                if (h.collider == null || h.collider == _capsule || h.collider == _ignoredOneWayCollider)
                {
                    continue;
                }
                if (h.normal.y < 0.5f) continue;

                if (h.collider.gameObject.layer == BloodDebtConstants.LayerTerrainOneWay)
                {
                    if (_rb.linearVelocity.y > 0.25f) continue;
                    _currentOneWayCollider = h.collider;
                }
                groundedNow = true;
                break;
            }

            IsGrounded = groundedNow;
            if (groundedNow)
            {
                _coyoteTimer = formConfig != null ? formConfig.coyoteTime : 0.10f;
                PlayerForm form = _hfsm != null ? _hfsm.CurrentForm : PlayerForm.Mordecai;
                if (form == PlayerForm.Viego)
                {
                    RefillViegoAirCharges();
                }
                if (!_wasGrounded && _rb.linearVelocity.y <= 0.5f)
                {
                    JustLanded = true;
                }
            }
            else if (_coyoteTimer > 0f)
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
            }
        }

        private void StepRoll(float dt)
        {
            _rollTimer -= dt;
            float rollDur = formConfig != null ? Mathf.Max(0.05f, formConfig.rollDuration) : 0.32f;
            float rollDist = formConfig != null ? formConfig.rollDistance : 3.4f;
            float iFrameDur = formConfig != null ? formConfig.rollIFrameDuration : 0.28f;

            float elapsed = rollDur - _rollTimer;
            gameObject.layer = elapsed <= iFrameDur ? BloodDebtConstants.LayerPlayerDodge : BloodDebtConstants.LayerPlayer;

            float speed = rollDist / rollDur;
            _rb.linearVelocity = new Vector2(_rollDir * speed, _rb.linearVelocity.y);

            if (_rollTimer <= 0f)
            {
                _isRolling = false;
                gameObject.layer = BloodDebtConstants.LayerPlayer;
                _hfsm?.NotifyDodgeFinished();
            }
        }

        private void StepDash(float dt)
        {
            _dashTimer -= dt;
            float dashSpeed = GetDashSpeed();
            float stepSweep = dashSpeed * dt + 0.55f;

            // Synchronously shatter DestructibleDoors ahead BEFORE Rigidbody2D impacts them
            SweepBreakableDoors(_dashDir, stepSweep);

            // Prevent tunneling against solid terrain walls by checking wall ahead
            Bounds b = _capsule.bounds;
            int wallHits = Physics2D.BoxCast(b.center, new Vector2(b.size.x * 0.9f, b.size.y * 0.85f), 0f,
                Vector2.right * _dashDir, _solidFilter, _wallHits, stepSweep);
            bool wallVeryClose = false;
            for (int i = 0; i < wallHits; i++)
            {
                if (_wallHits[i].collider != null && _wallHits[i].distance <= 0.04f)
                {
                    wallVeryClose = true;
                    break;
                }
            }

            _rb.gravityScale = 0f;
            _rb.linearVelocity = new Vector2(wallVeryClose ? 0f : _dashDir * dashSpeed, 0f);

            if (_dashTimer <= 0f)
            {
                _isDashing = false;
                gameObject.layer = BloodDebtConstants.LayerPlayer;
                _rb.gravityScale = formConfig != null ? formConfig.gravityScale : 4.5f;
                float exitSpeed = GetCurrentRunSpeed(PlayerForm.Viego);
                _rb.linearVelocity = new Vector2(_dashDir * exitSpeed * 0.65f, 0f);
                _hfsm?.NotifyDashFinished();
            }
        }

        private void SweepBreakableDoors(int dir, float distance)
        {
            if (_capsule == null) return;
            Bounds b = _capsule.bounds;
            int hits = Physics2D.BoxCast(
                b.center,
                new Vector2(b.size.x * 0.92f, b.size.y * 0.92f),
                0f,
                Vector2.right * dir,
                _doorFilter,
                _doorHits,
                distance);

            for (int i = 0; i < hits; i++)
            {
                Collider2D c = _doorHits[i].collider;
                if (c == null) continue;
                var door = c.GetComponent<IBreakableDoor>() ?? c.GetComponentInParent<IBreakableDoor>();
                if (door != null && !door.IsBroken)
                {
                    door.TryShatter(Vector2.right * dir);
                }
            }
        }

        private void SmashTouchedChestsIfViego(PlayerForm form)
        {
            if (form != PlayerForm.Viego || _capsule == null) return;
            Bounds b = _capsule.bounds;
            int count = Physics2D.OverlapBox(b.center, b.size + new Vector3(0.15f, 0.1f, 0f), 0f, _interactableFilter, _interactableOverlaps);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _interactableOverlaps[i];
                if (col == null) continue;
                var chest = col.GetComponent<IShatterableChest>() ?? col.GetComponentInParent<IShatterableChest>();
                if (chest != null && chest.IsClosed)
                {
                    chest.SmashByViego();
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other == null) return;
            if (other.gameObject.layer == BloodDebtConstants.LayerHazard && _spikeTickTimer <= 0f && _vitals != null)
            {
                _spikeTickTimer = 0.65f;
                float dmg = formConfig != null ? formConfig.spikeDamage : 15f;
                _vitals.ApplyDamage(new DamageInfo
                {
                    Amount = dmg,
                    HitPoint = transform.position,
                    HitDirection = Vector2.up,
                    Knockback = new Vector2(-FacingDir * 3.5f, 8.0f),
                    Kind = AttackKind.HazardSpike,
                    IsPlayerSource = false
                });
            }
        }
    }
}
