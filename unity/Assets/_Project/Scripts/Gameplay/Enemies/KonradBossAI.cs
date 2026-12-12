using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Act III Final Fortress Boss: Lord Konrad von Draken (boss_konrad).
    /// High-speed aristocratic vampire sword duelist with 2/3-hit slash combos,
    /// long-range crimson lunge pounces, and Phase II crimson wave slashes under 50% HP.
    /// </summary>
    public class KonradBossAI : EnemyBase
    {
        public enum KonradState
        {
            Stalk = 0,
            SlashWindup = 1,
            SlashStrike = 2,
            LungeWindup = 3,
            LungeDash = 4,
            Recovery = 5
        }

        [SerializeField] private EnemyProjectile crimsonWavePrefab;

        private KonradState _state = KonradState.Stalk;
        private float _stateTimerSec;
        private float _activeWindupSec;
        private float _lungeCooldownSec;
        private bool _didHitInState;
        private bool _firedWaveInLunge;
        private int _comboSwingCount;
        private PoolManager _pool;
        private readonly Collider2D[] _meleeHits = new Collider2D[4];

        public KonradState CurrentKonradState => _state;
        public bool IsPhase2 => CurrentHp <= CurrentMaxHp * 0.50f;

        protected override void Awake()
        {
            base.Awake();
            _pool = FindAnyObjectByType<PoolManager>();
        }

        protected override void InitializeFromConfig()
        {
            base.InitializeFromConfig();
            _state = KonradState.Stalk;
            _stateTimerSec = 0f;
            _lungeCooldownSec = 0.8f;
            _didHitInState = false;
            _firedWaveInLunge = false;
            _comboSwingCount = 0;
        }

        public void SetWavePrefab(EnemyProjectile prefab)
        {
            crimsonWavePrefab = prefab;
        }

        public override void ForceStagger(float durationSec)
        {
            if (!IsAlive || durationSec <= 0f) return;
            _state = KonradState.Stalk;
            _stateTimerSec = 0f;
            _comboSwingCount = 0;
            _didHitInState = false;
            base.ForceStagger(durationSec);
        }

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            _lungeCooldownSec = Mathf.Max(0f, _lungeCooldownSec - dtWorld);
            float vy = IntegrateVerticalVelocity(dtWorld);

            switch (_state)
            {
                case KonradState.Stalk:
                    if (TargetPlayer != null && HorizontalDistToPlayer() <= config.aggroRange &&
                        Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 4.5f && HasLineOfSightToPlayer())
                    {
                        float dx = TargetPlayer.position.x - transform.position.x;
                        float absDx = Mathf.Abs(dx);
                        int dir = dx >= 0f ? 1 : -1;
                        SetFacing(dir);

                        if (CooldownTimerSec <= 0f && absDx <= config.attackRange && Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 2.6f)
                        {
                            float baseWindup = IsPhase2 ? 0.28f : 0.36f;
                            BeginSlashWindup(baseWindup * OathWindupMultiplier, comboIndex: 0);
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                            break;
                        }

                        if (CooldownTimerSec <= 0f && _lungeCooldownSec <= 0f && absDx >= 3.4f && absDx <= 10.0f)
                        {
                            BeginLungeWindup(0.48f * OathWindupMultiplier);
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                            break;
                        }

                        if (HasGroundAhead(dir) && !HasWallAhead(dir))
                        {
                            float phaseSpeedMult = IsPhase2 ? 1.22f : 1.0f;
                            AnimDriver.PlayLoop("walk", (HasSpeedBuff ? 1.25f : 1.0f) * phaseSpeedMult);
                            Rb.linearVelocity = new Vector2(dir * EffectiveMoveSpeed * phaseSpeedMult * worldScale, vy * worldScale);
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
                        AnimDriver.PlayLoop("walk", 0.90f);
                        Rb.linearVelocity = new Vector2(PatrolDir * EffectivePatrolSpeed * worldScale, vy * worldScale);
                    }
                    break;

                case KonradState.SlashWindup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= _activeWindupSec)
                    {
                        _state = KonradState.SlashStrike;
                        _stateTimerSec = 0f;
                    }
                    break;

                case KonradState.SlashStrike:
                    float stepVx = HasGroundAhead(FacingDir) && !HasWallAhead(FacingDir) ? FacingDir * 6.5f : 0f;
                    Rb.linearVelocity = new Vector2(stepVx * worldScale, vy * worldScale);
                    if (!_didHitInState)
                    {
                        _didHitInState = true;
                        ExecuteMeleeHit(new Vector2(2.75f, 2.20f), new Vector2(FacingDir * 1.45f, 1.10f), config.attackDamage * OathDamageMultiplier, 7.0f);
                    }

                    if (_stateTimerSec >= 0.16f)
                    {
                        int maxSwings = IsPhase2 ? 3 : 2;
                        if (_comboSwingCount + 1 < maxSwings && TargetPlayer != null &&
                            Mathf.Abs(TargetPlayer.position.x - transform.position.x) <= 3.6f)
                        {
                            SetFacing(TargetPlayer.position.x >= transform.position.x ? 1 : -1);
                            float followWindup = Mathf.Max(0.20f, (IsPhase2 ? 0.24f : 0.30f) * OathWindupMultiplier);
                            BeginSlashWindup(followWindup, _comboSwingCount + 1);
                        }
                        else
                        {
                            if (IsPhase2)
                            {
                                FireCrimsonWave();
                            }
                            _state = KonradState.Recovery;
                            _stateTimerSec = 0f;
                        }
                    }
                    break;

                case KonradState.LungeWindup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= _activeWindupSec)
                    {
                        _state = KonradState.LungeDash;
                        _stateTimerSec = 0f;
                    }
                    break;

                case KonradState.LungeDash:
                    float dashVx = HasGroundAhead(FacingDir) && !HasWallAhead(FacingDir) ? FacingDir * 14.5f : 0f;
                    Rb.linearVelocity = new Vector2(dashVx * worldScale, vy * worldScale);
                    if (!_didHitInState)
                    {
                        _didHitInState = ExecuteMeleeHit(new Vector2(2.10f, 2.10f), new Vector2(FacingDir * 0.90f, 1.05f), config.attackDamage * 1.15f * OathDamageMultiplier, 8.5f);
                    }
                    if (_stateTimerSec >= 0.32f)
                    {
                        if (IsPhase2 && !_firedWaveInLunge)
                        {
                            _firedWaveInLunge = true;
                            FireCrimsonWave();
                        }
                        _lungeCooldownSec = IsPhase2 ? 2.6f : 3.8f;
                        _state = KonradState.Recovery;
                        _stateTimerSec = 0f;
                    }
                    break;

                case KonradState.Recovery:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= config.recoverySec)
                    {
                        CooldownTimerSec = IsPhase2 ? Mathf.Max(0.42f, config.cooldownSec * 0.72f) : config.cooldownSec;
                        _comboSwingCount = 0;
                        _state = KonradState.Stalk;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private void BeginSlashWindup(float windupSec, int comboIndex)
        {
            _state = KonradState.SlashWindup;
            _stateTimerSec = 0f;
            _activeWindupSec = windupSec;
            _didHitInState = false;
            _comboSwingCount = comboIndex;
            float totalDur = windupSec + 0.16f + config.recoverySec * 0.5f;
            AnimDriver.PlayOneShot("slash", totalDur, forceRestart: true);
            BeginAttackTelegraph(windupSec);
            TriggerFlash(new Color(0.98f, 0.20f, 0.28f, 1f), 0.12f);
        }

        private void BeginLungeWindup(float windupSec)
        {
            _state = KonradState.LungeWindup;
            _stateTimerSec = 0f;
            _activeWindupSec = windupSec;
            _didHitInState = false;
            _firedWaveInLunge = false;
            _comboSwingCount = 0;
            AnimDriver.PlayOneShot("lunge", windupSec + 0.32f + config.recoverySec, forceRestart: true);
            BeginAttackTelegraph(windupSec);
            TriggerFlash(new Color(0.88f, 0.10f, 0.22f, 1f), 0.18f);
        }

        private bool ExecuteMeleeHit(Vector2 size, Vector2 localOffset, float dmgAmt, float knockback)
        {
            Vector2 center = (Vector2)transform.position + localOffset;
            int hits = Physics2D.OverlapBox(center, size, 0f, PlayerFilter, _meleeHits);
            for (int i = 0; i < hits; i++)
            {
                IDamageable dmg = _meleeHits[i] != null ? _meleeHits[i].GetComponentInParent<IDamageable>() : null;
                if (dmg != null && dmg.IsAlive)
                {
                    dmg.ReceiveDamage(new DamageRequest
                    {
                        Amount = dmgAmt,
                        HitPoint = _meleeHits[i].ClosestPoint(center),
                        HitDirection = new Vector2(FacingDir, 0f),
                        Kind = AttackKind.EnemyMelee,
                        HitstopSec = 0.06f,
                        KnockbackSpeed = knockback
                    });
                    return true;
                }
            }
            return false;
        }

        private void FireCrimsonWave()
        {
            if (crimsonWavePrefab == null) return;
            Vector2 origin = (Vector2)transform.position + new Vector2(FacingDir * 1.1f, 1.15f);
            Vector2 dir = new Vector2(FacingDir, 0f);
            float speed = config.projectileSpeed > 0.5f ? config.projectileSpeed : 14.5f;
            float dmg = config.attackDamage * 0.75f * OathDamageMultiplier;

            EnemyProjectile wave = _pool != null
                ? _pool.Spawn(crimsonWavePrefab, origin, Quaternion.identity)
                : Instantiate(crimsonWavePrefab, origin, Quaternion.identity);
            if (wave != null)
            {
                wave.Launch(origin, dir, speed, dmg, _pool, crimsonWavePrefab);
            }
        }
    }
}
