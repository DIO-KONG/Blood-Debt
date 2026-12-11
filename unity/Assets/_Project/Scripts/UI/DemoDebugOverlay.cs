using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BloodDebt.UI
{
    /// <summary>
    /// Classroom &amp; Showcase Debug Overlay (GDD Vol.3 §4.3 &amp; Vol.5 M5):
    /// F1: +5 Blood Debt | F2: Toggle 2D Normal-Map Lighting vs Flat Comparison |
    /// F3: Reset Lantern, Full HP &amp; 5/5 Silver Bullets | F4: Cycle Next Theme Stage |
    /// F5: Grant/Upgrade all 3 Relics + 200 Gold | F9: Collapse/Expand overlay panel.
    /// </summary>
    public class DemoDebugOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private UnityEngine.UI.Button f1Button;
        [SerializeField] private TextMeshProUGUI f1Label;
        [SerializeField] private UnityEngine.UI.Button f2Button;
        [SerializeField] private TextMeshProUGUI f2Label;
        [SerializeField] private UnityEngine.UI.Button f3Button;
        [SerializeField] private TextMeshProUGUI f3Label;
        [SerializeField] private UnityEngine.UI.Button f4Button;
        [SerializeField] private TextMeshProUGUI f4Label;
        [SerializeField] private UnityEngine.UI.Button f5Button;
        [SerializeField] private TextMeshProUGUI f5Label;

        private DualFormHFSM _player;
        private BloodDebtSystem _debt;
        private RunSessionController _session;
        private bool _isPanelVisible = true;

        public bool IsPanelVisible => _isPanelVisible;

        public void WireReferences(
            GameObject root,
            TextMeshProUGUI header,
            UnityEngine.UI.Button btnF1, TextMeshProUGUI lblF1,
            UnityEngine.UI.Button btnF2, TextMeshProUGUI lblF2,
            UnityEngine.UI.Button btnF3, TextMeshProUGUI lblF3,
            UnityEngine.UI.Button btnF4, TextMeshProUGUI lblF4,
            UnityEngine.UI.Button btnF5, TextMeshProUGUI lblF5)
        {
            panelRoot = root;
            headerText = header;
            f1Button = btnF1;
            f1Label = lblF1;
            f2Button = btnF2;
            f2Label = lblF2;
            f3Button = btnF3;
            f3Label = lblF3;
            f4Button = btnF4;
            f4Label = lblF4;
            f5Button = btnF5;
            f5Label = lblF5;

            BindButtons();
            RefreshLabels();
        }

        private void Awake()
        {
            ResolveSceneActors();
            BindButtons();
        }

        private void OnEnable()
        {
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            GameEventBus.OnLightingComparisonModeChanged += HandleLightingComparisonChanged;
            RefreshLabels();
        }

        private void Start()
        {
            ResolveSceneActors();
            RefreshLabels();
        }

        private void OnDisable()
        {
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            GameEventBus.OnLightingComparisonModeChanged -= HandleLightingComparisonChanged;
        }

        private void ResolveSceneActors()
        {
            if (_player == null) _player = Object.FindAnyObjectByType<DualFormHFSM>();
            if (_debt == null && _player != null) _debt = _player.GetComponent<BloodDebtSystem>();
            if (_session == null) _session = Object.FindAnyObjectByType<RunSessionController>();
        }

        private void BindButtons()
        {
            BindSingle(f1Button, TriggerF1AddBloodDebt);
            BindSingle(f2Button, TriggerF2ToggleLightingComparison);
            BindSingle(f3Button, TriggerF3ResetLanternAndAmmo);
            BindSingle(f4Button, TriggerF4JumpNextTheme);
            BindSingle(f5Button, TriggerF5GrantOrUpgradeAllRelics);
        }

        private static void BindSingle(UnityEngine.UI.Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f1Key.wasPressedThisFrame) TriggerF1AddBloodDebt();
            if (kb.f2Key.wasPressedThisFrame) TriggerF2ToggleLightingComparison();
            if (kb.f3Key.wasPressedThisFrame) TriggerF3ResetLanternAndAmmo();
            if (kb.f4Key.wasPressedThisFrame) TriggerF4JumpNextTheme();
            if (kb.f5Key.wasPressedThisFrame) TriggerF5GrantOrUpgradeAllRelics();
            if (kb.f9Key.wasPressedThisFrame) TogglePanelVisibility();
        }

        public void TogglePanelVisibility()
        {
            _isPanelVisible = !_isPanelVisible;
            if (panelRoot != null)
            {
                panelRoot.SetActive(_isPanelVisible);
            }
        }

        public void TriggerF1AddBloodDebt()
        {
            ResolveSceneActors();
            if (_debt == null) return;
            GameEventBus.RaiseUiClickTriggered();
            _debt.AddStacks(5, allowOverflow: true);
            GameEventBus.RaisePromptChanged(LocalizationService.Format("DEMO_PROMPT_F1", _debt.CurrentStacks), 2.2f);
        }

        public void TriggerF2ToggleLightingComparison()
        {
            GameEventBus.RaiseUiClickTriggered();
            bool nextFlat = !GameEventBus.IsLightingComparisonModeActive;
            GameEventBus.SetLightingComparisonMode(nextFlat);
            GameEventBus.RaisePromptChanged(
                LocalizationService.Get(nextFlat ? "DEMO_PROMPT_F2_FLAT" : "DEMO_PROMPT_F2_LIT"),
                2.8f);
            RefreshLabels();
        }

        public void TriggerF3ResetLanternAndAmmo()
        {
            ResolveSceneActors();
            if (_player == null) return;
            GameEventBus.RaiseUiClickTriggered();
            _player.DebugResetLanternAndRefillAll();
            GameEventBus.RaisePromptChanged(LocalizationService.Get("DEMO_PROMPT_F3"), 2.4f);
        }

        public void TriggerF4JumpNextTheme()
        {
            ResolveSceneActors();
            if (_session == null) return;
            GameEventBus.RaiseUiClickTriggered();
            ThemeId nextTheme = _session.DebugCycleToNextThemeStage();
            string actKey = nextTheme == ThemeId.T03_AlchemicalCrypt
                ? "MENU_THEME_01"
                : (nextTheme == ThemeId.T02_BloodFortress ? "MENU_THEME_02" : "MENU_THEME_03");
            GameEventBus.RaisePromptChanged(
                LocalizationService.Format("DEMO_PROMPT_F4", LocalizationService.Get(actKey)),
                2.6f);
        }

        public void TriggerF5GrantOrUpgradeAllRelics()
        {
            ResolveSceneActors();
            if (_player == null || _player.RelicInventory == null) return;
            GameEventBus.RaiseUiClickTriggered();

            PlayerRelicInventory inv = _player.RelicInventory;
            int minLv = Mathf.Min(
                inv.GetLevel(RelicId.OverloadShatter),
                Mathf.Min(inv.GetLevel(RelicId.PiercingSilver), inv.GetLevel(RelicId.BoilingBloodwave)));
            int targetLv = Mathf.Clamp(minLv + 1, 1, 3);

            inv.ForceSetLevelForTest(RelicId.OverloadShatter, targetLv);
            inv.ForceSetLevelForTest(RelicId.PiercingSilver, targetLv);
            inv.ForceSetLevelForTest(RelicId.BoilingBloodwave, targetLv);
            _player.GrantGoldForTest(200);

            GameEventBus.RaisePromptChanged(LocalizationService.Format("DEMO_PROMPT_F5", targetLv), 2.6f);
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshLabels();
        }

        private void HandleLightingComparisonChanged(bool _)
        {
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            if (headerText != null) headerText.text = LocalizationService.Get("DEMO_PANEL_TITLE");
            if (f1Label != null) f1Label.text = LocalizationService.Get("DEMO_F1_BTN");
            if (f2Label != null)
            {
                f2Label.text = LocalizationService.Get(
                    GameEventBus.IsLightingComparisonModeActive ? "DEMO_F2_FLAT" : "DEMO_F2_LIT");
            }
            if (f3Label != null) f3Label.text = LocalizationService.Get("DEMO_F3_BTN");
            if (f4Label != null) f4Label.text = LocalizationService.Get("DEMO_F4_BTN");
            if (f5Label != null) f5Label.text = LocalizationService.Get("DEMO_F5_BTN");
        }
    }
}
