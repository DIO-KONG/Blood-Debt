using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Level
{
    /// <summary>
    /// Theme I interactive blackpowder barrel barricade hazard:
    /// detonates on melee hit, flintlock shot, or Viego dash, dealing heavy AOE blast damage to enemies.
    /// </summary>
    public class ExplosiveBarrelHazard : MonoBehaviour
    {
        [SerializeField] private float blastRadius = 3.5f;
        [SerializeField] private float blastDamage = 75f;

        private SpriteRenderer _sr;
        private BoxCollider2D _triggerCol;
        private Light2D _emberGlow;

        public bool IsDetonated { get; private set; }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            EnsureTriggerSetup();
        }

        public void Configure()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            IsDetonated = false;
            if (_sr != null) _sr.enabled = true;
            EnsureTriggerSetup();
            if (_triggerCol != null) _triggerCol.enabled = true;
            if (_emberGlow != null) _emberGlow.enabled = true;
        }

        private void EnsureTriggerSetup()
        {
            gameObject.layer = BloodDebtConstants.LayerInteractable;
            _triggerCol = GetComponent<BoxCollider2D>();
            if (_triggerCol == null)
            {
                _triggerCol = gameObject.AddComponent<BoxCollider2D>();
            }
            _triggerCol.isTrigger = true;
            _triggerCol.size = new Vector2(2.10f, 1.55f);
            _triggerCol.offset = new Vector2(0f, 0.78f);

            if (_emberGlow == null)
            {
                Transform existing = transform.Find("BarrelWarningLight");
                GameObject lGo = existing != null ? existing.gameObject : new GameObject("BarrelWarningLight");
                lGo.transform.SetParent(transform, false);
                lGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                _emberGlow = lGo.GetComponent<Light2D>();
                if (_emberGlow == null) _emberGlow = lGo.AddComponent<Light2D>();
                _emberGlow.lightType = Light2D.LightType.Point;
                _emberGlow.pointLightOuterRadius = 2.4f;
                _emberGlow.pointLightInnerRadius = 0.25f;
                _emberGlow.intensity = 0.65f;
                _emberGlow.falloffIntensity = 0.5f;
                _emberGlow.color = new Color(1.0f, 0.42f, 0.16f, 1f);
            }
        }

        public HazardBurstResult TryDetonate()
        {
            if (IsDetonated)
            {
                return default;
            }

            IsDetonated = true;
            if (_sr != null) _sr.enabled = false;
            if (_triggerCol != null) _triggerCol.enabled = false;
            if (_emberGlow != null) _emberGlow.enabled = false;

            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.85f);
            HazardBurstResult result = HazardDamageUtility.DealRadialEnemyDamage(
                center,
                blastRadius,
                blastDamage,
                AttackKind.HazardExplosion,
                breakFrontShield: true,
                knockbackSpeed: 7.5f,
                impulseForce: 0.62f);

            GameEventBus.RaiseFloatingStatus(center + Vector2.up * 0.6f, LocalizationService.Get("FCT_BOOM"), 4);
            return result;
        }
    }
}
