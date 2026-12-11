using System;
using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BloodDebt.UI
{
    /// <summary>
    /// Reusable bilingual Settings panel shared by MainMenu and PauseMenu:
    /// controls Master/BGM/SFX volumes, Brightness/Gamma offset, Display Resolution/Fullscreen,
    /// Screen Shake toggle, Language toggle, Tutorial Replay, and Reset Defaults.
    /// </summary>
    public class SettingsPanelView : MonoBehaviour
    {
        [Header("Root & Header")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private TextMeshProUGUI titleText;

        [Header("Audio Sliders")]
        [SerializeField] private TextMeshProUGUI masterLabel;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private TextMeshProUGUI masterValueText;

        [SerializeField] private TextMeshProUGUI bgmLabel;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private TextMeshProUGUI bgmValueText;

        [SerializeField] private TextMeshProUGUI sfxLabel;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TextMeshProUGUI sfxValueText;

        [Header("Brightness & Display")]
        [SerializeField] private TextMeshProUGUI brightnessLabel;
        [SerializeField] private Slider brightnessSlider;
        [SerializeField] private TextMeshProUGUI brightnessValueText;

        [SerializeField] private Button displayModeButton;
        [SerializeField] private TextMeshProUGUI displayModeLabel;

        [SerializeField] private Button screenShakeButton;
        [SerializeField] private TextMeshProUGUI screenShakeLabel;

        [SerializeField] private Button languageButton;
        [SerializeField] private TextMeshProUGUI languageLabel;

        [SerializeField] private Button replayTutorialButton;
        [SerializeField] private TextMeshProUGUI replayTutorialLabel;

        [SerializeField] private Button resetDefaultsButton;
        [SerializeField] private TextMeshProUGUI resetDefaultsLabel;

        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI backLabel;

        private bool _suppressCallbacks;
        private bool _isOpen;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public event Action OnBackRequested;
        public bool IsOpen => _isOpen || (rootPanel != null && rootPanel.activeSelf);

        private void Awake()
        {
            SettingsService.LoadIfNeeded();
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
            SettingsService.OnSettingsChanged += HandleSettingsChanged;
        }

        private void OnDisable()
        {
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            SettingsService.OnSettingsChanged -= HandleSettingsChanged;
        }

        public void WireReferences(
            GameObject root,
            TextMeshProUGUI titleTxt,
            TextMeshProUGUI mLbl, Slider mSlider, TextMeshProUGUI mVal,
            TextMeshProUGUI bLbl, Slider bSlider, TextMeshProUGUI bVal,
            TextMeshProUGUI sLbl, Slider sSlider, TextMeshProUGUI sVal,
            TextMeshProUGUI brLbl, Slider brSlider, TextMeshProUGUI brVal,
            Button dispBtn, TextMeshProUGUI dispLbl,
            Button shakeBtn, TextMeshProUGUI shakeLbl,
            Button langBtn, TextMeshProUGUI langLbl,
            Button tutBtn, TextMeshProUGUI tutLbl,
            Button resetBtn, TextMeshProUGUI resetLbl,
            Button backBtn, TextMeshProUGUI backLbl)
        {
            rootPanel = root;
            titleText = titleTxt;
            masterLabel = mLbl; masterSlider = mSlider; masterValueText = mVal;
            bgmLabel = bLbl; bgmSlider = bSlider; bgmValueText = bVal;
            sfxLabel = sLbl; sfxSlider = sSlider; sfxValueText = sVal;
            brightnessLabel = brLbl; brightnessSlider = brSlider; brightnessValueText = brVal;
            displayModeButton = dispBtn; displayModeLabel = dispLbl;
            screenShakeButton = shakeBtn; screenShakeLabel = shakeLbl;
            languageButton = langBtn; languageLabel = langLbl;
            replayTutorialButton = tutBtn; replayTutorialLabel = tutLbl;
            resetDefaultsButton = resetBtn; resetDefaultsLabel = resetLbl;
            backButton = backBtn; backLabel = backLbl;

            BindListeners();
            HideImmediate();
        }

        private void BindListeners()
        {
            if (masterSlider != null)
            {
                masterSlider.minValue = 0f;
                masterSlider.maxValue = 1f;
                masterSlider.onValueChanged.RemoveAllListeners();
                masterSlider.onValueChanged.AddListener(v =>
                {
                    if (_suppressCallbacks) return;
                    SettingsService.SetMasterVolume(v, save: true);
                });
            }
            if (bgmSlider != null)
            {
                bgmSlider.minValue = 0f;
                bgmSlider.maxValue = 1f;
                bgmSlider.onValueChanged.RemoveAllListeners();
                bgmSlider.onValueChanged.AddListener(v =>
                {
                    if (_suppressCallbacks) return;
                    SettingsService.SetBgmVolume(v, save: true);
                });
            }
            if (sfxSlider != null)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.onValueChanged.RemoveAllListeners();
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    if (_suppressCallbacks) return;
                    SettingsService.SetSfxVolume(v, save: true);
                });
            }
            if (brightnessSlider != null)
            {
                brightnessSlider.minValue = -0.5f;
                brightnessSlider.maxValue = 1.0f;
                brightnessSlider.onValueChanged.RemoveAllListeners();
                brightnessSlider.onValueChanged.AddListener(v =>
                {
                    if (_suppressCallbacks) return;
                    SettingsService.SetBrightnessOffset(v, save: true);
                });
            }
            if (displayModeButton != null)
            {
                displayModeButton.onClick.RemoveAllListeners();
                displayModeButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    SettingsService.CycleDisplayMode(save: true);
                });
            }
            if (screenShakeButton != null)
            {
                screenShakeButton.onClick.RemoveAllListeners();
                screenShakeButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    SettingsService.SetScreenShakeEnabled(!SettingsService.ScreenShakeEnabled, save: true);
                });
            }
            if (languageButton != null)
            {
                languageButton.onClick.RemoveAllListeners();
                languageButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    GameLanguage next = LocalizationService.CurrentLanguage == GameLanguage.ZhHans
                        ? GameLanguage.En
                        : GameLanguage.ZhHans;
                    SettingsService.SetLanguage(next, save: true);
                });
            }
            if (replayTutorialButton != null)
            {
                replayTutorialButton.onClick.RemoveAllListeners();
                replayTutorialButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    SettingsService.MarkTutorialCompleted(false, save: true);
                    DiegeticTutorialController tut = FindAnyObjectByType<DiegeticTutorialController>();
                    if (tut != null)
                    {
                        tut.ResetAndShowForReplay();
                    }
                    RefreshUI();
                });
            }
            if (resetDefaultsButton != null)
            {
                resetDefaultsButton.onClick.RemoveAllListeners();
                resetDefaultsButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    SettingsService.ResetToDefaults(applyDisplay: true);
                });
            }
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() =>
                {
                    GameEventBus.RaiseUiClickTriggered();
                    SettingsService.Save();
                    HideImmediate();
                    OnBackRequested?.Invoke();
                });
            }
        }

        public void Open()
        {
            _isOpen = true;
            SettingsService.LoadIfNeeded();
            if (rootPanel != null) rootPanel.SetActive(true);
            RefreshUI();
            FocusDefaultControl();
        }

        public void HideImmediate()
        {
            _isOpen = false;
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        public void FocusDefaultControl()
        {
            if (EventSystem.current == null) return;
            if (backButton != null && backButton.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(backButton.gameObject);
            }
            else if (masterSlider != null && masterSlider.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(masterSlider.gameObject);
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (IsOpen) RefreshUI();
        }

        private void HandleSettingsChanged()
        {
            if (IsOpen) RefreshUI();
        }

        public void RefreshUI()
        {
            _suppressCallbacks = true;
            if (masterSlider != null) masterSlider.value = SettingsService.MasterVolume;
            if (bgmSlider != null) bgmSlider.value = SettingsService.BgmVolume;
            if (sfxSlider != null) sfxSlider.value = SettingsService.SfxVolume;
            if (brightnessSlider != null) brightnessSlider.value = SettingsService.BrightnessOffset;
            _suppressCallbacks = false;

            if (titleText != null) titleText.text = LocalizationService.Get("SET_TITLE");
            if (masterLabel != null) masterLabel.text = LocalizationService.Get("SET_MASTER_VOL");
            if (bgmLabel != null) bgmLabel.text = LocalizationService.Get("SET_BGM_VOL");
            if (sfxLabel != null) sfxLabel.text = LocalizationService.Get("SET_SFX_VOL");
            if (brightnessLabel != null) brightnessLabel.text = LocalizationService.Get("SET_BRIGHTNESS");

            if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(SettingsService.MasterVolume * 100f)}%";
            if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(SettingsService.BgmVolume * 100f)}%";
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(SettingsService.SfxVolume * 100f)}%";
            if (brightnessValueText != null)
            {
                int pct = Mathf.RoundToInt(SettingsService.BrightnessOffset * 100f);
                brightnessValueText.text = pct >= 0 ? $"+{pct}%" : $"{pct}%";
            }

            if (displayModeLabel != null)
            {
                if (SettingsService.FullScreen)
                {
                    displayModeLabel.text = LocalizationService.Get("SET_DISP_FULLSCREEN");
                }
                else
                {
                    SettingsService.GetResolution(SettingsService.ResolutionIndex, out int w, out int h);
                    displayModeLabel.text = LocalizationService.Format("SET_DISP_WINDOWED_FMT", w, h);
                }
            }

            if (screenShakeLabel != null)
            {
                screenShakeLabel.text = SettingsService.ScreenShakeEnabled
                    ? LocalizationService.Get("SET_SHAKE_ON")
                    : LocalizationService.Get("SET_SHAKE_OFF");
            }

            if (languageLabel != null)
            {
                languageLabel.text = LocalizationService.Get("MENU_LANG_BTN");
            }

            if (replayTutorialLabel != null)
            {
                replayTutorialLabel.text = SettingsService.TutorialCompleted
                    ? LocalizationService.Get("SET_TUTORIAL_REPLAY")
                    : LocalizationService.Get("SET_TUTORIAL_ARMED");
            }

            if (resetDefaultsLabel != null) resetDefaultsLabel.text = LocalizationService.Get("SET_RESET");
            if (backLabel != null) backLabel.text = LocalizationService.Get("SET_BACK");
        }
    }
}
