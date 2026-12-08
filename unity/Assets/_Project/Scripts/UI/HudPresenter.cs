using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloodDebt.UI
{
    /// <summary>
    /// Screen-Space Overlay HUD presenter rendering player vitals, blood shield, Blood Debt bar,
    /// 3 Silver Bullets, Gold, owned Relics, Stage/Seed indicator, prompts, and Victory/Defeat banner.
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
        [SerializeField] private TextMeshProUGUI stageSeedText;
        [SerializeField] private TextMeshProUGUI relicsText;
        [SerializeField] private GameObject promptContainer;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private GameObject endBannerPanel;
        [SerializeField] private TextMeshProUGUI endBannerTitleText;
        [SerializeField] private TextMeshProUGUI endBannerSubText;
        [SerializeField] private UnityEngine.UI.Button endRestartButton;
        [SerializeField] private UnityEngine.UI.Button endMainMenuButton;

        private float _targetHpFrac = 1f;
        private float _displayHpFrac = 1f;
        private float _promptTimerSec;
        private int _currentStacks;
        private float _currentHp = 100f;
        private float _maxHp = 100f;
        private float _currentShieldHp;
        private bool _drainFrozen;
        private PlayerForm _currentForm = PlayerForm.Mordecai;

        private TMP_FontAsset _runtimeClonedFont;
        private TMP_FontAsset _runtimeCjkFallback;
        private DualFormHFSM _player;
        private RunSessionController _session;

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
            BindEndBannerButtons();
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
            UnityEngine.UI.Button menuBtn = null)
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
            stageSeedText = stageSeedTxt;
            relicsText = relicsTxt;
            promptContainer = promptBox;
            promptText = promptTxt;
            endBannerPanel = endPanel;
            endBannerTitleText = endTitle;
            endBannerSubText = endSub;
            endRestartButton = restartBtn;
            endMainMenuButton = menuBtn;
            BindEndBannerButtons();
        }

        private void BindEndBannerButtons()
        {
            if (endRestartButton != null)
            {
                endRestartButton.onClick.RemoveAllListeners();
                endRestartButton.onClick.AddListener(() =>
                {
                    if (_session == null) _session = Object.FindAnyObjectByType<RunSessionController>();
                    if (_session != null) _session.StartOrRestartRun();
                });
            }
            if (endMainMenuButton != null)
            {
                endMainMenuButton.onClick.RemoveAllListeners();
                endMainMenuButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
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
                string shieldSuffix = _currentShieldHp > 0.5f ? $" (+护盾{Mathf.CeilToInt(_currentShieldHp)})" : string.Empty;
                string suffix = _currentForm == PlayerForm.Viego
                    ? (_drainFrozen ? " [止血锁]" : " [失血中]")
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

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            if (stageSeedText == null) return;
            string actName = themeId == ThemeId.T01_OuterWall
                ? "雨夜外城"
                : (themeId == ThemeId.T02_BloodFortress ? "血染要塞" : "炼金地窖");
            stageSeedText.text = $"第 {stageIndex + 1}/{totalStages} 幕 · {actName} | Seed: {seed}";
        }

        private void HandleRelicsChanged()
        {
            if (relicsText == null) return;
            if (_player == null) _player = Object.FindAnyObjectByType<DualFormHFSM>();
            if (_player == null || _player.RelicInventory == null)
            {
                relicsText.text = "圣物: 无";
                return;
            }

            PlayerRelicInventory inv = _player.RelicInventory;
            int lv0 = inv.GetLevel(RelicId.OverloadShatter);
            int lv1 = inv.GetLevel(RelicId.PiercingSilver);
            int lv2 = inv.GetLevel(RelicId.BoilingBloodwave);
            if (lv0 + lv1 + lv2 == 0)
            {
                relicsText.text = "圣物: 尚未解锁（探索高台或祭坛获取）";
                return;
            }

            string txt = "圣物: ";
            bool first = true;
            if (lv0 > 0) { txt += $"过载爆裂 Lv.{lv0}"; first = false; }
            if (lv1 > 0) { txt += (first ? "" : " · ") + $"贯通银弹 Lv.{lv1}"; first = false; }
            if (lv2 > 0) { txt += (first ? "" : " · ") + $"沸血波纹 Lv.{lv2}"; }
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
            if (endBannerPanel == null) return;
            if (phase == RunPhase.Playing || phase == RunPhase.AltarSanctuary)
            {
                endBannerPanel.SetActive(false);
                return;
            }

            endBannerPanel.SetActive(true);
            if (endBannerTitleText != null)
            {
                endBannerTitleText.text = phase == RunPhase.Victory ? "圣油重燃 · 征途胜利" : "血竭而亡 · 重陷长夜";
                endBannerTitleText.color = phase == RunPhase.Victory
                    ? new Color(1.0f, 0.80f, 0.36f, 1f)
                    : new Color(0.92f, 0.18f, 0.24f, 1f);
            }
            if (endBannerSubText != null)
            {
                if (_session == null) _session = Object.FindAnyObjectByType<RunSessionController>();
                int seed = _session != null ? _session.CurrentRunSeed : RunLaunchConfig.DefaultSeed;
                endBannerSubText.text = phase == RunPhase.Victory
                    ? $"种子 {seed} 通关成功！按 [R] 重新开始或点击下方按钮"
                    : $"种子 {seed} 征途中断 — 按 [R] 立即重置";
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
