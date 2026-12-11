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
        [SerializeField] private float idleDurationSec = 3.8f;
        [SerializeField] private float telegraphDurationSec = 1.25f;
        [SerializeField] private float activeDurationSec = 0.95f;
        [SerializeField] private float tickIntervalSec = 0.55f;
        [SerializeField] private float playerDamage = 10f;
        [SerializeField] private float enemyDamage = 28f;

        private SpriteRenderer _sr;
        private Light2D _flameLight;
        private GameObject _telegraphRoot;
        private SpriteRenderer _telegraphColSr;
        private SpriteRenderer _telegraphRingSr;
        private SpriteRenderer _telegraphDiamondSr;
        private GameObject _flameRoot;
        private SpriteRenderer _flameOuterSr;
        private SpriteRenderer _flameCoreSr;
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
            if (_flameLight == null)
            {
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

            if (_telegraphRoot == null)
            {
                Transform oldTel = transform.Find("BrazierTelegraphZone");
                _telegraphRoot = oldTel != null ? oldTel.gameObject : new GameObject("BrazierTelegraphZone");
                _telegraphRoot.transform.SetParent(transform, false);
                _telegraphRoot.transform.localPosition = Vector3.zero;
                _telegraphColSr = HazardDamageUtility.CreateVisualQuad(
                    _telegraphRoot.transform, "TelegraphColumn",
                    new Vector3(0f, 1.55f, 0f), new Vector3(1.75f, 2.85f, 1f),
                    new Color(1.0f, 0.35f, 0.14f, 0.28f), sortingOrder: 15);
                _telegraphRingSr = HazardDamageUtility.CreateVisualQuad(
                    _telegraphRoot.transform, "TelegraphGroundRing",
                    new Vector3(0f, 0.16f, 0f), new Vector3(1.85f, 0.28f, 1f),
                    new Color(1.0f, 0.48f, 0.16f, 0.72f), sortingOrder: 16);
                _telegraphDiamondSr = HazardDamageUtility.CreateVisualQuad(
                    _telegraphRoot.transform, "TelegraphDiamond",
                    new Vector3(0f, 2.65f, 0f), new Vector3(0.28f, 0.28f, 1f),
                    new Color(1.0f, 0.75f, 0.22f, 0.92f), sortingOrder: 17, rotationZ: 45f);
                _telegraphRoot.SetActive(false);
            }

            if (_flameRoot == null)
            {
                Transform oldFlame = transform.Find("BrazierFlamePillar");
                _flameRoot = oldFlame != null ? oldFlame.gameObject : new GameObject("BrazierFlamePillar");
                _flameRoot.transform.SetParent(transform, false);
                _flameRoot.transform.localPosition = Vector3.zero;
                _flameOuterSr = HazardDamageUtility.CreateVisualQuad(
                    _flameRoot.transform, "FlameOuter",
                    new Vector3(0f, 1.65f, 0f), new Vector3(1.65f, 2.95f, 1f),
                    new Color(1.0f, 0.38f, 0.10f, 0.76f), sortingOrder: 16);
                _flameCoreSr = HazardDamageUtility.CreateVisualQuad(
                    _flameRoot.transform, "FlameCore",
                    new Vector3(0f, 1.45f, 0f), new Vector3(0.85f, 2.35f, 1f),
                    new Color(1.0f, 0.88f, 0.42f, 0.92f), sortingOrder: 17);
                _flameRoot.SetActive(false);
            }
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

            if (_telegraphRoot != null)
            {
                bool showTel = _phase == BrazierPhase.Telegraph;
                if (_telegraphRoot.activeSelf != showTel) _telegraphRoot.SetActive(showTel);
                if (showTel)
                {
                    float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * 20f);
                    if (_telegraphColSr != null) _telegraphColSr.color = new Color(1.0f, 0.35f, 0.14f, 0.16f + 0.24f * blink);
                    if (_telegraphRingSr != null) _telegraphRingSr.color = new Color(1.0f, 0.50f, 0.16f, 0.55f + 0.35f * blink);
                    if (_telegraphDiamondSr != null)
                    {
                        _telegraphDiamondSr.transform.localPosition = new Vector3(0f, 2.65f + 0.12f * blink, 0f);
                    }
                }
            }

            if (_flameRoot != null)
            {
                bool showFlame = _phase == BrazierPhase.Active;
                if (_flameRoot.activeSelf != showFlame) _flameRoot.SetActive(showFlame);
                if (showFlame)
                {
                    float flicker = 0.5f + 0.5f * Mathf.Sin(Time.time * 32f);
                    if (_flameOuterSr != null)
                    {
                        _flameOuterSr.transform.localScale = new Vector3(1.55f + 0.20f * flicker, 2.80f + 0.30f * flicker, 1f);
                    }
                    if (_flameCoreSr != null)
                    {
                        _flameCoreSr.transform.localScale = new Vector3(0.75f + 0.18f * (1f - flicker), 2.25f + 0.25f * flicker, 1f);
                    }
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
