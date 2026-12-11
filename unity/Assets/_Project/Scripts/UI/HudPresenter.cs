using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace BloodDebt.UI
{
    /// <summary>
    /// Screen-Space Overlay HUD presenter rendering player vitals, low-HP crimson alert frame,
    /// blood shield, boiling Blood Debt bar, 3 Silver Bullets, Gold, owned Relics, Stage/Seed indicator,
    /// right-edge Sacred Altar direction pulse arrow, live ZH/EN language switch, and Victory/Defeat banner.
    /// </summary>
    public class HudPresenter : MonoBehaviour
    {
        [SerializeField] private RectTransform hpFillRect;
        [SerializeField] private UnityEngine.UI.Image hpFillImage;
        [SerializeField] private UnityEngine.UI.Image hpAlertOutlineImage;
        [SerializeField] private TextMeshProUGUI hpValueText;
        [SerializeField] private TextMeshProUGUI formBadgeText;
        [SerializeField] private RectTransform debtFillRect;
        [SerializeField] private UnityEngine.UI.Image debtFillImage;
        [SerializeField] private TextMeshProUGUI debtText;
        [SerializeField] private UnityEngine.UI.Image[] bulletPips;
        [SerializeField] private TextMeshProUGUI goldText;
        [SerializeField] private TextMeshProUGUI stageSeedText;
        [SerializeField] private TextMeshProUGUI relicsText;
        [SerializeField] private GameObject promptContainer;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private GameObject altarPulsePanel;
        [SerializeField] private TextMeshProUGUI altarPulseText;
        [SerializeField] private GameObject endBannerPanel;
        [SerializeField] private TextMeshProUGUI endBannerTitleText;
        [SerializeField] private TextMeshProUGUI endBannerSubText;
        [SerializeField] private UnityEngine.UI.Button endRestartButton;
        [SerializeField] private TextMeshProUGUI endRestartLabel;
        [SerializeField] private UnityEngine.UI.Button endMainMenuButton;
        [SerializeField] private TextMeshProUGUI endMainMenuLabel;
        [SerializeField] private UnityEngine.UI.Button languageToggleButton;
        [SerializeField] private TextMeshProUGUI languageToggleLabel;

        [Header("M6 Ledger & Kill Streak")]
        [SerializeField] private GameObject killStreakContainer;
        [SerializeField] private TextMeshProUGUI killStreakText;
        [SerializeField] private TextMeshProUGUI endLedgerStatsText;

        private float _targetHpFrac = 1f;
        private float _displayHpFrac = 1f;
        private float _promptTimerSec;
        private int _currentStacks;
        private int _maxStacks = 20;
        private bool _isAwakened;
        private float _currentHp = 100f;
        private float _maxHp = 100f;
        private float _currentShieldHp;
        private bool _drainFrozen;
        private int _goldAmount;
        private ThemeId _currentThemeId = ThemeId.T01_OuterWall;
        private int _currentStageIndex;
        private int _totalStages = 3;
        private int _currentSeed = RunLaunchConfig.DefaultSeed;
        private PlayerForm _currentForm = PlayerForm.Mordecai;
        private RunPhase _currentRunPhase = RunPhase.Playing;

        private TMP_FontAsset _runtimeClonedFont;
        private TMP_FontAsset _runtimeCjkFallback;
        private DualFormHFSM _player;
        private RunSessionController _session;
        private RunStatsTracker _statsTracker;
        private SacredAltar _activeAltar;
        private int _currentKillStreak;
        private float _streakPunchTimerSec;
        private RunMetaSettlement _lastSettlement;
        private bool _hasLastSettlement;

        private static readonly Color MordecaiHpColor = new Color(0.84f, 0.24f, 0.26f, 1f);
        private static readonly Color ViegoHpColor = new Color(0.96f, 0.14f, 0.24f, 1f);
        private static readonly Color FrozenHpColor = new Color(0.95f, 0.68f, 0.24f, 1f);
        private static readonly Color AwakenedDebtColor = new Color(0.94f, 0.16f, 0.26f, 1f);
        private static readonly Color UnawakenedDebtColor = new Color(0.55f, 0.22f, 0.28f, 1f);
        private static readonly Color BulletFullColor = new Color(0.92f, 0.95f, 1.0f, 1f);
        private static readonly Color BulletEmptyColor = new Color(0.22f, 0.24f, 0.28f, 0.75f);

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _runtimeClonedFont, out _runtimeCjkFallback);
            BindButtons();
        }

        private void OnEnable()
        {
            GameEventBus.OnFormChanged += HandleFormChanged;
            GameEventBus.OnHealthChanged += HandleHealthChanged;
            GameEventBus.OnShieldChanged += HandleShieldChanged;
            GameEventBus.OnBloodDebtChanged += HandleBloodDebtChanged;
            GameEventBus.OnAmmoChanged += HandleAmmoChanged;
            GameEventBus.OnGoldChanged += HandleGoldChanged;
            GameEventBus.OnRelicsChanged += HandleRelicsChanged;
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
            GameEventBus.OnPromptChanged += HandlePromptChanged;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            GameEventBus.OnKillStreakChanged += HandleKillStreakChanged;
            GameEventBus.OnRunMetaSettled += HandleRunMetaSettled;
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            RefreshAllLocalizedLabels();
        }

        private void Start()
        {
            RefreshAllLocalizedLabels();
        }

        private void OnDisable()
        {
            GameEventBus.OnFormChanged -= HandleFormChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnShieldChanged -= HandleShieldChanged;
            GameEventBus.OnBloodDebtChanged -= HandleBloodDebtChanged;
            GameEventBus.OnAmmoChanged -= HandleAmmoChanged;
            GameEventBus.OnGoldChanged -= HandleGoldChanged;
            GameEventBus.OnRelicsChanged -= HandleRelicsChanged;
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
            GameEventBus.OnPromptChanged -= HandlePromptChanged;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            GameEventBus.OnKillStreakChanged -= HandleKillStreakChanged;
            GameEventBus.OnRunMetaSettled -= HandleRunMetaSettled;
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _runtimeClonedFont, ref _runtimeCjkFallback);
        }

        public void WireReferences(
            RectTransform hpFillR,
            UnityEngine.UI.Image hpFillImg,
            TextMeshProUGUI hpValTxt,
            TextMeshProUGUI formTxt,
            RectTransform debtFillR,
            UnityEngine.UI.Image debtFillImg,
            TextMeshProUGUI debtTxt,
            UnityEngine.UI.Image[] pips,
            TextMeshProUGUI goldTxt,
            GameObject promptBox,
            TextMeshProUGUI promptTxt,
            GameObject endPanel,
            TextMeshProUGUI endTitle,
            TextMeshProUGUI endSub,
            TextMeshProUGUI stageSeedTxt = null,
            TextMeshProUGUI relicsTxt = null,
            UnityEngine.UI.Button restartBtn = null,
            UnityEngine.UI.Button menuBtn = null,
            UnityEngine.UI.Image hpAlertImg = null,
            GameObject altarPulseObj = null,
            TextMeshProUGUI altarPulseTxt = null,
            UnityEngine.UI.Button langBtn = null,
            TextMeshProUGUI langLbl = null,
            TextMeshProUGUI restartLbl = null,
            TextMeshProUGUI menuLbl = null)
        {
            hpFillRect = hpFillR;
            hpFillImage = hpFillImg;
            hpAlertOutlineImage = hpAlertImg;
            hpValueText = hpValTxt;
            formBadgeText = formTxt;
            debtFillRect = debtFillR;
            debtFillImage = debtFillImg;
            debtText = debtTxt;
            bulletPips = pips;
            goldText = goldTxt;
            stageSeedText = stageSeedTxt;
            relicsText = relicsTxt;
            promptContainer = promptBox;
            promptText = promptTxt;
            altarPulsePanel = altarPulseObj;
            altarPulseText = altarPulseTxt;
            endBannerPanel = endPanel;
            endBannerTitleText = endTitle;
            endBannerSubText = endSub;
            endRestartButton = restartBtn;
            endMainMenuButton = menuBtn;
            endRestartLabel = restartLbl;
            endMainMenuLabel = menuLbl;
            languageToggleButton = langBtn;
            languageToggleLabel = langLbl;

            BindButtons();
            RefreshAllLocalizedLabels();
        }

        public void WireM6LedgerAndStreak(GameObject streakBox, TextMeshProUGUI streakTxt, TextMeshProUGUI ledgerStatsTxt)
        {
            killStreakContainer = streakBox;
            killStreakText = streakTxt;
            endLedgerStatsText = ledgerStatsTxt;
            if (killStreakContainer != null) killStreakContainer.SetActive(false);
        }

        private void BindButtons()
        {
            if (endRestartButton != null)
            {
                endRestartButton.onClick.RemoveAllListeners();
                endRestartButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    if (_session == null) _session = Object.FindAnyObjectByType<RunSessionController>();
                    if (_session != null) _session.StartOrRestartRun();
                });
            }
            if (endMainMenuButton != null)
            {
                endMainMenuButton.onClick.RemoveAllListeners();
                endMainMenuButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    SceneTransitionFader.LoadSceneWithFade("MainMenu", 0.20f, 0.25f);
                });
            }
            if (languageToggleButton != null)
            {
                languageToggleButton.onClick.RemoveAllListeners();
                languageToggleButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    GameLanguage next = LocalizationService.CurrentLanguage == GameLanguage.ZhHans
                        ? GameLanguage.En
                        : GameLanguage.ZhHans;
                    SettingsService.SetLanguage(next, save: true);
                });
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshAllLocalizedLabels();
        }

        private void RefreshAllLocalizedLabels()
        {
            RefreshFormBadge();
            RefreshHealthText();
            RefreshDebtText();
            RefreshGoldText();
            RefreshStageSeedText();
            HandleRelicsChanged();
            RefreshEndBannerText();
            RefreshKillStreakLabel();
            if (languageToggleLabel != null)
            {
                languageToggleLabel.text = LocalizationService.Get("HUD_LANG_BTN");
            }
            if (endRestartLabel != null)
            {
                endRestartLabel.text = LocalizationService.Get("HUD_BTN_RESTART");
            }
            if (endMainMenuLabel != null)
            {
                endMainMenuLabel.text = LocalizationService.Get("HUD_BTN_MENU");
            }
        }

        private void HandleFormChanged(PlayerForm form)
        {
            _currentForm = form;
            RefreshFormBadge();
            RefreshHealthText();
        }

        private void HandleHealthChanged(float current, float max, bool drainFrozen)
        {
            _currentHp = current;
            _maxHp = max;
            _drainFrozen = drainFrozen;
            _targetHpFrac = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;
            RefreshHealthText();
        }

        private void HandleShieldChanged(float currentShield, float maxHp)
        {
            _currentShieldHp = currentShield;
            RefreshHealthText();
        }

        private void RefreshHealthText()
        {
            if (hpValueText != null)
            {
                string shieldSuffix = _currentShieldHp > 0.5f
                    ? LocalizationService.Format("HUD_SHIELD_SUFFIX", Mathf.CeilToInt(_currentShieldHp))
                    : string.Empty;
                string suffix = _currentForm == PlayerForm.Viego
                    ? (_drainFrozen ? LocalizationService.Get("HUD_HP_FROZEN") : LocalizationService.Get("HUD_HP_BLEED"))
                    : string.Empty;
                hpValueText.text = $"{Mathf.CeilToInt(_currentHp)} / {Mathf.RoundToInt(_maxHp)}{shieldSuffix}{suffix}";
            }
            if (hpFillImage != null)
            {
                hpFillImage.color = _drainFrozen
                    ? FrozenHpColor
                    : (_currentForm == PlayerForm.Viego ? ViegoHpColor : MordecaiHpColor);
            }
        }

        private void HandleBloodDebtChanged(int stacks, int maxStacks, bool isAwakened)
        {
            _currentStacks = stacks;
            _maxStacks = Mathf.Max(1, maxStacks);
            _isAwakened = isAwakened;
            RefreshFormBadge();
            RefreshDebtText();
        }

        private void RefreshDebtText()
        {
            if (debtFillRect != null)
            {
                float frac = _maxStacks > 0 ? Mathf.Clamp01((float)_currentStacks / _maxStacks) : 0f;
                debtFillRect.anchorMax = new Vector2(frac, 1f);
            }
            if (debtFillImage != null)
            {
                debtFillImage.color = _isAwakened ? AwakenedDebtColor : UnawakenedDebtColor;
            }
            if (debtText != null)
            {
                string tag = _isAwakened ? LocalizationService.Get("HUD_DEBT_AWAKENED") : LocalizationService.Get("HUD_DEBT_LOCKED");
                debtText.text = LocalizationService.Format("HUD_DEBT_FMT", _currentStacks, _maxStacks, tag);
            }
        }

        private void HandleAmmoChanged(int current, int max)
        {
            if (bulletPips == null) return;
            for (int i = 0; i < bulletPips.Length; i++)
            {
                if (bulletPips[i] != null)
                {
                    bool slotActive = i < max;
                    if (bulletPips[i].gameObject.activeSelf != slotActive)
                    {
                        bulletPips[i].gameObject.SetActive(slotActive);
                    }
                    bulletPips[i].color = i < current ? BulletFullColor : BulletEmptyColor;
                }
            }
        }

        private void HandleGoldChanged(int totalGold, int delta)
        {
            _goldAmount = totalGold;
            RefreshGoldText();
        }

        private void RefreshGoldText()
        {
            if (goldText != null)
            {
                goldText.text = LocalizationService.Format("HUD_GOLD_FMT", _goldAmount);
            }
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            _currentThemeId = themeId;
            _currentStageIndex = stageIndex;
            _totalStages = totalStages;
            _currentSeed = seed;
            if (stageIndex == 0)
            {
                _hasLastSettlement = false;
            }
            _activeAltar = Object.FindAnyObjectByType<SacredAltar>();
            RefreshStageSeedText();
        }

        private void RefreshStageSeedText()
        {
            if (stageSeedText == null) return;
            string actKey = _currentThemeId == ThemeId.T01_OuterWall
                ? "HUD_ACT_01"
                : (_currentThemeId == ThemeId.T02_BloodFortress ? "HUD_ACT_02" : "HUD_ACT_03");
            string actName = LocalizationService.Get(actKey);
            string baseLine = LocalizationService.Format("HUD_STAGE_SEED_FMT", _currentStageIndex + 1, _totalStages, actName, _currentSeed);
            if (RunLaunchConfig.OathTier > 0)
            {
                string oathName = LocalizationService.Get(BloodOathCatalog.GetTitleKey(RunLaunchConfig.OathTier));
                stageSeedText.text = $"{baseLine}  ｜  {oathName}";
            }
            else
            {
                stageSeedText.text = baseLine;
            }
        }

        private void HandleRelicsChanged()
        {
            if (relicsText == null) return;
            if (_player == null) _player = Object.FindAnyObjectByType<DualFormHFSM>();
            if (_player == null || _player.RelicInventory == null)
            {
                relicsText.text = LocalizationService.Get("HUD_RELICS_NONE");
                return;
            }

            PlayerRelicInventory inv = _player.RelicInventory;
            if (inv.OwnedCount == 0)
            {
                relicsText.text = LocalizationService.Get("HUD_RELICS_EMPTY");
                return;
            }

            GameLanguage lang = LocalizationService.CurrentLanguage;
            string txt = LocalizationService.Get("HUD_RELICS_PREFIX");
            bool first = true;
            for (int i = 0; i < PlayerRelicInventory.RelicSlotCount; i++)
            {
                RelicId id = (RelicId)i;
                int lv = inv.GetLevel(id);
                if (lv <= 0) continue;
                RelicConfigSO c = inv.GetConfig(id);
                string rName = c != null ? c.GetDisplayName(lang) : id.ToString();
                txt += (first ? "" : " · ") + LocalizationService.Format("HUD_RELICS_ITEM_FMT", rName, lv);
                first = false;
            }
            relicsText.text = txt;
        }

        private void HandlePromptChanged(string message, float durationSec)
        {
            if (promptText != null)
            {
                promptText.text = message ?? string.Empty;
            }
            if (promptContainer != null)
            {
                promptContainer.SetActive(!string.IsNullOrEmpty(message));
            }
            _promptTimerSec = Mathf.Max(0.5f, durationSec);
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            _currentRunPhase = phase;
            if (endBannerPanel == null) return;
            if (phase == RunPhase.Playing || phase == RunPhase.AltarSanctuary)
            {
                endBannerPanel.SetActive(false);
                return;
            }

            endBannerPanel.SetActive(true);
            RefreshEndBannerText();
            if (EventSystem.current != null && endRestartButton != null)
            {
                EventSystem.current.SetSelectedGameObject(endRestartButton.gameObject);
            }
        }

        private void HandleRunMetaSettled(RunMetaSettlement settlement)
        {
            _lastSettlement = settlement;
            _hasLastSettlement = true;
            if (endBannerPanel != null && endBannerPanel.activeSelf)
            {
                RefreshEndBannerText();
            }
        }

        private void HandleKillStreakChanged(int streak, float remainingNorm)
        {
            bool increased = streak > _currentKillStreak && streak >= 2;
            _currentKillStreak = streak;
            if (increased)
            {
                _streakPunchTimerSec = 0.18f;
            }
            RefreshKillStreakLabel();
        }

        private void RefreshKillStreakLabel()
        {
            if (killStreakContainer == null) return;
            bool show = _currentKillStreak >= 2 && _currentRunPhase == RunPhase.Playing;
            killStreakContainer.SetActive(show);
            if (show && killStreakText != null)
            {
                killStreakText.text = LocalizationService.Format("HUD_STREAK_FMT", _currentKillStreak);
            }
        }

        private void RefreshEndBannerText()
        {
            if (_currentRunPhase != RunPhase.Victory && _currentRunPhase != RunPhase.Defeat) return;

            if (endBannerTitleText != null)
            {
                endBannerTitleText.text = _currentRunPhase == RunPhase.Victory
                    ? LocalizationService.Get("HUD_VICTORY_TITLE")
                    : LocalizationService.Get("HUD_DEFEAT_TITLE");
                endBannerTitleText.color = _currentRunPhase == RunPhase.Victory
                    ? new Color(1.0f, 0.80f, 0.36f, 1f)
                    : new Color(0.92f, 0.18f, 0.24f, 1f);
            }
            if (endBannerSubText != null)
            {
                if (_session == null) _session = Object.FindAnyObjectByType<RunSessionController>();
                int seed = _session != null ? _session.CurrentRunSeed : RunLaunchConfig.DefaultSeed;
                endBannerSubText.text = _currentRunPhase == RunPhase.Victory
                    ? LocalizationService.Format("HUD_VICTORY_SUB", seed)
                    : LocalizationService.Format("HUD_DEFEAT_SUB", seed);
            }
            if (endLedgerStatsText != null)
            {
                if (_statsTracker == null) _statsTracker = Object.FindAnyObjectByType<RunStatsTracker>();
                RunStatsSnapshot s = _statsTracker != null ? _statsTracker.GetSnapshot() : default;
                int totalSec = Mathf.Max(0, Mathf.FloorToInt(s.ElapsedSec));
                string timeStr = $"{totalSec / 60:00}:{totalSec % 60:00}";
                string causeLine = string.Empty;
                if (_currentRunPhase == RunPhase.Defeat)
                {
                    string causeKey = string.IsNullOrEmpty(s.KilledBySourceKey) ? "CAUSE_ENEMY_MELEE" : s.KilledBySourceKey;
                    causeLine = "\n" + LocalizationService.Format("LEDGER_CAUSE_FMT", LocalizationService.Get(causeKey));
                }
                string metaLine = string.Empty;
                if (_hasLastSettlement)
                {
                    metaLine = "\n" + LocalizationService.Format(
                        "LEDGER_REMNANTS_FMT",
                        _lastSettlement.TotalRemnantsEarned,
                        _lastSettlement.NewBalance);
                    if (_lastSettlement.UnlockedNewOath)
                    {
                        string oName = LocalizationService.Get(BloodOathCatalog.GetTitleKey(_lastSettlement.NewlyUnlockedOathTier));
                        metaLine += "  " + LocalizationService.Format("LEDGER_UNLOCK_OATH_FMT", oName);
                    }
                    if (_lastSettlement.UnlockedNewRelic)
                    {
                        int relIdx = (int)_lastSettlement.NewlyUnlockedRelicId - 3;
                        if (relIdx >= 0 && relIdx < 3)
                        {
                            metaLine += "  " + LocalizationService.Format("LEDGER_UNLOCK_REL_FMT", LocalizationService.Get($"META_REL_NAME_{relIdx}"));
                        }
                    }
                    if (_lastSettlement.UnlockedTrueEnding)
                    {
                        metaLine += "  " + LocalizationService.Get("LEDGER_TRUE_END");
                    }
                }
                endLedgerStatsText.text = LocalizationService.Format(
                    "LEDGER_BODY_FMT",
                    timeStr,
                    s.TotalKills,
                    s.EliteKills,
                    s.BestKillStreak,
                    s.HighestBloodDebt,
                    s.DoorsBreached,
                    s.ChestsOpened,
                    s.ChestsSmashed,
                    s.TotalGoldEarned) + causeLine + metaLine;
            }
        }

        private void RefreshFormBadge()
        {
            if (formBadgeText == null) return;
            if (_currentForm == PlayerForm.Mordecai)
            {
                formBadgeText.text = LocalizationService.Get("HUD_FORM_MORDECAI");
                formBadgeText.color = new Color(1.0f, 0.78f, 0.42f, 1f);
            }
            else if (_currentStacks >= 8)
            {
                formBadgeText.text = LocalizationService.Format("HUD_FORM_VIEGO_AWAKENED", _currentStacks);
                formBadgeText.color = new Color(1.0f, 0.25f, 0.35f, 1f);
            }
            else
            {
                formBadgeText.text = LocalizationService.Format("HUD_FORM_VIEGO_WEAK", _currentStacks);
                formBadgeText.color = new Color(0.82f, 0.48f, 0.56f, 1f);
            }
        }

        private void Update()
        {
            if (hpFillRect != null && Mathf.Abs(_displayHpFrac - _targetHpFrac) > 0.001f)
            {
                _displayHpFrac = Mathf.MoveTowards(_displayHpFrac, _targetHpFrac, Time.unscaledDeltaTime * 3.5f);
                hpFillRect.anchorMax = new Vector2(_displayHpFrac, 1f);
            }

            if (hpAlertOutlineImage != null)
            {
                bool showAlert = _currentRunPhase == RunPhase.Playing && (_targetHpFrac < 0.35f || (_currentForm == PlayerForm.Viego && !_drainFrozen));
                if (showAlert)
                {
                    float speed = _targetHpFrac < 0.35f ? 9.0f : 4.2f;
                    float alpha = 0.25f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * speed));
                    hpAlertOutlineImage.color = new Color(0.96f, 0.14f, 0.22f, alpha);
                }
                else
                {
                    hpAlertOutlineImage.color = new Color(0.96f, 0.14f, 0.22f, 0f);
                }
            }

            if (debtFillImage != null && _isAwakened)
            {
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 7.5f);
                debtFillImage.color = new Color(AwakenedDebtColor.r * pulse, AwakenedDebtColor.g, AwakenedDebtColor.b * pulse, 1f);
            }

            UpdateAltarPulseIndicator();

            if (_streakPunchTimerSec > 0f && killStreakContainer != null)
            {
                _streakPunchTimerSec = Mathf.Max(0f, _streakPunchTimerSec - Time.unscaledDeltaTime);
                float punch = 1f + 0.25f * (_streakPunchTimerSec / 0.18f);
                killStreakContainer.transform.localScale = new Vector3(punch, punch, 1f);
            }
            else if (killStreakContainer != null)
            {
                killStreakContainer.transform.localScale = Vector3.one;
            }

            if (_promptTimerSec > 0f)
            {
                _promptTimerSec -= Time.unscaledDeltaTime;
                if (_promptTimerSec <= 0f && promptContainer != null)
                {
                    promptContainer.SetActive(false);
                }
            }
        }

        private void UpdateAltarPulseIndicator()
        {
            if (altarPulsePanel == null) return;
            if (_currentRunPhase != RunPhase.Playing)
            {
                altarPulsePanel.SetActive(false);
                return;
            }

            if (_player == null) _player = Object.FindAnyObjectByType<DualFormHFSM>();
            if (_activeAltar == null) _activeAltar = Object.FindAnyObjectByType<SacredAltar>();

            if (_player == null || _activeAltar == null || _activeAltar.IsActivated)
            {
                altarPulsePanel.SetActive(false);
                return;
            }

            float dx = _activeAltar.transform.position.x - _player.transform.position.x;
            float dist = Mathf.Abs(dx);
            bool show = _currentForm == PlayerForm.Viego || dist <= 38f;
            altarPulsePanel.SetActive(show);
            if (show && altarPulseText != null)
            {
                int meters = Mathf.Max(1, Mathf.RoundToInt(dist));
                string arrow = dx >= 0f ? "▶▶" : "◀◀";
                altarPulseText.text = LocalizationService.Format("HUD_ALTAR_PULSE", meters, arrow);
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 5.2f);
                altarPulseText.color = _currentForm == PlayerForm.Viego
                    ? new Color(1.0f, 0.28f * pulse, 0.36f * pulse, 1f)
                    : new Color(1.0f, 0.78f, 0.36f, pulse);
            }
        }
    }
}
