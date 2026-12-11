using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BloodDebt.UI
{
    public enum AltarFlowStep
    {
        Hidden = 0,
        DraftUnlock = 1,
        GoldForge = 2
    }

    public enum AltarDraftOptionKind
    {
        UnlockRelic = 0,
        FreeUpgradeLowest = 1,
        BonusGold = 2
    }

    /// <summary>
    /// Sacred Oil Altar overlay implementing Step 1 (2-choose-1 free Lv.1 relic unlock with lore footnotes)
    /// and Step 2 (multi-upgrade Gold Forge: 60G -> Lv.2, 110G -> Lv.3, 40G -> 100% HP),
    /// with full live bilingual ZH/EN localization.
    /// </summary>
    public class AltarDraftPresenter : MonoBehaviour
    {
        public const int FullHealGoldCost = 40;

        [Header("Root & Step Containers")]
        [SerializeField] private GameObject altarRootPanel;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI summaryVitalsText;
        [SerializeField] private TextMeshProUGUI altarQuoteText;
        [SerializeField] private GameObject draftStepContainer;
        [SerializeField] private GameObject forgeStepContainer;

        [Header("Step 1: 2-Choose-1 Draft")]
        [SerializeField] private UnityEngine.UI.Button draftButton0;
        [SerializeField] private UnityEngine.UI.Image draftIcon0;
        [SerializeField] private TextMeshProUGUI draftTitle0;
        [SerializeField] private TextMeshProUGUI draftDesc0;
        [SerializeField] private TextMeshProUGUI draftFootnote0;
        [SerializeField] private UnityEngine.UI.Button draftButton1;
        [SerializeField] private UnityEngine.UI.Image draftIcon1;
        [SerializeField] private TextMeshProUGUI draftTitle1;
        [SerializeField] private TextMeshProUGUI draftDesc1;
        [SerializeField] private TextMeshProUGUI draftFootnote1;

        [Header("Step 2: Gold Forge")]
        [SerializeField] private UnityEngine.UI.Button[] forgeRelicButtons;
        [SerializeField] private UnityEngine.UI.Image[] forgeRelicIcons;
        [SerializeField] private TextMeshProUGUI[] forgeRelicLabels;
        [SerializeField] private TextMeshProUGUI[] forgeRelicCostTexts;
        [SerializeField] private UnityEngine.UI.Button healFullButton;
        [SerializeField] private TextMeshProUGUI healFullLabel;
        [SerializeField] private UnityEngine.UI.Button proceedButton;
        [SerializeField] private TextMeshProUGUI proceedLabel;
        [SerializeField] private UnityEngine.UI.Button rerollButton;
        [SerializeField] private TextMeshProUGUI rerollLabel;
        [SerializeField] private GameObject[] forgeRelicRowObjects;

        private DualFormHFSM _player;
        private RunSessionController _session;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        private readonly AltarDraftOptionKind[] _optionKinds = new AltarDraftOptionKind[2];
        private readonly RelicId[] _optionRelics = new RelicId[2];
        private ThemeId _completedTheme;
        private int _rerollsRemaining;
        private int _rerollSpinCount;

        public AltarFlowStep CurrentStep { get; private set; } = AltarFlowStep.Hidden;
        public int RerollsRemaining => _rerollsRemaining;
        public RelicId DraftOption0Relic => _optionRelics[0];
        public RelicId DraftOption1Relic => _optionRelics[1];
        public AltarDraftOptionKind DraftOption0Kind => _optionKinds[0];
        public AltarDraftOptionKind DraftOption1Kind => _optionKinds[1];

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            BindButtonCallbacks();
            HidePanel();
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            GameEventBus.OnAltarReached += HandleAltarReached;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            GameEventBus.OnGoldChanged += HandleGoldChanged;
            GameEventBus.OnHealthChanged += HandleHealthChanged;
            GameEventBus.OnRelicsChanged += HandleRelicsChanged;
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnAltarReached -= HandleAltarReached;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            GameEventBus.OnGoldChanged -= HandleGoldChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnRelicsChanged -= HandleRelicsChanged;
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
        }

        public void WireReferences(
            GameObject rootPanel,
            TextMeshProUGUI headerTxt,
            TextMeshProUGUI vitalsTxt,
            GameObject draftContainer,
            GameObject forgeContainer,
            UnityEngine.UI.Button dBtn0,
            TextMeshProUGUI dTitle0,
            TextMeshProUGUI dDesc0,
            UnityEngine.UI.Button dBtn1,
            TextMeshProUGUI dTitle1,
            TextMeshProUGUI dDesc1,
            UnityEngine.UI.Button[] fBtns,
            TextMeshProUGUI[] fLabels,
            TextMeshProUGUI[] fCosts,
            UnityEngine.UI.Button healBtn,
            TextMeshProUGUI healLbl,
            UnityEngine.UI.Button nextBtn,
            TextMeshProUGUI nextLbl,
            TextMeshProUGUI dFoot0 = null,
            TextMeshProUGUI dFoot1 = null,
            TextMeshProUGUI quoteTxt = null)
        {
            altarRootPanel = rootPanel;
            headerText = headerTxt;
            summaryVitalsText = vitalsTxt;
            altarQuoteText = quoteTxt;
            draftStepContainer = draftContainer;
            forgeStepContainer = forgeContainer;
            draftButton0 = dBtn0;
            draftTitle0 = dTitle0;
            draftDesc0 = dDesc0;
            draftFootnote0 = dFoot0;
            draftButton1 = dBtn1;
            draftTitle1 = dTitle1;
            draftDesc1 = dDesc1;
            draftFootnote1 = dFoot1;
            forgeRelicButtons = fBtns;
            forgeRelicLabels = fLabels;
            forgeRelicCostTexts = fCosts;
            healFullButton = healBtn;
            healFullLabel = healLbl;
            proceedButton = nextBtn;
            proceedLabel = nextLbl;
            BindButtonCallbacks();
            HidePanel();
        }

        public void WireM7Altar(
            UnityEngine.UI.Button rerollBtn,
            TextMeshProUGUI rerollLbl,
            GameObject[] forgeRows,
            UnityEngine.UI.Button[] allForgeBtns,
            TextMeshProUGUI[] allForgeLabels,
            TextMeshProUGUI[] allForgeCosts)
        {
            rerollButton = rerollBtn;
            rerollLabel = rerollLbl;
            forgeRelicRowObjects = forgeRows;
            if (allForgeBtns != null) forgeRelicButtons = allForgeBtns;
            if (allForgeLabels != null) forgeRelicLabels = allForgeLabels;
            if (allForgeCosts != null) forgeRelicCostTexts = allForgeCosts;
            BindButtonCallbacks();
        }

        public void WireRelicIcons(
            UnityEngine.UI.Image dIcon0,
            UnityEngine.UI.Image dIcon1,
            UnityEngine.UI.Image[] fIcons)
        {
            draftIcon0 = dIcon0;
            draftIcon1 = dIcon1;
            forgeRelicIcons = fIcons;
        }

        private void BindButtonCallbacks()
        {
            if (draftButton0 != null)
            {
                draftButton0.onClick.RemoveAllListeners();
                draftButton0.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); SelectDraftOption(0); });
            }
            if (draftButton1 != null)
            {
                draftButton1.onClick.RemoveAllListeners();
                draftButton1.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); SelectDraftOption(1); });
            }
            if (forgeRelicButtons != null)
            {
                for (int i = 0; i < forgeRelicButtons.Length; i++)
                {
                    if (forgeRelicButtons[i] == null) continue;
                    RelicId capturedId = (RelicId)i;
                    forgeRelicButtons[i].onClick.RemoveAllListeners();
                    forgeRelicButtons[i].onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); TryForgeUpgradeRelic(capturedId); });
                }
            }
            if (healFullButton != null)
            {
                healFullButton.onClick.RemoveAllListeners();
                healFullButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); TryPurchaseFullHeal(); });
            }
            if (proceedButton != null)
            {
                proceedButton.onClick.RemoveAllListeners();
                proceedButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); CompleteAltarAndProceed(); });
            }
            if (rerollButton != null)
            {
                rerollButton.onClick.RemoveAllListeners();
                rerollButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); TryRerollDraft(); });
            }
        }

        private void ResolveRuntimeRefs()
        {
            if (_player == null) _player = Object.FindAnyObjectByType<DualFormHFSM>();
            if (_session == null) _session = Object.FindAnyObjectByType<RunSessionController>();
        }

        private void HandleAltarReached(ThemeId completedTheme)
        {
            ResolveRuntimeRefs();
            _completedTheme = completedTheme;
            OpenDraftStep();
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            if (phase != RunPhase.AltarSanctuary)
            {
                HidePanel();
            }
        }

        private void HandleGoldChanged(int _, int __)
        {
            if (CurrentStep != AltarFlowStep.Hidden) RefreshUI();
        }

        private void HandleHealthChanged(float _, float __, bool ___)
        {
            if (CurrentStep != AltarFlowStep.Hidden) RefreshUI();
        }

        private void HandleRelicsChanged()
        {
            if (CurrentStep != AltarFlowStep.Hidden) RefreshUI();
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (CurrentStep != AltarFlowStep.Hidden) RefreshUI();
        }

        private void OpenDraftStep()
        {
            CurrentStep = AltarFlowStep.DraftUnlock;
            _rerollsRemaining = MetaSaveService.AltarRerollCount;
            _rerollSpinCount = 0;
            BuildDeterministicDraftOptions(excludeCurrent: false);
            if (altarRootPanel != null) altarRootPanel.SetActive(true);
            RefreshUI();
            if (EventSystem.current != null && draftButton0 != null && draftButton0.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(draftButton0.gameObject);
            }
        }

        public bool TryRerollDraft()
        {
            if (CurrentStep != AltarFlowStep.DraftUnlock || _rerollsRemaining <= 0)
            {
                return false;
            }
            ResolveRuntimeRefs();
            _rerollsRemaining--;
            _rerollSpinCount++;
            BuildDeterministicDraftOptions(excludeCurrent: true);
            RefreshUI();
            return true;
        }

        private void BuildDeterministicDraftOptions(bool excludeCurrent = false)
        {
            int seed = _session != null ? _session.CurrentRunSeed : RunLaunchConfig.DefaultSeed;
            var rng = new System.Random(unchecked(seed ^ (((int)_completedTheme + 1) * 4099) ^ (_rerollSpinCount * 10007)));
            var unowned = new RelicId[2];
            int unownedCount = 0;
            if (_player != null && _player.RelicInventory != null)
            {
                unownedCount = excludeCurrent
                    ? _player.RelicInventory.FillDraftChoicesExcluding(unowned, rng, _optionRelics[0], _optionRelics[1])
                    : _player.RelicInventory.FillDraftChoices(unowned, rng);
            }

            if (unownedCount >= 2)
            {
                _optionKinds[0] = AltarDraftOptionKind.UnlockRelic;
                _optionRelics[0] = unowned[0];
                _optionKinds[1] = AltarDraftOptionKind.UnlockRelic;
                _optionRelics[1] = unowned[1];
            }
            else if (unownedCount == 1)
            {
                _optionKinds[0] = AltarDraftOptionKind.UnlockRelic;
                _optionRelics[0] = unowned[0];
                _optionKinds[1] = AltarDraftOptionKind.BonusGold;
                _optionRelics[1] = RelicId.OverloadShatter;
            }
            else
            {
                _optionKinds[0] = AltarDraftOptionKind.BonusGold;
                _optionRelics[0] = RelicId.OverloadShatter;
                bool canUpgradeFree = _player != null && _player.RelicInventory != null && !_player.RelicInventory.AllMaxed;
                _optionKinds[1] = canUpgradeFree ? AltarDraftOptionKind.FreeUpgradeLowest : AltarDraftOptionKind.BonusGold;
                _optionRelics[1] = FindLowestNonMaxedRelic();
            }
        }

        private RelicId FindLowestNonMaxedRelic()
        {
            if (_player == null || _player.RelicInventory == null) return RelicId.OverloadShatter;
            RelicId best = RelicId.OverloadShatter;
            int bestLv = int.MaxValue;
            for (int i = 0; i < PlayerRelicInventory.RelicSlotCount; i++)
            {
                RelicId id = (RelicId)i;
                if (!MetaSaveService.IsRelicUnlockedInPool(id)) continue;
                int lv = _player.RelicInventory.GetLevel(id);
                if (lv > 0 && lv < 3 && lv < bestLv)
                {
                    bestLv = lv;
                    best = id;
                }
            }
            return best;
        }

        public bool SelectDraftOption(int optionIndex)
        {
            if (CurrentStep != AltarFlowStep.DraftUnlock || optionIndex < 0 || optionIndex > 1)
            {
                return false;
            }

            ResolveRuntimeRefs();
            AltarDraftOptionKind kind = _optionKinds[optionIndex];
            RelicId relicId = _optionRelics[optionIndex];

            if (kind == AltarDraftOptionKind.UnlockRelic && _player != null && _player.RelicInventory != null)
            {
                _player.RelicInventory.TryUnlock(relicId);
            }
            else if (kind == AltarDraftOptionKind.FreeUpgradeLowest && _player != null && _player.RelicInventory != null)
            {
                if (!_player.RelicInventory.TryUpgrade(relicId))
                {
                    _player.GrantGoldForTest(60);
                }
            }
            else if (_player != null)
            {
                _player.GrantGoldForTest(60);
            }

            CurrentStep = AltarFlowStep.GoldForge;
            RefreshUI();
            if (EventSystem.current != null && proceedButton != null && proceedButton.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(proceedButton.gameObject);
            }
            return true;
        }

        public bool TryForgeUpgradeRelic(RelicId relicId)
        {
            if (CurrentStep != AltarFlowStep.GoldForge)
            {
                return false;
            }

            ResolveRuntimeRefs();
            if (_player == null || _player.RelicInventory == null)
            {
                return false;
            }

            int lv = _player.RelicInventory.GetLevel(relicId);
            if (lv <= 0 || lv >= 3)
            {
                return false;
            }

            int cost = _player.RelicInventory.GetUpgradeCost(relicId);
            if (!_player.TrySpendGold(cost))
            {
                GameEventBus.RaisePromptChanged(LocalizationService.Format("PROMPT_GOLD_NEEDED_UPGRADE", cost, _player.Gold), 1.8f);
                return false;
            }

            _player.RelicInventory.TryUpgrade(relicId);
            RefreshUI();
            return true;
        }

        public bool TryPurchaseFullHeal()
        {
            if (CurrentStep != AltarFlowStep.GoldForge)
            {
                return false;
            }

            ResolveRuntimeRefs();
            if (_player == null || _player.CurrentHp >= _player.MaxHp - 0.1f)
            {
                return false;
            }

            if (!_player.TrySpendGold(FullHealGoldCost))
            {
                GameEventBus.RaisePromptChanged(LocalizationService.Format("PROMPT_GOLD_NEEDED_HEAL", FullHealGoldCost), 1.8f);
                return false;
            }

            _player.HealToFull();
            RefreshUI();
            return true;
        }

        public void CompleteAltarAndProceed()
        {
            if (CurrentStep == AltarFlowStep.Hidden)
            {
                return;
            }

            ResolveRuntimeRefs();
            HidePanel();
            if (_session != null)
            {
                _session.AdvanceAfterAltar();
            }
        }

        private void HidePanel()
        {
            CurrentStep = AltarFlowStep.Hidden;
            if (altarRootPanel != null)
            {
                altarRootPanel.SetActive(false);
            }
        }

        private void RefreshUI()
        {
            ResolveRuntimeRefs();
            GameLanguage lang = LocalizationService.CurrentLanguage;
            int gold = _player != null ? _player.Gold : 0;
            float hp = _player != null ? _player.CurrentHp : 100f;
            float maxHp = _player != null ? _player.MaxHp : 100f;

            if (summaryVitalsText != null)
            {
                summaryVitalsText.text = LocalizationService.Format("ALTAR_VITALS_FMT", gold, Mathf.CeilToInt(hp), Mathf.RoundToInt(maxHp));
            }

            if (altarQuoteText != null)
            {
                string quoteKey = _completedTheme == ThemeId.T01_OuterWall
                    ? "ALTAR_NOTE_01"
                    : (_completedTheme == ThemeId.T02_BloodFortress ? "ALTAR_NOTE_02" : "ALTAR_NOTE_03");
                altarQuoteText.text = LocalizationService.Get(quoteKey);
            }

            bool isDraft = CurrentStep == AltarFlowStep.DraftUnlock;
            if (draftStepContainer != null) draftStepContainer.SetActive(isDraft);
            if (forgeStepContainer != null) forgeStepContainer.SetActive(!isDraft);

            if (headerText != null)
            {
                headerText.text = isDraft
                    ? LocalizationService.Get("UI_ALTAR_TITLE")
                    : LocalizationService.Get("UI_ALTAR_FORGE_TITLE");
            }

            if (isDraft)
            {
                RenderDraftOption(0, draftIcon0, draftTitle0, draftDesc0, draftFootnote0, lang);
                RenderDraftOption(1, draftIcon1, draftTitle1, draftDesc1, draftFootnote1, lang);
                if (rerollButton != null)
                {
                    bool canShowReroll = MetaSaveService.AltarRerollCount > 0;
                    rerollButton.gameObject.SetActive(canShowReroll);
                    rerollButton.interactable = _rerollsRemaining > 0;
                    if (rerollLabel != null)
                    {
                        rerollLabel.text = LocalizationService.Format("ALTAR_REROLL_FMT", _rerollsRemaining);
                    }
                }
                return;
            }

            PlayerRelicInventory inv = _player != null ? _player.RelicInventory : null;
            if (forgeRelicLabels != null)
            {
                int slotCount = Mathf.Min(forgeRelicLabels.Length, PlayerRelicInventory.RelicSlotCount);
                for (int i = 0; i < slotCount; i++)
                {
                    RelicId id = (RelicId)i;
                    bool unlockedInPool = MetaSaveService.IsRelicUnlockedInPool(id);
                    int lv = inv != null ? inv.GetLevel(id) : 0;
                    if (forgeRelicRowObjects != null && i < forgeRelicRowObjects.Length && forgeRelicRowObjects[i] != null)
                    {
                        // Keep 3 starter rows visible cleanly on Oath 0; show rows 3..5 once unlocked/owned
                        bool visible = i < 3 || unlockedInPool || lv > 0;
                        forgeRelicRowObjects[i].SetActive(visible);
                    }

                    RelicConfigSO cfg = inv != null ? inv.GetConfig(id) : null;
                    string rName = cfg != null ? cfg.GetDisplayName(lang) : id.ToString();
                    int cost = inv != null ? inv.GetUpgradeCost(id) : 0;

                    if (forgeRelicIcons != null && i < forgeRelicIcons.Length && forgeRelicIcons[i] != null)
                    {
                        Sprite sp = cfg != null ? cfg.icon : null;
                        forgeRelicIcons[i].sprite = sp;
                        forgeRelicIcons[i].enabled = sp != null;
                        forgeRelicIcons[i].color = lv > 0 ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.65f);
                    }

                    if (forgeRelicLabels[i] != null)
                    {
                        string tierTxt = lv == 0
                            ? LocalizationService.Get("ALTAR_TIER_LOCKED")
                            : (lv >= 3 ? LocalizationService.Get("ALTAR_TIER_MAX") : LocalizationService.Format("ALTAR_TIER_STEP_FMT", lv, lv + 1));
                        string nextDesc = cfg != null ? cfg.GetLevelDesc(Mathf.Min(3, Mathf.Max(1, lv + 1)), lang) : string.Empty;
                        forgeRelicLabels[i].text = $"{rName} ({tierTxt})\n<size=13>{nextDesc}</size>";
                    }
                    if (forgeRelicCostTexts != null && i < forgeRelicCostTexts.Length && forgeRelicCostTexts[i] != null)
                    {
                        forgeRelicCostTexts[i].text = lv == 0
                            ? LocalizationService.Get("ALTAR_COST_UNOWNED")
                            : (lv >= 3 ? LocalizationService.Get("ALTAR_COST_MAXED") : LocalizationService.Format("ALTAR_COST_FORGE", cost));
                    }
                    if (forgeRelicButtons != null && i < forgeRelicButtons.Length && forgeRelicButtons[i] != null)
                    {
                        forgeRelicButtons[i].interactable = lv > 0 && lv < 3 && gold >= cost;
                    }
                }
            }

            if (healFullLabel != null)
            {
                healFullLabel.text = hp >= maxHp - 0.1f
                    ? LocalizationService.Get("ALTAR_HEAL_FULL")
                    : LocalizationService.Format("ALTAR_HEAL_BUY", FullHealGoldCost);
            }
            if (healFullButton != null)
            {
                healFullButton.interactable = hp < maxHp - 0.1f && gold >= FullHealGoldCost;
            }
            if (proceedLabel != null)
            {
                bool hasNextStage = _session != null &&
                                    _session.ActiveMode == RunGameMode.FullThreeThemeRun &&
                                    _session.CurrentStageIndex + 1 < _session.TotalStages;
                proceedLabel.text = hasNextStage
                    ? LocalizationService.Format("ALTAR_PROCEED_NEXT", _session.CurrentStageIndex + 2)
                    : LocalizationService.Get("ALTAR_PROCEED_FINAL");
            }
        }

        private void RenderDraftOption(int idx, UnityEngine.UI.Image iconImg, TextMeshProUGUI titleTxt, TextMeshProUGUI descTxt, TextMeshProUGUI footnoteTxt, GameLanguage lang)
        {
            PlayerRelicInventory inv = _player != null ? _player.RelicInventory : null;
            AltarDraftOptionKind kind = _optionKinds[idx];
            RelicId id = _optionRelics[idx];
            RelicConfigSO cfg = inv != null ? inv.GetConfig(id) : null;

            if (iconImg != null)
            {
                Sprite sp = (kind != AltarDraftOptionKind.BonusGold && cfg != null) ? cfg.icon : null;
                iconImg.sprite = sp;
                iconImg.enabled = sp != null;
                iconImg.color = Color.white;
            }

            if (kind == AltarDraftOptionKind.UnlockRelic)
            {
                string rName = cfg != null ? cfg.GetDisplayName(lang) : id.ToString();
                if (titleTxt != null) titleTxt.text = LocalizationService.Format("ALTAR_DRAFT_UNLOCK_FMT", rName);
                if (descTxt != null) descTxt.text = cfg != null ? cfg.GetLevelDesc(1, lang) : string.Empty;
                if (footnoteTxt != null)
                {
                    string loreKey = cfg != null && !string.IsNullOrEmpty(cfg.loreFootnoteKey)
                        ? cfg.loreFootnoteKey
                        : "ALTAR_NOTE_03";
                    footnoteTxt.text = LocalizationService.Get(loreKey);
                }
            }
            else if (kind == AltarDraftOptionKind.FreeUpgradeLowest)
            {
                int lv = inv != null ? inv.GetLevel(id) : 1;
                string rName = cfg != null ? cfg.GetDisplayName(lang) : id.ToString();
                if (titleTxt != null) titleTxt.text = LocalizationService.Format("ALTAR_DRAFT_FREE_UP_FMT", rName, lv + 1);
                if (descTxt != null) descTxt.text = cfg != null ? cfg.GetLevelDesc(lv + 1, lang) : string.Empty;
                if (footnoteTxt != null)
                {
                    string loreKey = cfg != null && !string.IsNullOrEmpty(cfg.loreFootnoteKey)
                        ? cfg.loreFootnoteKey
                        : "ALTAR_NOTE_02";
                    footnoteTxt.text = LocalizationService.Get(loreKey);
                }
            }
            else
            {
                if (titleTxt != null) titleTxt.text = LocalizationService.Get("ALTAR_DRAFT_GOLD_TITLE");
                if (descTxt != null) descTxt.text = LocalizationService.Get("ALTAR_DRAFT_GOLD_DESC");
                if (footnoteTxt != null) footnoteTxt.text = LocalizationService.Get("ALTAR_NOTE_01");
            }
        }
    }
}
