using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// P0 Church Inquisitor: 45 HP, guards high/mid platforms, 0.85s red laser aim telegraph,
    /// fires fast silver-lead projectile (22 dmg) with recoil step and 1.8s cooldown.
    /// </summary>
    public class InquisitorAI : EnemyBase
    {
        private enum State { Guard, AimTelegraph, ShootRecovery }

        [SerializeField] private EnemyProjectile projectilePrefab;
        [SerializeField] private LineRenderer aimLineRenderer;

        private State _state = State.Guard;
        private float _stateTimerSec;
        private float _recoilBurstTimerSec;
        private bool _firedShot;
        private PoolManager _pool;

        public bool IsAimingTelegraph => _state == State.AimTelegraph;
        public bool IsAimLineVisible => aimLineRenderer != null && aimLineRenderer.enabled;

        protected override void Awake()
        {
            base.Awake();
            _pool = FindAnyObjectByType<PoolManager>();
            if (aimLineRenderer == null)
            {
                aimLineRenderer = GetComponentInChildren<LineRenderer>(true);
            }
            if (aimLineRenderer != null)
            {
                aimLineRenderer.enabled = false;
            }
        }

        public void SetProjectilePrefab(EnemyProjectile prefab)
        {
            projectilePrefab = prefab;
        }

        public override void ForceStagger(float durationSec)
        {
            CancelAimTelegraph(Mathf.Max(0.95f, durationSec));
            base.ForceStagger(durationSec);
        }

        protected override void OnNonLethalHit(in DamageRequest request)
        {
            float interruptCd = config != null ? Mathf.Max(0.95f, config.cooldownSec * 0.55f) : 0.95f;
            CancelAimTelegraph(interruptCd);
            base.OnNonLethalHit(request);
        }

        private void CancelAimTelegraph(float interruptCooldownSec)
        {
            if (aimLineRenderer != null)
            {
                aimLineRenderer.enabled = false;
            }
            if (_state == State.AimTelegraph || (_state == State.ShootRecovery && !_firedShot))
            {
                _state = State.Guard;
                _stateTimerSec = 0f;
                _firedShot = false;
                CooldownTimerSec = Mathf.Max(CooldownTimerSec, interruptCooldownSec);
            }
        }

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            float vy = IntegrateVerticalVelocity(dtWorld);

            switch (_state)
            {
                case State.Guard:
                    if (aimLineRenderer != null) aimLineRenderer.enabled = false;

                    if (TargetPlayer != null)
                    {
                        float dx = TargetPlayer.position.x - transform.position.x;
                        float dy = Mathf.Abs(TargetPlayer.position.y - transform.position.y);
                        if (Mathf.Abs(dx) <= config.aggroRange && dy <= 5.5f && HasLineOfSightToPlayer())
                        {
                            SetFacing(dx >= 0f ? 1 : -1);
                            if (CooldownTimerSec <= 0f)
                            {
                                _state = State.AimTelegraph;
                                _stateTimerSec = 0f;
                                _firedShot = false;
                                BeginAttackTelegraph(config.windupSec * OathWindupMultiplier);
                                AnimDriver.PlayLoop("idle");
                                break;
                            }
                        }
                    }

                    // Slow patrol step on platform
                    if (Mathf.Abs(transform.position.x - SpawnOrigin.x) > config.patrolRadius)
                    {
                        PatrolDir = transform.position.x > SpawnOrigin.x ? -1f : 1f;
                    }
                    if (!HasGroundAhead(PatrolDir) || HasWallAhead(PatrolDir))
                    {
                        PatrolDir = -PatrolDir;
                    }
                    SetFacing((int)PatrolDir);
                    AnimDriver.PlayLoop("walk");
                    Rb.linearVelocity = new Vector2(PatrolDir * config.patrolSpeed * worldScale, vy * worldScale);
                    break;

                case State.AimTelegraph:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (TargetPlayer == null || !HasLineOfSightToPlayer())
                    {
                        CancelAimTelegraph(0.45f);
                        break;
                    }
                    SetFacing(TargetPlayer.position.x >= transform.position.x ? 1 : -1);
                    UpdateAimLine();
                    if (_stateTimerSec >= config.windupSec * OathWindupMultiplier)
                    {
                        if (aimLineRenderer != null) aimLineRenderer.enabled = false;
                        _state = State.ShootRecovery;
                        _stateTimerSec = 0f;
                        _recoilBurstTimerSec = 0.14f;
                        AnimDriver.PlayOneShot("shoot", config.activeSec + config.recoverySec, forceRestart: true);
                        FireBolt();
                    }
                    break;

                case State.ShootRecovery:
                    float recVx = _recoilBurstTimerSec > 0f && HasGroundAhead(-FacingDir) && !HasWallAhead(-FacingDir)
                        ? -FacingDir * config.recoilStepSpeed
                        : 0f;
                    _recoilBurstTimerSec = Mathf.Max(0f, _recoilBurstTimerSec - dtWorld);
                    Rb.linearVelocity = new Vector2(recVx * worldScale, vy * worldScale);

                    if (_stateTimerSec >= config.activeSec + config.recoverySec)
                    {
                        CooldownTimerSec = config.cooldownSec;
                        _state = State.Guard;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private void UpdateAimLine()
        {
            if (aimLineRenderer == null) return;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(FacingDir * 0.7f, 1.15f);
            Vector2 dir = TargetPlayer != null
                ? ((Vector2)TargetPlayer.position + new Vector2(0f, 1.0f) - muzzle).normalized
                : new Vector2(FacingDir, 0f);
            aimLineRenderer.enabled = true;
            aimLineRenderer.positionCount = 2;
            aimLineRenderer.SetPosition(0, muzzle);
            aimLineRenderer.SetPosition(1, muzzle + dir * config.aggroRange);
        }

        private void FireBolt()
        {
            if (_firedShot || projectilePrefab == null) return;
            _firedShot = true;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(FacingDir * 0.7f, 1.15f);
            Vector2 dir = TargetPlayer != null
                ? ((Vector2)TargetPlayer.position + new Vector2(0f, 1.0f) - muzzle).normalized
                : new Vector2(FacingDir, 0f);
            // Clamp steep vertical angle to keep dodgeable side-scroller lane shots
            dir = new Vector2(Mathf.Abs(dir.x) < 0.25f ? FacingDir * 0.9f : dir.x, Mathf.Clamp(dir.y, -0.45f, 0.45f)).normalized;

            EnemyProjectile bolt = _pool != null
                ? _pool.Spawn(projectilePrefab, muzzle, Quaternion.identity)
                : Instantiate(projectilePrefab, muzzle, Quaternion.identity);
            if (bolt != null)
            {
                bolt.Launch(muzzle, dir, config.projectileSpeed, config.attackDamage * OathDamageMultiplier, _pool, projectilePrefab);
            }
        }

        protected override void Die()
        {
            if (aimLineRenderer != null) aimLineRenderer.enabled = false;
            base.Die();
        }
    }
}
