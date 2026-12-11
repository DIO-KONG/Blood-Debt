using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// Attached to Terrain_Spikes tilemap colliders to inflict hazard damage on contact
    /// without artificial glowing warning markers.
    /// </summary>
    public class SpikeHazardZone : MonoBehaviour
    {
        [SerializeField] private float hazardDamage = 11f;

        private void OnTriggerEnter2D(Collider2D other) => TryDamage(other);

        private void OnTriggerStay2D(Collider2D other) => TryDamage(other);

        private void TryDamage(Collider2D other)
        {
            if (other == null || other.gameObject.layer != BloodDebtConstants.LayerPlayer)
            {
                return;
            }

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive)
            {
                return;
            }

            Vector2 pt = other.bounds.center;
            damageable.ReceiveDamage(new DamageRequest
            {
                Amount = hazardDamage,
                HitPoint = pt,
                HitDirection = Vector2.up,
                Kind = AttackKind.HazardSpike,
                BloodDebtStacks = 0,
                CanBreakFrontShield = false,
                HitstopSec = 0.03f,
                KnockbackSpeed = 4.5f
            });
        }
    }
}
