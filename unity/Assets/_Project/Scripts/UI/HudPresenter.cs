using System.Collections.Generic;
using BloodDebt.Core;
using TMPro;
using UnityEngine;

namespace BloodDebt.UI
{
    /// <summary>
    /// Screen-Space Overlay HUD presenter rendering player vitals, Blood Debt bar, 3 Silver Bullets,
    /// Gold counter, combat prompts, and Victory/Defeat banner with runtime OS CJK TMP fallback.
    /// </summary>
    public class HudPresenter : MonoBehaviour
    {
        [SerializeField] private RectTransform hpFillRect;
        [SerializeField] private UnityEngine.UI.Image hpFillImage;
        [SerializeField] private TextMeshProUGUI hpValueText;
        [SerializeField] private TextMeshProUGUI formBadgeText;
        [SerializeField] private RectTransform debtFillRect;
        [SerializeField] private UnityEngine.UI.Image debtFillImage;
        [SerializeField] private TextMeshProUGUI debtText;
        [SerializeField] private UnityEngine.UI.Image[] bulletPips;
        [SerializeField] private TextMeshProUGUI goldText;
        [SerializeField] private GameObject promptContainer;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private GameObject endBannerPanel;
        [SerializeField] private TextMeshProUGUI endBannerTitleText;
        [SerializeField] private TextMeshProUGUI endBannerSubText;

        private float _targetHpFrac = 1f;
        private float _displayHpFrac = 1f;
        private float _promptTimerSec;
        private int _currentStacks;
        private PlayerForm _currentForm = PlayerForm.Mordecai;

        private TMP_FontAsset _runtimeClonedFont;
        private TMP_FontAsset _runtimeCjkFallback;

        private static readonly Color MordecaiHpColor = new Color(0.84f, 0.24f, 0.26f, 1f);
        private static readonly Color ViegoHpColor = new Color(0.96f, 0.14f, 0.24f, 1f);
        private static readonly Color FrozenHpColor = new Color(0.95f, 0.68f, 0.24f, 1f);
        private static readonly Color AwakenedDebtColor = new Color(0.94f, 0.16f, 0.26f, 1f);
        private static readonly Color UnawakenedDebtColor = new Color(0.55f, 0.22f, 0.28f, 1f);
        private static readonly Color BulletFullColor = new Color(0.92f, 0.95f, 1.0f, 1f);
        private static readonly Color BulletEmptyColor = new Color(0.22f, 0.24f, 0.28f, 0.75f);

        private void Awake()
        {
            InstallRuntimeCjkFallback();
        }

        private void OnEnable()
        {
            GameEventBus.OnFormChanged += HandleFormChanged;
            GameEventBus.OnHealthChanged += HandleHealthChanged;
            GameEventBus.OnBloodDebtChanged += HandleBloodDebtChanged;
            GameEventBus.OnAmmoChanged += HandleAmmoChanged;
            GameEventBus.OnGoldChanged += HandleGoldChanged;
            GameEventBus.OnPromptChanged += HandlePromptChanged;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnFormChanged -= HandleFormChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnBloodDebtChanged -= HandleBloodDebtChanged;
            GameEventBus.OnAmmoChanged -= HandleAmmoChanged;
            GameEventBus.OnGoldChanged -= HandleGoldChanged;
            GameEventBus.OnPromptChanged -= HandlePromptChanged;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
        }

        private void OnDestroy()
        {
            if (_runtimeCjkFallback != null) Destroy(_runtimeCjkFallback);
            if (_runtimeClonedFont != null) Destroy(_runtimeClonedFont);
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
            TextMeshProUGUI endSub)
        {
            hpFillRect = hpFillR;
            hpFillImage = hpFillImg;
            hpValueText = hpValTxt;
            formBadgeText = formTxt;
            debtFillRect = debtFillR;
            debtFillImage = debtFillImg;
            debtText = debtTxt;
            bulletPips = pips;
            goldText = goldTxt;
            promptContainer = promptBox;
            promptText = promptTxt;
            endBannerPanel = endPanel;
            endBannerTitleText = endTitle;
            endBannerSubText = endSub;
        }

        private void InstallRuntimeCjkFallback()
        {
            if (!Application.isPlaying) return;

            string[] osCandidates = { "PingFang SC", "Hiragino Sans GB", "Heiti SC", "STHeiti", "Arial Unicode MS", "Microsoft YaHei" };
            Font osFont = Font.CreateDynamicFontFromOSFont(osCandidates, 32);
            if (osFont == null) return;

            _runtimeCjkFallback = TMP_FontAsset.CreateFontAsset(osFont);
            if (_runtimeCjkFallback == null) return;

            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
            TMP_FontAsset baseFont = texts.Length > 0 && texts[0].font != null ? texts[0].font : TMP_Settings.defaultFontAsset;
            if (baseFont == null)
            {
                for (int i = 0; i < texts.Length; i++) texts[i].font = _runtimeCjkFallback;
                return;
            }

            // Clone in-memory so disk LiberationSans SDF.asset is never dirtied in Git.
            _runtimeClonedFont = Instantiate(baseFont);
            _runtimeClonedFont.fallbackFontAssetTable = new List<TMP_FontAsset>(baseFont.fallbackFontAssetTable ?? new List<TMP_FontAsset>())
            {
                _runtimeCjkFallback
            };

            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].font = _runtimeClonedFont;
            }
        }

        private void HandleFormChanged(PlayerForm form)
        {
            _currentForm = form;
            RefreshFormBadge();
        }

        private void HandleHealthChanged(float current, float max, bool drainFrozen)
        {
            _targetHpFrac = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;
            if (hpValueText != null)
            {
                string suffix = _currentForm == PlayerForm.Viego
                    ? (drainFrozen ? " [止血锁]" : " [失血中]")
                    : string.Empty;
                hpValueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.RoundToInt(max)}{suffix}";
            }
            if (hpFillImage != null)
            {
                hpFillImage.color = drainFrozen
                    ? FrozenHpColor
                    : (_currentForm == PlayerForm.Viego ? ViegoHpColor : MordecaiHpColor);
            }
        }

        private void HandleBloodDebtChanged(int stacks, int maxStacks, bool isAwakened)
        {
            _currentStacks = stacks;
            RefreshFormBadge();

            if (debtFillRect != null)
            {
                float frac = maxStacks > 0 ? Mathf.Clamp01((float)stacks / maxStacks) : 0f;
                debtFillRect.anchorMax = new Vector2(frac, 1f);
            }
            if (debtFillImage != null)
            {
                debtFillImage.color = isAwakened ? AwakenedDebtColor : UnawakenedDebtColor;
            }
            if (debtText != null)
            {
                string tag = isAwakened ? "【已苏醒·可破盾】" : "(需>=8层)";
                debtText.text = $"血债 {stacks}/{maxStacks} {tag}";
            }
        }

        private void HandleAmmoChanged(int current, int max)
        {
            if (bulletPips == null) return;
            for (int i = 0; i < bulletPips.Length; i++)
            {
                if (bulletPips[i] != null)
                {
                    bulletPips[i].color = i < current ? BulletFullColor : BulletEmptyColor;
                }
            }
        }

        private void HandleGoldChanged(int totalGold, int delta)
        {
            if (goldText != null)
            {
                goldText.text = $"金币: {totalGold} G";
            }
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
            if (endBannerPanel == null) return;
            if (phase == RunPhase.Playing)
            {
                endBannerPanel.SetActive(false);
                return;
            }

            endBannerPanel.SetActive(true);
            if (endBannerTitleText != null)
            {
                endBannerTitleText.text = phase == RunPhase.Victory ? "圣油重燃 · 防线突破" : "血竭而亡 · 重陷长夜";
                endBannerTitleText.color = phase == RunPhase.Victory
                    ? new Color(1.0f, 0.80f, 0.36f, 1f)
                    : new Color(0.92f, 0.18f, 0.24f, 1f);
            }
            if (endBannerSubText != null)
            {
                endBannerSubText.text = phase == RunPhase.Victory
                    ? "Theme 01 外城垂直切片通关！按 [R] 再次游玩"
                    : "按 [R] 立即重置 Theme 01 再次挑战";
            }
        }

        private void RefreshFormBadge()
        {
            if (formBadgeText == null) return;
            if (_currentForm == PlayerForm.Mordecai)
            {
                formBadgeText.text = "莫德凯 · 持灯压制";
                formBadgeText.color = new Color(1.0f, 0.78f, 0.42f, 1f);
            }
            else if (_currentStacks >= 8)
            {
                formBadgeText.text = $"佛耶戈 · 狂暴苏醒 ({_currentStacks}层)";
                formBadgeText.color = new Color(1.0f, 0.25f, 0.35f, 1f);
            }
            else
            {
                formBadgeText.text = $"佛耶戈 · 残魂羸弱 ({_currentStacks}层)";
                formBadgeText.color = new Color(0.82f, 0.48f, 0.56f, 1f);
            }
        }

        private void Update()
        {
            // Smooth HP bar interpolation without snapping
            if (hpFillRect != null && Mathf.Abs(_displayHpFrac - _targetHpFrac) > 0.001f)
            {
                _displayHpFrac = Mathf.MoveTowards(_displayHpFrac, _targetHpFrac, Time.unscaledDeltaTime * 3.5f);
                hpFillRect.anchorMax = new Vector2(_displayHpFrac, 1f);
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
    }
}
