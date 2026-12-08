using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// Pooled wooden door splinter driven by LocalTimeScaleService (0.25x during door breach dilation).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class DoorDebrisShard : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private Vector2 _unscaledVel;
        private float _unscaledAngVel;
        private float _lastAppliedScale = 1f;
        private float _worldAgeSec;
        private float _maxLifetimeSec = 2.4f;
        private PoolManager _ownerPool;
        private DoorDebrisShard _prefabKey;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            gameObject.layer = BloodDebtConstants.LayerDebris;
            _rb.gravityScale = 0f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public void Launch(Sprite sprite, Vector2 unscaledVel, float unscaledAngVel, PoolManager ownerPool, DoorDebrisShard prefabKey, float lifetimeSec = 2.4f)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();

            _sr.sprite = sprite;
            _ownerPool = ownerPool;
            _prefabKey = prefabKey;
            _unscaledVel = unscaledVel;
            _unscaledAngVel = unscaledAngVel;
            _lastAppliedScale = Mathf.Max(0.05f, LocalTimeScaleService.WorldTimeScale);
            _worldAgeSec = 0f;
            _maxLifetimeSec = lifetimeSec;

            _rb.linearVelocity = _unscaledVel * _lastAppliedScale;
            _rb.angularVelocity = _unscaledAngVel * _lastAppliedScale;
        }

        private void FixedUpdate()
        {
            float scale = Mathf.Max(0.05f, LocalTimeScaleService.WorldTimeScale);

            // Reconstruct post-collision unscaled velocity from Box2D if an impact occurred on solid terrain.
            if (_lastAppliedScale > 0.01f)
            {
                _unscaledVel = _rb.linearVelocity / _lastAppliedScale;
            }

            float dtWorld = Time.fixedDeltaTime * scale;
            _unscaledVel.y -= 26.0f * dtWorld;
            _unscaledVel.x *= Mathf.Max(0f, 1f - 0.6f * dtWorld);

            _rb.linearVelocity = _unscaledVel * scale;
            _rb.angularVelocity = _unscaledAngVel * scale;
            _lastAppliedScale = scale;

            _worldAgeSec += dtWorld;
            if (_worldAgeSec >= _maxLifetimeSec)
            {
                if (_ownerPool != null && _prefabKey != null)
                {
                    _ownerPool.Despawn(this, _prefabKey);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
