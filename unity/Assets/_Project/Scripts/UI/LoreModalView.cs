using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BloodDebt.UI
{
    /// <summary>
    /// Gothic Lore Tablet reading modal displayed when inspecting environmental tablets in each Act.
    /// Lives on an always-active UI host so GameEventBus.OnLoreTabletOpened is always received cleanly.
    /// </summary>
    public class LoreModalView : MonoBehaviour
    {
        [SerializeField] private GameObject modalOverlay;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private TextMeshProUGUI stampText;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI closeLabel;

        private bool _isOpen;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public bool IsOpen => _isOpen && modalOverlay != null && modalOverlay.activeSelf;

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(CloseModal);
            }
            if (!_isOpen)
            {
                HideImmediate();
            }
        }

        private void OnDestroy()
        {
            if (_isOpen)
            {
                Time.timeScale = 1.0f;
                GameEventBus.SetGamePaused(false);
            }
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            GameEventBus.OnLoreTabletOpened += HandleLoreOpened;
            GameEventBus.OnThemeStageStarted += HandleStageStarted;
        }

        private void OnDisable()
        {
            GameEventBus.OnLoreTabletOpened -= HandleLoreOpened;
            GameEventBus.OnThemeStageStarted -= HandleStageStarted;
        }

        public void WireReferences(
            GameObject overlay,
            TextMeshProUGUI titleTxt,
            TextMeshProUGUI bodyTxt,
            TextMeshProUGUI stampTxt,
            Button closeBtn,
            TextMeshProUGUI closeLbl)
        {
            modalOverlay = overlay;
            titleText = titleTxt;
            bodyText = bodyTxt;
            stampText = stampTxt;
            closeButton = closeBtn;
            closeLabel = closeLbl;
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(CloseModal);
            }
            HideImmediate();
        }

        public void HideImmediate()
        {
            _isOpen = false;
            if (modalOverlay != null)
            {
                modalOverlay.SetActive(false);
            }
        }

        private void HandleStageStarted(ThemeId themeId, int idx, int total, int seed)
        {
            if (_isOpen)
            {
                CloseModal();
            }
        }

        private void HandleLoreOpened(int tabletIndex, string title, string body)
        {
            _isOpen = true;
            if (modalOverlay != null)
            {
                modalOverlay.SetActive(true);
            }
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (stampText != null) stampText.text = LocalizationService.Get("LORE_MODAL_STAMP");
            if (closeLabel != null) closeLabel.text = LocalizationService.Get("LORE_MODAL_CLOSE");

            Time.timeScale = 0f;
            GameEventBus.SetGamePaused(true);
        }

        public void CloseModal()
        {
            if (!_isOpen && (modalOverlay == null || !modalOverlay.activeSelf))
            {
                return;
            }
            _isOpen = false;
            if (modalOverlay != null)
            {
                modalOverlay.SetActive(false);
            }
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
            GameEventBus.RaiseUiClickTriggered();
        }

        private void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                CloseModal();
            }
        }
    }
}
