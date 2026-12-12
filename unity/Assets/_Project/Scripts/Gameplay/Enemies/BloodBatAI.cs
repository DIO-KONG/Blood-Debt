using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Flying Blood Bat Scout: 35/50/65 HP (center-pivoted sprite & collider),
    /// hovers horizontally on patrol, locks diagonal trajectory (0.45s), dives sharply, then pulls back.
    /// </summary>
    public class BloodBatAI : EnemyBase
    {
        public enum BatState { HoverPatrol = 0, DiveLock = 1, DiveStrike = 2, Pullback = 3, DiveRecovery = 4 }

        private BatState _state = BatState.HoverPatrol;
        private float _stateTimerSec;
        private float _hoverPhase;
        private Vector2 _diveDir;
        private bool _didDiveHit;
        private readonly Collider2D[] _diveHits = new Collider2D[4];

        public BatState CurrentBatState => _state;

        protected override void InitializeFromConfig()
        {
            base.InitializeFromConfig();
            _state = BatState.HoverPatrol;
            _stateTimerSec = 0f;
            _hoverPhase = 0f;
            _didDiveHit = false;
        }

        protected override float IntegrateVerticalVelocity(float dtWorld)
        {
            // Flying enemy never falls to floor under gravity or hitstun.
            return 0f;
        }

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            _hoverPhase += dtWorld;

            switch (_state)
            {
                case BatState.HoverPatrol:
                    if (TargetPlayer != null && CooldownTimerSec <= 0f)
                    {
                        float dist = HorizontalDistToPlayer();
                        if (dist <= config.aggroRange && HasLineOfSightToPlayer())
                        {
                            Vector2 toTarget = ((Vector2)TargetPlayer.position + new Vector2(0f, 1.0f)) - (Vector2)transform.position;
                            SetFacing(toTarget.x >= 0f ? 1 : -1);
                            _diveDir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : new Vector2(FacingDir, -0.35f).normalized;
                            _state = BatState.DiveLock;
                            _stateTimerSec = 0f;
                            _didDiveHit = false;
                            AnimDriver.PlayLoop("hover", 1.35f);
                            BeginAttackTelegraph(config.windupSec * OathWindupMultiplier);
                            TriggerFlash(new Color(1f, 0.35f, 0.40f, 1f), 0.14f);
                            Rb.linearVelocity = new Vector2(0f, 1.6f * worldScale);
                            break;
                        }
                    }

                    if (Mathf.Abs(transform.position.x - SpawnOrigin.x) > config.patrolRadius)
                    {
                        PatrolDir = transform.position.x > SpawnOrigin.x ? -1f : 1f;
                    }
                    if (IsFlyingBlockedInDirection(new Vector2(PatrolDir, 0f), 0.7f))
                    {
                        PatrolDir = -PatrolDir;
                    }
                    SetFacing((int)PatrolDir);
                    AnimDriver.PlayLoop("hover");

                    float targetY = SpawnOrigin.y + Mathf.Sin(_hoverPhase * 2.8f) * 0.45f;
                    float bobVy = (targetY - transform.position.y) * 3.5f;
                    Rb.linearVelocity = new Vector2(PatrolDir * EffectivePatrolSpeed * worldScale, bobVy * worldScale);
                    break;

                case BatState.DiveLock:
                    if (TargetPlayer != null)
                    {
                        Vector2 aimDelta = ((Vector2)TargetPlayer.position + new Vector2(0f, 1.0f)) - (Vector2)transform.position;
                        if (aimDelta.sqrMagnitude > 0.01f)
                        {
                            _diveDir = aimDelta.normalized;
                            SetFacing(_diveDir.x >= 0f ? 1 : -1);
                        }
                    }
                    // Slight coil upward before diving
                    Rb.linearVelocity = new Vector2(-FacingDir * 1.1f * worldScale, 1.3f * worldScale);
                    if (_stateTimerSec >= config.windupSec * OathWindupMultiplier)
                    {
                        _state = BatState.DiveStrike;
                        _stateTimerSec = 0f;
                        AnimDriver.PlayOneShot("dive", config.activeSec, forceRestart: true);
                    }
                    break;

                case BatState.DiveStrike:
                    float diveSpeed = Mathf.Max(9.5f, EffectiveMoveSpeed);
                    if (IsFlyingBlockedInDirection(_diveDir, 0.55f))
                    {
                        EnterDiveRecovery();
                        break;
                    }

                    Rb.linearVelocity = _diveDir * diveSpeed * worldScale;
                    if (!_didDiveHit && TryHitPlayerDuringDive())
                    {
                        _didDiveHit = true;
                        EnterDiveRecovery();
                        break;
                    }

                    if (_stateTimerSec >= config.activeSec)
                    {
                        EnterDiveRecovery();
                    }
                    break;

                case BatState.DiveRecovery:
                    Rb.linearVelocity = Vector2.zero;
                    if (_stateTimerSec >= config.divePauseSec)
                    {
                        EnterPullback();
                    }
                    break;

                case BatState.Pullback:
                    AnimDriver.PlayLoop("hover", 1.15f);
                    float goalY = SpawnOrigin.y + 0.65f;
                    float riseVy = Mathf.Clamp((goalY - transform.position.y) * 4.5f, -3.5f, 5.2f);
                    float backVx = -FacingDir * EffectivePatrolSpeed * 1.1f;
                    if (IsFlyingBlockedInDirection(new Vector2(Mathf.Sign(backVx), 0f), 0.6f))
                    {
                        backVx = 0f;
                    }
                    Rb.linearVelocity = new Vector2(backVx * worldScale, riseVy * worldScale);
                    if (_stateTimerSec >= config.recoverySec)
                    {
                        CooldownTimerSec = config.cooldownSec;
                        _state = BatState.HoverPatrol;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private void EnterDiveRecovery()
        {
            _state = BatState.DiveRecovery;
            _stateTimerSec = 0f;
            Rb.linearVelocity = Vector2.zero;
            AnimDriver.PlayLoop("hover");
        }

        private void EnterPullback()
        {
            _state = BatState.Pullback;
            _stateTimerSec = 0f;
        }

        private bool TryHitPlayerDuringDive()
        {
            int hits = Physics2D.OverlapBox(transform.position, new Vector2(0.95f, 0.85f), 0f, PlayerFilter, _diveHits);
            for (int i = 0; i < hits; i++)
            {
                IDamageable dmg = _diveHits[i] != null ? _diveHits[i].GetComponentInParent<IDamageable>() : null;
                if (dmg != null && dmg.IsAlive)
                {
                    dmg.ReceiveDamage(new DamageRequest
                    {
                        Amount = config.attackDamage * OathDamageMultiplier,
                        HitPoint = _diveHits[i].ClosestPoint(transform.position),
                        HitDirection = new Vector2(FacingDir, _diveDir.y).normalized,
                        Kind = AttackKind.EnemyMelee,
                        HitstopSec = 0.04f,
                        KnockbackSpeed = 4.6f
                    });
                    return true;
                }
            }
            return false;
        }

        protected override Vector2 LineOfSightOrigin => transform.position;
        protected override float LineOfSightMinDistance => 0.1f;

        private bool IsFlyingBlockedInDirection(Vector2 dir, float dist)
        {
            if (dir.sqrMagnitude < 0.001f) return false;
            int mask = (1 << BloodDebtConstants.LayerTerrainSolid) | (1 << BloodDebtConstants.LayerDestructibleDoor);
            RaycastHit2D hit = Physics2D.CircleCast(transform.position, 0.30f, dir.normalized, dist, mask);
            return hit.collider != null;
        }
    }
}
