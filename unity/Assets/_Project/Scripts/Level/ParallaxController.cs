using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// 21:9 horizontal repeating parallax driver for Parallax_Far (0.10) and Parallax_Mid (0.35).
    /// Runs in LateUpdate after Cinemachine positions the camera.
    /// </summary>
    public class ParallaxController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform[] farPanels;
        [SerializeField] private Transform[] midPanels;
        [SerializeField] private float farParallaxFactor = 0.10f;
        [SerializeField] private float midParallaxFactor = 0.35f;
        [SerializeField] private float farBaseY = 2.0f;
        [SerializeField] private float midBaseY = 2.2f;
        [SerializeField] private float yFollowFactor = 0.25f;

        private float _panelWidth = 21.0f;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            SpriteRenderer sr = null;
            if (farPanels != null && farPanels.Length > 0 && farPanels[0] != null)
            {
                sr = farPanels[0].GetComponent<SpriteRenderer>();
            }
            if (sr != null && sr.sprite != null)
            {
                _panelWidth = sr.sprite.bounds.size.x;
            }
        }

        public void ConfigurePanels(Camera cam, Transform[] far, Transform[] mid)
        {
            targetCamera = cam;
            farPanels = far;
            midPanels = mid;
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
            UpdateLayerStrip(farPanels, camPos, farParallaxFactor, farBaseY);
            UpdateLayerStrip(midPanels, camPos, midParallaxFactor, midBaseY);
        }

        private void UpdateLayerStrip(Transform[] panels, Vector3 camPos, float factor, float baseY)
        {
            if (panels == null || panels.Length == 0 || _panelWidth <= 0.1f)
            {
                return;
            }

            float scrollShift = camPos.x * (1f - factor);
            float centerX = Mathf.Round((camPos.x - scrollShift) / _panelWidth) * _panelWidth + scrollShift;
            float y = baseY + (camPos.y - 6.0f) * yFollowFactor;

            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                int offsetSlot = i - (panels.Length / 2);
                panels[i].position = new Vector3(centerX + offsetSlot * _panelWidth, y, 0f);
            }
        }
    }
}
