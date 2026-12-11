using System;
using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BloodDebt.UI
{
    public enum CodexUnlockKind
    {
        AlwaysUnlocked = 0,
        PoolRelic = 1,
        LoreTablet = 2,
        TrueCrown = 3
    }

    [Serializable]
    public struct CodexItemData
    {
        public int categoryIndex; // 0=Characters, 1=Bestiary, 2=Relics, 3=Tablets
        public string titleKey;
        public string subtitleKey;
        public string bodyKey;
        public Sprite artwork;
        public CodexUnlockKind unlockKind;
        public int unlockRefIndex;
    }

    /// <summary>
    /// Bilingual in-game Codex ("血债手札 / Codex") showcasing Characters, Bestiary, Relics,
    /// and discovered Lore Tablets with concept artwork from design/raw_assets/.
    /// </summary>
    public class CodexPresenter : MonoBehaviour
    {
        [SerializeField] private GameObject rootOverlay;
        [SerializeField] private TextMeshProUGUI headerTitleText;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private TextMeshProUGUI[] tabLabels;
        [SerializeField] private Button[] entryButtons;
        [SerializeField] private TextMeshProUGUI[] entryLabels;
        [SerializeField] private Image entryArtworkImage;
        [SerializeField] private TextMeshProUGUI entryTitleText;
        [SerializeField] private TextMeshProUGUI entrySubtitleText;
        [SerializeField] private TextMeshProUGUI entryBodyText;
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI backLabel;
        [SerializeField] private CodexItemData[] catalogItems;
        [SerializeField] private Sprite activeTabSprite;
        [SerializeField] private Sprite inactiveTabSprite;

        private readonly int[] _visibleIndices = new int[6];
        private int _visibleCount;
        private int _activeTab;
        private int _selectedLocalIdx;
        private bool _isOpen;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public event Action OnBackRequested;

        public bool IsOpen => _isOpen && rootOverlay != null && rootOverlay.activeSelf;
        public int ActiveTabIndex => _activeTab;
        public int SelectedEntryIndex => _selectedLocalIdx;

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            BindListeners();
            if (!_isOpen) HideImmediate();
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            LocalizationService.OnLanguageChanged += HandleRefreshEvent;
            MetaSaveService.OnMetaProfileChanged += HandleProfileChanged;
            RefreshView();
        }

        private void OnDisable()
        {
            LocalizationService.OnLanguageChanged -= HandleRefreshEvent;
            MetaSaveService.OnMetaProfileChanged -= HandleProfileChanged;
        }

        public void WireReferences(
            GameObject overlay,
            TextMeshProUGUI headerTxt,
            Button[] tabs,
            TextMeshProUGUI[] tabLbls,
            Button[] entries,
            TextMeshProUGUI[] entryLbls,
            Image artworkImg,
            TextMeshProUGUI titleTxt,
            TextMeshProUGUI subTxt,
            TextMeshProUGUI bodyTxt,
            Button backBtn,
            TextMeshProUGUI backLbl,
            CodexItemData[] items,
            Sprite activeSp,
            Sprite inactiveSp)
        {
            rootOverlay = overlay;
            headerTitleText = headerTxt;
            tabButtons = tabs;
            tabLabels = tabLbls;
            entryButtons = entries;
            entryLabels = entryLbls;
            entryArtworkImage = artworkImg;
            entryTitleText = titleTxt;
            entrySubtitleText = subTxt;
            entryBodyText = bodyTxt;
            backButton = backBtn;
            backLabel = backLbl;
            catalogItems = items;
            activeTabSprite = activeSp;
            inactiveTabSprite = inactiveSp;

            BindListeners();
            HideImmediate();
        }

        private void BindListeners()
        {
            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    if (tabButtons[i] == null) continue;
                    int idx = i;
                    tabButtons[i].onClick.RemoveAllListeners();
                    tabButtons[i].onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); SelectTab(idx); });
                }
            }
            if (entryButtons != null)
            {
                for (int i = 0; i < entryButtons.Length; i++)
                {
                    if (entryButtons[i] == null) continue;
                    int idx = i;
                    entryButtons[i].onClick.RemoveAllListeners();
                    entryButtons[i].onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); SelectEntry(idx); });
                }
            }
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(Close);
            }
        }

        public void Open()
        {
            _isOpen = true;
            _activeTab = 0;
            _selectedLocalIdx = 0;
            if (rootOverlay != null) rootOverlay.SetActive(true);
            RefreshView();
            if (EventSystem.current != null && backButton != null)
            {
                EventSystem.current.SetSelectedGameObject(backButton.gameObject);
            }
        }

        public void Close()
        {
            if (!_isOpen) return;
            GameEventBus.RaiseUiClickTriggered();
            HideImmediate();
            OnBackRequested?.Invoke();
        }

        public void HideImmediate()
        {
            _isOpen = false;
            if (rootOverlay != null) rootOverlay.SetActive(false);
        }

        public void SelectTab(int tabIdx)
        {
            _activeTab = Mathf.Clamp(tabIdx, 0, 3);
            _selectedLocalIdx = 0;
            RefreshView();
        }

        public void SelectEntry(int localIdx)
        {
            if (_visibleCount <= 0) return;
            _selectedLocalIdx = Mathf.Clamp(localIdx, 0, _visibleCount - 1);
            RefreshView();
        }

        private void HandleRefreshEvent(GameLanguage _) => RefreshView();
        private void HandleProfileChanged() => RefreshView();

        private void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) ||
                (gp != null && gp.buttonEast.wasPressedThisFrame))
            {
                Close();
            }
        }

        private bool IsUnlocked(in CodexItemData item)
        {
            switch (item.unlockKind)
            {
                case CodexUnlockKind.PoolRelic:
                    return MetaSaveService.IsRelicUnlockedInPool((RelicId)item.unlockRefIndex);
                case CodexUnlockKind.LoreTablet:
                    return MetaSaveService.IsLoreTabletDiscovered(item.unlockRefIndex);
                case CodexUnlockKind.TrueCrown:
                    return MetaSaveService.TrueEndingUnlocked;
                default:
                    return true;
            }
        }

        private void RefreshView()
        {
            if (headerTitleText != null) headerTitleText.text = LocalizationService.Get("CODEX_TITLE");
            if (backLabel != null) backLabel.text = LocalizationService.Get("SET_BACK");

            string[] tabKeys = { "CODEX_TAB_CHAR", "CODEX_TAB_BESTIARY", "CODEX_TAB_RELICS", "CODEX_TAB_LORE" };
            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null && i < tabKeys.Length)
                    {
                        tabLabels[i].text = LocalizationService.Get(tabKeys[i]);
                    }
                    if (tabButtons[i] != null)
                    {
                        Image img = tabButtons[i].GetComponent<Image>();
                        if (img != null && activeTabSprite != null && inactiveTabSprite != null)
                        {
                            img.sprite = (i == _activeTab) ? activeTabSprite : inactiveTabSprite;
                        }
                    }
                }
            }

            _visibleCount = 0;
            if (catalogItems != null)
            {
                for (int i = 0; i < catalogItems.Length && _visibleCount < _visibleIndices.Length; i++)
                {
                    if (catalogItems[i].categoryIndex == _activeTab)
                    {
                        _visibleIndices[_visibleCount++] = i;
                    }
                }
            }

            if (_visibleCount == 0) return;
            _selectedLocalIdx = Mathf.Clamp(_selectedLocalIdx, 0, _visibleCount - 1);

            if (entryButtons != null)
            {
                for (int i = 0; i < entryButtons.Length; i++)
                {
                    bool activeSlot = i < _visibleCount;
                    if (entryButtons[i] != null) entryButtons[i].gameObject.SetActive(activeSlot);
                    if (!activeSlot) continue;

                    CodexItemData item = catalogItems[_visibleIndices[i]];
                    bool unlocked = IsUnlocked(in item);
                    if (entryLabels != null && i < entryLabels.Length && entryLabels[i] != null)
                    {
                        entryLabels[i].text = unlocked
                            ? LocalizationService.Get(item.titleKey)
                            : LocalizationService.Get("CODEX_ENTRY_LOCKED");
                    }
                    if (entryButtons[i] != null)
                    {
                        Image img = entryButtons[i].GetComponent<Image>();
                        if (img != null && activeTabSprite != null && inactiveTabSprite != null)
                        {
                            img.sprite = (i == _selectedLocalIdx) ? activeTabSprite : inactiveTabSprite;
                        }
                    }
                }
            }

            CodexItemData selected = catalogItems[_visibleIndices[_selectedLocalIdx]];
            bool selUnlocked = IsUnlocked(in selected);

            if (entryArtworkImage != null)
            {
                entryArtworkImage.sprite = selected.artwork;
                entryArtworkImage.color = selected.artwork == null
                    ? Color.clear
                    : (selUnlocked ? Color.white : new Color(0.18f, 0.16f, 0.18f, 0.85f));
            }
            if (entryTitleText != null)
            {
                entryTitleText.text = selUnlocked
                    ? LocalizationService.Get(selected.titleKey)
                    : LocalizationService.Get("CODEX_ENTRY_LOCKED");
            }
            if (entrySubtitleText != null)
            {
                entrySubtitleText.text = selUnlocked
                    ? LocalizationService.Get(selected.subtitleKey)
                    : LocalizationService.Get("CODEX_LOCKED_SUB");
            }
            if (entryBodyText != null)
            {
                entryBodyText.text = selUnlocked
                    ? LocalizationService.Get(selected.bodyKey)
                    : LocalizationService.Get("CODEX_LOCKED_BODY");
            }
        }
    }
}
