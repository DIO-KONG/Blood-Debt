using BloodDebt.Core;
using BloodDebt.Gameplay.Enemies;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Lightweight zero-GC overhead HP, Blood Shield, and Attack Telegraph indicator attached to enemies.
    /// Hidden while enemy is at full health without shield/telegraph to preserve ambient dark silhouettes.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyWorldStatusBar : MonoBehaviour
    {
        private EnemyBase _enemy;
        private Transform _rootTf;
        private SpriteRenderer _bgSr;
        private SpriteRenderer _hpSr;
        private SpriteRenderer _shieldSr;
        private SpriteRenderer _telegraphSr;

        private float _barWidth = 0.98f;
        private float _barHeight = 0.12f;
        private float _barLocalY = 2.25f;

        private static Sprite s_whitePixelSprite;

        public bool IsBarVisible => _rootTf != null && _rootTf.gameObject.activeSelf;
        public bool IsTelegraphGlintVisible => _telegraphSr != null && _telegraphSr.enabled;

        private void Awake()
        {
            _enemy = GetComponent<EnemyBase>();
            CapsuleCollider2D col = GetComponent<CapsuleCollider2D>();
            if (col != null)
            {
                _barLocalY = col.offset.y + col.size.y * 0.5f + 0.34f;
            }
            if (_enemy != null && _enemy.IsElite)
            {
                _barWidth = 1.38f;
                _barHeight = 0.14f;
            }
            BuildBarHierarchy();
        }

        private void BuildBarHierarchy()
        {
            Transform existing = transform.Find("_OverheadStatusBar");
            GameObject rootGo = existing != null ? existing.gameObject : new GameObject("_OverheadStatusBar");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = new Vector3(0f, _barLocalY, 0f);
            _rootTf = rootGo.transform;

            Sprite px = GetWhitePixelSprite();
            _bgSr = CreateBarQuad(_rootTf, "Bg", Vector3.zero, new Vector3(_barWidth + 0.08f, _barHeight + 0.06f, 1f),
                new Color(0.06f, 0.05f, 0.08f, 0.88f), 60, px);
            _hpSr = CreateBarQuad(_rootTf, "HpFill", new Vector3(-_barWidth * 0.5f, 0f, 0f), new Vector3(_barWidth, _barHeight, 1f),
                new Color(0.86f, 0.15f, 0.22f, 0.96f), 61, px);
            _shieldSr = CreateBarQuad(_rootTf, "ShieldFill", new Vector3(-_barWidth * 0.5f, _barHeight + 0.04f, 0f), new Vector3(_barWidth, _barHeight * 0.65f, 1f),
                new Color(1.0f, 0.42f, 0.68f, 0.95f), 62, px);

            _telegraphSr = CreateBarQuad(_rootTf, "TelegraphGlint", new Vector3(0f, _barHeight * 2.1f + 0.14f, 0f),
                new Vector3(0.22f, 0.22f, 1f), new Color(1.0f, 0.26f, 0.18f, 1f), 63, px);
            _telegraphSr.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _telegraphSr.enabled = false;

            _rootTf.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_enemy == null || _rootTf == null)
            {
                return;
            }

            if (!_enemy.IsAlive)
            {
                if (_rootTf.gameObject.activeSelf)
                {
                    _rootTf.gameObject.SetActive(false);
                }
                return;
            }

            float maxHp = Mathf.Max(1f, _enemy.MaxHp);
            float hpFrac = Mathf.Clamp01(_enemy.Hp / maxHp);
            float shieldFrac = Mathf.Clamp01(_enemy.CurrentBloodShield / maxHp);
            bool telegraphing = _enemy.IsTelegraphingAttack;
            bool injured = hpFrac < 0.995f || shieldFrac > 0.005f;

            bool shouldShow = injured || telegraphing;
            if (_rootTf.gameObject.activeSelf != shouldShow)
            {
                _rootTf.gameObject.SetActive(shouldShow);
            }
            if (!shouldShow)
            {
                return;
            }

            // Counter-flip so overhead bars always fill left-to-right regardless of enemy FacingDir
            float parentSignX = Mathf.Sign(transform.lossyScale.x);
            if (Mathf.Approximately(parentSignX, 0f)) parentSignX = 1f;
            float invScaleX = Mathf.Abs(transform.localScale.x) > 0.01f ? (1f / transform.localScale.x) : 1f;
            _rootTf.localScale = new Vector3(invScaleX * parentSignX * Mathf.Abs(parentSignX), 1f, 1f);
            // Keep world X positive even when parent.localScale.x is negative
            Vector3 sc = _rootTf.localScale;
            sc.x = transform.localScale.x < 0f ? -Mathf.Abs(invScaleX) : Mathf.Abs(invScaleX);
            _rootTf.localScale = sc;

            if (_hpSr != null)
            {
                float fillW = Mathf.Max(0.001f, _barWidth * hpFrac);
                _hpSr.transform.localPosition = new Vector3((-_barWidth + fillW) * 0.5f, 0f, 0f);
                _hpSr.transform.localScale = new Vector3(fillW, _barHeight, 1f);
            }

            if (_shieldSr != null)
            {
                bool hasShield = shieldFrac > 0.005f;
                _shieldSr.enabled = hasShield;
                if (hasShield)
                {
                    float sW = Mathf.Max(0.001f, _barWidth * shieldFrac);
                    _shieldSr.transform.localPosition = new Vector3((-_barWidth + sW) * 0.5f, _barHeight + 0.05f, 0f);
                    _shieldSr.transform.localScale = new Vector3(sW, _barHeight * 0.65f, 1f);
                }
            }

            if (_telegraphSr != null)
            {
                _telegraphSr.enabled = telegraphing;
                if (telegraphing)
                {
                    float pulse = 0.78f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 18f));
                    _telegraphSr.transform.localScale = new Vector3(0.20f * pulse, 0.20f * pulse, 1f);
                    _telegraphSr.color = Color.Lerp(
                        new Color(1.0f, 0.20f, 0.16f, 1f),
                        new Color(1.0f, 0.86f, 0.32f, 1f),
                        0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 24f));
                }
            }
        }

        private static SpriteRenderer CreateBarQuad(
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localScale,
            Color color,
            int sortingOrder,
            Sprite sprite)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Fg_Weather_VFX";
            sr.sortingOrder = sortingOrder;
            sr.color = color;
            return sr;
        }

        private static Sprite GetWhitePixelSprite()
        {
            if (s_whitePixelSprite != null) return s_whitePixelSprite;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "BloodDebt_BarWhitePx"
            };
            Color[] px = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(px);
            tex.Apply(false, true);
            s_whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            s_whitePixelSprite.name = "BloodDebt_BarWhitePxSprite";
            return s_whitePixelSprite;
        }
    }
}
