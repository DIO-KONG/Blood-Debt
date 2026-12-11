using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Gatekeeper Heavy Blood Knight Elite: 280/360/450 HP (+3 Blood Debt, 20% Viego heal on kill),
    /// Super Armor against normal hitstun (vulnerable to Overload Shatter Lv.2 ForceStagger),
    /// menacing greatsword Cleave (0.65s windup, 38 dmg) with enraged combo cleave under 65% HP.
    /// </summary>
    public class BloodKnightAI : EnemyBase
    {
        public enum KnightState { PatrolAdvance = 0, CleaveWindup = 1, CleaveStrike = 2, Recovery = 3 }

        private KnightState _state = KnightState.PatrolAdvance;
        private float _stateTimerSec;
        private float _activeWindupSec;
        private bool _didCleaveHit;
        private int _comboSwingCount;
        private readonly Collider2D[] _cleaveHits = new Collider2D[4];

        public KnightState CurrentKnightState => _state;

        protected override void InitializeFromConfig()
        {
            base.InitializeFromConfig();
            _state = KnightState.PatrolAdvance;
            _stateTimerSec = 0f;
            _comboSwingCount = 0;
        }

        public override void ForceStagger(float durationSec)
        {
            if (!IsAlive || durationSec <= 0f) return;
            _state = KnightState.PatrolAdvance;
            _stateTimerSec = 0f;
            _comboSwingCount = 0;
            base.ForceStagger(durationSec);
        }

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            float vy = IntegrateVerticalVelocity(dtWorld);

            switch (_state)
            {
                case KnightState.PatrolAdvance:
                    if (TargetPlayer != null && HorizontalDistToPlayer() <= config.aggroRange &&
                        Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 3.8f)
                    {
                        float dx = TargetPlayer.position.x - transform.position.x;
                        int dir = dx >= 0f ? 1 : -1;
                        SetFacing(dir);

                        if (Mathf.Abs(dx) <= config.attackRange && Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 2.4f && CooldownTimerSec <= 0f)
                        {
                            BeginCleaveWindup(config.windupSec * OathWindupMultiplier, comboIndex: 0);
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                            break;
                        }

                        if (HasGroundAhead(dir) && !HasWallAhead(dir))
                        {
                            AnimDriver.PlayLoop("walk", HasSpeedBuff ? 1.25f : 1.0f);
                            Rb.linearVelocity = new Vector2(dir * EffectiveMoveSpeed * worldScale, vy * worldScale);
                        }
                        else
                        {
                            AnimDriver.PlayLoop("idle");
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                        }
                    }
                    else
                    {
                        if (Mathf.Abs(transform.position.x - SpawnOrigin.x) > config.patrolRadius)
                        {
                            PatrolDir = transform.position.x > SpawnOrigin.x ? -1f : 1f;
                        }
                        if (!HasGroundAhead(PatrolDir) || HasWallAhead(PatrolDir))
                        {
                            PatrolDir = -PatrolDir;
                        }
                        SetFacing((int)PatrolDir);
                        AnimDriver.PlayLoop("walk", 0.85f);
                        Rb.linearVelocity = new Vector2(PatrolDir * EffectivePatrolSpeed * worldScale, vy * worldScale);
                    }
                    break;

                case KnightState.CleaveWindup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= _activeWindupSec)
                    {
                        _state = KnightState.CleaveStrike;
                        _stateTimerSec = 0f;
                    }
                    break;

                case KnightState.CleaveStrike:
                    float lungeVx = HasGroundAhead(FacingDir) && !HasWallAhead(FacingDir) ? FacingDir * 5.4f : 0f;
                    Rb.linearVelocity = new Vector2(lungeVx * worldScale, vy * worldScale);
                    if (!_didCleaveHit)
                    {
                        _didCleaveHit = true;
                        ExecuteGreatswordCleave();
                    }

                    if (_stateTimerSec >= config.activeSec)
                    {
                        // Enraged 2-hit cleave follow-up when under 70% HP and target remains close
                        if (_comboSwingCount == 0 && CurrentHp <= CurrentMaxHp * 0.70f &&
                            TargetPlayer != null && Mathf.Abs(TargetPlayer.position.x - transform.position.x) <= config.attackRange * 1.25f)
                        {
                            SetFacing(TargetPlayer.position.x >= transform.position.x ? 1 : -1);
                            BeginCleaveWindup(Mathf.Max(0.26f, config.windupSec * OathWindupMultiplier * 0.68f), comboIndex: 1);
                        }
                        else
                        {
                            _state = KnightState.Recovery;
                            _stateTimerSec = 0f;
                        }
                    }
                    break;

                case KnightState.Recovery:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= config.recoverySec)
                    {
                        CooldownTimerSec = config.cooldownSec;
                        _comboSwingCount = 0;
                        _state = KnightState.PatrolAdvance;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private void BeginCleaveWindup(float windupSec, int comboIndex)
        {
            _state = KnightState.CleaveWindup;
            _stateTimerSec = 0f;
            _activeWindupSec = windupSec;
            _didCleaveHit = false;
            _comboSwingCount = comboIndex;
            float totalDur = windupSec + config.activeSec + config.recoverySec;
            AnimDriver.PlayOneShot("cleave", totalDur, forceRestart: true);
            BeginAttackTelegraph(windupSec);
            TriggerFlash(new Color(1f, 0.25f, 0.28f, 1f), 0.14f);
        }

        private void ExecuteGreatswordCleave()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(FacingDir * 1.50f, 1.15f);
            int hits = Physics2D.OverlapBox(center, new Vector2(2.65f, 2.40f), 0f, PlayerFilter, _cleaveHits);
            for (int i = 0; i < hits; i++)
            {
                IDamageable dmg = _cleaveHits[i] != null ? _cleaveHits[i].GetComponentInParent<IDamageable>() : null;
                if (dmg != null && dmg.IsAlive)
                {
                    dmg.ReceiveDamage(new DamageRequest
                    {
                        Amount = config.attackDamage * OathDamageMultiplier,
                        HitPoint = _cleaveHits[i].ClosestPoint(center),
                        HitDirection = new Vector2(FacingDir, 0f),
                        Kind = AttackKind.EnemyMelee,
                        HitstopSec = 0.06f,
                        KnockbackSpeed = 7.5f
                    });
                    break;
                }
            }
        }
    }
}
