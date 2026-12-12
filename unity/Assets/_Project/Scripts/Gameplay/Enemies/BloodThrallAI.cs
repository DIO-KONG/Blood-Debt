using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// P0 Melee Thrall: 40 HP, patrols platform, chases within 8u, winds up 0.35s before clawing at 1.5u.
    /// </summary>
    public class BloodThrallAI : EnemyBase
    {
        private enum State { Patrol, Chase, Windup, Active, Recovery }

        private State _state = State.Patrol;
        private float _stateTimerSec;
        private bool _didStrike;
        private readonly Collider2D[] _attackHits = new Collider2D[4];

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            float dist = HorizontalDistToPlayer();
            float vy = IntegrateVerticalVelocity(dtWorld);

            switch (_state)
            {
                case State.Patrol:
                    if (TargetPlayer != null && dist <= config.aggroRange && Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 3.2f && HasLineOfSightToPlayer())
                    {
                        _state = State.Chase;
                        _stateTimerSec = 0f;
                        break;
                    }

                    if (Mathf.Abs(transform.position.x - SpawnOrigin.x) > config.patrolRadius)
                    {
                        PatrolDir = transform.position.x > SpawnOrigin.x ? -1f : 1f;
                    }
                    if (!HasGroundAhead(PatrolDir) || HasWallAhead(PatrolDir))
                    {
                        PatrolDir = -PatrolDir;
                    }
                    SetFacing((int)PatrolDir);
                    AnimDriver.PlayLoop("run", 0.7f);
                    Rb.linearVelocity = new Vector2(PatrolDir * EffectivePatrolSpeed * worldScale, vy * worldScale);
                    break;

                case State.Chase:
                    if (TargetPlayer == null || dist > config.aggroRange * 1.45f)
                    {
                        _state = State.Patrol;
                        _stateTimerSec = 0f;
                        break;
                    }

                    float dx = TargetPlayer.position.x - transform.position.x;
                    int dir = dx >= 0f ? 1 : -1;
                    SetFacing(dir);

                    if (Mathf.Abs(dx) <= config.attackRange && Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 1.8f && CooldownTimerSec <= 0f)
                    {
                        _state = State.Windup;
                        _stateTimerSec = 0f;
                        _didStrike = false;
                        float windup = config.windupSec * OathWindupMultiplier;
                        float totalAtkSec = windup + config.activeSec + config.recoverySec;
                        AnimDriver.PlayOneShot("attack", totalAtkSec, forceRestart: true);
                        BeginAttackTelegraph(windup);
                        Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                        break;
                    }

                    bool canStep = HasGroundAhead(dir) && !HasWallAhead(dir);
                    if (canStep)
                    {
                        AnimDriver.PlayLoop("run", HasSpeedBuff ? 1.25f : 1.0f);
                        Rb.linearVelocity = new Vector2(dir * EffectiveMoveSpeed * worldScale, vy * worldScale);
                    }
                    else
                    {
                        AnimDriver.PlayLoop("idle");
                        Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    }
                    break;

                case State.Windup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= config.windupSec * OathWindupMultiplier)
                    {
                        _state = State.Active;
                        _stateTimerSec = 0f;
                    }
                    break;

                case State.Active:
                    Rb.linearVelocity = new Vector2(FacingDir * 2.2f * worldScale, vy * worldScale);
                    if (!_didStrike)
                    {
                        _didStrike = true;
                        ExecuteMeleeHitCheck();
                    }
                    if (_stateTimerSec >= config.activeSec)
                    {
                        _state = State.Recovery;
                        _stateTimerSec = 0f;
                    }
                    break;

                case State.Recovery:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= config.recoverySec)
                    {
                        CooldownTimerSec = config.cooldownSec;
                        _state = State.Chase;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private void ExecuteMeleeHitCheck()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(FacingDir * 0.95f, 0.9f);
            int hits = Physics2D.OverlapBox(center, new Vector2(1.45f, 1.4f), 0f, PlayerFilter, _attackHits);
            for (int i = 0; i < hits; i++)
            {
                IDamageable dmg = _attackHits[i] != null ? _attackHits[i].GetComponentInParent<IDamageable>() : null;
                if (dmg != null && dmg.IsAlive)
                {
                    dmg.ReceiveDamage(new DamageRequest
                    {
                        Amount = config.attackDamage * OathDamageMultiplier,
                        HitPoint = _attackHits[i].ClosestPoint(center),
                        HitDirection = new Vector2(FacingDir, 0f),
                        Kind = AttackKind.EnemyMelee,
                        HitstopSec = 0.04f,
                        KnockbackSpeed = 4.2f
                    });
                    break;
                }
            }
        }
    }
}
