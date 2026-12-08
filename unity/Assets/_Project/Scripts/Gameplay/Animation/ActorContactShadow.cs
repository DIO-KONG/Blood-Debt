using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Animation
{
    /// <summary>
    /// Drops a crisp grounded Contact Shadow directly onto the nearest solid or one-way floor underneath an actor,
    /// scaling inversely with airborne height without casting extra dynamic 2D lights.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class ActorContactShadow : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer shadowRenderer;
        [SerializeField] private float rayOriginOffsetY = 0.25f;
        [SerializeField] private float maxGroundDistance = 4.5f;
        [SerializeField] private Vector2 baseScale = new Vector2(0.95f, 0.85f);
        [SerializeField] private float maxAlpha = 0.58f;

        private IDamageable _ownerDamageable;
        private int _groundLayerMask;
        private Transform _shadowTransform;

        private void Awake()
        {
            _groundLayerMask = (1 << BloodDebtConstants.LayerTerrainSolid) | (1 << BloodDebtConstants.LayerTerrainOneWay);
            _ownerDamageable = GetComponentInParent<IDamageable>();
            if (shadowRenderer != null)
            {
                _shadowTransform = shadowRenderer.transform;
            }
        }

        public void Configure(SpriteRenderer sr, Vector2 scale, float originOffsetY = 0.25f)
        {
            shadowRenderer = sr;
            baseScale = scale;
            rayOriginOffsetY = originOffsetY;
            if (sr != null)
            {
                _shadowTransform = sr.transform;
            }
        }

        private void LateUpdate()
        {
            if (shadowRenderer == null || _shadowTransform == null)
            {
                return;
            }

            if (_ownerDamageable != null && !_ownerDamageable.IsAlive)
            {
                shadowRenderer.enabled = false;
                return;
            }

            Vector2 origin = (Vector2)transform.position + new Vector2(0f, rayOriginOffsetY);
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, maxGroundDistance, _groundLayerMask);
            if (hit.collider == null)
            {
                shadowRenderer.enabled = false;
                return;
            }

            float heightAboveGround = Mathf.Max(0f, hit.distance - rayOriginOffsetY);
            float t = 1f - Mathf.Clamp01(heightAboveGround / 3.8f);
            if (t <= 0.04f)
            {
                shadowRenderer.enabled = false;
                return;
            }

            shadowRenderer.enabled = true;
            _shadowTransform.position = new Vector3(transform.position.x, hit.point.y + 0.02f, 0f);
            _shadowTransform.rotation = Quaternion.identity;

            float parentSignX = transform.lossyScale.x < 0f ? -1f : 1f;
            float scaleFactor = Mathf.Lerp(0.45f, 1.0f, t);
            _shadowTransform.localScale = new Vector3(parentSignX * baseScale.x * scaleFactor, baseScale.y * scaleFactor, 1f);

            Color col = shadowRenderer.color;
            col.r = 1f;
            col.g = 1f;
            col.b = 1f;
            col.a = maxAlpha * t;
            shadowRenderer.color = col;
        }
    }
}
