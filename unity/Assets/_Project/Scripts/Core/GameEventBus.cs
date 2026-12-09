using System;

namespace BloodDebt.Core
{
    /// <summary>
    /// Static zero-allocation event bus for gameplay state and UI synchronization.
    /// </summary>
    public static class GameEventBus
    {
        public static event Action<PlayerForm> OnFormChanged;
        public static event Action<float, float, bool> OnHealthChanged;
        public static event Action<float, float> OnShieldChanged;
        public static event Action<int, int, bool> OnBloodDebtChanged;
        public static event Action<int, bool> OnLanternShattered;
        public static event Action<int, int> OnAmmoChanged;
        public static event Action<int, int> OnGoldChanged;
        public static event Action OnRelicsChanged;
        public static event Action<ThemeId, int, int, int> OnThemeStageStarted;
        public static event Action<UnityEngine.Color, float, UnityEngine.Color, float, UnityEngine.Color, PlayerForm> OnThemeLightingChanged;
        public static event Action<string, float> OnPromptChanged;
        public static event Action<ThemeId> OnAltarReached;
        public static event Action<bool> OnChestOpened;
        public static event Action OnChestSmashed;
        public static event Action<int> OnIntroCueTriggered;
        public static event Action OnUiClickTriggered;
        public static event Action<RunPhase> OnRunPhaseChanged;
        public static event Action<bool> OnLightingComparisonModeChanged;

        public static bool IsLightingComparisonModeActive { get; private set; }

        public static void RaiseFormChanged(PlayerForm form)
            => OnFormChanged?.Invoke(form);

        public static void RaiseHealthChanged(float current, float max, bool drainFrozen)
            => OnHealthChanged?.Invoke(current, max, drainFrozen);

        public static void RaiseShieldChanged(float currentShield, float maxHp)
            => OnShieldChanged?.Invoke(currentShield, maxHp);

        public static void RaiseBloodDebtChanged(int stacks, int maxStacks, bool isAwakened)
            => OnBloodDebtChanged?.Invoke(stacks, maxStacks, isAwakened);

        public static void RaiseLanternShattered(int stacks, bool isForcedLastStand)
            => OnLanternShattered?.Invoke(stacks, isForcedLastStand);

        public static void RaiseAmmoChanged(int current, int max)
            => OnAmmoChanged?.Invoke(current, max);

        public static void RaiseGoldChanged(int totalGold, int delta)
            => OnGoldChanged?.Invoke(totalGold, delta);

        public static void RaiseRelicsChanged()
            => OnRelicsChanged?.Invoke();

        public static void RaiseThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
            => OnThemeStageStarted?.Invoke(themeId, stageIndex, totalStages, seed);

        public static void RaiseThemeLightingChanged(
            UnityEngine.Color mordColor,
            float mordIntensity,
            UnityEngine.Color viegoColor,
            float viegoIntensity,
            UnityEngine.Color camBackground,
            PlayerForm activeForm)
            => OnThemeLightingChanged?.Invoke(mordColor, mordIntensity, viegoColor, viegoIntensity, camBackground, activeForm);

        public static void RaisePromptChanged(string message, float durationSec = 2.5f)
            => OnPromptChanged?.Invoke(message, durationSec);

        public static void RaiseAltarReached(ThemeId completedTheme)
            => OnAltarReached?.Invoke(completedTheme);

        public static void RaiseChestOpened(bool isGreed)
            => OnChestOpened?.Invoke(isGreed);

        public static void RaiseChestSmashed()
            => OnChestSmashed?.Invoke();

        public static void RaiseIntroCueTriggered(int cueIndex)
            => OnIntroCueTriggered?.Invoke(cueIndex);

        public static void RaiseUiClickTriggered()
            => OnUiClickTriggered?.Invoke();

        public static void RaiseRunPhaseChanged(RunPhase phase)
            => OnRunPhaseChanged?.Invoke(phase);

        public static void SetLightingComparisonMode(bool flatComparisonActive)
        {
            IsLightingComparisonModeActive = flatComparisonActive;
            OnLightingComparisonModeChanged?.Invoke(flatComparisonActive);
        }

        public static void ClearAll()
        {
            OnFormChanged = null;
            OnHealthChanged = null;
            OnShieldChanged = null;
            OnBloodDebtChanged = null;
            OnLanternShattered = null;
            OnAmmoChanged = null;
            OnGoldChanged = null;
            OnRelicsChanged = null;
            OnThemeStageStarted = null;
            OnThemeLightingChanged = null;
            OnPromptChanged = null;
            OnAltarReached = null;
            OnChestOpened = null;
            OnChestSmashed = null;
            OnIntroCueTriggered = null;
            OnUiClickTriggered = null;
            OnRunPhaseChanged = null;
            OnLightingComparisonModeChanged = null;
            IsLightingComparisonModeActive = false;
        }
    }
}
