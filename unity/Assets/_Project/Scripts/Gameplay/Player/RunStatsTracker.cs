using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Tracks real-time run metrics (elapsed time, kills, elite kills, kill streak,
    /// peak Blood Debt, doors breached, chests opened/smashed, gold, stages cleared,
    /// and cause of death) for the Blood Debt Ledger and future meta-progression rewards.
    /// </summary>
    public class RunStatsTracker : MonoBehaviour
    {
        [SerializeField] private float killStreakWindowSec = 4.0f;

        private RunStatsSnapshot _stats;
        private RunPhase _runPhase = RunPhase.Playing;
        private float _streakRemainingSec;

        public RunStatsSnapshot CurrentStats => _stats;

        private void OnEnable()
        {
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
            GameEventBus.OnBloodDebtChanged += HandleBloodDebtChanged;
            GameEventBus.OnGoldChanged += HandleGoldChanged;
            GameEventBus.OnChestOpened += HandleChestOpened;
            GameEventBus.OnChestSmashed += HandleChestSmashed;
            GameEventBus.OnAltarReached += HandleAltarReached;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            GameEventBus.OnPlayerKilledBy += HandlePlayerKilledBy;
            CombatFeedbackBus.OnCombatHit += HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached += HandleDoorBreached;
        }

        private void OnDisable()
        {
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
            GameEventBus.OnBloodDebtChanged -= HandleBloodDebtChanged;
            GameEventBus.OnGoldChanged -= HandleGoldChanged;
            GameEventBus.OnChestOpened -= HandleChestOpened;
            GameEventBus.OnChestSmashed -= HandleChestSmashed;
            GameEventBus.OnAltarReached -= HandleAltarReached;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            GameEventBus.OnPlayerKilledBy -= HandlePlayerKilledBy;
            CombatFeedbackBus.OnCombatHit -= HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached -= HandleDoorBreached;
        }

        private void Update()
        {
            if (_runPhase != RunPhase.Playing || GameEventBus.IsGamePaused)
            {
                return;
            }

            _stats.ElapsedSec += Time.deltaTime;

            if (_stats.CurrentKillStreak > 0)
            {
                _streakRemainingSec -= Time.deltaTime;
                if (_streakRemainingSec <= 0f)
                {
                    _streakRemainingSec = 0f;
                    _stats.CurrentKillStreak = 0;
                    GameEventBus.RaiseKillStreakChanged(0, 0f);
                }
                else
                {
                    float norm = killStreakWindowSec > 0.01f ? Mathf.Clamp01(_streakRemainingSec / killStreakWindowSec) : 0f;
                    GameEventBus.RaiseKillStreakChanged(_stats.CurrentKillStreak, norm);
                }
            }
        }

        public RunStatsSnapshot GetSnapshot()
        {
            return _stats;
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            if (stageIndex == 0)
            {
                _stats = new RunStatsSnapshot
                {
                    KilledBySourceKey = string.Empty
                };
                _streakRemainingSec = 0f;
                _runPhase = RunPhase.Playing;
                GameEventBus.RaiseKillStreakChanged(0, 0f);
            }
        }

        private void HandleBloodDebtChanged(int stacks, int maxStacks, bool isAwakened)
        {
            if (stacks > _stats.HighestBloodDebt)
            {
                _stats.HighestBloodDebt = stacks;
            }
        }

        private void HandleGoldChanged(int totalGold, int delta)
        {
            if (delta > 0)
            {
                _stats.TotalGoldEarned += delta;
            }
        }

        private void HandleChestOpened(bool isGreed)
        {
            _stats.ChestsOpened++;
        }

        private void HandleChestSmashed()
        {
            _stats.ChestsSmashed++;
        }

        private void HandleAltarReached(ThemeId completedTheme)
        {
            _stats.StagesCleared++;
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            _runPhase = phase;
        }

        private void HandlePlayerKilledBy(string sourceKey)
        {
            if (!string.IsNullOrEmpty(sourceKey))
            {
                _stats.KilledBySourceKey = sourceKey;
            }
        }

        private void HandleDoorBreached(DoorBreachContext ctx)
        {
            _stats.DoorsBreached++;
        }

        private void HandleCombatHit(HitContext ctx)
        {
            if (ctx.Outcome != DamageOutcome.Killed || !IsPlayerAttack(ctx.Kind))
            {
                return;
            }

            _stats.TotalKills++;
            if (ctx.IsElite)
            {
                _stats.EliteKills++;
            }

            _stats.CurrentKillStreak++;
            if (_stats.CurrentKillStreak > _stats.BestKillStreak)
            {
                _stats.BestKillStreak = _stats.CurrentKillStreak;
            }

            _streakRemainingSec = killStreakWindowSec;
            GameEventBus.RaiseKillStreakChanged(_stats.CurrentKillStreak, 1f);
        }

        private static bool IsPlayerAttack(AttackKind kind)
        {
            return kind == AttackKind.MordecaiSword ||
                   kind == AttackKind.MordecaiFlintlock ||
                   kind == AttackKind.ViegoClaw ||
                   kind == AttackKind.RelicOverloadShatter ||
                   kind == AttackKind.RelicBoilingBloodwave ||
                   kind == AttackKind.RelicBurningZone;
        }
    }
}
