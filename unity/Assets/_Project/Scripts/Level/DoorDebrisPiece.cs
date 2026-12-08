using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// Individual wooden door debris shard obeying LocalTimeScaleService (0.25x Breach Time Dilation).
    /// Scales velocity and gravity as k and k^2 so parabolic trajectories match world time identically.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class DoorDebrisPiece : MonoBehaviour, ITimeScalable, IPoolable
    {
        [SerializeField] private float baseGravityScale = 3.2f;
        [SerializeField] private float lifetimeWorldSeconds = 2.8f;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private float _appliedScale = 1f;
        private float _lifeRemaining;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            gameObject.layer = BloodDebtConstants.LayerDebris;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void OnEnable()
        {
            LocalTimeScaleService.Instance?.Register(this);
        }

        private void OnDisable()
        {
            if (LocalTimeScaleService.Instance != null)
            {
                LocalTimeScaleService.Instance.Unregister(this);
            }
        }

        public void OnSpawned()
        {
            _appliedScale = 1f;
            _lifeRemaining = lifetimeWorldSeconds;
            if (_rb != null)
            {
                _rb.gravityScale = baseGravityScale;
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }
        }

        public void OnDespawned()
        {
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }
        }

        public void Launch(Sprite shardSprite, Vector2 initialVelocity, float angularVelocityDeg)
        {
            if (_sr != null && shardSprite != null)
            {
                _sr.sprite = shardSprite;
            }

            float scale = LocalTimeScaleService.Instance != null ? LocalTimeScaleService.Instance.WorldTimeScale : 1f;
            _appliedScale = scale;
            if (_rb != null)
            {
                _rb.gravityScale = baseGravityScale * scale * scale;
                _rb.linearVelocity = initialVelocity * scale;
                _rb.angularVelocity = angularVelocityDeg * scale;
            }
        }

        public void OnLocalTimeScaleChanged(float newScale)
        {
            float clamped = Mathf.Clamp(newScale, 0.05f, 1f);
            if (_rb != null && _appliedScale > 0.001f && !Mathf.Approximately(_appliedScale, clamped))
            {
                float ratio = clamped / _appliedScale;
                _rb.linearVelocity *= ratio;
                _rb.angularVelocity *= ratio;
                _rb.gravityScale = baseGravityScale * clamped * clamped;
            }
            _appliedScale = clamped;
        }

        private void Update()
        {
            _lifeRemaining -= Time.deltaTime * _appliedScale;
            if (_lifeRemaining <= 0f)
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
}
