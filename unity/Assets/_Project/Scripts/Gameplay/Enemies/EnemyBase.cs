using BloodDebt.Core;
using BloodDebt.Gameplay.Animation;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Base enemy controller handling LocalTimeScale scaling, hitstop, hit-flash,
    /// ground/ledge sensing, and IDamageable reactions.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CapsuleCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(ActorAnimatorDriver))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable, IEnemySpawnInitializable
    {
        [SerializeField] protected EnemyConfigSO config;

        protected Rigidbody2D Rb;
        protected CapsuleCollider2D Capsule;
        protected SpriteRenderer Sr;
        protected ActorAnimatorDriver AnimDriver;

        protected float CurrentMaxHp;
        protected float CurrentHp;
        protected float BloodShieldHp;
        protected float SpeedBuffTimerSec;
        protected float SpeedBuffMultiplier = 1f;
        protected Vector2 SpawnOrigin;
        protected int FacingDir = 1;
        protected float PatrolDir = 1f;
        protected float HitstopTimerSec;
        protected float HitFlashTimerSec;
        protected float HitstunTimerSec;
        protected float KnockbackVelX;
        protected float CooldownTimerSec;
        protected float DeathCleanupTimerSec;
        protected Transform TargetPlayer;

        protected readonly Collider2D[] ProbeHits = new Collider2D[8];
        protected ContactFilter2D SolidAndOneWayFilter;
        protected ContactFilter2D SolidFilter;
        protected ContactFilter2D PlayerFilter;

        protected float OathDamageMultiplier = 1f;
        protected float OathWindupMultiplier = 1f;

        private Color _baseTint = Color.white;
        private Color _flashTint = Color.white;
        private float _appliedScale = 1f;
        private MaterialPropertyBlock _mpb;
        private float _telegraphTimerSec;
        private float _telegraphDurationSec;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private static readonly int BloodScentTargetId = Shader.PropertyToID("_BloodScentTarget");

        public bool IsAlive { get; protected set; } = true;
        public float Hp => CurrentHp;
        public float MaxHp => CurrentMaxHp;
        public float CurrentBloodShield => BloodShieldHp;
        public bool IsElite => config != null && config.isElite;
        public bool HasSpeedBuff => SpeedBuffTimerSec > 0f;
        public bool IsTelegraphingAttack => IsAlive && _telegraphTimerSec > 0f;
        public float TelegraphNormalized => _telegraphDurationSec > 0.001f ? Mathf.Clamp01(_telegraphTimerSec / _telegraphDurationSec) : 0f;
        public float EffectiveMoveSpeed => (config != null ? config.moveSpeed : 3f) * (SpeedBuffTimerSec > 0f ? SpeedBuffMultiplier : 1f);
        public float EffectivePatrolSpeed => (config != null ? config.patrolSpeed : 1.5f) * (SpeedBuffTimerSec > 0f ? SpeedBuffMultiplier : 1f);
        public EnemyConfigSO Config => config;
        public int Facing => FacingDir;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Capsule = GetComponent<CapsuleCollider2D>();
            Sr = GetComponent<SpriteRenderer>();
            AnimDriver = GetComponent<ActorAnimatorDriver>();

            gameObject.layer = BloodDebtConstants.LayerEnemy;
            Rb.bodyType = RigidbodyType2D.Dynamic;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            Rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            Rb.gravityScale = 0f;

            SolidAndOneWayFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            SolidAndOneWayFilter.SetLayerMask((1 << BloodDebtConstants.LayerTerrainSolid) | (1 << BloodDebtConstants.LayerTerrainOneWay));

            SolidFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            SolidFilter.SetLayerMask((1 << BloodDebtConstants.LayerTerrainSolid) | (1 << BloodDebtConstants.LayerDestructibleDoor));

            PlayerFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            PlayerFilter.SetLayerMask((1 << BloodDebtConstants.LayerPlayer) | (1 << BloodDebtConstants.LayerPlayerDodge));

            SpawnOrigin = transform.position;
            FacingDir = transform.localScale.x < 0f ? -1 : 1;

            InitializeFromConfig();
        }

        protected virtual void Start()
        {
            SpawnOrigin = transform.position;
            AcquirePlayerTarget();
        }

        public virtual void ApplyConfigOverride(EnemyConfigSO configOverride)
        {
            if (configOverride == null) return;
            config = configOverride;
            InitializeFromConfig();
        }

        public virtual void ApplyThemeMaxHp(float maxHpOverride)
        {
            if (maxHpOverride <= 0f) return;
            CurrentMaxHp = maxHpOverride;
            CurrentHp = maxHpOverride;
            BloodShieldHp = 0f;
        }

        public virtual void ApplyOathModifiers(float hpMultiplier, float damageMultiplier, float windupMultiplier)
        {
            float cleanHpMult = Mathf.Max(0.25f, hpMultiplier);
            CurrentMaxHp = Mathf.Round(CurrentMaxHp * cleanHpMult);
            CurrentHp = CurrentMaxHp;
            OathDamageMultiplier = Mathf.Max(0.25f, damageMultiplier);
            OathWindupMultiplier = Mathf.Clamp(windupMultiplier, 0.40f, 2.0f);
        }

        protected virtual void InitializeFromConfig()
        {
            if (config == null) return;
            CurrentMaxHp = config.maxHp;
            CurrentHp = CurrentMaxHp;
            BloodShieldHp = 0f;
            SpeedBuffTimerSec = 0f;
            SpeedBuffMultiplier = 1f;
            OathDamageMultiplier = 1f;
            OathWindupMultiplier = 1f;
            _telegraphTimerSec = 0f;
            _telegraphDurationSec = 0f;
            IsAlive = true;
            if (Capsule != null)
            {
                Capsule.size = config.colliderSize;
                Capsule.offset = config.colliderOffset;
            }
            ApplyShaderBlock(flashAmount: 0f, _flashTint, bloodScentTarget: 1f);
        }

        public void ApplyBloodPriestBuff(float shieldFraction, float speedMult, float durationSec)
        {
            if (!IsAlive) return;
            float shieldAmt = CurrentMaxHp * Mathf.Max(0f, shieldFraction);
            BloodShieldHp = Mathf.Max(BloodShieldHp, shieldAmt);
            SpeedBuffMultiplier = Mathf.Max(SpeedBuffMultiplier, speedMult);
            SpeedBuffTimerSec = Mathf.Max(SpeedBuffTimerSec, durationSec);
            TriggerFlash(new Color(0.95f, 0.25f, 0.45f, 1f), 0.16f);
        }

        public virtual void ForceStagger(float durationSec)
        {
            if (!IsAlive || durationSec <= 0f) return;
            _telegraphTimerSec = 0f;
            _telegraphDurationSec = 0f;
            HitstunTimerSec = Mathf.Max(HitstunTimerSec, durationSec);
            KnockbackVelX = 0f;
            TriggerFlash(new Color(1f, 0.35f, 0.20f, 1f), 0.18f);
            if (AnimDriver != null && AnimDriver.HasAction("hit"))
            {
                AnimDriver.PlayOneShot("hit", Mathf.Min(0.35f, durationSec), forceRestart: true);
            }
        }

        protected void AcquirePlayerTarget()
        {
            if (TargetPlayer != null) return;
            var p = FindAnyObjectByType<Player.DualFormHFSM>();
            if (p != null) TargetPlayer = p.transform;
        }

        protected void SetFacing(int dir)
        {
            int clean = dir >= 0 ? 1 : -1;
            FacingDir = clean;
            Vector3 sc = transform.localScale;
            float magX = Mathf.Abs(sc.x) > 0.001f ? Mathf.Abs(sc.x) : 1f;
            float targetX = magX * clean;
            if (!Mathf.Approximately(sc.x, targetX))
            {
                sc.x = targetX;
                transform.localScale = sc;
            }
        }

        protected virtual void Update()
        {
            _baseTint = (BloodShieldHp > 0f || SpeedBuffTimerSec > 0f)
                ? new Color(1f, 0.72f, 0.80f, 1f)
                : Color.white;

            if (HitFlashTimerSec > 0f)
            {
                HitFlashTimerSec = Mathf.Max(0f, HitFlashTimerSec - Time.deltaTime);
                if (Sr != null) Sr.color = HitFlashTimerSec > 0f ? _flashTint : _baseTint;
                if (HitFlashTimerSec <= 0f)
                {
                    ApplyShaderBlock(flashAmount: 0f, _flashTint, bloodScentTarget: IsAlive ? 1f : 0f);
                }
            }
            else if (IsAlive && Sr != null)
            {
                Sr.color = _baseTint;
            }
        }

        protected virtual void FixedUpdate()
        {
            float worldScale = LocalTimeScaleService.WorldTimeScale;
            float dtWorld = Time.fixedDeltaTime * worldScale;
            _appliedScale = worldScale;

            if (!IsAlive)
            {
                AnimDriver.SetWorldScaleAndHitstop(false, worldScale);
                Rb.linearVelocity = Vector2.zero;
                DeathCleanupTimerSec -= dtWorld;
                TickDying(dtWorld);
                if (DeathCleanupTimerSec <= 0f)
                {
                    gameObject.SetActive(false);
                }
                return;
            }

            if (HitstopTimerSec > 0f)
            {
                HitstopTimerSec = Mathf.Max(0f, HitstopTimerSec - Time.fixedDeltaTime);
                AnimDriver.SetWorldScaleAndHitstop(true, worldScale);
                Rb.linearVelocity = Vector2.zero;
                return;
            }

            AnimDriver.SetWorldScaleAndHitstop(false, worldScale);
            CooldownTimerSec = Mathf.Max(0f, CooldownTimerSec - dtWorld);
            if (_telegraphTimerSec > 0f)
            {
                _telegraphTimerSec = Mathf.Max(0f, _telegraphTimerSec - dtWorld);
            }
            if (SpeedBuffTimerSec > 0f)
            {
                SpeedBuffTimerSec = Mathf.Max(0f, SpeedBuffTimerSec - dtWorld);
                if (SpeedBuffTimerSec <= 0f)
                {
                    SpeedBuffMultiplier = 1f;
                }
            }

            if (TargetPlayer == null)
            {
                AcquirePlayerTarget();
            }

            if (HitstunTimerSec > 0f)
            {
                HitstunTimerSec = Mathf.Max(0f, HitstunTimerSec - dtWorld);
                float vy = IntegrateVerticalVelocity(dtWorld);
                Rb.linearVelocity = new Vector2(KnockbackVelX * worldScale, vy * worldScale);
                KnockbackVelX = Mathf.MoveTowards(KnockbackVelX, 0f, 18f * dtWorld);
                return;
            }

            TickAI(dtWorld, worldScale);
        }

        protected virtual void TickDying(float dtWorld) { }

        protected abstract void TickAI(float dtWorld, float worldScale);

        protected virtual float IntegrateVerticalVelocity(float dtWorld)
        {
            Vector2 feet = (Vector2)transform.position + new Vector2(0f, -0.02f);
            bool grounded = Physics2D.OverlapBox(feet, new Vector2(Capsule.size.x * 0.8f, 0.08f), 0f, SolidAndOneWayFilter, ProbeHits) > 0;
            float currentUnscaledVy = _appliedScale > 0.01f ? (Rb.linearVelocity.y / _appliedScale) : 0f;
            if (grounded && currentUnscaledVy <= 0f)
            {
                return -0.25f;
            }
            return Mathf.Max(-18f, currentUnscaledVy - 32f * dtWorld);
        }

        protected bool HasGroundAhead(float dirX)
        {
            Vector2 aheadFeet = (Vector2)transform.position + new Vector2(dirX * (Capsule.size.x * 0.55f + 0.25f), -0.15f);
            return Physics2D.OverlapBox(aheadFeet, new Vector2(0.28f, 0.35f), 0f, SolidAndOneWayFilter, ProbeHits) > 0;
        }

        protected bool HasWallAhead(float dirX)
        {
            Vector2 wallCheck = (Vector2)transform.position + new Vector2(dirX * (Capsule.size.x * 0.5f + 0.22f), Capsule.offset.y);
            return Physics2D.OverlapBox(wallCheck, new Vector2(0.20f, Capsule.size.y * 0.65f), 0f, SolidFilter, ProbeHits) > 0;
        }

        protected float HorizontalDistToPlayer()
        {
            if (TargetPlayer == null) return float.MaxValue;
            return Vector2.Distance(transform.position, TargetPlayer.position);
        }

        protected virtual Vector2 LineOfSightOrigin => (Vector2)transform.position + new Vector2(0f, 1.0f);
        protected virtual float LineOfSightMinDistance => 0.05f;

        protected bool HasLineOfSightToPlayer()
        {
            if (TargetPlayer == null) return false;
            if (config != null && !config.enableLineOfSight) return true;
            Vector2 origin = LineOfSightOrigin;
            Vector2 dest = (Vector2)TargetPlayer.position + new Vector2(0f, 1.0f);
            Vector2 delta = dest - origin;
            float dist = delta.magnitude;
            if (dist < LineOfSightMinDistance) return true;
            int losMask = (1 << BloodDebtConstants.LayerTerrainSolid) | (1 << BloodDebtConstants.LayerDestructibleDoor);
            RaycastHit2D hit = Physics2D.Raycast(origin, delta / dist, dist, losMask);
            return hit.collider == null;
        }

        protected void TriggerFlash(Color color, float durationSec = 0.08f)
        {
            _flashTint = color;
            HitFlashTimerSec = durationSec;
            if (Sr != null) Sr.color = color;
            Color hdrFlash = new Color(color.r * 1.25f, color.g * 1.25f, color.b * 1.25f, 1f);
            ApplyShaderBlock(flashAmount: 1f, hdrFlash, bloodScentTarget: IsAlive ? 1f : 0f);
        }

        private void ApplyShaderBlock(float flashAmount, Color flashColor, float bloodScentTarget)
        {
            if (Sr == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Sr.GetPropertyBlock(_mpb);
            _mpb.SetFloat(FlashAmountId, flashAmount);
            _mpb.SetColor(FlashColorId, flashColor);
            _mpb.SetFloat(BloodScentTargetId, bloodScentTarget);
            Sr.SetPropertyBlock(_mpb);
        }

        public virtual DamageReport ReceiveDamage(in DamageRequest request)
        {
            if (!IsAlive)
            {
                return new DamageReport { Outcome = DamageOutcome.IgnoredInvulnerable };
            }

            float dmg = Mathf.Max(0f, request.Amount);
            if (BloodShieldHp > 0f)
            {
                float absorbed = Mathf.Min(BloodShieldHp, dmg);
                BloodShieldHp -= absorbed;
                dmg -= absorbed;
            }
            CurrentHp -= dmg;
            HitstopTimerSec = Mathf.Max(HitstopTimerSec, request.HitstopSec);
            TriggerFlash(Color.white, 0.08f);

            if (CurrentHp <= 0f)
            {
                Die();
                return new DamageReport
                {
                    Outcome = DamageOutcome.Killed,
                    AppliedDamage = request.Amount,
                    TargetIsElite = config != null && config.isElite,
                    TargetIsHighArmor = config != null && config.isHighArmor,
                    GrantsMajorKillHeal = config != null && (config.isElite || config.grantsMajorKillHeal),
                    BloodDebtReward = config != null ? config.bloodDebtReward : 1,
                    GoldReward = config != null ? config.goldReward : 8,
                    AmmoReward = config != null ? config.ammoRewardOnKill : 0
                };
            }

            OnNonLethalHit(request);

            return new DamageReport
            {
                Outcome = DamageOutcome.Hit,
                AppliedDamage = request.Amount,
                TargetIsElite = config != null && config.isElite,
                TargetIsHighArmor = config != null && config.isHighArmor,
                GrantsMajorKillHeal = config != null && (config.isElite || config.grantsMajorKillHeal)
            };
        }

        protected virtual void OnNonLethalHit(in DamageRequest request)
        {
            if (config != null && config.hasSuperArmor)
            {
                return;
            }

            _telegraphTimerSec = 0f;
            _telegraphDurationSec = 0f;
            float dir = Mathf.Abs(request.HitDirection.x) > 0.01f ? Mathf.Sign(request.HitDirection.x) : -FacingDir;
            KnockbackVelX = dir * request.KnockbackSpeed;
            HitstunTimerSec = 0.22f;
            if (AnimDriver.HasAction("hit"))
            {
                AnimDriver.PlayOneShot("hit", 0.22f, forceRestart: true);
            }
        }

        protected void BeginAttackTelegraph(float durationSec)
        {
            if (!IsAlive || durationSec <= 0f) return;
            _telegraphDurationSec = durationSec;
            _telegraphTimerSec = durationSec;
            CombatFeedbackBus.RaiseEnemyTelegraphStarted((Vector2)transform.position + new Vector2(0f, 1.9f), durationSec);
        }

        protected virtual void Die()
        {
            IsAlive = false;
            _telegraphTimerSec = 0f;
            _telegraphDurationSec = 0f;
            Capsule.enabled = false;
            Rb.linearVelocity = Vector2.zero;
            DeathCleanupTimerSec = 0.65f;
            ApplyShaderBlock(flashAmount: 0f, _flashTint, bloodScentTarget: 0f);
            if (AnimDriver.HasAction("death"))
            {
                AnimDriver.PlayOneShot("death", 0.60f, forceRestart: true);
            }
        }
    }
}
