using BloodDebt.Core;
using TMPro;
using UnityEngine;

namespace BloodDebt.UI
{
    /// <summary>
    /// Non-blocking dual-color parasitic whisper presenter enforcing a 12-second global cooldown
    /// for combat barks while allowing priority stage monologues and altar reclaim quotes.
    /// Colors: Mordecai #E6ECF5, Viego #E5243B, Mirror #F2A93B.
    /// </summary>
    public class MicroBarkPresenter : MonoBehaviour
    {
        public const float CombatBarkCooldownSec = 12.0f;

        [SerializeField] private GameObject barkPanel;
        [SerializeField] private CanvasGroup barkCanvasGroup;
        [SerializeField] private TextMeshProUGUI speakerTagText;
        [SerializeField] private TextMeshProUGUI barkBodyText;
        [SerializeField] private IntroSequencePresenter introPresenter;

        private static readonly Color MordecaiColor = new Color(0.902f, 0.925f, 0.961f, 1f); // #E6ECF5
        private static readonly Color ViegoColor = new Color(0.898f, 0.141f, 0.231f, 1f);    // #E5243B
        private static readonly Color MirrorColor = new Color(0.949f, 0.663f, 0.231f, 1f);   // #F2A93B

        private float _lastCombatBarkUnscaled = -999f;
        private float _displayTimerSec;
        private float _pendingFollowUpTimerSec;
        private string _pendingFollowUpKey;
        private int _debtReadyToggle;
        private int _weakFormToggle;
        private int _chestSmashToggle;
        private int _prevDebtStacks;
        private PlayerForm _currentForm = PlayerForm.Mordecai;
        private ThemeId _currentThemeId = ThemeId.T03_AlchemicalCrypt;

        public string CurrentBarkKey { get; private set; } = string.Empty;
        public bool IsShowingBark => _displayTimerSec > 0f && !string.IsNullOrEmpty(CurrentBarkKey);

        private void Awake()
        {
            if (introPresenter == null) introPresenter = GetComponent<IntroSequencePresenter>();
            HideImmediate();
        }

        private void OnEnable()
        {
            GameEventBus.OnFormChanged += HandleFormChanged;
            GameEventBus.OnBloodDebtChanged += HandleBloodDebtChanged;
            GameEventBus.OnLanternShattered += HandleLanternShattered;
            GameEventBus.OnChestSmashed += HandleChestSmashed;
            GameEventBus.OnAltarReached += HandleAltarReached;
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
            CombatFeedbackBus.OnDoorBreached += HandleDoorBreached;
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            if (introPresenter != null)
            {
                introPresenter.OnIntroCompleted += HandleIntroCompleted;
            }
        }

        private void OnDisable()
        {
            GameEventBus.OnFormChanged -= HandleFormChanged;
            GameEventBus.OnBloodDebtChanged -= HandleBloodDebtChanged;
            GameEventBus.OnLanternShattered -= HandleLanternShattered;
            GameEventBus.OnChestSmashed -= HandleChestSmashed;
            GameEventBus.OnAltarReached -= HandleAltarReached;
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
            CombatFeedbackBus.OnDoorBreached -= HandleDoorBreached;
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            if (introPresenter != null)
            {
                introPresenter.OnIntroCompleted -= HandleIntroCompleted;
            }
        }

        public void WireReferences(
            GameObject panel,
            CanvasGroup group,
            TextMeshProUGUI speakerTag,
            TextMeshProUGUI body,
            IntroSequencePresenter intro = null)
        {
            if (introPresenter != null) introPresenter.OnIntroCompleted -= HandleIntroCompleted;
            barkPanel = panel;
            barkCanvasGroup = group;
            speakerTagText = speakerTag;
            barkBodyText = body;
            if (intro != null) introPresenter = intro;
            if (isActiveAndEnabled && introPresenter != null)
            {
                introPresenter.OnIntroCompleted += HandleIntroCompleted;
            }
            HideImmediate();
        }

        public void ResetCooldownForTest()
        {
            _lastCombatBarkUnscaled = -999f;
            _pendingFollowUpTimerSec = 0f;
            _pendingFollowUpKey = null;
        }

        private static string GetStageEnterBarkKey(ThemeId themeId)
        {
            switch (themeId)
            {
                case ThemeId.T03_AlchemicalCrypt: return "STAGE_T03_ENTER";
                case ThemeId.T01_OuterWall: return "STAGE_T01_ENTER";
                default: return "STAGE_T02_ENTER";
            }
        }

        private void HandleIntroCompleted()
        {
            TriggerBark(GetStageEnterBarkKey(_currentThemeId), bypassCooldown: true, durationSec: 4.2f);
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            _prevDebtStacks = 0;
            _currentForm = PlayerForm.Mordecai;
            _currentThemeId = themeId;
            _pendingFollowUpTimerSec = 0f;
            _pendingFollowUpKey = null;
            if (stageIndex >= 1)
            {
                TriggerBark(GetStageEnterBarkKey(themeId), bypassCooldown: true, durationSec: 4.4f);
            }
        }

        private void HandleFormChanged(PlayerForm form)
        {
            _currentForm = form;
        }

        private void HandleBloodDebtChanged(int stacks, int maxStacks, bool isAwakened)
        {
            if (_currentForm == PlayerForm.Mordecai && _prevDebtStacks < 8 && stacks >= 8)
            {
                string key = (_debtReadyToggle++ % 2 == 0) ? "BARK_DEBT_READY_01" : "BARK_DEBT_READY_02";
                TriggerBark(key, bypassCooldown: false, durationSec: 4.0f);
            }
            _prevDebtStacks = stacks;
        }

        private void HandleLanternShattered(int stacks, bool isForcedLastStand)
        {
            if (isForcedLastStand)
            {
                TriggerBark("BARK_LAST_STAND", bypassCooldown: true, durationSec: 4.2f);
            }
            else if (stacks < 8)
            {
                string key = (_weakFormToggle++ % 2 == 0) ? "BARK_WEAK_FORM_01" : "BARK_WEAK_FORM_02";
                TriggerBark(key, bypassCooldown: false, durationSec: 4.0f);
            }
            else
            {
                if (TriggerBark("BARK_SHATTER_HIGH_M", bypassCooldown: false, durationSec: 1.55f))
                {
                    _pendingFollowUpKey = "BARK_SHATTER_HIGH_V";
                    _pendingFollowUpTimerSec = 1.60f;
                }
            }
        }

        private void HandleChestSmashed()
        {
            string key = (_chestSmashToggle++ % 2 == 0) ? "BARK_CHEST_SMASH_01" : "BARK_CHEST_SMASH_02";
            TriggerBark(key, bypassCooldown: false, durationSec: 3.6f);
        }

        private void HandleDoorBreached(DoorBreachContext ctx)
        {
            TriggerBark("BARK_DOOR_SLOWMO", bypassCooldown: false, durationSec: 3.8f);
        }

        private void HandleAltarReached(ThemeId completedTheme)
        {
            _pendingFollowUpTimerSec = 0f;
            _pendingFollowUpKey = null;
            TriggerBark("BARK_ALTAR_RECLAIM", bypassCooldown: true, durationSec: 3.5f);
        }

        public bool TriggerBark(string locKey, bool bypassCooldown, float durationSec = 3.8f)
        {
            if (string.IsNullOrEmpty(locKey)) return false;

            float now = Time.unscaledTime;
            if (!bypassCooldown && (now - _lastCombatBarkUnscaled) < CombatBarkCooldownSec)
            {
                return false;
            }

            if (!bypassCooldown)
            {
                _lastCombatBarkUnscaled = now;
            }

            CurrentBarkKey = locKey;
            _displayTimerSec = Mathf.Max(1.0f, durationSec);
            if (barkPanel != null) barkPanel.SetActive(true);
            if (barkCanvasGroup != null) barkCanvasGroup.alpha = 1f;
            RenderCurrentBark();
            return true;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (IsShowingBark)
            {
                RenderCurrentBark();
            }
        }

        private void RenderCurrentBark()
        {
            if (string.IsNullOrEmpty(CurrentBarkKey)) return;

            LocalizationEntry entry;
            bool hasEntry = LocalizationService.TryGetEntry(CurrentBarkKey, out entry);
            BarkSpeaker speaker = hasEntry ? entry.speaker : BarkSpeaker.Mirror;
            string body = LocalizationService.Get(CurrentBarkKey);

            Color speakerCol = speaker == BarkSpeaker.Mordecai
                ? MordecaiColor
                : (speaker == BarkSpeaker.Viego ? ViegoColor : MirrorColor);

            if (speakerTagText != null)
            {
                string tagKey = speaker == BarkSpeaker.Mordecai
                    ? "SPEAKER_MORDECAI"
                    : (speaker == BarkSpeaker.Viego ? "SPEAKER_VIEGO" : "SPEAKER_MIRROR");
                speakerTagText.text = LocalizationService.Get(tagKey);
                speakerTagText.color = speakerCol;
            }

            if (barkBodyText != null)
            {
                barkBodyText.text = body;
                barkBodyText.color = speakerCol;
            }
        }

        private void HideImmediate()
        {
            _displayTimerSec = 0f;
            CurrentBarkKey = string.Empty;
            if (barkPanel != null) barkPanel.SetActive(false);
            if (barkCanvasGroup != null) barkCanvasGroup.alpha = 0f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (!string.IsNullOrEmpty(_pendingFollowUpKey))
            {
                _pendingFollowUpTimerSec -= dt;
                if (_pendingFollowUpTimerSec <= 0f)
                {
                    string nextKey = _pendingFollowUpKey;
                    _pendingFollowUpKey = null;
                    TriggerBark(nextKey, bypassCooldown: true, durationSec: 3.6f);
                }
            }

            if (_displayTimerSec > 0f)
            {
                _displayTimerSec -= dt;
                if (barkCanvasGroup != null)
                {
                    barkCanvasGroup.alpha = _displayTimerSec < 0.45f ? Mathf.Clamp01(_displayTimerSec / 0.45f) : 1f;
                }
                if (_displayTimerSec <= 0f)
                {
                    HideImmediate();
                }
            }
        }
    }
}
