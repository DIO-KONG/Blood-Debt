using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace BloodDebt.UI
{
    /// <summary>
    /// Title Menu presenter: selects Full Three-Theme Run vs Single-Stage Showcase Mode,
    /// deterministic RNG Seed, live ZH/EN language toggle, and launches Gameplay_Run.
    /// </summary>
    public class MainMenuPresenter : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button fullRunModeButton;
        [SerializeField] private UnityEngine.UI.Button showcaseModeButton;
        [SerializeField] private GameObject showcaseThemeGroup;
        [SerializeField] private UnityEngine.UI.Button[] showcaseThemeButtons;
        [SerializeField] private TMP_InputField seedInputField;
        [SerializeField] private UnityEngine.UI.Button randomSeedButton;
        [SerializeField] private UnityEngine.UI.Button startGameButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;
        [SerializeField] private TextMeshProUGUI modeSummaryText;

        [Header("Bilingual M4 Labels")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI fullRunLabel;
        [SerializeField] private TextMeshProUGUI showcaseLabel;
        [SerializeField] private TextMeshProUGUI[] showcaseThemeLabels;
        [SerializeField] private TextMeshProUGUI seedLabelText;
        [SerializeField] private TextMeshProUGUI seedPlaceholderText;
        [SerializeField] private TextMeshProUGUI randomSeedLabel;
        [SerializeField] private TextMeshProUGUI startButtonLabel;
        [SerializeField] private TextMeshProUGUI quitButtonLabel;
        [SerializeField] private UnityEngine.UI.Button languageToggleButton;
        [SerializeField] private TextMeshProUGUI languageToggleLabel;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private TextMeshProUGUI settingsButtonLabel;
        [SerializeField] private SettingsPanelView settingsPanel;

        [Header("M7 Blood Oath & Sanctum")]
        [SerializeField] private GameObject oathGroup;
        [SerializeField] private UnityEngine.UI.Button oathPrevButton;
        [SerializeField] private UnityEngine.UI.Button oathNextButton;
        [SerializeField] private TextMeshProUGUI oathTitleText;
        [SerializeField] private TextMeshProUGUI oathDescText;
        [SerializeField] private UnityEngine.UI.Button sanctumButton;
        [SerializeField] private TextMeshProUGUI sanctumButtonLabel;
        [SerializeField] private BloodPactSanctumView sanctumPanel;

        [Header("M9 Codex & Gallery")]
        [SerializeField] private UnityEngine.UI.Button codexButton;
        [SerializeField] private TextMeshProUGUI codexButtonLabel;
        [SerializeField] private CodexPresenter codexPanel;
        [SerializeField] private UnityEngine.UI.Button galleryButton;
        [SerializeField] private TextMeshProUGUI galleryButtonLabel;
        [SerializeField] private GalleryPresenter galleryPanel;

        [SerializeField] private Sprite activeButtonSprite;
        [SerializeField] private Sprite inactiveButtonSprite;

        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        private static readonly ThemeId[] CampaignThemeOrder =
        {
            ThemeId.T03_AlchemicalCrypt,
            ThemeId.T02_BloodFortress,
            ThemeId.T01_OuterWall
        };

        public RunGameMode SelectedMode { get; private set; } = RunGameMode.FullThreeThemeRun;
        public ThemeId SelectedShowcaseTheme { get; private set; } = ThemeId.T03_AlchemicalCrypt;
        public int CurrentSeed { get; private set; } = RunLaunchConfig.DefaultSeed;
        public int SelectedOathTier { get; private set; }

        private static readonly Color ActiveBtnColor = new Color(1.0f, 0.96f, 0.94f, 1.0f);
        private static readonly Color InactiveBtnColor = new Color(0.84f, 0.80f, 0.76f, 0.96f);
        private static readonly Color ActiveFallbackColor = new Color(0.56f, 0.11f, 0.16f, 1f);
        private static readonly Color InactiveFallbackColor = new Color(0.14f, 0.12f, 0.16f, 0.95f);

        private void Awake()
        {
            MetaSaveService.LoadIfNeeded();
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            BindListeners();
            SetMode(RunGameMode.FullThreeThemeRun);
            SetSeed(RunLaunchConfig.IsConfigured ? RunLaunchConfig.Seed : RunLaunchConfig.DefaultSeed);
            SetOathTier(RunLaunchConfig.IsConfigured ? RunLaunchConfig.OathTier : 0);
        }

        private void OnEnable()
        {
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            MetaSaveService.OnMetaProfileChanged += HandleMetaChanged;
            if (settingsPanel != null)
            {
                settingsPanel.OnBackRequested += HandleSettingsClosed;
            }
            if (sanctumPanel != null)
            {
                sanctumPanel.OnBackRequested += HandleSettingsClosed;
            }
            if (codexPanel != null)
            {
                codexPanel.OnBackRequested += HandleSettingsClosed;
            }
            if (galleryPanel != null)
            {
                galleryPanel.OnBackRequested += HandleSettingsClosed;
            }
            RefreshVisuals();
            FocusStartButton();
        }

        private void OnDisable()
        {
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            MetaSaveService.OnMetaProfileChanged -= HandleMetaChanged;
            if (settingsPanel != null)
            {
                settingsPanel.OnBackRequested -= HandleSettingsClosed;
            }
            if (sanctumPanel != null)
            {
                sanctumPanel.OnBackRequested -= HandleSettingsClosed;
            }
            if (codexPanel != null)
            {
                codexPanel.OnBackRequested -= HandleSettingsClosed;
            }
            if (galleryPanel != null)
            {
                galleryPanel.OnBackRequested -= HandleSettingsClosed;
            }
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        public void WireReferences(
            UnityEngine.UI.Button fullBtn,
            UnityEngine.UI.Button showcaseBtn,
            GameObject themeGroup,
            UnityEngine.UI.Button[] themeBtns,
            TMP_InputField seedInput,
            UnityEngine.UI.Button randSeedBtn,
            UnityEngine.UI.Button startBtn,
            UnityEngine.UI.Button quitBtn,
            TextMeshProUGUI summaryTxt,
            TextMeshProUGUI titleTxt = null,
            TextMeshProUGUI fullLbl = null,
            TextMeshProUGUI showcaseLbl = null,
            TextMeshProUGUI[] themeLbls = null,
            TextMeshProUGUI seedLbl = null,
            TextMeshProUGUI seedPlaceholder = null,
            TextMeshProUGUI randLbl = null,
            TextMeshProUGUI startLbl = null,
            TextMeshProUGUI quitLbl = null,
            UnityEngine.UI.Button langBtn = null,
            TextMeshProUGUI langLbl = null,
            TextMeshProUGUI subTitleTxt = null,
            Sprite activeBtnSp = null,
            Sprite inactiveBtnSp = null)
        {
            fullRunModeButton = fullBtn;
            showcaseModeButton = showcaseBtn;
            showcaseThemeGroup = themeGroup;
            showcaseThemeButtons = themeBtns;
            seedInputField = seedInput;
            randomSeedButton = randSeedBtn;
            startGameButton = startBtn;
            quitButton = quitBtn;
            modeSummaryText = summaryTxt;

            titleText = titleTxt;
            subtitleText = subTitleTxt;
            fullRunLabel = fullLbl;
            showcaseLabel = showcaseLbl;
            showcaseThemeLabels = themeLbls;
            seedLabelText = seedLbl;
            seedPlaceholderText = seedPlaceholder;
            randomSeedLabel = randLbl;
            startButtonLabel = startLbl;
            quitButtonLabel = quitLbl;
            languageToggleButton = langBtn;
            languageToggleLabel = langLbl;
            activeButtonSprite = activeBtnSp;
            inactiveButtonSprite = inactiveBtnSp;

            BindListeners();
            RefreshVisuals();
        }

        public void WireSettings(UnityEngine.UI.Button settingsBtn, TextMeshProUGUI settingsLbl, SettingsPanelView panel)
        {
            settingsButton = settingsBtn;
            settingsButtonLabel = settingsLbl;
            settingsPanel = panel;
            BindListeners();
            if (settingsPanel != null)
            {
                settingsPanel.OnBackRequested -= HandleSettingsClosed;
                settingsPanel.OnBackRequested += HandleSettingsClosed;
            }
            RefreshVisuals();
        }

        public void WireM7MetaAndOath(
            GameObject oathGrp,
            UnityEngine.UI.Button prevBtn,
            UnityEngine.UI.Button nextBtn,
            TextMeshProUGUI oathTitle,
            TextMeshProUGUI oathDesc,
            UnityEngine.UI.Button sanctumBtn,
            TextMeshProUGUI sanctumLbl,
            BloodPactSanctumView sanctumView)
        {
            oathGroup = oathGrp;
            oathPrevButton = prevBtn;
            oathNextButton = nextBtn;
            oathTitleText = oathTitle;
            oathDescText = oathDesc;
            sanctumButton = sanctumBtn;
            sanctumButtonLabel = sanctumLbl;
            sanctumPanel = sanctumView;

            BindListeners();
            if (sanctumPanel != null)
            {
                sanctumPanel.OnBackRequested -= HandleSettingsClosed;
                sanctumPanel.OnBackRequested += HandleSettingsClosed;
            }
            RefreshVisuals();
        }

        public void WireM9CodexAndGallery(
            UnityEngine.UI.Button codexBtn,
            TextMeshProUGUI codexLbl,
            CodexPresenter codexView,
            UnityEngine.UI.Button galleryBtn,
            TextMeshProUGUI galleryLbl,
            GalleryPresenter galleryView)
        {
            codexButton = codexBtn;
            codexButtonLabel = codexLbl;
            codexPanel = codexView;
            galleryButton = galleryBtn;
            galleryButtonLabel = galleryLbl;
            galleryPanel = galleryView;

            BindListeners();
            if (codexPanel != null)
            {
                codexPanel.OnBackRequested -= HandleSettingsClosed;
                codexPanel.OnBackRequested += HandleSettingsClosed;
            }
            if (galleryPanel != null)
            {
                galleryPanel.OnBackRequested -= HandleSettingsClosed;
                galleryPanel.OnBackRequested += HandleSettingsClosed;
            }
            RefreshVisuals();
        }

        private void BindListeners()
        {
            if (fullRunModeButton != null)
            {
                fullRunModeButton.onClick.RemoveAllListeners();
                fullRunModeButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); SetMode(RunGameMode.FullThreeThemeRun); });
            }
            if (showcaseModeButton != null)
            {
                showcaseModeButton.onClick.RemoveAllListeners();
                showcaseModeButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); SetMode(RunGameMode.SingleStageShowcase); });
            }
            if (showcaseThemeButtons != null)
            {
                for (int i = 0; i < showcaseThemeButtons.Length; i++)
                {
                    if (showcaseThemeButtons[i] == null) continue;
                    ThemeId theme = i < CampaignThemeOrder.Length ? CampaignThemeOrder[i] : (ThemeId)i;
                    showcaseThemeButtons[i].onClick.RemoveAllListeners();
                    showcaseThemeButtons[i].onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); SetShowcaseTheme(theme); });
                }
            }
            if (randomSeedButton != null)
            {
                randomSeedButton.onClick.RemoveAllListeners();
                randomSeedButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); RollRandomSeed(); });
            }
            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveAllListeners();
                startGameButton.onClick.AddListener(LaunchGameplayRunWithFade);
            }
            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(Application.Quit);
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
            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    if (settingsPanel != null) settingsPanel.Open();
                });
            }
            if (oathPrevButton != null)
            {
                oathPrevButton.onClick.RemoveAllListeners();
                oathPrevButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    SetOathTier(SelectedOathTier - 1);
                });
            }
            if (oathNextButton != null)
            {
                oathNextButton.onClick.RemoveAllListeners();
                oathNextButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    SetOathTier(SelectedOathTier + 1);
                });
            }
            if (sanctumButton != null)
            {
                sanctumButton.onClick.RemoveAllListeners();
                sanctumButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    if (sanctumPanel != null) sanctumPanel.Open();
                });
            }
            if (codexButton != null)
            {
                codexButton.onClick.RemoveAllListeners();
                codexButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    if (codexPanel != null) codexPanel.Open();
                });
            }
            if (galleryButton != null)
            {
                galleryButton.onClick.RemoveAllListeners();
                galleryButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    if (galleryPanel != null) galleryPanel.Open();
                });
            }
        }

        private void HandleMetaChanged()
        {
            RefreshVisuals();
        }

        public void SetOathTier(int tier)
        {
            int maxUnlocked = MetaSaveService.HighestUnlockedOath;
            SelectedOathTier = Mathf.Clamp(tier, 0, maxUnlocked);
            RefreshVisuals();
        }

        private void HandleSettingsClosed()
        {
            RefreshVisuals();
            FocusStartButton();
        }

        private void FocusStartButton()
        {
            if (EventSystem.current != null && startGameButton != null && startGameButton.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(startGameButton.gameObject);
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshVisuals();
        }

        public void SetMode(RunGameMode mode)
        {
            SelectedMode = mode;
            RefreshVisuals();
        }

        public void SetShowcaseTheme(ThemeId themeId)
        {
            SelectedShowcaseTheme = themeId;
            RefreshVisuals();
        }

        public void SetSeed(int seed)
        {
            CurrentSeed = seed;
            if (seedInputField != null)
            {
                seedInputField.text = seed.ToString();
            }
            RefreshVisuals();
        }

        public void RollRandomSeed()
        {
            SetSeed(UnityEngine.Random.Range(100000, 9999999));
        }

        public void LaunchGameplayRun()
        {
            PrepareRunLaunchConfig();
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
            SceneManager.LoadScene("Gameplay_Run", LoadSceneMode.Single);
        }

        public void LaunchGameplayRunWithFade()
        {
            PrepareRunLaunchConfig();
            SceneTransitionFader.LoadSceneWithFade("Gameplay_Run", 0.22f, 0.28f);
        }

        private void PrepareRunLaunchConfig()
        {
            if (seedInputField != null && int.TryParse(seedInputField.text, out int parsed))
            {
                CurrentSeed = parsed;
            }

            if (SelectedMode == RunGameMode.FullThreeThemeRun)
            {
                RunLaunchConfig.ConfigureFullRun(CurrentSeed, SelectedOathTier);
            }
            else
            {
                RunLaunchConfig.ConfigureShowcase(SelectedShowcaseTheme, CurrentSeed);
            }
        }

        private void RefreshVisuals()
        {
            SetButtonHighlight(fullRunModeButton, SelectedMode == RunGameMode.FullThreeThemeRun);
            SetButtonHighlight(showcaseModeButton, SelectedMode == RunGameMode.SingleStageShowcase);

            if (showcaseThemeGroup != null)
            {
                showcaseThemeGroup.SetActive(SelectedMode == RunGameMode.SingleStageShowcase);
            }

            if (showcaseThemeButtons != null)
            {
                for (int i = 0; i < showcaseThemeButtons.Length; i++)
                {
                    ThemeId btnTheme = i < CampaignThemeOrder.Length ? CampaignThemeOrder[i] : (ThemeId)i;
                    SetButtonHighlight(showcaseThemeButtons[i], SelectedShowcaseTheme == btnTheme);
                }
            }

            if (titleText != null) titleText.text = LocalizationService.Get("MENU_TITLE");
            if (subtitleText != null) subtitleText.text = LocalizationService.Get("MENU_SUBTITLE");
            if (fullRunLabel != null) fullRunLabel.text = LocalizationService.Get("MENU_MODE_FULL");
            if (showcaseLabel != null) showcaseLabel.text = LocalizationService.Get("MENU_MODE_SHOWCASE");
            if (seedLabelText != null) seedLabelText.text = LocalizationService.Get("MENU_SEED_LABEL");
            if (seedPlaceholderText != null) seedPlaceholderText.text = LocalizationService.Get("MENU_SEED_PLACEHOLDER");
            if (randomSeedLabel != null) randomSeedLabel.text = LocalizationService.Get("MENU_RANDOM_SEED");
            if (startButtonLabel != null) startButtonLabel.text = LocalizationService.Get("MENU_START_GAME");
            if (quitButtonLabel != null) quitButtonLabel.text = LocalizationService.Get("MENU_QUIT_GAME");
            if (languageToggleLabel != null) languageToggleLabel.text = LocalizationService.Get("MENU_LANG_BTN");
            if (settingsButtonLabel != null) settingsButtonLabel.text = LocalizationService.Get("MENU_SETTINGS_BTN");
            if (sanctumButtonLabel != null)
            {
                sanctumButtonLabel.text = LocalizationService.Format("MENU_SANCTUM_BTN_FMT", MetaSaveService.BloodRemnants);
            }
            if (codexButtonLabel != null) codexButtonLabel.text = LocalizationService.Get("MENU_CODEX_BTN");
            if (galleryButtonLabel != null) galleryButtonLabel.text = LocalizationService.Get("MENU_GALLERY_BTN");

            if (oathGroup != null)
            {
                oathGroup.SetActive(SelectedMode == RunGameMode.FullThreeThemeRun);
            }
            if (SelectedMode == RunGameMode.FullThreeThemeRun)
            {
                int maxUnlocked = MetaSaveService.HighestUnlockedOath;
                SelectedOathTier = Mathf.Clamp(SelectedOathTier, 0, maxUnlocked);
                if (oathPrevButton != null) oathPrevButton.interactable = SelectedOathTier > 0;
                if (oathNextButton != null) oathNextButton.interactable = SelectedOathTier < maxUnlocked;
                if (oathTitleText != null)
                {
                    string oName = LocalizationService.Get(BloodOathCatalog.GetTitleKey(SelectedOathTier));
                    string crown = MetaSaveService.TrueEndingUnlocked ? LocalizationService.Get("MENU_CROWN_TAG") : string.Empty;
                    oathTitleText.text = LocalizationService.Format("MENU_OATH_TITLE_FMT", oName, maxUnlocked, crown);
                }
                if (oathDescText != null)
                {
                    oathDescText.text = LocalizationService.Get(BloodOathCatalog.GetDescKey(SelectedOathTier));
                }
            }

            if (showcaseThemeLabels != null)
            {
                if (showcaseThemeLabels.Length > 0 && showcaseThemeLabels[0] != null)
                    showcaseThemeLabels[0].text = LocalizationService.Get("MENU_THEME_01");
                if (showcaseThemeLabels.Length > 1 && showcaseThemeLabels[1] != null)
                    showcaseThemeLabels[1].text = LocalizationService.Get("MENU_THEME_02");
                if (showcaseThemeLabels.Length > 2 && showcaseThemeLabels[2] != null)
                    showcaseThemeLabels[2].text = LocalizationService.Get("MENU_THEME_03");
            }

            if (modeSummaryText != null)
            {
                if (SelectedMode == RunGameMode.FullThreeThemeRun)
                {
                    modeSummaryText.text = LocalizationService.Format("MENU_SUMMARY_FULL", CurrentSeed);
                }
                else
                {
                    string act = SelectedShowcaseTheme == ThemeId.T03_AlchemicalCrypt
                        ? LocalizationService.Get("MENU_THEME_01")
                        : (SelectedShowcaseTheme == ThemeId.T02_BloodFortress
                            ? LocalizationService.Get("MENU_THEME_02")
                            : LocalizationService.Get("MENU_THEME_03"));
                    modeSummaryText.text = LocalizationService.Format("MENU_SUMMARY_SHOWCASE", act, CurrentSeed);
                }
            }
        }

        private void SetButtonHighlight(UnityEngine.UI.Button btn, bool active)
        {
            if (btn == null) return;
            UnityEngine.UI.Image img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                Sprite targetSprite = active ? activeButtonSprite : inactiveButtonSprite;
                if (targetSprite != null)
                {
                    img.sprite = targetSprite;
                    img.type = UnityEngine.UI.Image.Type.Sliced;
                    img.color = active ? ActiveBtnColor : InactiveBtnColor;
                }
                else
                {
                    img.color = active ? ActiveFallbackColor : InactiveFallbackColor;
                }
            }
        }
    }
}
