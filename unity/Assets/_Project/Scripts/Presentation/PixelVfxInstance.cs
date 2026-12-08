using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Pooled animated pixel VFX sprite player returning itself cleanly to PoolManager upon completion.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PixelVfxInstance : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Sprite[] _frames;
        private float _fps = 24f;
        private float _elapsedSec;
        private float _durationSec;
        private bool _useWorldTimeScale;
        private Vector2 _driftVelocity;
        private Color _startColor = Color.white;
        private Color _endColor = Color.white;
        private PoolManager _pool;
        private PixelVfxInstance _prefabKey;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        public void Play(
            Sprite[] frames,
            Vector3 worldPos,
            Vector3 localScale,
            float rotationDeg,
            float fps,
            Color startColor,
            Color endColor,
            Vector2 driftVelocity,
            bool useWorldTimeScale,
            int sortingOrder,
            PoolManager pool,
            PixelVfxInstance prefabKey)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            _frames = frames;
            _fps = Mathf.Max(8f, fps);
            _elapsedSec = 0f;
            _useWorldTimeScale = useWorldTimeScale;
            _driftVelocity = driftVelocity;
            _startColor = startColor;
            _endColor = endColor;
            _pool = pool;
            _prefabKey = prefabKey;

            int frameCount = frames != null && frames.Length > 0 ? frames.Length : 1;
            _durationSec = frameCount / _fps;

            transform.position = worldPos;
            transform.rotation = Quaternion.Euler(0f, 0f, rotationDeg);
            transform.localScale = localScale;

            if (_sr != null)
            {
                _sr.sortingLayerName = "Fg_Weather_VFX";
                _sr.sortingOrder = sortingOrder;
                _sr.color = startColor;
                if (frames != null && frames.Length > 0 && frames[0] != null)
                {
                    _sr.sprite = frames[0];
                }
            }
        }

        private void Update()
        {
            float dt = _useWorldTimeScale ? LocalTimeScaleService.WorldDeltaTime : Time.deltaTime;
            _elapsedSec += dt;

            if (_driftVelocity.sqrMagnitude > 0.0001f)
            {
                transform.position += new Vector3(_driftVelocity.x * dt, _driftVelocity.y * dt, 0f);
            }

            float t = _durationSec > 0.001f ? Mathf.Clamp01(_elapsedSec / _durationSec) : 1f;
            if (_sr != null)
            {
                _sr.color = Color.Lerp(_startColor, _endColor, t);
                if (_frames != null && _frames.Length > 0)
                {
                    int idx = Mathf.Clamp(Mathf.FloorToInt(_elapsedSec * _fps), 0, _frames.Length - 1);
                    if (_frames[idx] != null)
                    {
                        _sr.sprite = _frames[idx];
                    }
                }
            }

            if (_elapsedSec >= _durationSec)
            {
                if (_pool != null && _prefabKey != null)
                {
                    _pool.Despawn(this, _prefabKey);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
