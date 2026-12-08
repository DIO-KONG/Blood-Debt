using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// Tracks Blood Debt stacks (N), awakening state (N >= 8), drain rate, and the 4 anti-frustration survival valves.
    /// </summary>
    public sealed class BloodDebtSystem : MonoBehaviour
    {
        public static BloodDebtSystem Instance { get; private set; }

        [SerializeField] private BloodDebtFormulaConfigSO config;

        private int _currentStacks;
        private float _drainFreezeRemaining;
        private bool _lastSentStanchState;
        private bool _lastSentBreachState;

        public BloodDebtFormulaConfigSO Config => config;
        public int CurrentStacks => _currentStacks;
        public int NormalMaxStacks => config != null ? config.normalMaxStacks : 20;
        public int OverflowMaxStacks => config != null ? config.overflowMaxStacks : 25;
        public bool IsAwakened => BloodDebtCalculator.IsAwakened(_currentStacks, config);
        public bool CanBreakShield => BloodDebtCalculator.CanBreakShield(_currentStacks, config);
        public float DrainFreezeRemaining => _drainFreezeRemaining;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            GameEventBus.RaiseBloodDebtChanged(_currentStacks, 0, IsAwakened);
            GameEventBus.RaiseDrainStatusChanged(_drainFreezeRemaining, false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetConfig(BloodDebtFormulaConfigSO formulaConfig)
        {
            config = formulaConfig;
        }

        public float GetAttackMultiplier() => BloodDebtCalculator.GetAttackMultiplier(_currentStacks, config);
        public float GetSpeedMultiplier() => BloodDebtCalculator.GetSpeedMultiplier(_currentStacks, config);
        public float GetDrainPctPerSec() => BloodDebtCalculator.GetDrainPctPerSec(_currentStacks, config);

        public void SetStacksForTest(int stacks)
        {
            int cap = OverflowMaxStacks;
            int prev = _currentStacks;
            _currentStacks = Mathf.Clamp(stacks, 0, cap);
            _drainFreezeRemaining = 0f;
            GameEventBus.RaiseBloodDebtChanged(_currentStacks, _currentStacks - prev, IsAwakened);
            PublishDrainStatus(force: true);
        }

        public int AddStacks(int amount, bool allowOverflow = false)
        {
            if (amount <= 0) return 0;

            int cap = allowOverflow ? OverflowMaxStacks : NormalMaxStacks;
            int next = Mathf.Min(cap, _currentStacks + amount);
            int delta = next - _currentStacks;
            if (delta > 0)
            {
                _currentStacks = next;
                GameEventBus.RaiseBloodDebtChanged(_currentStacks, delta, IsAwakened);
            }
            return delta;
        }

        public void ClearStacks()
        {
            int prev = _currentStacks;
            _currentStacks = 0;
            _drainFreezeRemaining = 0f;
            GameEventBus.RaiseBloodDebtChanged(0, -prev, false);
            PublishDrainStatus(force: true);
        }

        /// <summary>
        /// Valve #1 (Kill Grace Period): Returns heal fraction (12% or 20%) and refreshes 0.65s drain freeze without stacking.
        /// </summary>
        public float NotifyViegoKill(bool targetIsElite)
        {
            float freezeDur = config != null ? config.killGraceDuration : 0.65f;
            _drainFreezeRemaining = Mathf.Max(_drainFreezeRemaining, freezeDur);
            PublishDrainStatus(force: true);

            if (config == null)
            {
                return targetIsElite ? 0.20f : 0.12f;
            }
            return targetIsElite ? config.killHealPctElite : config.killHealPctNormal;
        }

        /// <summary>
        /// Valve #2 (Hit Stanch): Hitting elite or heavy-armor enemies pauses drain for 0.30s without healing.
        /// </summary>
        public void NotifyViegoHeavyHit()
        {
            float stanchDur = config != null ? config.eliteHitStanchDuration : 0.30f;
            _drainFreezeRemaining = Mathf.Max(_drainFreezeRemaining, stanchDur);
            PublishDrainStatus(force: true);
        }

        /// <summary>
        /// Computes HP to drain during Viego form. Respects Kill Grace / Hit Stanch freeze and Breach Time Dilation (0.25x).
        /// </summary>
        public float TickDrain(float rawDeltaTime, float worldTimeScale, float maxHealth)
        {
            if (rawDeltaTime <= 0f || maxHealth <= 0f)
            {
                return 0f;
            }

            if (_drainFreezeRemaining > 0f)
            {
                _drainFreezeRemaining = Mathf.Max(0f, _drainFreezeRemaining - rawDeltaTime);
                PublishDrainStatus(force: false);
                return 0f;
            }

            PublishDrainStatus(force: false);
            float drainPct = GetDrainPctPerSec();
            return maxHealth * drainPct * rawDeltaTime * Mathf.Clamp(worldTimeScale, 0.01f, 1f);
        }

        private void PublishDrainStatus(bool force)
        {
            bool stanched = _drainFreezeRemaining > 0f;
            bool breachSlow = LocalTimeScaleService.Instance != null && LocalTimeScaleService.Instance.IsBreachDilationActive;
            if (force || stanched != _lastSentStanchState || breachSlow != _lastSentBreachState)
            {
                _lastSentStanchState = stanched;
                _lastSentBreachState = breachSlow;
                GameEventBus.RaiseDrainStatusChanged(_drainFreezeRemaining, breachSlow);
            }
        }
    }
}
