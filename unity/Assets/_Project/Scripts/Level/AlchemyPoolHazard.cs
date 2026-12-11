using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Level
{
    /// <summary>
    /// Theme III Alchemical Crypt corrosive vat hazard:
    /// damages grounded targets stepping through the spilled basin,
    /// and can be shattered once by player attacks to splash 35 Acid damage across nearby enemies.
    /// </summary>
    public class AlchemyPoolHazard : MonoBehaviour
    {
        [SerializeField] private float playerTickDamage = 6f;
        [SerializeField] private float enemyTickDamage = 14f;
        [SerializeField] private float tickCooldownSec = 0.90f;
        [SerializeField] private float splashRadius = 2.9f;
        [SerializeField] private float splashDamage = 40f;

        private BoxCollider2D _poolTrigger;
        private Light2D _acidGlow;
        private SpriteRenderer _sr;
        private SpriteRenderer _puddleOuterSr;
        private SpriteRenderer _puddleInnerSr;
        private SpriteRenderer _vialGlintSr;
        private readonly Dictionary<EntityId, float> _lastTickByEntity = new Dictionary<EntityId, float>(8);
        private float _elapsedWorldTime;

        public bool IsVialSplashed { get; private set; }
        public int AcidTicksDealt { get; private set; }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            EnsureTriggerAndGlow();
        }

        public void Configure()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            IsVialSplashed = false;
            AcidTicksDealt = 0;
            _elapsedWorldTime = 0f;
            _lastTickByEntity.Clear();
            if (_sr != null) _sr.color = Color.white;
            EnsureTriggerAndGlow();
            if (_poolTrigger != null) _poolTrigger.enabled = true;
            if (_vialGlintSr != null)
            {
                _vialGlintSr.enabled = true;
            }
            if (_acidGlow != null)
            {
                _acidGlow.enabled = true;
                _acidGlow.intensity = 1.15f;
            }
        }

        private void EnsureTriggerAndGlow()
        {
            gameObject.layer = BloodDebtConstants.LayerInteractable;
            _poolTrigger = GetComponent<BoxCollider2D>();
            if (_poolTrigger == null)
            {
                _poolTrigger = gameObject.AddComponent<BoxCollider2D>();
            }
            _poolTrigger.isTrigger = true;
            _poolTrigger.size = new Vector2(2.15f, 1.50f);
            _poolTrigger.offset = new Vector2(0f, 0.75f);

            if (_acidGlow == null)
            {
                Transform existing = transform.Find("AlchemyAcidGlow");
                GameObject go = existing != null ? existing.gameObject : new GameObject("AlchemyAcidGlow");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                _acidGlow = go.GetComponent<Light2D>();
                if (_acidGlow == null) _acidGlow = go.AddComponent<Light2D>();
                _acidGlow.lightType = Light2D.LightType.Point;
                _acidGlow.pointLightInnerRadius = 0.35f;
                _acidGlow.pointLightOuterRadius = 3.1f;
                _acidGlow.intensity = 1.15f;
                _acidGlow.falloffIntensity = 0.45f;
                _acidGlow.color = new Color(0.32f, 0.94f, 0.56f, 1f);
            }

            if (_puddleOuterSr == null)
            {
                Transform existing = transform.Find("AcidPuddleVisual");
                GameObject puddleGo = existing != null ? existing.gameObject : new GameObject("AcidPuddleVisual");
                puddleGo.transform.SetParent(transform, false);
                puddleGo.transform.localPosition = Vector3.zero;
                _puddleOuterSr = HazardDamageUtility.CreateVisualQuad(
                    puddleGo.transform, "OuterSpill",
                    new Vector3(0f, 0.14f, 0f), new Vector3(2.15f, 0.34f, 1f),
                    new Color(0.22f, 0.88f, 0.46f, 0.62f), sortingOrder: 14);
                _puddleInnerSr = HazardDamageUtility.CreateVisualQuad(
                    puddleGo.transform, "InnerCore",
                    new Vector3(0f, 0.16f, 0f), new Vector3(1.65f, 0.18f, 1f),
                    new Color(0.56f, 1.0f, 0.68f, 0.78f), sortingOrder: 15);
            }

            if (_vialGlintSr == null)
            {
                _vialGlintSr = HazardDamageUtility.CreateVisualQuad(
                    transform, "AlchemyVialGlint",
                    new Vector3(0f, 1.35f, 0f), new Vector3(0.26f, 0.26f, 1f),
                    new Color(0.65f, 1.0f, 0.72f, 0.85f), sortingOrder: 16, rotationZ: 45f);
            }
        }

        private void Update()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.8f);
            if (_puddleInnerSr != null)
            {
                _puddleInnerSr.color = new Color(0.56f, 1.0f, 0.68f, 0.52f + 0.34f * pulse);
                _puddleInnerSr.transform.localScale = new Vector3(1.55f + 0.22f * pulse, 0.16f + 0.04f * pulse, 1f);
            }
            if (_vialGlintSr != null && _vialGlintSr.enabled)
            {
                float glint = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.0f);
                _vialGlintSr.color = new Color(0.68f, 1.0f, 0.74f, 0.45f + 0.48f * glint);
            }
        }

        private void FixedUpdate()
        {
            if (!GameEventBus.IsGamePaused)
            {
                _elapsedWorldTime += Time.fixedDeltaTime * LocalTimeScaleService.WorldTimeScale;
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryApplyCorrosiveTick(other);

        private void OnTriggerStay2D(Collider2D other) => TryApplyCorrosiveTick(other);

        private void TryApplyCorrosiveTick(Collider2D other)
        {
            if (other == null || GameEventBus.IsGamePaused) return;
            // Only scorch grounded/low-altitude actors whose feet touch the floor acid spill
            if (other.bounds.min.y > transform.position.y + 0.45f) return;
            int layer = other.gameObject.layer;
            if (layer != BloodDebtConstants.LayerPlayer && layer != BloodDebtConstants.LayerEnemy)
            {
                return;
            }

            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) return;

            EntityId id = ((Component)target).GetEntityId();
            if (_lastTickByEntity.TryGetValue(id, out float nextAllowed) && _elapsedWorldTime < nextAllowed)
            {
                return;
            }
            _lastTickByEntity[id] = _elapsedWorldTime + tickCooldownSec;

            bool isPlayer = layer == BloodDebtConstants.LayerPlayer;
            DamageReport rep = target.ReceiveDamage(new DamageRequest
            {
                Amount = isPlayer ? playerTickDamage : enemyTickDamage,
                HitPoint = other.bounds.center,
                HitDirection = Vector2.up,
                Kind = AttackKind.HazardAcid,
                CanBreakFrontShield = false,
                HitstopSec = 0f,
                KnockbackSpeed = isPlayer ? 2.2f : 1.0f
            });

            if (rep.Outcome == DamageOutcome.Hit || rep.Outcome == DamageOutcome.Killed)
            {
                AcidTicksDealt++;
                GameEventBus.RaiseFloatingStatus((Vector2)other.bounds.center + Vector2.up * 0.6f, LocalizationService.Get("FCT_ACID"), 2);
            }
        }

        public HazardBurstResult TrySplashVial()
        {
            if (IsVialSplashed)
            {
                return default;
            }

            IsVialSplashed = true;
            if (_vialGlintSr != null) _vialGlintSr.enabled = false;
            if (_sr != null)
            {
                _sr.color = new Color(0.68f, 0.90f, 0.72f, 0.90f);
            }
            if (_vialGlintSr != null)
            {
                _vialGlintSr.enabled = true;
            }
            if (_acidGlow != null)
            {
                _acidGlow.intensity = 1.65f;
            }

            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.85f);
            HazardBurstResult res = HazardDamageUtility.DealRadialEnemyDamage(
                center,
                splashRadius,
                splashDamage,
                AttackKind.HazardAcid,
                breakFrontShield: false,
                knockbackSpeed: 4.5f,
                impulseForce: 0.35f);

            GameEventBus.RaiseFloatingStatus(center + Vector2.up * 0.7f, LocalizationService.Get("FCT_ACID"), 2);
            return res;
        }
    }
}
