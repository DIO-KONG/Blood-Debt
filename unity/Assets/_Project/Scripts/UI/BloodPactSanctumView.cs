using System;
using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BloodDebt.UI
{
    /// <summary>
    /// MainMenu Blood Pact Sanctum modal allowing permanent 3-level upgrades funded by Blood Remnants,
    /// unlocking the 3 additional relics into the Roguelite pool, and full-refund respec.
    /// </summary>
    public class BloodPactSanctumView : MonoBehaviour
    {
        [Header("Root & Header")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI balanceText;

        [Header("6 Upgrade Rows (MetaUpgradeId 0..5)")]
        [SerializeField] private TextMeshProUGUI[] upgradeInfoTexts;
        [SerializeField] private Button[] upgradeBuyButtons;
        [SerializeField] private TextMeshProUGUI[] upgradeBuyLabels;

        [Header("3 Pool Relic Unlocks (RelicId 3..5)")]
        [SerializeField] private Button[] relicUnlockButtons;
        [SerializeField] private TextMeshProUGUI[] relicUnlockLabels;

        [Header("Footer")]
        [SerializeField] private Button refundAllButton;
        [SerializeField] private TextMeshProUGUI refundAllLabel;
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI backLabel;

        private bool _isOpen;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public event Action OnBackRequested;
        public bool IsOpen => _isOpen || (rootPanel != null && rootPanel.activeSelf);

        private void Awake()
        {
            MetaSaveService.LoadIfNeeded();
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            BindListeners();
            if (!_isOpen)
            {
                HideImmediate();
            }
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            MetaSaveService.OnMetaProfileChanged += HandleMetaChanged;
        }

        private void OnDisable()
        {
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            MetaSaveService.OnMetaProfileChanged -= HandleMetaChanged;
        }

        public void WireReferences(
            GameObject root,
            TextMeshProUGUI titleTxt,
            TextMeshProUGUI balTxt,
            TextMeshProUGUI[] infoTxts,
            Button[] buyBtns,
            TextMeshProUGUI[] buyLbls,
            Button[] relBtns,
            TextMeshProUGUI[] relLbls,
            Button refundBtn,
            TextMeshProUGUI refundLbl,
            Button backBtn,
            TextMeshProUGUI backLbl)
        {
            rootPanel = root;
            titleText = titleTxt;
            balanceText = balTxt;
            upgradeInfoTexts = infoTxts;
            upgradeBuyButtons = buyBtns;
            upgradeBuyLabels = buyLbls;
            relicUnlockButtons = relBtns;
            relicUnlockLabels = relLbls;
            refundAllButton = refundBtn;
            refundAllLabel = refundLbl;
            backButton = backBtn;
            backLabel = backLbl;

            BindListeners();
            if (!_isOpen)
            {
                HideImmediate();
            }
        }

        private void BindListeners()
        {
            if (upgradeBuyButtons != null)
            {
                for (int i = 0; i < upgradeBuyButtons.Length; i++)
                {
                    if (upgradeBuyButtons[i] == null) continue;
                    MetaUpgradeId id = (MetaUpgradeId)i;
                    upgradeBuyButtons[i].onClick.RemoveAllListeners();
                    upgradeBuyButtons[i].onClick.AddListener(() =>
                    {
                        GameEventBus.RaiseUiClickTriggered();
                        MetaSaveService.TryBuyUpgrade(id);
                        RefreshUI();
                    });
                }
            }

            if (relicUnlockButtons != null)
            {
                for (int i = 0; i < relicUnlockButtons.Length; i++)
                {
                    if (relicUnlockButtons[i] == null) continue;
                    RelicId relicId = (RelicId)(3 + i);
                    relicUnlockButtons[i].onClick.RemoveAllListeners();
                    relicUnlockButtons[i].onClick.AddListener(() =>
                    {
                        GameEventBus.RaiseUiClickTriggered();
                        MetaSaveService.TryUnlockRelicWithRemnants(relicId);
                        RefreshUI();
                    });
                }
            }

            if (refundAllButton != null)
            {
                refundAllButton.onClick.RemoveAllListeners();
                refundAllButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    MetaSaveService.RefundAllUpgrades();
                    RefreshUI();
                });
            }

            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    HideImmediate();
                    OnBackRequested?.Invoke();
                });
            }
        }

        public void Open()
        {
            _isOpen = true;
            MetaSaveService.LoadIfNeeded();
            if (rootPanel != null) rootPanel.SetActive(true);
            RefreshUI();
            if (EventSystem.current != null && backButton != null && backButton.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(backButton.gameObject);
            }
        }

        public void HideImmediate()
        {
            _isOpen = false;
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (IsOpen) RefreshUI();
        }

        private void HandleMetaChanged()
        {
            if (IsOpen) RefreshUI();
        }

        public void RefreshUI()
        {
            MetaSaveService.LoadIfNeeded();
            int remnants = MetaSaveService.BloodRemnants;

            if (titleText != null) titleText.text = LocalizationService.Get("SANCTUM_TITLE");
            if (balanceText != null)
            {
                string cleared = MetaSaveService.HighestClearedOath >= 0
                    ? LocalizationService.Get(BloodOathCatalog.GetTitleKey(MetaSaveService.HighestClearedOath))
                    : LocalizationService.Get("SANCTUM_NONE_CLEARED");
                balanceText.text = LocalizationService.Format("SANCTUM_BALANCE_FMT", remnants, cleared, MetaSaveService.TotalVictories);
            }

            for (int i = 0; i < MetaSaveService.UpgradeCount; i++)
            {
                MetaUpgradeId id = (MetaUpgradeId)i;
                int lv = MetaSaveService.GetUpgradeLevel(id);
                int cost = MetaSaveService.GetNextUpgradeCost(id);

                if (upgradeInfoTexts != null && i < upgradeInfoTexts.Length && upgradeInfoTexts[i] != null)
                {
                    string uTitle = LocalizationService.Get($"META_UPG_NAME_{i}");
                    string uDesc = LocalizationService.Get($"META_UPG_DESC_{i}");
                    upgradeInfoTexts[i].text = LocalizationService.Format("SANCTUM_UPG_ROW_FMT", uTitle, lv, MetaSaveService.MaxUpgradeLevel, uDesc);
                }

                if (upgradeBuyLabels != null && i < upgradeBuyLabels.Length && upgradeBuyLabels[i] != null)
                {
                    upgradeBuyLabels[i].text = lv >= MetaSaveService.MaxUpgradeLevel
                        ? LocalizationService.Get("SANCTUM_MAXED")
                        : LocalizationService.Format("SANCTUM_BUY_COST_FMT", cost);
                }

                if (upgradeBuyButtons != null && i < upgradeBuyButtons.Length && upgradeBuyButtons[i] != null)
                {
                    upgradeBuyButtons[i].interactable = lv < MetaSaveService.MaxUpgradeLevel && remnants >= cost;
                }
            }

            for (int i = 0; i < 3; i++)
            {
                RelicId rid = (RelicId)(3 + i);
                bool unlocked = MetaSaveService.IsRelicUnlockedInPool(rid);
                int cost = MetaSaveService.GetRelicUnlockCost(rid);
                string rName = LocalizationService.Get($"META_REL_NAME_{i}");

                if (relicUnlockLabels != null && i < relicUnlockLabels.Length && relicUnlockLabels[i] != null)
                {
                    relicUnlockLabels[i].text = unlocked
                        ? LocalizationService.Format("SANCTUM_REL_OWNED_FMT", rName)
                        : LocalizationService.Format("SANCTUM_REL_BUY_FMT", rName, cost);
                }

                if (relicUnlockButtons != null && i < relicUnlockButtons.Length && relicUnlockButtons[i] != null)
                {
                    relicUnlockButtons[i].interactable = !unlocked && remnants >= cost;
                }
            }

            if (refundAllLabel != null) refundAllLabel.text = LocalizationService.Get("SANCTUM_REFUND_ALL");
            if (backLabel != null) backLabel.text = LocalizationService.Get("SET_BACK");
        }
    }
}
