using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// Interactive blackpowder barrel barricade hazard:
    /// detonates on melee hit, flintlock shot, or Viego dash, dealing heavy AOE blast damage to enemies.
    /// </summary>
    public class ExplosiveBarrelHazard : MonoBehaviour
    {
        [SerializeField] private float blastRadius = 3.5f;
        [SerializeField] private float blastDamage = 75f;

        private SpriteRenderer _sr;
        private BoxCollider2D _triggerCol;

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
