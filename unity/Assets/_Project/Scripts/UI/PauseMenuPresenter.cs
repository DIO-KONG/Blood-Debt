using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BloodDebt.UI
{
    /// <summary>
    /// [Esc] / [Start] Pause overlay presenter for Gameplay_Run: freezes Time.timeScale cleanly,
    /// houses Resume / Restart / Settings (via SettingsPanelView) / Controls Overview / Main Menu,
    /// and always restores Time.timeScale = 1.0f on disable, restart, or scene exit.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class PauseMenuPresenter : MonoBehaviour
    {
        [Header("Pause Root & Sub-Panels")]
        [SerializeField] private GameObject pauseRootPanel;
        [SerializeField] private GameObject pauseMainContainer;
        [SerializeField] private GameObject controlsContainer;
        [SerializeField] private SettingsPanelView settingsPanel;

        [Header("Main Buttons")]
        [SerializeField] private TextMeshProUGUI pauseTitleText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private TextMeshProUGUI resumeLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private TextMeshProUGUI restartLabel;
        [SerializeField] private Button settingsButton;
        [SerializeField] private TextMeshProUGUI settingsLabel;
        [SerializeField] private Button controlsButton;
        [SerializeField] private TextMeshProUGUI controlsLabel;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private TextMeshProUGUI mainMenuLabel;

        [Header("Controls Sub-Panel")]
        [SerializeField] private TextMeshProUGUI controlsTitleText;
        [SerializeField] private TextMeshProUGUI controlsBodyText;
        [SerializeField] private Button controlsBackButton;
        [SerializeField] private TextMeshProUGUI controlsBackLabel;

        private RunSessionController _session;
        private DualFormHFSM _player;
        private IntroSequencePresenter _intro;
        private LoreModalView _loreModal;
        private CutscenePlayerController _cutscenePlayer;
        private bool _introWasActivePrevFrame;
        private bool _loreWasOpenPrevFrame;
        private bool _cutsceneWasPlayingPrevFrame;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public bool IsPaused => GameEventBus.IsGamePaused;
        public bool IsSettingsOpen => settingsPanel != null && settingsPanel.IsOpen;
        public bool IsControlsOpen => controlsContainer != null && controlsContainer.activeSelf;

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            BindButtons();
            CloseAllImmediate();
        }

        private void OnDestroy()
        {
            if (GameEventBus.IsGamePaused)
            {
                Time.timeScale = 1.0f;
                GameEventBus.SetGamePaused(false);
            }
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            if (settingsPanel != null)
            {
                settingsPanel.OnBackRequested += ReturnToPauseRoot;
            }
        }

        private void OnDisable()
        {
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            if (settingsPanel != null)
            {
                settingsPanel.OnBackRequested -= ReturnToPauseRoot;
            }
            if (GameEventBus.IsGamePaused)
            {
                Time.timeScale = 1.0f;
                GameEventBus.SetGamePaused(false);
            }
        }

        public void WireReferences(
            GameObject rootPanel,
            GameObject mainContainer,
            GameObject ctrlContainer,
            SettingsPanelView settingsView,
            TextMeshProUGUI titleTxt,
            Button resumeBtn, TextMeshProUGUI resumeLbl,
            Button restartBtn, TextMeshProUGUI restartLbl,
            Button settingsBtn, TextMeshProUGUI settingsLbl,
            Button controlsBtn, TextMeshProUGUI controlsLbl,
            Button menuBtn, TextMeshProUGUI menuLbl,
            TextMeshProUGUI ctrlTitleTxt, TextMeshProUGUI ctrlBodyTxt,
            Button ctrlBackBtn, TextMeshProUGUI ctrlBackLbl)
        {
            pauseRootPanel = rootPanel;
            pauseMainContainer = mainContainer;
            controlsContainer = ctrlContainer;
            settingsPanel = settingsView;
            pauseTitleText = titleTxt;
            resumeButton = resumeBtn; resumeLabel = resumeLbl;
            restartButton = restartBtn; restartLabel = restartLbl;
            settingsButton = settingsBtn; settingsLabel = settingsLbl;
            controlsButton = controlsBtn; controlsLabel = controlsLbl;
            mainMenuButton = menuBtn; mainMenuLabel = menuLbl;
            controlsTitleText = ctrlTitleTxt;
            controlsBodyText = ctrlBodyTxt;
            controlsBackButton = ctrlBackBtn;
            controlsBackLabel = ctrlBackLbl;

            BindButtons();
            if (settingsPanel != null)
            {
                settingsPanel.OnBackRequested -= ReturnToPauseRoot;
                settingsPanel.OnBackRequested += ReturnToPauseRoot;
            }
            CloseAllImmediate();
        }

        private void BindButtons()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); ResumeGame(); });
            }
            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); RestartRun(); });
            }
            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); ShowSettings(); });
            }
            if (controlsButton != null)
            {
                controlsButton.onClick.RemoveAllListeners();
                controlsButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); ShowControls(); });
            }
            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); ReturnToMainMenu(); });
            }
            if (controlsBackButton != null)
            {
                controlsBackButton.onClick.RemoveAllListeners();
                controlsBackButton.onClick.AddListener(() => { GameEventBus.RaiseUiClickTriggered(); ReturnToPauseRoot(); });
            }
        }

        private void ResolveRefs()
        {
            if (_player == null) _player = FindAnyObjectByType<DualFormHFSM>();
            if (_session == null) _session = FindAnyObjectByType<RunSessionController>();
            if (_intro == null) _intro = FindAnyObjectByType<IntroSequencePresenter>();
            if (_loreModal == null) _loreModal = FindAnyObjectByType<LoreModalView>();
            if (_cutscenePlayer == null) _cutscenePlayer = FindAnyObjectByType<CutscenePlayerController>();
        }

        private void Update()
        {
            ResolveRefs();
            bool introActiveNow = _intro != null && _intro.IsIntroActive;
            bool loreOpenNow = _loreModal != null && _loreModal.IsOpen;
            bool cutscenePlayingNow = _cutscenePlayer != null && _cutscenePlayer.IsPlaying;

            bool escPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool startPressed = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;

            if (escPressed || startPressed)
            {
                // Avoid consuming [Esc] that dismissed the opening intro, Lore modal, or active CG cutscene
                if (!introActiveNow && !_introWasActivePrevFrame &&
                    !loreOpenNow && !_loreWasOpenPrevFrame &&
                    !cutscenePlayingNow && !_cutsceneWasPlayingPrevFrame)
                {
                    if (IsPaused)
                    {
                        if (IsSettingsOpen || IsControlsOpen)
                        {
                            ReturnToPauseRoot();
                        }
                        else
                        {
                            ResumeGame();
                        }
                    }
                    else if (_player == null || _player.CurrentRunPhase == RunPhase.Playing)
                    {
                        PauseGame();
                    }
                }
            }

            _introWasActivePrevFrame = introActiveNow;
            _loreWasOpenPrevFrame = loreOpenNow;
            _cutsceneWasPlayingPrevFrame = cutscenePlayingNow;
        }

        public void PauseGame()
        {
            ResolveRefs();
            if (_player != null && _player.CurrentRunPhase != RunPhase.Playing)
            {
                return;
            }

            Time.timeScale = 0f;
            GameEventBus.SetGamePaused(true);
            if (pauseRootPanel != null) pauseRootPanel.SetActive(true);
            ReturnToPauseRoot();
        }

        public void ResumeGame()
        {
            CloseAllImmediate();
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
        }

        public void ShowSettings()
        {
            if (pauseMainContainer != null) pauseMainContainer.SetActive(false);
            if (controlsContainer != null) controlsContainer.SetActive(false);
            if (settingsPanel != null) settingsPanel.Open();
        }

        public void ShowControls()
        {
            if (pauseMainContainer != null) pauseMainContainer.SetActive(false);
            if (settingsPanel != null) settingsPanel.HideImmediate();
            if (controlsContainer != null) controlsContainer.SetActive(true);
            RefreshTexts();
            if (EventSystem.current != null && controlsBackButton != null)
            {
                EventSystem.current.SetSelectedGameObject(controlsBackButton.gameObject);
            }
        }

        public void ReturnToPauseRoot()
        {
            if (settingsPanel != null) settingsPanel.HideImmediate();
            if (controlsContainer != null) controlsContainer.SetActive(false);
            if (pauseMainContainer != null) pauseMainContainer.SetActive(true);
            RefreshTexts();
            if (EventSystem.current != null && resumeButton != null && resumeButton.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            }
        }

        public void RestartRun()
        {
            ResumeGame();
            ResolveRefs();
            if (_session != null)
            {
                _session.StartOrRestartRun();
            }
        }

        public void ReturnToMainMenu()
        {
            ResumeGame();
            SceneTransitionFader.LoadSceneWithFade("MainMenu", 0.20f, 0.25f);
        }

        private void CloseAllImmediate()
        {
            if (settingsPanel != null) settingsPanel.HideImmediate();
            if (controlsContainer != null) controlsContainer.SetActive(false);
            if (pauseMainContainer != null) pauseMainContainer.SetActive(true);
            if (pauseRootPanel != null) pauseRootPanel.SetActive(false);
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            if (phase != RunPhase.Playing && IsPaused)
            {
                ResumeGame();
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (IsPaused) RefreshTexts();
        }

        private void RefreshTexts()
        {
            if (pauseTitleText != null) pauseTitleText.text = LocalizationService.Get("PAUSE_TITLE");
            if (resumeLabel != null) resumeLabel.text = LocalizationService.Get("PAUSE_RESUME");
            if (restartLabel != null) restartLabel.text = LocalizationService.Get("PAUSE_RESTART");
            if (settingsLabel != null) settingsLabel.text = LocalizationService.Get("PAUSE_SETTINGS");
            if (controlsLabel != null) controlsLabel.text = LocalizationService.Get("PAUSE_CONTROLS");
            if (mainMenuLabel != null) mainMenuLabel.text = LocalizationService.Get("PAUSE_MAINMENU");
            if (controlsTitleText != null) controlsTitleText.text = LocalizationService.Get("CTRL_TITLE");
            if (controlsBodyText != null) controlsBodyText.text = LocalizationService.Get("CTRL_BODY");
            if (controlsBackLabel != null) controlsBackLabel.text = LocalizationService.Get("SET_BACK");
        }
    }
}
