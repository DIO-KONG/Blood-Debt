using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Level
{
    public enum BrazierPhase
    {
        Idle = 0,
        Telegraph = 1,
        Active = 2
    }

    /// <summary>
    /// Theme II Fortress Brazier hazard: cycles periodically through Idle -> Telegraph -> Flame Surge,
    /// scorching both player and nearby enemies above the brazier basin.
    /// </summary>
    public class BrazierFlameHazard : MonoBehaviour
    {
        [SerializeField] private float idleDurationSec = 2.6f;
        [SerializeField] private float telegraphDurationSec = 0.9f;
        [SerializeField] private float activeDurationSec = 1.1f;
        [SerializeField] private float tickIntervalSec = 0.55f;
        [SerializeField] private float playerDamage = 16f;
        [SerializeField] private float enemyDamage = 28f;

        private SpriteRenderer _sr;
        private Light2D _flameLight;
        private BrazierPhase _phase = BrazierPhase.Idle;
        private float _phaseTimerSec;
        private float _damageTickTimerSec;
        private Color _baseColor = Color.white;

        private readonly Collider2D[] _hitBuffer = new Collider2D[16];
        private ContactFilter2D _actorFilter;

        public BrazierPhase CurrentPhase => _phase;
        public int FlameDamageTicksDealt { get; private set; }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _baseColor = _sr.color;
            _actorFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _actorFilter.SetLayerMask((1 << BloodDebtConstants.LayerPlayer) | (1 << BloodDebtConstants.LayerEnemy));
            EnsureFlameLight();
        }

        public void Configure(float initialPhaseOffsetSec)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            _actorFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _actorFilter.SetLayerMask((1 << BloodDebtConstants.LayerPlayer) | (1 << BloodDebtConstants.LayerEnemy));
            EnsureFlameLight();
            _phase = BrazierPhase.Idle;
            _phaseTimerSec = Mathf.Repeat(initialPhaseOffsetSec, Mathf.Max(0.2f, idleDurationSec));
            _damageTickTimerSec = 0f;
            FlameDamageTicksDealt = 0;
            ApplyVisualState();
        }

        public void ForcePhaseForTest(BrazierPhase phase)
        {
            _phase = phase;
            _phaseTimerSec = 0f;
            _damageTickTimerSec = 0f;
            ApplyVisualState();
            if (phase == BrazierPhase.Active)
            {
                DealFlamePulseDamage();
            }
        }

        private void EnsureFlameLight()
        {
            if (_flameLight != null) return;
            Transform existing = transform.Find("BrazierSurgeLight");
            GameObject go = existing != null ? existing.gameObject : new GameObject("BrazierSurgeLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            _flameLight = go.GetComponent<Light2D>();
            if (_flameLight == null) _flameLight = go.AddComponent<Light2D>();
            _flameLight.lightType = Light2D.LightType.Point;
            _flameLight.pointLightInnerRadius = 0.35f;
            _flameLight.pointLightOuterRadius = 3.2f;
            _flameLight.intensity = 1.1f;
            _flameLight.falloffIntensity = 0.44f;
            _flameLight.color = new Color(1.0f, 0.56f, 0.20f, 1f);
        }

        private void FixedUpdate()
        {
            if (GameEventBus.IsGamePaused) return;
            float dt = Time.fixedDeltaTime * LocalTimeScaleService.WorldTimeScale;
            if (dt <= 0f) return;

            _phaseTimerSec += dt;
            switch (_phase)
            {
                case BrazierPhase.Idle:
                    if (_phaseTimerSec >= idleDurationSec)
                    {
                        _phase = BrazierPhase.Telegraph;
                        _phaseTimerSec = 0f;
                    }
                    break;

                case BrazierPhase.Telegraph:
                    if (_phaseTimerSec >= telegraphDurationSec)
                    {
                        _phase = BrazierPhase.Active;
                        _phaseTimerSec = 0f;
                        _damageTickTimerSec = 0f;
                        DealFlamePulseDamage();
                    }
                    break;

                case BrazierPhase.Active:
                    _damageTickTimerSec += dt;
                    if (_damageTickTimerSec >= tickIntervalSec)
                    {
                        _damageTickTimerSec = 0f;
                        DealFlamePulseDamage();
                    }
                    if (_phaseTimerSec >= activeDurationSec)
                    {
                        _phase = BrazierPhase.Idle;
                        _phaseTimerSec = 0f;
                    }
                    break;
            }

            ApplyVisualState();
        }

        private void DealFlamePulseDamage()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 1.65f);
            int hits = Physics2D.OverlapBox(center, new Vector2(1.75f, 3.0f), 0f, _actorFilter, _hitBuffer);
            bool hitAny = false;
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = _hitBuffer[i];
                if (col == null) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                bool isPlayer = col.gameObject.layer == BloodDebtConstants.LayerPlayer;
                DamageReport rep = target.ReceiveDamage(new DamageRequest
                {
                    Amount = isPlayer ? playerDamage : enemyDamage,
                    HitPoint = col.ClosestPoint(center),
                    HitDirection = Vector2.up,
                    Kind = AttackKind.HazardFlame,
                    CanBreakFrontShield = false,
                    HitstopSec = 0.015f,
                    KnockbackSpeed = 3.5f
                });

                if (rep.Outcome == DamageOutcome.Hit || rep.Outcome == DamageOutcome.Killed)
                {
                    FlameDamageTicksDealt++;
                    hitAny = true;
                }
            }

            if (hitAny)
            {
                GameEventBus.RaiseFloatingStatus(center + Vector2.up * 0.5f, LocalizationService.Get("FCT_BURN"), 4);
            }
            CombatFeedbackBus.RaiseCombatHit(new HitContext
            {
                Point = center,
                Direction = Vector2.up,
                Kind = AttackKind.HazardFlame,
                Outcome = DamageOutcome.Hit,
                HitstopSec = 0f,
                ImpulseForce = hitAny ? 0.20f : 0.04f
            });
        }

        private void ApplyVisualState()
        {
            if (_sr != null)
            {
                switch (_phase)
                {
                    case BrazierPhase.Idle:
                        _sr.color = _baseColor;
                        break;
                    case BrazierPhase.Telegraph:
                        float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f);
                        _sr.color = Color.Lerp(new Color(1.2f, 0.72f, 0.35f, 1f), new Color(1.45f, 0.42f, 0.18f, 1f), blink);
                        break;
                    case BrazierPhase.Active:
                        _sr.color = new Color(1.55f, 0.48f, 0.14f, 1f);
                        break;
                }
            }

            if (_flameLight != null)
            {
                switch (_phase)
                {
                    case BrazierPhase.Idle:
                        _flameLight.intensity = 0.95f;
                        _flameLight.pointLightOuterRadius = 3.0f;
                        break;
                    case BrazierPhase.Telegraph:
                        _flameLight.intensity = 1.65f + 0.45f * Mathf.Sin(Time.time * 22f);
                        _flameLight.pointLightOuterRadius = 3.8f;
                        break;
                    case BrazierPhase.Active:
                        _flameLight.intensity = 2.60f;
                        _flameLight.pointLightOuterRadius = 4.6f;
                        break;
                }
            }
        }
    }
}
