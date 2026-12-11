using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Pooled projectile fired by Inquisitor gunners; obeys LocalTimeScaleService (0.25x during door breach).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class EnemyProjectile : MonoBehaviour
    {
        private Vector2 _direction;
        private float _speed;
        private float _damage;
        private float _ageWorldSec;
        private PoolManager _ownerPool;
        private EnemyProjectile _prefabKey;

        private void Awake()
        {
            gameObject.layer = BloodDebtConstants.LayerEnemyHitbox;
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
        }

        public void Launch(Vector2 pos, Vector2 dir, float speed, float damage, PoolManager pool, EnemyProjectile prefabKey)
        {
            transform.position = pos;
            _direction = dir.normalized;
            _speed = speed;
            _damage = damage;
            _ageWorldSec = 0f;
            _ownerPool = pool;
            _prefabKey = prefabKey;

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void FixedUpdate()
        {
            float dtWorld = LocalTimeScaleService.WorldFixedDeltaTime;
            transform.position += (Vector3)(_direction * (_speed * dtWorld));
            _ageWorldSec += dtWorld;
            if (_ageWorldSec >= 3.0f)
            {
                ReturnToPool();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;

            if (other.gameObject.layer == BloodDebtConstants.LayerTerrainSolid ||
                other.gameObject.layer == BloodDebtConstants.LayerDestructibleDoor)
            {
                ReturnToPool();
                return;
            }

            if (other.gameObject.layer == BloodDebtConstants.LayerPlayer)
            {
                IDamageable target = other.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.ReceiveDamage(new DamageRequest
                    {
                        Amount = _damage,
                        HitPoint = transform.position,
                        HitDirection = _direction,
                        Kind = AttackKind.EnemyProjectile,
                        HitstopSec = 0.04f,
                        KnockbackSpeed = 4.0f
                    });
                }
                ReturnToPool();
            }
        }

        private void ReturnToPool()
        {
            if (_ownerPool != null && _prefabKey != null)
            {
                _ownerPool.Despawn(this, _prefabKey);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
