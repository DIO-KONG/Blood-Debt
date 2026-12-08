using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloodDebt.UI
{
    /// <summary>
    /// Title Menu presenter: selects Full Three-Theme Run vs Single-Stage Showcase Mode,
    /// deterministic RNG Seed, and launches Gameplay_Run.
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

        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public RunGameMode SelectedMode { get; private set; } = RunGameMode.FullThreeThemeRun;
        public ThemeId SelectedShowcaseTheme { get; private set; } = ThemeId.T01_OuterWall;
        public int CurrentSeed { get; private set; } = RunLaunchConfig.DefaultSeed;

        private static readonly Color ActiveBtnColor = new Color(0.76f, 0.20f, 0.26f, 1f);
        private static readonly Color InactiveBtnColor = new Color(0.18f, 0.20f, 0.26f, 0.92f);

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            BindListeners();
            SetMode(RunGameMode.FullThreeThemeRun);
            SetSeed(RunLaunchConfig.IsConfigured ? RunLaunchConfig.Seed : RunLaunchConfig.DefaultSeed);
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
            TextMeshProUGUI summaryTxt)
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
            BindListeners();
            RefreshVisuals();
        }

        private void BindListeners()
        {
            if (fullRunModeButton != null)
            {
                fullRunModeButton.onClick.RemoveAllListeners();
                fullRunModeButton.onClick.AddListener(() => SetMode(RunGameMode.FullThreeThemeRun));
            }
            if (showcaseModeButton != null)
            {
                showcaseModeButton.onClick.RemoveAllListeners();
                showcaseModeButton.onClick.AddListener(() => SetMode(RunGameMode.SingleStageShowcase));
            }
            if (showcaseThemeButtons != null)
            {
                for (int i = 0; i < showcaseThemeButtons.Length; i++)
                {
                    if (showcaseThemeButtons[i] == null) continue;
                    ThemeId theme = (ThemeId)i;
                    showcaseThemeButtons[i].onClick.RemoveAllListeners();
                    showcaseThemeButtons[i].onClick.AddListener(() => SetShowcaseTheme(theme));
                }
            }
            if (randomSeedButton != null)
            {
                randomSeedButton.onClick.RemoveAllListeners();
                randomSeedButton.onClick.AddListener(RollRandomSeed);
            }
            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveAllListeners();
                startGameButton.onClick.AddListener(LaunchGameplayRun);
            }
            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(Application.Quit);
            }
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
            if (seedInputField != null && int.TryParse(seedInputField.text, out int parsed))
            {
                CurrentSeed = parsed;
            }

            if (SelectedMode == RunGameMode.FullThreeThemeRun)
            {
                RunLaunchConfig.ConfigureFullRun(CurrentSeed);
            }
            else
            {
                RunLaunchConfig.ConfigureShowcase(SelectedShowcaseTheme, CurrentSeed);
            }

            SceneManager.LoadScene("Gameplay_Run", LoadSceneMode.Single);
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
                    SetButtonHighlight(showcaseThemeButtons[i], (int)SelectedShowcaseTheme == i);
                }
            }

            if (modeSummaryText != null)
            {
                if (SelectedMode == RunGameMode.FullThreeThemeRun)
                {
                    modeSummaryText.text = $"模式：完整三主题征途（外城 → 血要塞 → 炼金地窖） | 种子: {CurrentSeed}";
                }
                else
                {
                    string act = SelectedShowcaseTheme == ThemeId.T01_OuterWall
                        ? "Theme 01 · 雨夜外城"
                        : (SelectedShowcaseTheme == ThemeId.T02_BloodFortress ? "Theme 02 · 血染要塞" : "Theme 03 · 炼金地窖");
                    modeSummaryText.text = $"模式：单关速通演示（{act}） | 种子: {CurrentSeed}";
                }
            }
        }

        private static void SetButtonHighlight(UnityEngine.UI.Button btn, bool active)
        {
            if (btn == null) return;
            UnityEngine.UI.Image img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.color = active ? ActiveBtnColor : InactiveBtnColor;
            }
        }
    }
}
