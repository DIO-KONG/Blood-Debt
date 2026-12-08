using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// Base enemy controller supporting IDamageable, LocalTimeScaleService scaling, front shields,
    /// white hit flash, hitstop, ledge/wall checks, and clean death cleanup.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable, ITimeScalable
    {
        [SerializeField] protected EnemyConfigSO config;
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected Animator animator;

        protected Rigidbody2D _rb;
        protected BoxCollider2D _box;
        protected Transform _playerTarget;

        private readonly Dictionary<string, float> _clipLengths = new Dictionary<string, float>(16);
        private readonly RaycastHit2D[] _probeHits = new RaycastHit2D[4];
        private readonly List<Collider2D> _playerOverlapHits = new List<Collider2D>(4);

        protected ContactFilter2D _groundFilter;
        protected ContactFilter2D _solidFilter;
        protected ContactFilter2D _playerFilter;

        protected float _currentHealth;
        protected int _facingDir = -1;
        protected Vector3 _spawnPosition;
        protected float _worldTimeScale = 1f;
        protected float _hitstopTimer;
        protected float _hurtStaggerTimer;
        protected float _flashTimer;
        protected Color _baseTint = Color.white;
        protected bool _isDead;
        protected float _deathTimer;
        protected string _activeClip = string.Empty;

        public EnemyConfigSO Config => config;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => config != null ? config.maxHealth : 40f;
        public bool IsAlive => !_isDead && _currentHealth > 0f;
        public bool IsElite => config != null && config.isElite;
        public bool IsHeavyArmor => config != null && config.isHeavyArmor;
        public bool HasActiveShield { get; protected set; }
        public int FacingDir => _facingDir;

        protected virtual void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _box = GetComponent<BoxCollider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer != null) _baseTint = spriteRenderer.color;

            gameObject.layer = BloodDebtConstants.LayerEnemy;
            ConfigurePhysics();
            ConfigureFilters();
            CacheClips();
            InitializeStats();
        }

        protected virtual void OnEnable()
        {
            LocalTimeScaleService.Instance?.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (LocalTimeScaleService.Instance != null)
            {
                LocalTimeScaleService.Instance.Unregister(this);
            }
        }

        public void SetConfig(EnemyConfigSO cfg, SpriteRenderer sr = null, Animator anim = null, Color? tint = null)
        {
            config = cfg;
            if (sr != null) spriteRenderer = sr;
            if (anim != null) animator = anim;
            if (tint.HasValue && spriteRenderer != null)
            {
                _baseTint = tint.Value;
                spriteRenderer.color = _baseTint;
            }
            ConfigurePhysics();
            CacheClips();
            InitializeStats();
        }

        protected void ConfigurePhysics()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_box == null) _box = GetComponent<BoxCollider2D>();

            if (_rb != null)
            {
                _rb.bodyType = RigidbodyType2D.Dynamic;
                _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                _rb.freezeRotation = true;
                _rb.gravityScale = 4.0f;
            }
            if (_box != null && config != null)
            {
                _box.size = config.colliderSize;
                _box.offset = config.colliderOffset;
            }
        }

        private void ConfigureFilters()
        {
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = (1 << BloodDebtConstants.LayerTerrainSolid) | (1 << BloodDebtConstants.LayerTerrainOneWay),
                useTriggers = false
            };
            _solidFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << BloodDebtConstants.LayerTerrainSolid,
                useTriggers = false
            };
            _playerFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << BloodDebtConstants.LayerPlayer,
                useTriggers = false
            };
        }

        private void CacheClips()
        {
            _clipLengths.Clear();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (AnimationClip c in animator.runtimeAnimatorController.animationClips)
            {
                if (c != null && !_clipLengths.ContainsKey(c.name))
                {
                    _clipLengths[c.name] = c.length;
                }
            }
        }

        public virtual void InitializeStats()
        {
            _spawnPosition = transform.position;
            _currentHealth = MaxHealth;
            HasActiveShield = config != null && config.hasFrontShield;
            _isDead = false;
            _hitstopTimer = 0f;
            _hurtStaggerTimer = 0f;
            _flashTimer = 0f;
            _deathTimer = 0f;
            if (_box != null) _box.enabled = true;
            if (_rb != null)
            {
                _rb.simulated = true;
                _rb.linearVelocity = Vector2.zero;
            }
            if (spriteRenderer != null) spriteRenderer.color = _baseTint;
            SetFacing(-1);
        }

        public void OnLocalTimeScaleChanged(float worldScale)
        {
            _worldTimeScale = worldScale;
        }

        protected virtual void Update()
        {
            float rawDt = Time.deltaTime;
            float scaledDt = rawDt * _worldTimeScale;

            if (_flashTimer > 0f)
            {
                _flashTimer -= rawDt;
                if (_flashTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.color = _baseTint;
                }
            }

            if (_hitstopTimer > 0f)
            {
                _hitstopTimer -= rawDt;
                if (animator != null) animator.speed = 0f;
                return;
            }

            if (_isDead)
            {
                _deathTimer += scaledDt;
                if (animator != null) animator.speed = _worldTimeScale * 1.3f;
                if (_deathTimer >= 1.1f)
                {
                    Destroy(gameObject);
                }
                return;
            }

            if (_hurtStaggerTimer > 0f)
            {
                _hurtStaggerTimer = Mathf.Max(0f, _hurtStaggerTimer - scaledDt);
                if (animator != null) animator.speed = _worldTimeScale;
                return;
            }

            if (_playerTarget == null)
            {
                var player = FindAnyObjectByType<DualFormHFSM>();
                if (player != null) _playerTarget = player.transform;
            }

            TickAI(scaledDt);
        }

        protected abstract void TickAI(float scaledDt);
        protected abstract string HitClipName { get; }
        protected abstract string DeathClipName { get; }

        public virtual DamageResult ApplyDamage(in DamageInfo info)
        {
            if (!IsAlive) return default;

            bool shieldBrokenThisHit = false;
            if (HasActiveShield && IsHitFromFront(info.HitDirection))
            {
                if (!info.BreaksShield)
                {
                    TriggerFlash(new Color(1f, 0.90f, 0.55f, 1f), 0.06f);
                    return new DamageResult
                    {
                        WasHit = true,
                        WasBlocked = true,
                        Killed = false,
                        TargetIsElite = IsElite,
                        TargetIsHeavyArmor = IsHeavyArmor,
                        ActualDamage = 0f,
                        BloodDebtReward = 0
                    };
                }

                HasActiveShield = false;
                shieldBrokenThisHit = true;
            }

            float prev = _currentHealth;
            _currentHealth = Mathf.Max(0f, _currentHealth - Mathf.Max(0f, info.Amount));
            float dealt = prev - _currentHealth;

            TriggerFlash(shieldBrokenThisHit ? new Color(1f, 0.55f, 0.35f, 1f) : new Color(2.2f, 2.2f, 2.2f, 1f), 0.08f);
            _hitstopTimer = Mathf.Max(_hitstopTimer, 0.04f);

            float kbResist = config != null ? Mathf.Clamp01(config.knockbackResistance) : 0f;
            Vector2 kb = info.Knockback * (1f - kbResist);
            if (_rb != null && kb.sqrMagnitude > 0.01f)
            {
                _rb.linearVelocity = new Vector2(kb.x, Mathf.Max(_rb.linearVelocity.y, kb.y));
            }

            if (_currentHealth <= 0f)
            {
                Die();
                return new DamageResult
                {
                    WasHit = true,
                    WasBlocked = false,
                    Killed = true,
                    TargetIsElite = IsElite,
                    TargetIsHeavyArmor = IsHeavyArmor,
                    ActualDamage = dealt,
                    BloodDebtReward = config != null ? config.bloodDebtReward : 1
                };
            }

            if (!IsElite || shieldBrokenThisHit)
            {
                _hurtStaggerTimer = shieldBrokenThisHit ? 0.35f : 0.16f;
                if (!string.IsNullOrEmpty(HitClipName))
                {
                    PlayClipScaled(HitClipName, _hurtStaggerTimer, _worldTimeScale);
                }
            }

            return new DamageResult
            {
                WasHit = true,
                WasBlocked = false,
                Killed = false,
                TargetIsElite = IsElite,
                TargetIsHeavyArmor = IsHeavyArmor,
                ActualDamage = dealt,
                BloodDebtReward = 0
            };
        }

        protected virtual void Die()
        {
            if (_isDead) return;
            _isDead = true;
            _deathTimer = 0f;
            if (_box != null) _box.enabled = false;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.gravityScale = 0f;
                _rb.simulated = false;
            }
            if (!string.IsNullOrEmpty(DeathClipName))
            {
                PlayClipScaled(DeathClipName, 1.0f, _worldTimeScale);
            }
        }

        private bool IsHitFromFront(Vector2 incomingHitDirection)
        {
            if (incomingHitDirection.sqrMagnitude < 0.0001f) return true;
            return Vector2.Dot(incomingHitDirection.normalized, Vector2.right * _facingDir) < -0.1f;
        }

        protected void SetFacing(int dir)
        {
            if (dir == 0) return;
            _facingDir = dir > 0 ? 1 : -1;
            float s = config != null ? config.visualScale : 1f;
            transform.localScale = new Vector3(_facingDir * s, s, 1f);
        }

        protected void MoveHorizontal(float speed)
        {
            if (_rb == null || _isDead) return;
            _rb.linearVelocity = new Vector2(speed * _worldTimeScale, _rb.linearVelocity.y);
        }

        protected bool HasGroundAhead(int dir)
        {
            if (_box == null) return true;
            Bounds b = _box.bounds;
            Vector2 origin = new Vector2(b.center.x + dir * (b.extents.x + 0.35f), b.min.y + 0.15f);
            int hits = Physics2D.Raycast(origin, Vector2.down, _groundFilter, _probeHits, 0.85f);
            return hits > 0;
        }

        protected bool HasWallAhead(int dir)
        {
            if (_box == null) return false;
            Bounds b = _box.bounds;
            Vector2 origin = new Vector2(b.center.x, b.min.y + 0.45f);
            int hits = Physics2D.Raycast(origin, Vector2.right * dir, _solidFilter, _probeHits, b.extents.x + 0.35f);
            return hits > 0;
        }

        protected bool DamagePlayerInBox(Vector2 center, Vector2 size, float damage, AttackKind kind, Vector2 knockback)
        {
            int count = Physics2D.OverlapBox(center, size, 0f, _playerFilter, _playerOverlapHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _playerOverlapHits[i];
                if (col == null) continue;
                var dmgTarget = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
                if (dmgTarget == null || !dmgTarget.IsAlive) continue;

                dmgTarget.ApplyDamage(new DamageInfo
                {
                    Amount = damage,
                    HitPoint = col.bounds.center,
                    HitDirection = Vector2.right * _facingDir,
                    Knockback = knockback,
                    Kind = kind,
                    BreaksShield = false,
                    IsPlayerSource = false,
                    FromViego = false,
                    Instigator = gameObject
                });
                return true;
            }
            return false;
        }

        protected void PlayClipScaled(string clipName, float desiredDuration, float scaleMultiplier = 1f)
        {
            if (animator == null || string.IsNullOrEmpty(clipName)) return;

            float clipLen = _clipLengths.TryGetValue(clipName, out float len) ? len : 0.8f;
            float baseSpd = desiredDuration > 0.01f ? Mathf.Clamp(clipLen / desiredDuration, 0.3f, 8f) : 1f;
            animator.speed = baseSpd * scaleMultiplier;

            if (_activeClip != clipName)
            {
                _activeClip = clipName;
                animator.Play(clipName, 0, 0f);
            }
        }

        protected void ForcePlayClipScaled(string clipName, float desiredDuration, float scaleMultiplier = 1f)
        {
            _activeClip = string.Empty;
            PlayClipScaled(clipName, desiredDuration, scaleMultiplier);
        }

        protected void TriggerFlash(Color c, float duration)
        {
            if (spriteRenderer == null) return;
            spriteRenderer.color = c;
            _flashTimer = duration;
        }
    }
}
