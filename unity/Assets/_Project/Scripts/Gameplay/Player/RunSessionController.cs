using BloodDebt.Core;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Gameplay.Input;
using BloodDebt.Level;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Orchestrates seeded multi-theme runs (T01 -> T02 -> T03 streaming transitions or Single-Stage Showcase),
    /// parallax/ambient lighting swaps, PoolManager reclamation, and clean [R] restart.
    /// </summary>
    public class RunSessionController : MonoBehaviour
    {
        [SerializeField] private ChunkStitcher chunkStitcher;
        [SerializeField] private DualFormHFSM player;
        [SerializeField] private PlayerInputStateMachine playerInput;
        [SerializeField] private ParallaxController parallaxController;
        [SerializeField] private PoolManager poolManager;
        [SerializeField] private ThemeConfigSO[] themeConfigs;

        public ChunkStitcher Stitcher => chunkStitcher;
        public DualFormHFSM Player => player;
        public RunGameMode ActiveMode { get; private set; } = RunGameMode.FullThreeThemeRun;
        public int CurrentRunSeed { get; private set; } = RunLaunchConfig.DefaultSeed;
        public int ActiveOathTier { get; private set; }
        public int CurrentStageIndex { get; private set; }
        public int TotalStages => ActiveMode == RunGameMode.SingleStageShowcase ? 1 : (themeConfigs != null && themeConfigs.Length > 0 ? themeConfigs.Length : 1);
        public ThemeConfigSO CurrentThemeConfig { get; private set; }

        private ThemeId _showcaseTheme = ThemeId.T03_AlchemicalCrypt;
        private RunStatsTracker _statsTracker;
        private BossEncounterController _bossController;
        private bool _hasSettledCurrentRun;
        private bool _hasPlayedOpeningThisSession;

        private void Awake()
        {
            ResolveSceneDependencies();
        }

        private void OnEnable()
        {
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
        }

        private void Start()
        {
            if (RunLaunchConfig.IsConfigured)
            {
                StartNewRun(RunLaunchConfig.Seed, RunLaunchConfig.Mode, RunLaunchConfig.ShowcaseTheme);
            }
            else
            {
                StartNewRun(RunLaunchConfig.DefaultSeed, RunGameMode.FullThreeThemeRun, ThemeId.T03_AlchemicalCrypt);
            }
        }

        public void Configure(
            ChunkStitcher stitcher,
            DualFormHFSM playerHfsm,
            ThemeConfigSO[] themes = null,
            ParallaxController parallax = null,
            PoolManager pool = null)
        {
            chunkStitcher = stitcher;
            player = playerHfsm;
            playerInput = playerHfsm != null ? playerHfsm.GetComponent<PlayerInputStateMachine>() : null;
            if (themes != null) themeConfigs = themes;
            if (parallax != null) parallaxController = parallax;
            if (pool != null) poolManager = pool;
        }

        private void ResolveSceneDependencies()
        {
            if (chunkStitcher == null) chunkStitcher = FindAnyObjectByType<ChunkStitcher>();
            if (player == null) player = FindAnyObjectByType<DualFormHFSM>();
            if (playerInput == null && player != null) playerInput = player.GetComponent<PlayerInputStateMachine>();
            if (parallaxController == null) parallaxController = FindAnyObjectByType<ParallaxController>();
            if (poolManager == null) poolManager = FindAnyObjectByType<PoolManager>();
            if (_statsTracker == null) _statsTracker = FindAnyObjectByType<RunStatsTracker>();
            if (_bossController == null) _bossController = FindAnyObjectByType<BossEncounterController>();
        }

        public void StartOrRestartRun()
        {
            StartNewRun(CurrentRunSeed, ActiveMode, _showcaseTheme);
        }

        public void StartNewRun(int seed, RunGameMode mode, ThemeId showcaseTheme = ThemeId.T03_AlchemicalCrypt)
        {
            ResolveSceneDependencies();
            CurrentRunSeed = seed;
            ActiveMode = mode;
            _showcaseTheme = showcaseTheme;
            ActiveOathTier = mode == RunGameMode.FullThreeThemeRun ? RunLaunchConfig.OathTier : 0;
            CurrentStageIndex = 0;
            _hasSettledCurrentRun = false;

            LocalTimeScaleService.Reset();
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
            if (poolManager != null)
            {
                poolManager.ReclaimAllActive();
            }

            ThemeConfigSO firstTheme = ResolveThemeForStageIndex(0);
            if (ActiveMode == RunGameMode.SingleStageShowcase && firstTheme != null && themeConfigs != null)
            {
                for (int i = 0; i < themeConfigs.Length; i++)
                {
                    if (themeConfigs[i] == firstTheme)
                    {
                        CurrentStageIndex = i;
                        break;
                    }
                }
            }
            CurrentThemeConfig = firstTheme;
            BuildActiveThemeStage(firstTheme);

            if (player != null)
            {
                Vector3 spawnPos = chunkStitcher != null ? chunkStitcher.PlayerSpawnPosition : new Vector3(4.5f, 4.0f, 0f);
                player.ResetRunAtSpawn(spawnPos);
            }

            ApplyThemePresentation(firstTheme);
            GameEventBus.RaiseThemeStageStarted(
                firstTheme != null ? firstTheme.themeId : ThemeId.T03_AlchemicalCrypt,
                CurrentStageIndex,
                TotalStages,
                CurrentRunSeed);

            string modeLabel = ActiveMode == RunGameMode.FullThreeThemeRun
                ? LocalizationService.Get("MODE_FULL_SHORT")
                : LocalizationService.Get("MODE_SHOWCASE_SHORT");
            string themeName = firstTheme != null
                ? (LocalizationService.CurrentLanguage == GameLanguage.En ? firstTheme.displayNameEn : firstTheme.displayNameZh)
                : LocalizationService.Get("ACT_01_NAME");
            GameEventBus.RaisePromptChanged(LocalizationService.Format("PROMPT_RUN_START_FMT", modeLabel, themeName, CurrentRunSeed), 4.0f);

            if (ActiveMode == RunGameMode.FullThreeThemeRun && !_hasPlayedOpeningThisSession)
            {
                _hasPlayedOpeningThisSession = true;
                MetaSaveService.MarkCutsceneUnlocked(CutsceneId.Opening);
                GameEventBus.RaiseCutsceneRequested(CutsceneId.Opening, onlyIfVideoClipReady: true);
            }
        }

        public bool AdvanceAfterAltar()
        {
            ResolveSceneDependencies();
            if (player == null) return false;

            if (ActiveMode == RunGameMode.FullThreeThemeRun && CurrentStageIndex + 1 < TotalStages)
            {
                CurrentStageIndex++;
                ThemeConfigSO nextTheme = ResolveThemeForStageIndex(CurrentStageIndex);
                CurrentThemeConfig = nextTheme;

                LocalTimeScaleService.Reset();
                Time.timeScale = 1.0f;
                if (poolManager != null)
                {
                    poolManager.ReclaimAllActive();
                }

                BuildActiveThemeStage(nextTheme);
                Vector3 spawnPos = chunkStitcher != null ? chunkStitcher.PlayerSpawnPosition : new Vector3(4.5f, 4.0f, 0f);
                player.PlaceAtNewThemeStageStart(spawnPos);
                ApplyThemePresentation(nextTheme);

                GameEventBus.RaiseThemeStageStarted(
                    nextTheme != null ? nextTheme.themeId : ThemeId.T01_OuterWall,
                    CurrentStageIndex,
                    TotalStages,
                    CurrentRunSeed);

                string themeName = nextTheme != null
                    ? (LocalizationService.CurrentLanguage == GameLanguage.En ? nextTheme.displayNameEn : nextTheme.displayNameZh)
                    : string.Empty;
                GameEventBus.RaisePromptChanged(LocalizationService.Format("PROMPT_STAGE_ENTER", themeName, CurrentStageIndex + 1, TotalStages), 4.0f);

                if (nextTheme != null)
                {
                    CutsceneId stageCg = nextTheme.themeId == ThemeId.T01_OuterWall
                        ? CutsceneId.Act2Fortress
                        : (nextTheme.themeId == ThemeId.T02_BloodFortress ? CutsceneId.Act3Crypt : CutsceneId.Opening);
                    if (stageCg == CutsceneId.Act2Fortress || stageCg == CutsceneId.Act3Crypt)
                    {
                        MetaSaveService.MarkCutsceneUnlocked(stageCg);
                        GameEventBus.RaiseCutsceneRequested(stageCg, onlyIfVideoClipReady: true);
                    }
                }
                return true;
            }

            player.CompleteFinalVictory();
            return false;
        }

        /// <summary>
        /// Demo/Showcase F4 helper: cycles seamlessly across T01 -> T02 -> T03 -> T01 in-place
        /// while preserving player gold, relics, and ammo for live multi-theme demonstration.
        /// </summary>
        public ThemeId DebugCycleToNextThemeStage()
        {
            ResolveSceneDependencies();
            if (themeConfigs == null || themeConfigs.Length == 0)
            {
                return ThemeId.T01_OuterWall;
            }

            int nextIdx = (CurrentStageIndex + 1) % themeConfigs.Length;
            CurrentStageIndex = nextIdx;
            ThemeConfigSO nextTheme = themeConfigs[nextIdx];
            if (ActiveMode == RunGameMode.SingleStageShowcase && nextTheme != null)
            {
                _showcaseTheme = nextTheme.themeId;
            }
            CurrentThemeConfig = nextTheme;

            LocalTimeScaleService.Reset();
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
            if (poolManager != null)
            {
                poolManager.ReclaimAllActive();
            }

            BuildActiveThemeStage(nextTheme);
            if (player != null)
            {
                Vector3 spawnPos = chunkStitcher != null ? chunkStitcher.PlayerSpawnPosition : new Vector3(4.5f, 4.0f, 0f);
                player.PlaceAtNewThemeStageStart(spawnPos);
            }
            ApplyThemePresentation(nextTheme);

            ThemeId resolvedId = nextTheme != null ? nextTheme.themeId : ThemeId.T01_OuterWall;
            GameEventBus.RaiseThemeStageStarted(
                resolvedId,
                CurrentStageIndex,
                themeConfigs.Length,
                CurrentRunSeed);
            return resolvedId;
        }

        private void BuildActiveThemeStage(ThemeConfigSO themeConfig)
        {
            if (chunkStitcher == null) return;
            if (themeConfig != null)
            {
                chunkStitcher.BuildThemeStage(themeConfig, CurrentRunSeed);
            }
            else
            {
                chunkStitcher.BuildStage();
            }

            if (_bossController != null)
            {
                _bossController.ConfigureForStage(themeConfig, chunkStitcher, player);
            }
        }

        private void ApplyThemePresentation(ThemeConfigSO themeConfig)
        {
            if (themeConfig == null) return;
            if (parallaxController != null)
            {
                parallaxController.ApplyThemeSprites(themeConfig.parallaxFarSprite, themeConfig.parallaxMidSprite);
            }
            GameEventBus.RaiseThemeLightingChanged(
                themeConfig.mordecaiAmbientColor,
                themeConfig.mordecaiAmbientIntensity,
                themeConfig.viegoAmbientColor,
                themeConfig.viegoAmbientIntensity,
                themeConfig.cameraBackgroundColor,
                player != null ? player.CurrentForm : PlayerForm.Mordecai);
        }

        private ThemeConfigSO ResolveThemeForStageIndex(int stageIndex)
        {
            if (themeConfigs == null || themeConfigs.Length == 0) return null;

            if (ActiveMode == RunGameMode.SingleStageShowcase)
            {
                for (int i = 0; i < themeConfigs.Length; i++)
                {
                    if (themeConfigs[i] != null && themeConfigs[i].themeId == _showcaseTheme)
                    {
                        return themeConfigs[i];
                    }
                }
                return themeConfigs[0];
            }

            int clamped = Mathf.Clamp(stageIndex, 0, themeConfigs.Length - 1);
            return themeConfigs[clamped];
        }

        private void Update()
        {
            LocalTimeScaleService.Tick(Time.deltaTime);

            if (!GameEventBus.IsGamePaused && playerInput != null && player != null &&
                (player.CurrentRunPhase == RunPhase.Victory || player.CurrentRunPhase == RunPhase.Defeat) &&
                playerInput.TryConsume(PlayerInputCommand.Restart))
            {
                StartOrRestartRun();
            }
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            if (_hasSettledCurrentRun || (phase != RunPhase.Victory && phase != RunPhase.Defeat))
            {
                return;
            }
            _hasSettledCurrentRun = true;
            ResolveSceneDependencies();
            RunStatsSnapshot snap = _statsTracker != null ? _statsTracker.GetSnapshot() : default;
            RunMetaSettlement settlement = MetaSaveService.SettleCompletedRun(
                snap,
                phase == RunPhase.Victory,
                ActiveMode,
                ActiveOathTier);
            if (phase == RunPhase.Victory)
            {
                MetaSaveService.MarkCutsceneUnlocked(CutsceneId.EndingNormal);
                GameEventBus.RaiseCutsceneRequested(CutsceneId.EndingNormal, onlyIfVideoClipReady: true);
            }
            GameEventBus.RaiseRunMetaSettled(settlement);
        }
    }
}
