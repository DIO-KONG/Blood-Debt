using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// 21:9 horizontal repeating parallax driver for Parallax_Far (0.10) and Parallax_Mid (0.35),
    /// with vertical window-coverage clamping above floor geometry and gothic dark tinting.
    /// Runs in LateUpdate after Cinemachine positions the camera.
    /// </summary>
    public class ParallaxController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform[] farPanels;
        [SerializeField] private Transform[] midPanels;
        [SerializeField] private float farParallaxFactor = 0.10f;
        [SerializeField] private float midParallaxFactor = 0.35f;
        [SerializeField] private float farBaseY = 3.65f;
        [SerializeField] private float midBaseY = 3.55f;
        [SerializeField] private float farYFollowFactor = 0.58f;
        [SerializeField] private float midYFollowFactor = 0.46f;
        [SerializeField] private float verticalScale = 1.38f;
        [SerializeField] private Color farDarkTint = new Color(0.48f, 0.51f, 0.58f, 1f);
        [SerializeField] private Color midDarkTint = new Color(0.54f, 0.57f, 0.64f, 1f);
        [SerializeField] private Color viegoFarDarkTint = new Color(0.28f, 0.30f, 0.36f, 1f);
        [SerializeField] private Color viegoMidDarkTint = new Color(0.34f, 0.36f, 0.42f, 1f);

        private float _panelWidth = 21.0f;
        private float _farHeight = 9.0f;
        private float _midHeight = 9.0f;
        private float _lightningFlashFactor;
        private float _viegoBlend;

        public float CurrentFarBottomY { get; private set; }
        public float CurrentFarTopY { get; private set; }

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            CacheSpriteMetrics();
            ApplyPanelTints();
        }

        private void CacheSpriteMetrics()
        {
            if (farPanels != null && farPanels.Length > 0 && farPanels[0] != null)
            {
                SpriteRenderer sr = farPanels[0].GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    _panelWidth = sr.sprite.bounds.size.x;
                    _farHeight = sr.sprite.bounds.size.y;
                }
            }
            if (midPanels != null && midPanels.Length > 0 && midPanels[0] != null)
            {
                SpriteRenderer sr = midPanels[0].GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    _midHeight = sr.sprite.bounds.size.y;
                }
            }
        }

        public void ConfigurePanels(Camera cam, Transform[] far, Transform[] mid)
        {
            targetCamera = cam;
            farPanels = far;
            midPanels = mid;
            CacheSpriteMetrics();
            ApplyPanelTints();
        }

        public void ApplyThemeSprites(Sprite farSprite, Sprite midSprite)
        {
            if (farPanels != null && farSprite != null)
            {
                for (int i = 0; i < farPanels.Length; i++)
                {
                    if (farPanels[i] == null) continue;
                    SpriteRenderer sr = farPanels[i].GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        sr.sprite = farSprite;
                    }
                }
                _panelWidth = farSprite.bounds.size.x;
                _farHeight = farSprite.bounds.size.y;
            }

            if (midPanels != null && midSprite != null)
            {
                for (int i = 0; i < midPanels.Length; i++)
                {
                    if (midPanels[i] == null) continue;
                    SpriteRenderer sr = midPanels[i].GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        sr.sprite = midSprite;
                    }
                }
                _midHeight = midSprite.bounds.size.y;
            }

            ApplyPanelTints();
        }

        public void SetLightningFlashFactor(float factor01)
        {
            float clamped = Mathf.Clamp01(factor01);
            if (Mathf.Approximately(clamped, _lightningFlashFactor)) return;
            _lightningFlashFactor = clamped;
            ApplyPanelTints();
        }

        public void SetViegoFormBlend(float blend01)
        {
            float clamped = Mathf.Clamp01(blend01);
            if (Mathf.Abs(clamped - _viegoBlend) <= 0.002f) return;
            _viegoBlend = clamped;
            ApplyPanelTints();
        }

        private void ApplyPanelTints()
        {
            Color flashTarget = new Color(0.78f, 0.85f, 0.96f, 1f);
            Color baseFar = Color.Lerp(farDarkTint, viegoFarDarkTint, _viegoBlend);
            Color baseMid = Color.Lerp(midDarkTint, viegoMidDarkTint, _viegoBlend);
            Color farCol = Color.Lerp(baseFar, flashTarget, _lightningFlashFactor * 0.72f);
            Color midCol = Color.Lerp(baseMid, flashTarget, _lightningFlashFactor * 0.55f);

            ApplyTintToStrip(farPanels, farCol);
            ApplyTintToStrip(midPanels, midCol);
        }

        private static void ApplyTintToStrip(Transform[] panels, Color col)
        {
            if (panels == null) return;
            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                SpriteRenderer sr = panels[i].GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = col;
                }
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            Vector3 camPos = targetCamera.transform.position;
            float farY = UpdateLayerStrip(farPanels, camPos, farParallaxFactor, farYFollowFactor, farBaseY, _farHeight);
            UpdateLayerStrip(midPanels, camPos, midParallaxFactor, midYFollowFactor, midBaseY, _midHeight);
            CurrentFarBottomY = farY;
            CurrentFarTopY = farY + (_farHeight * Mathf.Max(1f, verticalScale));
        }

        private float UpdateLayerStrip(Transform[] panels, Vector3 camPos, float xFactor, float yFollow, float baseY, float spriteHeight)
        {
            if (panels == null || panels.Length == 0 || _panelWidth <= 0.1f)
            {
                return baseY;
            }

            float vScale = Mathf.Max(1f, verticalScale);
            float panelHeight = Mathf.Max(4f, spriteHeight) * vScale;
            float orthoHalfH = targetCamera != null && targetCamera.orthographic ? targetCamera.orthographicSize : 4.22f;

            float scrollShift = camPos.x * (1f - xFactor);
            float centerX = Mathf.Round((camPos.x - scrollShift) / _panelWidth) * _panelWidth + scrollShift;

            // Floor geometry masks y < 4.0, so the bottom of parallax can sit near 3.60..3.65 to reach higher above 2nd/3rd floors
            float rawY = baseY + Mathf.Max(0f, camPos.y - 5.35f) * yFollow;
            float requiredBottom = Mathf.Max(3.60f, camPos.y - orthoHalfH - 0.30f);
            float requiredTop = camPos.y + orthoHalfH + 0.30f;
            float minYForTopCoverage = requiredTop - panelHeight;
            float y = minYForTopCoverage <= requiredBottom
                ? Mathf.Clamp(rawY, minYForTopCoverage, requiredBottom)
                : minYForTopCoverage;

            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                int offsetSlot = i - (panels.Length / 2);
                panels[i].localScale = new Vector3(1f, vScale, 1f);
                panels[i].position = new Vector3(centerX + offsetSlot * _panelWidth, y, 0f);
            }

            return y;
        }
    }
}
