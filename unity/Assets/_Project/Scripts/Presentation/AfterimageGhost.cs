using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Pooled single-sprite ghost snapshot fading rapidly behind Viego dashes/sprints and Mordecai rolls.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AfterimageGhost : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Color _startColor;
        private Color _endColor;
        private float _elapsedSec;
        private float _durationSec;
        private PoolManager _pool;
        private AfterimageGhost _prefabKey;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        public void Activate(
            Sprite sprite,
            Vector3 worldPos,
            Vector3 localScale,
            Color startColor,
            Color endColor,
            float durationSec,
            PoolManager pool,
            AfterimageGhost prefabKey)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            _startColor = startColor;
            _endColor = endColor;
            _elapsedSec = 0f;
            _durationSec = Mathf.Max(0.05f, durationSec);
            _pool = pool;
            _prefabKey = prefabKey;

            transform.position = worldPos;
            transform.rotation = Quaternion.identity;
            transform.localScale = localScale;

            if (_sr != null)
            {
                _sr.sprite = sprite;
                _sr.color = startColor;
                _sr.sortingLayerName = "Gameplay_Actors";
                _sr.sortingOrder = 1;
            }
        }

        private void Update()
        {
            _elapsedSec += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsedSec / _durationSec);
            if (_sr != null)
            {
                _sr.color = Color.Lerp(_startColor, _endColor, t);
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
