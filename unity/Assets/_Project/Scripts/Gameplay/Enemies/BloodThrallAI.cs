using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// P0 Enemy: Blood Thrall (40 HP). Patrols -> spots player at 8u -> chases -> 0.35s windup slash.
    /// Primary blood-pack sustain target for Viego.
    /// </summary>
    public sealed class BloodThrallAI : EnemyBase
    {
        private enum State { Patrol, Chase, Windup, Recovery, Cooldown }

        private State _state = State.Patrol;
        private float _stateTimer;
        private float _cooldownTimer;
        private int _patrolDir = -1;

        protected override string HitClipName => "blood_thrall_anim_hit";
        protected override string DeathClipName => "blood_thrall_anim_death";

        public override void InitializeStats()
        {
            base.InitializeStats();
            _state = State.Patrol;
            _stateTimer = 0f;
            _cooldownTimer = 0f;
            _patrolDir = -1;
        }

        protected override void TickAI(float scaledDt)
        {
            if (_cooldownTimer > 0f) _cooldownTimer = Mathf.Max(0f, _cooldownTimer - scaledDt);

            float aggroRange = config != null ? config.aggroRange : 8f;
            float atkRange = config != null ? config.attackRange : 1.5f;
            float moveSpd = config != null ? config.moveSpeed : 4.2f;
            float windup = config != null ? config.attackWindup : 0.35f;
            float recovery = config != null ? config.attackRecovery : 0.30f;
            float atkDmg = config != null ? config.attackDamage : 15f;
            float cd = config != null ? config.attackCooldown : 1.1f;

            float distToPlayer = _playerTarget != null ? Vector2.Distance(transform.position, _playerTarget.position) : float.MaxValue;
            float dx = _playerTarget != null ? (_playerTarget.position.x - transform.position.x) : 0f;
            float dy = _playerTarget != null ? Mathf.Abs(_playerTarget.position.y - transform.position.y) : 99f;

            switch (_state)
            {
                case State.Patrol:
                    if (_playerTarget != null && distToPlayer <= aggroRange && dy <= 2.8f)
                    {
                        _state = State.Chase;
                        break;
                    }

                    float patrolRad = config != null ? config.patrolRadius : 3f;
                    if (HasWallAhead(_patrolDir) || !HasGroundAhead(_patrolDir) ||
                        (_patrolDir > 0 && transform.position.x - _spawnPosition.x > patrolRad) ||
                        (_patrolDir < 0 && _spawnPosition.x - transform.position.x > patrolRad))
                    {
                        _patrolDir = -_patrolDir;
                    }
                    SetFacing(_patrolDir);
                    MoveHorizontal(_patrolDir * moveSpd * 0.45f);
                    PlayClipScaled("blood_thrall_anim_run", 0.9f, _worldTimeScale);
                    break;

                case State.Chase:
                    if (_playerTarget == null || distToPlayer > aggroRange * 1.45f)
                    {
                        _state = State.Patrol;
                        break;
                    }

                    int dir = dx >= 0f ? 1 : -1;
                    SetFacing(dir);

                    if (Mathf.Abs(dx) <= atkRange && dy <= 1.8f && _cooldownTimer <= 0f)
                    {
                        _state = State.Windup;
                        _stateTimer = windup;
                        MoveHorizontal(0f);
                        ForcePlayClipScaled("blood_thrall_anim_attack", windup + recovery, _worldTimeScale);
                        break;
                    }

                    if (!HasWallAhead(dir) && HasGroundAhead(dir) && Mathf.Abs(dx) > 0.6f)
                    {
                        MoveHorizontal(dir * moveSpd);
                        PlayClipScaled("blood_thrall_anim_run", 0.55f, _worldTimeScale);
                    }
                    else
                    {
                        MoveHorizontal(0f);
                        PlayClipScaled("blood_thrall_anim_idle", 1.2f, _worldTimeScale);
                    }
                    break;

                case State.Windup:
                    MoveHorizontal(0f);
                    _stateTimer -= scaledDt;
                    if (_stateTimer <= 0f)
                    {
                        Vector2 hitCenter = (Vector2)transform.position + new Vector2(_facingDir * (atkRange * 0.6f), 0.85f);
                        DamagePlayerInBox(hitCenter, new Vector2(1.55f, 1.35f), atkDmg, AttackKind.EnemyMelee,
                            new Vector2(_facingDir * 4.5f, 2.5f));
                        _state = State.Recovery;
                        _stateTimer = recovery;
                    }
                    break;

                case State.Recovery:
                    MoveHorizontal(0f);
                    _stateTimer -= scaledDt;
                    if (_stateTimer <= 0f)
                    {
                        _cooldownTimer = cd;
                        _state = State.Cooldown;
                        _stateTimer = 0.25f;
                    }
                    break;

                case State.Cooldown:
                    MoveHorizontal(0f);
                    PlayClipScaled("blood_thrall_anim_idle", 1.2f, _worldTimeScale);
                    _stateTimer -= scaledDt;
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Chase;
                    }
                    break;
            }
        }
    }
}
