using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// Seamless 3-tile infinite parallax scroller for Far (0.10x) and Mid (0.35x) 21:9 backdrop layers.
    /// Runs in LateUpdate after camera movement to avoid pixel jitter.
    /// </summary>
    public sealed class ParallaxController : MonoBehaviour
    {
        [System.Serializable]
        private class ParallaxLayerRig
        {
            public Sprite sprite;
            public Material unlitMaterial;
            public string sortingLayerName;
            public float parallaxFactor;
            public float anchorY = 1.5f;

            [HideInInspector] public float spriteWidth;
            [HideInInspector] public Transform[] panels;
        }

        [SerializeField] private ParallaxLayerRig farLayer = new ParallaxLayerRig
        {
            sortingLayerName = "Parallax_Far",
            parallaxFactor = 0.10f,
            anchorY = 1.5f
        };

        [SerializeField] private ParallaxLayerRig midLayer = new ParallaxLayerRig
        {
            sortingLayerName = "Parallax_Mid",
            parallaxFactor = 0.35f,
            anchorY = 1.5f
        };

        private Camera _cam;

        private void Awake()
        {
            BuildLayerPanels(farLayer, "Far");
            BuildLayerPanels(midLayer, "Mid");
        }

        public void SetSprites(Sprite farSprite, Sprite midSprite, Material unlitMat)
        {
            farLayer.sprite = farSprite;
            farLayer.unlitMaterial = unlitMat;
            midLayer.sprite = midSprite;
            midLayer.unlitMaterial = unlitMat;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(transform.GetChild(i).gameObject);
            }
            BuildLayerPanels(farLayer, "Far");
            BuildLayerPanels(midLayer, "Mid");
        }

        private void BuildLayerPanels(ParallaxLayerRig layer, string label)
        {
            if (layer.sprite == null) return;
            layer.spriteWidth = layer.sprite.bounds.size.x;
            layer.panels = new Transform[3];

            for (int i = 0; i < 3; i++)
            {
                string childName = $"Parallax_{label}_{i}";
                Transform existing = transform.Find(childName);
                GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
                go.transform.SetParent(transform, false);
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr == null) sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = layer.sprite;
                if (layer.unlitMaterial != null) sr.sharedMaterial = layer.unlitMaterial;
                sr.sortingLayerName = layer.sortingLayerName;
                sr.sortingOrder = 0;
                layer.panels[i] = go.transform;
            }
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            float camX = _cam.transform.position.x;
            UpdateLayer(farLayer, camX);
            UpdateLayer(midLayer, camX);
        }

        private static void UpdateLayer(ParallaxLayerRig layer, float camX)
        {
            if (layer.panels == null || layer.spriteWidth <= 0.1f) return;

            float w = layer.spriteWidth;
            float scrollOffset = camX * (1f - layer.parallaxFactor);
            float centerSlot = Mathf.Round((camX - scrollOffset) / w);

            for (int i = 0; i < 3; i++)
            {
                if (layer.panels[i] == null) continue;
                float slotIdx = centerSlot + (i - 1);
                float worldX = scrollOffset + slotIdx * w;
                layer.panels[i].position = new Vector3(worldX, layer.anchorY, 0f);
            }
        }
    }
}
