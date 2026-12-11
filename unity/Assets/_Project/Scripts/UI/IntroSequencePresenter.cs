using System;
using BloodDebt.Core;
using BloodDebt.Gameplay.Input;
using BloodDebt.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BloodDebt.UI
{
    /// <summary>
    /// 5-second skippable black-screen confrontation overlay at run start (INTRO_01 + INTRO_02).
    /// Non-blocking: never intercepts combat input and skips cleanly on [Space]/[Esc]/[Enter] or movement.
    /// </summary>
    public class IntroSequencePresenter : MonoBehaviour
    {
        [SerializeField] private GameObject introPanel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI line1Text;
        [SerializeField] private TextMeshProUGUI line2Text;
        [SerializeField] private TextMeshProUGUI skipHintText;
        [SerializeField] private UnityEngine.UI.Button skipButton;

        private PlayerInputStateMachine _input;
        private DualFormHFSM _player;
        private float _elapsedSec;
        private bool _line1Shown;
        private bool _line2Shown;
        private bool _isPlayingIntro;

        public bool IsIntroActive => _isPlayingIntro;
        public event Action OnIntroCompleted;

        private void Awake()
        {
            BindSkipButton();
            HideImmediate();
        }

        private void OnEnable()
        {
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
        }

        public void WireReferences(
            GameObject panel,
            CanvasGroup group,
            TextMeshProUGUI l1,
            TextMeshProUGUI l2,
            TextMeshProUGUI hint,
            UnityEngine.UI.Button skipBtn)
        {
            introPanel = panel;
            canvasGroup = group;
            line1Text = l1;
            line2Text = l2;
            skipHintText = hint;
            skipButton = skipBtn;
            BindSkipButton();
            HideImmediate();
        }

        private void BindSkipButton()
        {
            if (skipButton == null) return;
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(SkipIntro);
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            CutscenePlayerController cgPlayer = FindAnyObjectByType<CutscenePlayerController>(FindObjectsInactive.Include);
            if (cgPlayer != null && cgPlayer.IsPlaying)
            {
                HideImmediate();
                return;
            }

            if (stageIndex == 0 && !CutscenePlayerController.SuppressAutoPlayForTests &&
                cgPlayer != null && cgPlayer.TryGetScript(CutsceneId.Opening, out CutsceneScriptSO opening) &&
                opening.HasPlayableMedia)
            {
                HideImmediate();
                return;
            }

            if (stageIndex == 0)
            {
                BeginIntro();
            }
            else
            {
                HideImmediate();
            }
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            if (phase != RunPhase.Playing && _isPlayingIntro)
            {
                HideImmediate();
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshTexts();
        }

        public void BeginIntro()
        {
            if (_player == null) _player = FindAnyObjectByType<DualFormHFSM>();
            if (_input == null && _player != null) _input = _player.GetComponent<PlayerInputStateMachine>();

            _isPlayingIntro = true;
            _elapsedSec = 0f;
            _line1Shown = false;
            _line2Shown = false;

            if (introPanel != null) introPanel.SetActive(true);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = false;
            }
            if (line1Text != null)
            {
                line1Text.text = string.Empty;
                line1Text.color = new Color(0.902f, 0.925f, 0.961f, 1f); // #E6ECF5
            }
            if (line2Text != null)
            {
                line2Text.text = string.Empty;
                line2Text.color = new Color(0.898f, 0.141f, 0.231f, 1f); // #E5243B
            }
            RefreshTexts();
        }

        public void SkipIntro()
        {
            if (!_isPlayingIntro) return;
            GameEventBus.RaiseUiClickTriggered();
            FinishIntro();
        }

        private void FinishIntro()
        {
            _isPlayingIntro = false;
            if (introPanel != null) introPanel.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            OnIntroCompleted?.Invoke();
        }

        private void HideImmediate()
        {
            _isPlayingIntro = false;
            if (introPanel != null) introPanel.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        private void RefreshTexts()
        {
            if (skipHintText != null)
            {
                skipHintText.text = LocalizationService.Get("UI_INTRO_SKIP");
            }
            if (_line1Shown && line1Text != null)
            {
                line1Text.text = LocalizationService.Get("INTRO_01");
            }
            if (_line2Shown && line2Text != null)
            {
                line2Text.text = LocalizationService.Get("INTRO_02");
            }
        }

        private void Update()
        {
            if (!_isPlayingIntro) return;

            _elapsedSec += Time.unscaledDeltaTime;

            if (!_line1Shown && _elapsedSec >= 0.45f)
            {
                _line1Shown = true;
                if (line1Text != null) line1Text.text = LocalizationService.Get("INTRO_01");
                GameEventBus.RaiseIntroCueTriggered(1);
            }

            if (!_line2Shown && _elapsedSec >= 2.35f)
            {
                _line2Shown = true;
                if (line2Text != null) line2Text.text = LocalizationService.Get("INTRO_02");
                GameEventBus.RaiseIntroCueTriggered(2);
            }

            // Allow instant non-blocking skip via keyboard or player combat/move activity after brief settle
            if (_elapsedSec >= 0.12f)
            {
                if (Keyboard.current != null &&
                    (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                {
                    SkipIntro();
                    return;
                }

                if (_input != null &&
                    (_input.MoveAxis.sqrMagnitude > 0.04f ||
                     _input.Peek(PlayerInputCommand.Jump) ||
                     _input.Peek(PlayerInputCommand.PrimaryAttack) ||
                     _input.Peek(PlayerInputCommand.SecondaryAttack) ||
                     _input.Peek(PlayerInputCommand.DodgeDash) ||
                     _input.Peek(PlayerInputCommand.ShatterLantern) ||
                     _input.Peek(PlayerInputCommand.Interact)))
                {
                    FinishIntro();
                    return;
                }
            }

            if (_elapsedSec >= 4.20f && canvasGroup != null)
            {
                float fadeT = Mathf.Clamp01((_elapsedSec - 4.20f) / 0.80f);
                canvasGroup.alpha = 1f - fadeT;
            }

            if (_elapsedSec >= 5.00f)
            {
                FinishIntro();
            }
        }
    }
}
