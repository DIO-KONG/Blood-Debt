using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// Coordinates stage clear, player defeat, and full stage restarts without reloading scenes.
    /// </summary>
    public sealed class RunManager : MonoBehaviour
    {
        public static RunManager Instance { get; private set; }

        [SerializeField] private MonoBehaviour stageControllerBehaviour;
        [SerializeField] private DualFormHFSM playerHfsm;
        [SerializeField] private PlayerHealthAndResources playerVitals;

        private IStageController _stageController;

        public RunState State { get; private set; } = RunState.Playing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResolveReferences();
        }

        private void OnEnable()
        {
            GameEventBus.OnAltarReached += HandleAltarReached;
        }

        private void OnDisable()
        {
            GameEventBus.OnAltarReached -= HandleAltarReached;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetReferences(MonoBehaviour stageCtrl, DualFormHFSM hfsm, PlayerHealthAndResources vitals)
        {
            stageControllerBehaviour = stageCtrl;
            playerHfsm = hfsm;
            playerVitals = vitals;
            _stageController = stageCtrl as IStageController;
        }

        private void ResolveReferences()
        {
            if (stageControllerBehaviour != null)
            {
                _stageController = stageControllerBehaviour as IStageController;
            }
            if (_stageController == null)
            {
                foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>())
                {
                    if (mb is IStageController sc)
                    {
                        _stageController = sc;
                        stageControllerBehaviour = mb;
                        break;
                    }
                }
            }
            if (playerHfsm == null) playerHfsm = FindAnyObjectByType<DualFormHFSM>();
            if (playerVitals == null) playerVitals = FindAnyObjectByType<PlayerHealthAndResources>();
        }

        private void HandleAltarReached(ThemeId completedTheme)
        {
            if (State != RunState.Playing) return;
            State = RunState.StageCleared;
            GameEventBus.RaiseRunStateChanged(State);
        }

        public void NotifyPlayerDefeated()
        {
            if (State != RunState.Playing) return;
            State = RunState.Defeated;
            GameEventBus.RaiseRunStateChanged(State);
        }

        public void RestartRun()
        {
            ResolveReferences();
            LocalTimeScaleService.Instance?.ResetTimeScale();
            PoolManager.Instance?.DespawnAllActive();
            BloodDebtSystem.Instance?.ClearStacks();

            State = RunState.Playing;
            playerVitals?.ResetForRun();
            playerHfsm?.ResetToMordecaiForRun();
            _stageController?.RestartStage();
            GameEventBus.RaiseRunStateChanged(RunState.Playing);
        }
    }
}
