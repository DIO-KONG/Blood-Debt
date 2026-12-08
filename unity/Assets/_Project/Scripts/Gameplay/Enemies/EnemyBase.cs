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

        protected float CurrentHp;
        protected Vector2 SpawnOrigin;
        protected int FacingDir = -1;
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

        private Color _baseTint = Color.white;
        private Color _flashTint = Color.white;
        private float _appliedScale = 1f;

        public bool IsAlive { get; protected set; } = true;
        public float Hp => CurrentHp;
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
            SolidFilter.SetLayerMask(1 << BloodDebtConstants.LayerTerrainSolid);

            PlayerFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            PlayerFilter.SetLayerMask((1 << BloodDebtConstants.LayerPlayer) | (1 << BloodDebtConstants.LayerPlayerDodge));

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

        protected virtual void InitializeFromConfig()
        {
            if (config == null) return;
            CurrentHp = config.maxHp;
            IsAlive = true;
            if (Capsule != null)
            {
                Capsule.size = config.colliderSize;
                Capsule.offset = config.colliderOffset;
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
            if (FacingDir == clean) return;
            FacingDir = clean;
            Vector3 sc = transform.localScale;
            sc.x = Mathf.Abs(sc.x) * clean;
            transform.localScale = sc;
        }

        protected virtual void Update()
        {
            if (HitFlashTimerSec > 0f)
            {
                HitFlashTimerSec = Mathf.Max(0f, HitFlashTimerSec - Time.deltaTime);
                Sr.color = HitFlashTimerSec > 0f ? _flashTint : _baseTint;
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

        protected abstract void TickAI(float dtWorld, float worldScale);

        protected float IntegrateVerticalVelocity(float dtWorld)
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

        protected bool HasLineOfSightToPlayer()
        {
            if (TargetPlayer == null) return false;
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, 1.0f);
            Vector2 dest = (Vector2)TargetPlayer.position + new Vector2(0f, 1.0f);
            Vector2 delta = dest - origin;
            float dist = delta.magnitude;
            if (dist < 0.05f) return true;
            RaycastHit2D hit = Physics2D.Raycast(origin, delta / dist, dist, 1 << BloodDebtConstants.LayerTerrainSolid);
            return hit.collider == null;
        }

        protected void TriggerFlash(Color color, float durationSec = 0.08f)
        {
            _flashTint = color;
            HitFlashTimerSec = durationSec;
            Sr.color = color;
        }

        public virtual DamageReport ReceiveDamage(in DamageRequest request)
        {
            if (!IsAlive)
            {
                return new DamageReport { Outcome = DamageOutcome.IgnoredInvulnerable };
            }

            float dmg = Mathf.Max(0f, request.Amount);
            CurrentHp -= dmg;
            HitstopTimerSec = Mathf.Max(HitstopTimerSec, request.HitstopSec);
            TriggerFlash(Color.white, 0.08f);

            if (CurrentHp <= 0f)
            {
                Die();
                return new DamageReport
                {
                    Outcome = DamageOutcome.Killed,
                    AppliedDamage = dmg,
                    TargetIsElite = config != null && config.isElite,
                    TargetIsHighArmor = config != null && config.isHighArmor,
                    BloodDebtReward = config != null ? config.bloodDebtReward : 1,
                    GoldReward = config != null ? config.goldReward : 8
                };
            }

            OnNonLethalHit(request);

            return new DamageReport
            {
                Outcome = DamageOutcome.Hit,
                AppliedDamage = dmg,
                TargetIsElite = config != null && config.isElite,
                TargetIsHighArmor = config != null && config.isHighArmor
            };
        }

        protected virtual void OnNonLethalHit(in DamageRequest request)
        {
            if (config != null && config.hasSuperArmor)
            {
                return;
            }

            float dir = Mathf.Abs(request.HitDirection.x) > 0.01f ? Mathf.Sign(request.HitDirection.x) : -FacingDir;
            KnockbackVelX = dir * request.KnockbackSpeed;
            HitstunTimerSec = 0.22f;
            if (AnimDriver.HasAction("hit"))
            {
                AnimDriver.PlayOneShot("hit", 0.22f, forceRestart: true);
            }
        }

        protected virtual void Die()
        {
            IsAlive = false;
            Capsule.enabled = false;
            Rb.linearVelocity = Vector2.zero;
            DeathCleanupTimerSec = 0.65f;
            if (AnimDriver.HasAction("death"))
            {
                AnimDriver.PlayOneShot("death", 0.60f, forceRestart: true);
            }
        }
    }
}
