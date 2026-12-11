using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Level
{
    /// <summary>
    /// Environmental Lore Tablet placed at the start of each Act.
    /// Readable via [E] in both Mordecai and Viego forms; unlocks persistent Codex records in MetaSaveService.
    /// </summary>
    public class LoreTabletInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private int tabletIndex;
        [SerializeField] private string titleKey;
        [SerializeField] private string bodyKey;

        private SpriteRenderer _sr;
        private Light2D _glintLight;
        private BoxCollider2D _box;

        public InteractableKind Kind => InteractableKind.LoreTablet;
        public int TabletIndex => tabletIndex;
        public bool HasBeenReadInRun { get; private set; }

        public void Configure(int index, string titleLocKey, string bodyLocKey, Sprite steleSprite, Material litMat)
        {
            tabletIndex = Mathf.Clamp(index, 0, 2);
            titleKey = titleLocKey;
            bodyKey = bodyLocKey;
            HasBeenReadInRun = false;

            gameObject.layer = BloodDebtConstants.LayerInteractable;
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = steleSprite != null ? steleSprite : CreateFallbackSteleSprite();
            if (litMat != null) _sr.sharedMaterial = litMat;
            _sr.sortingLayerName = "Bg_Props_And_AO";
            _sr.sortingOrder = 1;
            _sr.color = MetaSaveService.IsLoreTabletDiscovered(tabletIndex)
                ? new Color(0.75f, 0.70f, 0.58f, 1f)
                : new Color(1.0f, 0.88f, 0.58f, 1f);
            transform.localScale = steleSprite != null ? new Vector3(0.46f, 0.46f, 1f) : Vector3.one;

            _box = GetComponent<BoxCollider2D>();
            if (_box == null) _box = gameObject.AddComponent<BoxCollider2D>();
            _box.isTrigger = true;
            _box.size = new Vector2(2.6f, 2.6f);
            _box.offset = new Vector2(0f, 1.0f);

            Transform lightTf = transform.Find("LoreTabletGlint");
            GameObject lightGo = lightTf != null ? lightTf.gameObject : new GameObject("LoreTabletGlint");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            _glintLight = lightGo.GetComponent<Light2D>();
            if (_glintLight == null) _glintLight = lightGo.AddComponent<Light2D>();
            _glintLight.lightType = Light2D.LightType.Point;
            _glintLight.pointLightInnerRadius = 0.35f;
            _glintLight.pointLightOuterRadius = 3.6f;
            _glintLight.intensity = 1.25f;
            _glintLight.falloffIntensity = 0.45f;
            _glintLight.color = new Color(0.95f, 0.78f, 0.36f, 1f);
        }

        public bool CanInteract(PlayerForm form)
        {
            return true;
        }

        public string GetPromptText(PlayerForm form)
        {
            return LocalizationService.Get("PROMPT_LORE_READ");
        }

        public void Interact(IPlayerInteractionContext player)
        {
            HasBeenReadInRun = true;
            MetaSaveService.MarkLoreTabletDiscovered(tabletIndex);
            if (_sr != null)
            {
                _sr.color = new Color(0.75f, 0.70f, 0.58f, 1f);
            }
            if (_glintLight != null)
            {
                _glintLight.intensity = 0.65f;
            }
            string title = LocalizationService.Get(titleKey);
            string body = LocalizationService.Get(bodyKey);
            GameEventBus.RaiseUiClickTriggered();
            GameEventBus.RaiseLoreTabletOpened(tabletIndex, title, body);
        }

        private static Sprite CreateFallbackSteleSprite()
        {
            var tex = new Texture2D(32, 48, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color stone = new Color(0.28f, 0.26f, 0.25f, 1f);
            Color rune = new Color(0.92f, 0.74f, 0.34f, 1f);
            Color border = new Color(0.14f, 0.12f, 0.12f, 1f);
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    bool inside = x >= 4 && x <= 27 && y < 42 - (Mathf.Abs(x - 15) / 4);
                    if (!inside)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (x <= 5 || x >= 26 || y <= 1)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else if (y >= 16 && y <= 30 && (x == 15 || x == 16 || (y == 24 && x >= 10 && x <= 21)))
                    {
                        tex.SetPixel(x, y, rune);
                    }
                    else
                    {
                        tex.SetPixel(x, y, stone);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 48), new Vector2(0.5f, 0f), 32f);
        }
    }
}
