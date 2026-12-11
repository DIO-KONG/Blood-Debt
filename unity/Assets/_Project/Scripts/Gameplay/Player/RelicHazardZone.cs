using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Pooled visual & damage zone shared by Lv.3 Overload Shatter (4.0s blood-flame domain),
    /// Lv.3 Piercing Silver (1.5s silver trail), Lv.3 Boiling Bloodwave (2.0s burning trail),
    /// and brief shockwave/shrapnel impact bursts.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class RelicHazardZone : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Vector2 _zoneSize;
        private float _remainingSec;
        private float _totalDurationSec;
        private float _tickDamage;
        private float _tickIntervalSec;
        private float _tickTimerSec;
        private bool _isVisualOnly;
        private Vector3 _startScale;
        private Vector3 _endScale;
        private Color _baseColor;
        private AttackKind _attackKind;
        private DualFormHFSM _owner;
        private PoolManager _pool;
        private RelicHazardZone _prefabKey;

        private ContactFilter2D _enemyFilter;
        private readonly Collider2D[] _hitBuffer = new Collider2D[16];

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null)
            {
                _sr.sprite = null;
                _sr.enabled = false;
            }
            _enemyFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _enemyFilter.SetLayerMask(1 << BloodDebtConstants.LayerEnemy);
        }

        public void ActivateZone(
            Vector2 center,
            Vector2 size,
            float durationSec,
            float tickDamage,
            float tickIntervalSec,
            Color tint,
            AttackKind attackKind,
            DualFormHFSM owner,
            PoolManager pool,
            RelicHazardZone prefabKey)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            transform.position = new Vector3(center.x, center.y, 0f);
            transform.localScale = new Vector3(Mathf.Max(0.25f, size.x), Mathf.Max(0.25f, size.y), 1f);
            _zoneSize = size;
            _totalDurationSec = Mathf.Max(0.05f, durationSec);
            _remainingSec = _totalDurationSec;
            _tickDamage = tickDamage;
            _tickIntervalSec = Mathf.Max(0.15f, tickIntervalSec);
            _tickTimerSec = 0.05f;
            _isVisualOnly = tickDamage <= 0f;
            _startScale = transform.localScale;
            _endScale = _startScale;
            _baseColor = tint;
            _attackKind = attackKind;
            _owner = owner;
            _pool = pool;
            _prefabKey = prefabKey;

            if (_sr != null)
            {
                _sr.sprite = null;
                _sr.enabled = false;
            }
        }

        public void ActivateVisualBurst(
            Vector2 center,
            Vector2 startSize,
            Vector2 endSize,
            float durationSec,
            Color tint,
            PoolManager pool,
            RelicHazardZone prefabKey)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            transform.position = new Vector3(center.x, center.y, 0f);
            _startScale = new Vector3(Mathf.Max(0.2f, startSize.x), Mathf.Max(0.2f, startSize.y), 1f);
            _endScale = new Vector3(Mathf.Max(0.2f, endSize.x), Mathf.Max(0.2f, endSize.y), 1f);
            transform.localScale = _startScale;
            _zoneSize = startSize;
            _totalDurationSec = Mathf.Max(0.05f, durationSec);
            _remainingSec = _totalDurationSec;
            _tickDamage = 0f;
            _tickIntervalSec = 1f;
            _tickTimerSec = 1f;
            _isVisualOnly = true;
            _baseColor = tint;
            _attackKind = AttackKind.RelicBurningZone;
            _owner = null;
            _pool = pool;
            _prefabKey = prefabKey;

            if (_sr != null)
            {
                _sr.sprite = null;
                _sr.enabled = false;
            }
        }

        private void FixedUpdate()
        {
            float dt = LocalTimeScaleService.WorldDeltaTime;
            _remainingSec -= dt;

            if (_isVisualOnly)
            {
                float t = 1f - Mathf.Clamp01(_remainingSec / _totalDurationSec);
                transform.localScale = Vector3.Lerp(_startScale, _endScale, t);
            }
            else
            {
                _tickTimerSec -= dt;
                if (_tickTimerSec <= 0f)
                {
                    _tickTimerSec = _tickIntervalSec;
                    ApplyBurningTick();
                }
            }

            if (_remainingSec <= 0f)
            {
                DespawnSelf();
            }
        }

        private void ApplyBurningTick()
        {
            int count = Physics2D.OverlapBox(transform.position, _zoneSize, 0f, _enemyFilter, _hitBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitBuffer[i];
                if (col == null) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                DamageReport report = target.ReceiveDamage(new DamageRequest
                {
                    Amount = _tickDamage,
                    HitPoint = col.ClosestPoint(transform.position),
                    HitDirection = Vector2.up,
                    Kind = _attackKind,
                    BloodDebtStacks = 0,
                    CanBreakFrontShield = false,
                    HitstopSec = 0f,
                    KnockbackSpeed = 0f
                });

                if (report.Outcome == DamageOutcome.Hit || report.Outcome == DamageOutcome.Killed)
                {
                    if (_owner != null)
                    {
                        _owner.ReportRelicHitOrKill(report, -1f, addBloodDebtStacks: true);
                    }

                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = col.ClosestPoint(transform.position),
                        Direction = Vector2.up,
                        Kind = _attackKind,
                        Outcome = report.Outcome,
                        IsElite = report.TargetIsElite,
                        ShieldBroken = report.ShieldWasBroken,
                        HitstopSec = 0f,
                        ImpulseForce = 0f,
                        AppliedDamage = report.AppliedDamage,
                        BloodDebtReward = report.Outcome == DamageOutcome.Killed ? Mathf.Max(1, report.BloodDebtReward) : 0
                    });
                }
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
