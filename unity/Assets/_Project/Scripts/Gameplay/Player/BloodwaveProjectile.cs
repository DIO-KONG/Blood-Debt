using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Pooled Boiling Bloodwave crescent projectile fired by Viego claws when HP is below the relic threshold.
    /// Lv.1: 7.5u range, 65% claw dmg, Hit Stanch on elites.
    /// Lv.2: 10.0u range, 85% claw dmg, breaks front shields.
    /// Lv.3: wave kills extend Kill Grace to 0.90s and leave a 2.0s burning blood trail.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class BloodwaveProjectile : MonoBehaviour
    {
        [SerializeField] private Sprite[] animationFrames;

        private readonly Collider2D[] _hitBuffer = new Collider2D[12];
        private readonly Collider2D[] _wallBuffer = new Collider2D[4];
        private readonly HashSet<EntityId> _hitTargets = new HashSet<EntityId>(12);

        private ContactFilter2D _enemyFilter;
        private ContactFilter2D _solidFilter;
        private SpriteRenderer _sr;
        private float _animElapsedSec;

        private int _dirX = 1;
        private int _relicLevel = 1;
        private float _speed = 18.0f;
        private float _damage;
        private float _maxRange = 7.5f;
        private float _traveledDist;
        private float _trailStepAccum;
        private Vector2 _waveBoxSize;
        private DualFormHFSM _owner;
        private PoolManager _pool;
        private BloodwaveProjectile _prefabKey;
        private RelicHazardZone _trailZonePrefab;
        private float _trailDurationSec;
        private float _trailTickDamage;
        private float _lv3KillGraceSec;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _enemyFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _enemyFilter.SetLayerMask(1 << BloodDebtConstants.LayerEnemy);

            _solidFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _solidFilter.SetLayerMask(1 << BloodDebtConstants.LayerTerrainSolid);
        }

        public void SetAnimationFrames(Sprite[] frames)
        {
            animationFrames = frames;
        }

        public void Launch(
            Vector2 origin,
            int dirX,
            int relicLevel,
            float damage,
            float maxRange,
            float killGraceOverrideSec,
            float trailDurationSec,
            float trailTickDamage,
            DualFormHFSM owner,
            PoolManager pool,
            BloodwaveProjectile prefabKey,
            RelicHazardZone trailZonePrefab)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            _hitTargets.Clear();

            _dirX = dirX >= 0 ? 1 : -1;
            _relicLevel = relicLevel;
            _damage = damage;
            _maxRange = Mathf.Max(2f, maxRange);
            _lv3KillGraceSec = killGraceOverrideSec;
            _trailDurationSec = trailDurationSec;
            _trailTickDamage = trailTickDamage;
            _owner = owner;
            _pool = pool;
            _prefabKey = prefabKey;
            _trailZonePrefab = trailZonePrefab;
            _traveledDist = 0f;
            _trailStepAccum = 0f;
            _animElapsedSec = 0f;

            bool hasFrames = animationFrames != null && animationFrames.Length > 0;
            float waveHeight = relicLevel >= 2 ? 2.45f : 2.0f;
            _waveBoxSize = new Vector2(0.95f, waveHeight);

            transform.position = new Vector3(origin.x, origin.y, 0f);
            if (hasFrames)
            {
                float spriteScale = relicLevel >= 2 ? 1.40f : 1.12f;
                transform.localScale = new Vector3(_dirX * spriteScale, spriteScale, 1f);
                if (_sr != null && animationFrames[0] != null)
                {
                    _sr.sprite = animationFrames[0];
                }
            }
            else
            {
                transform.localScale = new Vector3(_dirX * (relicLevel >= 2 ? 1.1f : 0.85f), waveHeight, 1f);
            }

            if (_sr != null)
            {
                if (hasFrames)
                {
                    _sr.enabled = true;
                    _sr.color = Color.white;
                    if (animationFrames[0] != null)
                    {
                        _sr.sprite = animationFrames[0];
                    }
                }
                else
                {
                    _sr.sprite = null;
                    _sr.enabled = false;
                }
            }
        }

        private void Update()
        {
            if (_sr == null || animationFrames == null || animationFrames.Length == 0)
            {
                return;
            }
            _animElapsedSec += Time.deltaTime;
            int idx = Mathf.FloorToInt(_animElapsedSec * 24f) % animationFrames.Length;
            if (animationFrames[idx] != null && _sr.sprite != animationFrames[idx])
            {
                _sr.sprite = animationFrames[idx];
            }
        }

        private void FixedUpdate()
        {
            float step = _speed * Time.fixedDeltaTime;
            Vector2 pos = transform.position;
            Vector2 nextPos = pos + new Vector2(_dirX * step, 0f);

            // Check wall impact ahead
            int solidHits = Physics2D.OverlapBox(nextPos, new Vector2(0.35f, 1.1f), 0f, _solidFilter, _wallBuffer);
            if (solidHits > 0)
            {
                DespawnSelf();
                return;
            }

            transform.position = new Vector3(nextPos.x, nextPos.y, 0f);
            _traveledDist += step;
            _trailStepAccum += step;

            // Lv.3 leaves 2.0s burning blood ground trail segments along path
            if (_relicLevel >= 3 && _trailDurationSec > 0f && _trailZonePrefab != null && _trailStepAccum >= 1.75f)
            {
                _trailStepAccum = 0f;
                Vector2 groundCenter = new Vector2(nextPos.x, nextPos.y - 0.55f);
                RelicHazardZone zone = _pool != null
                    ? _pool.Spawn(_trailZonePrefab, groundCenter, Quaternion.identity)
                    : Instantiate(_trailZonePrefab, groundCenter, Quaternion.identity);
                if (zone != null)
                {
                    zone.ActivateZone(
                        groundCenter,
                        new Vector2(2.0f, 0.95f),
                        _trailDurationSec,
                        _trailTickDamage > 0f ? _trailTickDamage : 10f,
                        0.45f,
                        new Color(0.88f, 0.12f, 0.20f, 0.55f),
                        AttackKind.RelicBurningZone,
                        _owner,
                        _pool,
                        _trailZonePrefab);
                }
            }

            // Damage sweep along wave hitbox
            int enemyCount = Physics2D.OverlapBox(nextPos, _waveBoxSize, 0f, _enemyFilter, _hitBuffer);
            for (int i = 0; i < enemyCount; i++)
            {
                Collider2D col = _hitBuffer[i];
                if (col == null) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                EntityId key = ((Component)target).GetEntityId();
                if (!_hitTargets.Add(key)) continue;

                Vector2 hitPt = col.ClosestPoint(nextPos);
                DamageReport report = target.ReceiveDamage(new DamageRequest
                {
                    Amount = _damage,
                    HitPoint = hitPt,
                    HitDirection = new Vector2(_dirX, 0f),
                    Kind = AttackKind.RelicBoilingBloodwave,
                    BloodDebtStacks = 0,
                    CanBreakFrontShield = _relicLevel >= 2,
                    HitstopSec = 0.025f,
                    KnockbackSpeed = 4.5f
                });

                if (report.Outcome == DamageOutcome.Hit || report.Outcome == DamageOutcome.Killed)
                {
                    if (_owner != null)
                    {
                        float killGraceOverride = (_relicLevel >= 3 && report.Outcome == DamageOutcome.Killed)
                            ? _lv3KillGraceSec
                            : -1f;
                        _owner.ReportRelicHitOrKill(report, killGraceOverride, addBloodDebtStacks: true);
                    }

                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = hitPt,
                        Direction = new Vector2(_dirX, 0f),
                        Kind = AttackKind.RelicBoilingBloodwave,
                        Outcome = report.Outcome,
                        IsElite = report.TargetIsElite,
                        ShieldBroken = report.ShieldWasBroken,
                        HitstopSec = 0.02f,
                        ImpulseForce = 0.24f,
                        AppliedDamage = report.AppliedDamage,
                        BloodDebtReward = report.Outcome == DamageOutcome.Killed ? Mathf.Max(1, report.BloodDebtReward) : 0
                    });
                }
            }

            if (_traveledDist >= _maxRange)
            {
                DespawnSelf();
            }
        }

        private void DespawnSelf()
        {
            if (_pool != null && _prefabKey != null)
            {
                _pool.Despawn(this, _prefabKey);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
