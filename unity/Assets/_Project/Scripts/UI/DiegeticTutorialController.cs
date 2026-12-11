using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace BloodDebt.UI
{
    /// <summary>
    /// Non-blocking 60-second diegetic tutorial ribbon shown only on a player's first Act I run
    /// (unless manually replayed from Settings). Guides movement/combat, building 8 Blood Debt,
    /// shattering lantern &amp; breaching doors, and reclaiming the Sacred Altar.
    /// </summary>
    public class DiegeticTutorialController : MonoBehaviour
    {
        [SerializeField] private GameObject tutorialPanel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI stepBadgeText;
        [SerializeField] private TextMeshProUGUI bodyText;

        private DualFormHFSM _player;
        private IntroSequencePresenter _intro;
        private float _startX;
        private bool _hasFiredOrSlashed;
        private bool _isActiveForRun;
        private int _currentStep = -1;
        private float _stepElapsedSec;
        private RunPhase _runPhase = RunPhase.Playing;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public int CurrentStep => _currentStep;
        public bool IsTutorialVisible => tutorialPanel != null && tutorialPanel.activeSelf;

        private void Awake()
        {
            SettingsService.LoadIfNeeded();
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            HideImmediate();
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            GameEventBus.OnBloodDebtChanged += HandleBloodDebtChanged;
            GameEventBus.OnLanternShattered += HandleLanternShattered;
            GameEventBus.OnAltarReached += HandleAltarReached;
            GameEventBus.OnInputDeviceChanged += HandleDeviceChanged;
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            CombatFeedbackBus.OnPlayerAttackStarted += HandlePlayerAttack;
            CombatFeedbackBus.OnFlintlockFired += HandleFlintlockFired;
            CombatFeedbackBus.OnDoorBreached += HandleDoorBreached;
        }

        private void OnDisable()
        {
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            GameEventBus.OnBloodDebtChanged -= HandleBloodDebtChanged;
            GameEventBus.OnLanternShattered -= HandleLanternShattered;
            GameEventBus.OnAltarReached -= HandleAltarReached;
            GameEventBus.OnInputDeviceChanged -= HandleDeviceChanged;
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            CombatFeedbackBus.OnPlayerAttackStarted -= HandlePlayerAttack;
            CombatFeedbackBus.OnFlintlockFired -= HandleFlintlockFired;
            CombatFeedbackBus.OnDoorBreached -= HandleDoorBreached;
        }

        public void WireReferences(GameObject panel, CanvasGroup group, TextMeshProUGUI badgeTxt, TextMeshProUGUI bodyTxt)
        {
            tutorialPanel = panel;
            canvasGroup = group;
            stepBadgeText = badgeTxt;
            bodyText = bodyTxt;
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            HideImmediate();
        }

        public void ResetAndShowForReplay()
        {
            SettingsService.MarkTutorialCompleted(false, save: true);
            BeginFromStart();
        }

        public void CompleteTutorialNow()
        {
            SettingsService.MarkTutorialCompleted(true, save: true);
            _isActiveForRun = false;
            _currentStep = 4;
            HideImmediate();
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            SettingsService.LoadIfNeeded();
            if (stageIndex == 0 && !SettingsService.TutorialCompleted)
            {
                BeginFromStart();
            }
            else if (stageIndex > 0)
            {
                _isActiveForRun = false;
                HideImmediate();
            }
        }

        private void BeginFromStart()
        {
            if (_player == null) _player = FindAnyObjectByType<DualFormHFSM>();
            if (_intro == null) _intro = FindAnyObjectByType<IntroSequencePresenter>();
            _startX = _player != null ? _player.transform.position.x : 0f;
            _hasFiredOrSlashed = false;
            _isActiveForRun = true;
            _runPhase = RunPhase.Playing;
            SetStep(0);
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            _runPhase = phase;
            if (phase != RunPhase.Playing)
            {
                HideImmediate();
            }
            else if (_isActiveForRun && _currentStep >= 0 && _currentStep <= 3)
            {
                RefreshCurrentStepText();
            }
        }

        private void HandlePlayerAttack(PlayerForm form, PlayerActionState state, Vector2 pos, int dir)
        {
            _hasFiredOrSlashed = true;
        }

        private void HandleFlintlockFired(Vector2 muzzle, Vector2 dir)
        {
            _hasFiredOrSlashed = true;
        }

        private void HandleBloodDebtChanged(int stacks, int maxStacks, bool isAwakened)
        {
            if (_isActiveForRun && _currentStep <= 1 && (isAwakened || stacks >= 8))
            {
                SetStep(2);
            }
        }

        private void HandleLanternShattered(int stacks, bool isForced)
        {
            if (_isActiveForRun && _currentStep <= 1)
            {
                SetStep(2);
            }
            else if (_isActiveForRun && _currentStep == 2)
            {
                SetStep(3);
            }
        }

        private void HandleDoorBreached(DoorBreachContext ctx)
        {
            if (_isActiveForRun && _currentStep <= 2)
            {
                SetStep(3);
            }
        }

        private void HandleAltarReached(ThemeId completedTheme)
        {
            if (_isActiveForRun)
            {
                CompleteTutorialNow();
            }
        }

        private void HandleDeviceChanged(bool _)
        {
            if (_isActiveForRun && IsTutorialVisible) RefreshCurrentStepText();
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (_isActiveForRun && IsTutorialVisible) RefreshCurrentStepText();
        }

        private void Update()
        {
            if (!_isActiveForRun || _runPhase != RunPhase.Playing || GameEventBus.IsGamePaused)
            {
                return;
            }

            if (_intro == null) _intro = FindAnyObjectByType<IntroSequencePresenter>();
            bool introActive = _intro != null && _intro.IsIntroActive;
            if (introActive)
            {
                if (tutorialPanel != null && tutorialPanel.activeSelf) tutorialPanel.SetActive(false);
                return;
            }

            if (tutorialPanel != null && !tutorialPanel.activeSelf && _currentStep >= 0 && _currentStep <= 3)
            {
                tutorialPanel.SetActive(true);
                RefreshCurrentStepText();
            }

            _stepElapsedSec += Time.deltaTime;
            if (_currentStep == 0)
            {
                if (_player == null) _player = FindAnyObjectByType<DualFormHFSM>();
                float distMoved = _player != null ? Mathf.Abs(_player.transform.position.x - _startX) : 0f;
                if ((distMoved >= 2.5f && _hasFiredOrSlashed) || _stepElapsedSec >= 14f)
                {
                    SetStep(1);
                }
            }
        }

        private void SetStep(int step)
        {
            _currentStep = step;
            _stepElapsedSec = 0f;
            if (tutorialPanel != null && _runPhase == RunPhase.Playing)
            {
                bool introBlocking = _intro != null && _intro.IsIntroActive;
                tutorialPanel.SetActive(!introBlocking && step >= 0 && step <= 3);
            }
            RefreshCurrentStepText();
        }

        private void HideImmediate()
        {
            if (tutorialPanel != null) tutorialPanel.SetActive(false);
        }

        private void RefreshCurrentStepText()
        {
            if (_currentStep < 0 || _currentStep > 3) return;
            if (stepBadgeText != null)
            {
                stepBadgeText.text = LocalizationService.Format("TUT_BADGE_FMT", _currentStep + 1, 4);
            }
            if (bodyText != null)
            {
                string suffix = GameEventBus.IsUsingGamepad ? "PAD" : "KBM";
                string key = $"TUT_STEP_{_currentStep}_{suffix}";
                bodyText.text = LocalizationService.Get(key);
            }
        }
    }
}
