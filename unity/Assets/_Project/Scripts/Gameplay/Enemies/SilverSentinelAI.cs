using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// P0 Silver Sentinel: 110 HP (220 Elite variant), frontal shield blocks Mordecai sword & N<8 Viego claws
    /// (BlockedClang, 0 damage); broken by Flintlock (3.0s guard break), bypassed from behind,
    /// or shattered permanently by N>=8 Viego claws.
    /// </summary>
    public class SilverSentinelAI : EnemyBase
    {
        private enum State { PatrolAdvance, Windup, ActiveSlam, Recovery }

        private State _state = State.PatrolAdvance;
        private float _stateTimerSec;
        private float _guardBrokenTimerSec;
        private float _turnCooldownTimerSec;
        private bool _didSlam;
        private readonly Collider2D[] _slamHits = new Collider2D[4];

        public bool ShieldPermanentlyShattered { get; private set; }
        public bool IsGuardActive => !ShieldPermanentlyShattered && _guardBrokenTimerSec <= 0f;

        protected override void InitializeFromConfig()
        {
            base.InitializeFromConfig();
            ShieldPermanentlyShattered = false;
            _guardBrokenTimerSec = 0f;
            _turnCooldownTimerSec = 0f;
        }

        public override void ForceStagger(float durationSec)
        {
            if (!IsAlive || durationSec <= 0f) return;
            _guardBrokenTimerSec = Mathf.Max(_guardBrokenTimerSec, durationSec);
            _state = State.PatrolAdvance;
            _stateTimerSec = 0f;
            base.ForceStagger(durationSec);
        }

        public override DamageReport ReceiveDamage(in DamageRequest request)
        {
            if (!IsAlive)
            {
                return new DamageReport { Outcome = DamageOutcome.IgnoredInvulnerable };
            }

            // Determine whether attack came from in front of Sentinel's shield direction
            bool hitFromFront;
            if (Mathf.Abs(request.HitDirection.x) > 0.05f)
            {
                hitFromFront = (request.HitDirection.x * FacingDir) < 0f;
            }
            else
            {
                hitFromFront = Mathf.Sign(request.HitPoint.x - transform.position.x) == FacingDir;
            }

            if (IsGuardActive && hitFromFront)
            {
                if (request.Kind == AttackKind.MordecaiFlintlock)
                {
                    // Flintlock pierces front shield & opens a 3.0s stagger window
                    _guardBrokenTimerSec = 3.0f;
                    TriggerFlash(new Color(1f, 0.85f, 0.35f, 1f), 0.14f);
                    DamageReport report = base.ReceiveDamage(request);
                    report.ShieldWasBroken = true;
                    GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_SENTINEL_SILVER_BREAK"), 1.8f);
                    return report;
                }

                if ((request.Kind == AttackKind.ViegoClaw || request.Kind == AttackKind.RelicBoilingBloodwave) &&
                    request.CanBreakFrontShield)
                {
                    // Blood Debt N >= 8 Viego claws (or Lv.2+ Boiling Bloodwave) shatter front shields
                    ShieldPermanentlyShattered = true;
                    TriggerFlash(new Color(1f, 0.25f, 0.35f, 1f), 0.16f);
                    DamageReport report = base.ReceiveDamage(request);
                    report.ShieldWasBroken = true;
                    GameEventBus.RaisePromptChanged(
                        request.Kind == AttackKind.RelicBoilingBloodwave
                            ? LocalizationService.Get("PROMPT_SENTINEL_WAVE_SHATTER")
                            : LocalizationService.Get("PROMPT_SENTINEL_CLAW_SHATTER"),
                        1.8f);
                    return report;
                }

                // Frontal clang block: 0 damage, immune to frontal knockback
                HitstopTimerSec = Mathf.Max(HitstopTimerSec, 0.04f);
                TriggerFlash(new Color(0.75f, 0.90f, 1.0f, 1f), 0.08f);
                GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_SENTINEL_CLANG"), 2.2f);
                return new DamageReport
                {
                    Outcome = DamageOutcome.BlockedClang,
                    AppliedDamage = 0f,
                    TargetIsElite = config != null && config.isElite,
                    TargetIsHighArmor = true
                };
            }

            // Unshielded or backstab hit
            DamageRequest effectiveReq = request;
            if (!hitFromFront)
            {
                effectiveReq.Amount *= 1.25f;
            }
            return base.ReceiveDamage(effectiveReq);
        }

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            _guardBrokenTimerSec = Mathf.Max(0f, _guardBrokenTimerSec - dtWorld);
            _turnCooldownTimerSec = Mathf.Max(0f, _turnCooldownTimerSec - dtWorld);
            float vy = IntegrateVerticalVelocity(dtWorld);

            switch (_state)
            {
                case State.PatrolAdvance:
                    if (TargetPlayer != null && HorizontalDistToPlayer() <= config.aggroRange && Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 3.0f && HasLineOfSightToPlayer())
                    {
                        float dx = TargetPlayer.position.x - transform.position.x;
                        int desiredFacing = dx >= 0f ? 1 : -1;
                        if (desiredFacing != FacingDir && _turnCooldownTimerSec <= 0f)
                        {
                            SetFacing(desiredFacing);
                            _turnCooldownTimerSec = 0.45f; // Allows Mordecai Roll behind backstab!
                        }

                        if (Mathf.Abs(dx) <= config.attackRange && Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 1.8f && CooldownTimerSec <= 0f)
                        {
                            _state = State.Windup;
                            _stateTimerSec = 0f;
                            _didSlam = false;
                            float windup = config.windupSec * OathWindupMultiplier;
                            AnimDriver.PlayOneShot("attack", windup + config.activeSec + config.recoverySec, forceRestart: true);
                            BeginAttackTelegraph(windup);
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                            break;
                        }

                        if (HasGroundAhead(FacingDir) && !HasWallAhead(FacingDir))
                        {
                            AnimDriver.PlayLoop("walk", HasSpeedBuff ? 1.25f : 1.0f);
                            Rb.linearVelocity = new Vector2(FacingDir * EffectiveMoveSpeed * worldScale, vy * worldScale);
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
                        AnimDriver.PlayLoop("walk", 0.8f);
                        Rb.linearVelocity = new Vector2(PatrolDir * EffectivePatrolSpeed * worldScale, vy * worldScale);
                    }
                    break;

                case State.Windup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= config.windupSec * OathWindupMultiplier)
                    {
                        _state = State.ActiveSlam;
                        _stateTimerSec = 0f;
                    }
                    break;

                case State.ActiveSlam:
                    Rb.linearVelocity = new Vector2(FacingDir * 1.5f * worldScale, vy * worldScale);
                    if (!_didSlam)
                    {
                        _didSlam = true;
                        ExecuteHammerSlam();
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
                        _state = State.PatrolAdvance;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private void ExecuteHammerSlam()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(FacingDir * 1.15f, 0.9f);
            int hits = Physics2D.OverlapBox(center, new Vector2(1.85f, 1.55f), 0f, PlayerFilter, _slamHits);
            for (int i = 0; i < hits; i++)
            {
                IDamageable dmg = _slamHits[i] != null ? _slamHits[i].GetComponentInParent<IDamageable>() : null;
                if (dmg != null && dmg.IsAlive)
                {
                    dmg.ReceiveDamage(new DamageRequest
                    {
                        Amount = config.attackDamage * OathDamageMultiplier,
                        HitPoint = _slamHits[i].ClosestPoint(center),
                        HitDirection = new Vector2(FacingDir, 0f),
                        Kind = AttackKind.EnemyMelee,
                        HitstopSec = 0.055f,
                        KnockbackSpeed = 6.5f
                    });
                    break;
                }
            }
        }
    }
}
