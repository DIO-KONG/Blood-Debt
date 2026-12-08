using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// P0 Enemy: Silver Sentinel (110 HP, front shield blocks Mordecai sword) & Elite Arena Stand-in (240 HP).
    /// Shield breaks on Mordecai Flintlock, backstab roll-through, or Viego Blood Debt N >= 8 claws.
    /// </summary>
    public sealed class SilverSentinelAI : EnemyBase
    {
        private enum State { Idle, Advance, Windup, Recovery, Cooldown }

        private State _state = State.Idle;
        private float _stateTimer;
        private float _cooldownTimer;
        private float _turnDelayTimer;

        protected override string HitClipName => string.Empty; // silver_sentinel has idle, walk, attack, death
        protected override string DeathClipName => "silver_sentinel_anim_death";

        public override void InitializeStats()
        {
            base.InitializeStats();
            _state = State.Idle;
            _stateTimer = 0f;
            _cooldownTimer = 0f;
            _turnDelayTimer = 0f;
        }

        protected override void TickAI(float scaledDt)
        {
            if (_cooldownTimer > 0f) _cooldownTimer = Mathf.Max(0f, _cooldownTimer - scaledDt);

            float aggroRange = config != null ? config.aggroRange : 8.5f;
            float atkRange = config != null ? config.attackRange : 1.85f;
            float moveSpd = config != null ? config.moveSpeed : 2.2f;
            float windup = config != null ? config.attackWindup : 0.55f;
            float recovery = config != null ? config.attackRecovery : 0.35f;
            float atkDmg = config != null ? config.attackDamage : 30f;
            float cd = config != null ? config.attackCooldown : 1.4f;

            float distToPlayer = _playerTarget != null ? Vector2.Distance(transform.position, _playerTarget.position) : float.MaxValue;
            float dx = _playerTarget != null ? _playerTarget.position.x - transform.position.x : 0f;
            float dy = _playerTarget != null ? Mathf.Abs(_playerTarget.position.y - transform.position.y) : 99f;

            switch (_state)
            {
                case State.Idle:
                    MoveHorizontal(0f);
                    PlayClipScaled("silver_sentinel_anim_idle", 1.2f, _worldTimeScale);
                    if (_playerTarget != null && distToPlayer <= aggroRange && dy <= 3.5f)
                    {
                        _state = State.Advance;
                    }
                    break;

                case State.Advance:
                    if (_playerTarget == null || distToPlayer > aggroRange * 1.5f)
                    {
                        _state = State.Idle;
                        break;
                    }

                    int desiredDir = dx >= 0f ? 1 : -1;
                    if (desiredDir != _facingDir)
                    {
                        // Small turn inertia so Mordecai rolling behind earns a fair backstab window
                        _turnDelayTimer += scaledDt;
                        if (_turnDelayTimer >= 0.35f)
                        {
                            SetFacing(desiredDir);
                            _turnDelayTimer = 0f;
                        }
                    }
                    else
                    {
                        _turnDelayTimer = 0f;
                    }

                    if (Mathf.Abs(dx) <= atkRange && dy <= 2.2f && _cooldownTimer <= 0f)
                    {
                        SetFacing(desiredDir);
                        _state = State.Windup;
                        _stateTimer = windup;
                        MoveHorizontal(0f);
                        ForcePlayClipScaled("silver_sentinel_anim_attack", windup + recovery, _worldTimeScale);
                        break;
                    }

                    if (!HasWallAhead(_facingDir) && HasGroundAhead(_facingDir) && Mathf.Abs(dx) > 0.85f)
                    {
                        MoveHorizontal(_facingDir * moveSpd);
                        PlayClipScaled("silver_sentinel_anim_walk", 0.9f, _worldTimeScale);
                    }
                    else
                    {
                        MoveHorizontal(0f);
                        PlayClipScaled("silver_sentinel_anim_idle", 1.2f, _worldTimeScale);
                    }
                    break;

                case State.Windup:
                    MoveHorizontal(0f);
                    _stateTimer -= scaledDt;
                    if (_stateTimer <= 0f)
                    {
                        Vector2 slamCenter = (Vector2)transform.position + new Vector2(_facingDir * (atkRange * 0.65f), 0.95f);
                        DamagePlayerInBox(slamCenter, new Vector2(2.0f, 1.65f), atkDmg, AttackKind.EnemyMelee,
                            new Vector2(_facingDir * 6.5f, 3.0f));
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
                    PlayClipScaled("silver_sentinel_anim_idle", 1.2f, _worldTimeScale);
                    _stateTimer -= scaledDt;
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Advance;
                    }
                    break;
            }
        }
    }
}
