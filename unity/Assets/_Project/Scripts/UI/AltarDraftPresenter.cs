using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using TMPro;
using UnityEngine;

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
    /// Sacred Oil Altar overlay implementing Step 1 (2-choose-1 free Lv.1 relic unlock)
    /// and Step 2 (multi-upgrade Gold Forge: 60G -> Lv.2, 110G -> Lv.3, 40G -> 100% HP).
    /// </summary>
    public class AltarDraftPresenter : MonoBehaviour
    {
        public const int FullHealGoldCost = 40;

        [Header("Root & Step Containers")]
        [SerializeField] private GameObject altarRootPanel;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI summaryVitalsText;
        [SerializeField] private GameObject draftStepContainer;
        [SerializeField] private GameObject forgeStepContainer;

        [Header("Step 1: 2-Choose-1 Draft")]
        [SerializeField] private UnityEngine.UI.Button draftButton0;
        [SerializeField] private TextMeshProUGUI draftTitle0;
        [SerializeField] private TextMeshProUGUI draftDesc0;
        [SerializeField] private UnityEngine.UI.Button draftButton1;
        [SerializeField] private TextMeshProUGUI draftTitle1;
        [SerializeField] private TextMeshProUGUI draftDesc1;

        [Header("Step 2: Gold Forge")]
        [SerializeField] private UnityEngine.UI.Button[] forgeRelicButtons;
        [SerializeField] private TextMeshProUGUI[] forgeRelicLabels;
        [SerializeField] private TextMeshProUGUI[] forgeRelicCostTexts;
        [SerializeField] private UnityEngine.UI.Button healFullButton;
        [SerializeField] private TextMeshProUGUI healFullLabel;
        [SerializeField] private UnityEngine.UI.Button proceedButton;
        [SerializeField] private TextMeshProUGUI proceedLabel;

        private DualFormHFSM _player;
        private RunSessionController _session;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        private readonly AltarDraftOptionKind[] _optionKinds = new AltarDraftOptionKind[2];
        private readonly RelicId[] _optionRelics = new RelicId[2];
        private ThemeId _completedTheme;

        public AltarFlowStep CurrentStep { get; private set; } = AltarFlowStep.Hidden;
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
        }

        private void OnDisable()
        {
            GameEventBus.OnAltarReached -= HandleAltarReached;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            GameEventBus.OnGoldChanged -= HandleGoldChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnRelicsChanged -= HandleRelicsChanged;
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
            TextMeshProUGUI nextLbl)
        {
            altarRootPanel = rootPanel;
            headerText = headerTxt;
            summaryVitalsText = vitalsTxt;
            draftStepContainer = draftContainer;
            forgeStepContainer = forgeContainer;
            draftButton0 = dBtn0;
            draftTitle0 = dTitle0;
            draftDesc0 = dDesc0;
            draftButton1 = dBtn1;
            draftTitle1 = dTitle1;
            draftDesc1 = dDesc1;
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

        private void BindButtonCallbacks()
        {
            if (draftButton0 != null)
            {
                draftButton0.onClick.RemoveAllListeners();
                draftButton0.onClick.AddListener(() => SelectDraftOption(0));
            }
            if (draftButton1 != null)
            {
                draftButton1.onClick.RemoveAllListeners();
                draftButton1.onClick.AddListener(() => SelectDraftOption(1));
            }
            if (forgeRelicButtons != null)
            {
                for (int i = 0; i < forgeRelicButtons.Length; i++)
                {
                    if (forgeRelicButtons[i] == null) continue;
                    RelicId capturedId = (RelicId)i;
                    forgeRelicButtons[i].onClick.RemoveAllListeners();
                    forgeRelicButtons[i].onClick.AddListener(() => TryForgeUpgradeRelic(capturedId));
                }
            }
            if (healFullButton != null)
            {
                healFullButton.onClick.RemoveAllListeners();
                healFullButton.onClick.AddListener(() => TryPurchaseFullHeal());
            }
            if (proceedButton != null)
            {
                proceedButton.onClick.RemoveAllListeners();
                proceedButton.onClick.AddListener(CompleteAltarAndProceed);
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

        private void OpenDraftStep()
        {
            CurrentStep = AltarFlowStep.DraftUnlock;
            BuildDeterministicDraftOptions();
            if (altarRootPanel != null) altarRootPanel.SetActive(true);
            RefreshUI();
        }

        private void BuildDeterministicDraftOptions()
        {
            int seed = _session != null ? _session.CurrentRunSeed : RunLaunchConfig.DefaultSeed;
            var rng = new System.Random(unchecked(seed ^ (((int)_completedTheme + 1) * 4099)));
            var unowned = new RelicId[2];
            int unownedCount = _player != null && _player.RelicInventory != null
                ? _player.RelicInventory.FillDraftChoices(unowned, rng)
                : 0;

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
                // All 3 relics owned: Option 0 grants +60G, Option 1 grants free +1 level upgrade (or +80G if all maxed)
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
            for (int i = 0; i < 3; i++)
            {
                RelicId id = (RelicId)i;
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
                GameEventBus.RaisePromptChanged($"金币不足：升级需要 {cost} G（当前 {_player.Gold} G）", 1.8f);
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
                GameEventBus.RaisePromptChanged($"金币不足：完全恢复需要 {FullHealGoldCost} G", 1.8f);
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
            int gold = _player != null ? _player.Gold : 0;
            float hp = _player != null ? _player.CurrentHp : 100f;
            float maxHp = _player != null ? _player.MaxHp : 100f;

            if (summaryVitalsText != null)
            {
                summaryVitalsText.text = $"当前金币: {gold} G   |   当前生命: {Mathf.CeilToInt(hp)} / {Mathf.RoundToInt(maxHp)}";
            }

            bool isDraft = CurrentStep == AltarFlowStep.DraftUnlock;
            if (draftStepContainer != null) draftStepContainer.SetActive(isDraft);
            if (forgeStepContainer != null) forgeStepContainer.SetActive(!isDraft);

            if (headerText != null)
            {
                headerText.text = isDraft
                    ? "圣油祭坛 · 【圣火抉择：2 选 1 免费解锁圣物】"
                    : "圣油祭坛 · 【圣火锻造：消耗金币强化圣物】";
            }

            if (isDraft)
            {
                RenderDraftOption(0, draftTitle0, draftDesc0);
                RenderDraftOption(1, draftTitle1, draftDesc1);
                return;
            }

            PlayerRelicInventory inv = _player != null ? _player.RelicInventory : null;
            if (forgeRelicLabels != null)
            {
                for (int i = 0; i < forgeRelicLabels.Length && i < 3; i++)
                {
                    RelicId id = (RelicId)i;
                    RelicConfigSO cfg = inv != null ? inv.GetConfig(id) : null;
                    string rName = cfg != null ? cfg.displayNameZh : id.ToString();
                    int lv = inv != null ? inv.GetLevel(id) : 0;
                    int cost = inv != null ? inv.GetUpgradeCost(id) : 0;

                    if (forgeRelicLabels[i] != null)
                    {
                        string tierTxt = lv == 0 ? "未解锁" : (lv >= 3 ? "Lv.3 [终极满级]" : $"Lv.{lv} -> Lv.{lv + 1}");
                        string nextDesc = cfg != null ? cfg.GetLevelDescZh(Mathf.Min(3, Mathf.Max(1, lv + 1))) : string.Empty;
                        forgeRelicLabels[i].text = $"{rName} ({tierTxt})\n<size=15>{nextDesc}</size>";
                    }
                    if (forgeRelicCostTexts != null && i < forgeRelicCostTexts.Length && forgeRelicCostTexts[i] != null)
                    {
                        forgeRelicCostTexts[i].text = lv == 0 ? "未拥有" : (lv >= 3 ? "已满级" : $"锻造 ({cost} G)");
                    }
                    if (forgeRelicButtons != null && i < forgeRelicButtons.Length && forgeRelicButtons[i] != null)
                    {
                        forgeRelicButtons[i].interactable = lv > 0 && lv < 3 && gold >= cost;
                    }
                }
            }

            if (healFullLabel != null)
            {
                healFullLabel.text = hp >= maxHp - 0.1f ? "生命已满 (100%)" : $"圣油愈合至 100% ({FullHealGoldCost} G)";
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
                    ? $"踏入雾门 · 进入第 {_session.CurrentStageIndex + 2} 幕"
                    : "完成最终净化 · 进入凯旋结算";
            }
        }

        private void RenderDraftOption(int idx, TextMeshProUGUI titleTxt, TextMeshProUGUI descTxt)
        {
            PlayerRelicInventory inv = _player != null ? _player.RelicInventory : null;
            AltarDraftOptionKind kind = _optionKinds[idx];
            RelicId id = _optionRelics[idx];
            RelicConfigSO cfg = inv != null ? inv.GetConfig(id) : null;

            if (kind == AltarDraftOptionKind.UnlockRelic)
            {
                string rName = cfg != null ? cfg.displayNameZh : id.ToString();
                if (titleTxt != null) titleTxt.text = $"{rName} [Lv.1 解锁]";
                if (descTxt != null) descTxt.text = cfg != null ? cfg.descLv1Zh : string.Empty;
            }
            else if (kind == AltarDraftOptionKind.FreeUpgradeLowest)
            {
                int lv = inv != null ? inv.GetLevel(id) : 1;
                string rName = cfg != null ? cfg.displayNameZh : id.ToString();
                if (titleTxt != null) titleTxt.text = $"{rName} [免费升至 Lv.{lv + 1}]";
                if (descTxt != null) descTxt.text = cfg != null ? cfg.GetLevelDescZh(lv + 1) : string.Empty;
            }
            else
            {
                if (titleTxt != null) titleTxt.text = "圣油赏金 [+60 金币]";
                if (descTxt != null) descTxt.text = "立即获得 60 金币，可在下一步圣火锻造面板中强化主力圣物！";
            }
        }
    }
}
