using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// Fast flintlock projectile fired by InquisitorAI. Slows cleanly to 0.25x during Breach Time Dilation.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class EnemyProjectile : MonoBehaviour, IPoolable
    {
        private Rigidbody2D _rb;
        private Vector2 _direction;
        private float _speed;
        private float _damage;
        private float _lifeRemaining;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.gravityScale = 0f;
            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.18f;
            gameObject.layer = BloodDebtConstants.LayerEnemyHitbox;
        }

        public void Launch(Vector2 direction, float speed, float damage, float lifetime = 3.0f)
        {
            _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.left;
            _speed = speed;
            _damage = damage;
            _lifeRemaining = lifetime;
        }

        public void OnSpawned()
        {
            _lifeRemaining = 3.0f;
        }

        public void OnDespawned()
        {
            _speed = 0f;
        }

        private void Update()
        {
            float worldDt = LocalTimeScaleService.Instance != null ? LocalTimeScaleService.Instance.WorldDeltaTime : Time.deltaTime;
            transform.position += (Vector3)(_direction * (_speed * worldDt));
            _lifeRemaining -= worldDt;
            if (_lifeRemaining <= 0f)
            {
                DespawnSelf();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;
            int layer = other.gameObject.layer;

            if (layer == BloodDebtConstants.LayerTerrainSolid)
            {
                DespawnSelf();
                return;
            }

            if (layer == BloodDebtConstants.LayerPlayer)
            {
                var target = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.ApplyDamage(new DamageInfo
                    {
                        Amount = _damage,
                        HitPoint = transform.position,
                        HitDirection = _direction,
                        Knockback = new Vector2(Mathf.Sign(_direction.x) * 4.0f, 1.5f),
                        Kind = AttackKind.EnemyProjectile,
                        BreaksShield = false,
                        IsPlayerSource = false
                    });
                }
                DespawnSelf();
            }
        }

        private void DespawnSelf()
        {
            if (PoolManager.Instance != null)
            {
                PoolManager.Instance.Despawn(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
