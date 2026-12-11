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
        public static event Action<bool> OnGamePausedChanged;
        public static event Action<int, float> OnKillStreakChanged;
        public static event Action<string> OnPlayerKilledBy;
        public static event Action<UnityEngine.Vector2, string, int> OnFloatingStatusRequested;
        public static event Action<bool> OnInputDeviceChanged;
        public static event Action<RunMetaSettlement> OnRunMetaSettled;
        public static event Action<int, string, string> OnLoreTabletOpened;
        public static event Action<bool, string, string, float, float, float, bool> OnBossEncounterStateChanged;
        public static event Action<CutsceneId, bool> OnCutsceneRequested;

        public static bool IsLightingComparisonModeActive { get; private set; }
        public static bool IsGamePaused { get; private set; }
        public static bool IsUsingGamepad { get; private set; }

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

        public static void SetGamePaused(bool paused)
        {
            if (IsGamePaused == paused)
            {
                return;
            }
            IsGamePaused = paused;
            OnGamePausedChanged?.Invoke(paused);
        }

        public static void RaiseKillStreakChanged(int streak, float remainingNormalized)
            => OnKillStreakChanged?.Invoke(streak, remainingNormalized);

        public static void RaisePlayerKilledBy(string sourceKey)
            => OnPlayerKilledBy?.Invoke(sourceKey);

        public static void RaiseFloatingStatus(UnityEngine.Vector2 worldPos, string text, int styleCode)
            => OnFloatingStatusRequested?.Invoke(worldPos, text, styleCode);

        public static void SetUsingGamepad(bool usingGamepad)
        {
            if (IsUsingGamepad == usingGamepad)
            {
                return;
            }
            IsUsingGamepad = usingGamepad;
            OnInputDeviceChanged?.Invoke(usingGamepad);
        }

        public static void RaiseRunMetaSettled(in RunMetaSettlement settlement)
            => OnRunMetaSettled?.Invoke(settlement);

        public static void RaiseLoreTabletOpened(int tabletIndex, string title, string body)
            => OnLoreTabletOpened?.Invoke(tabletIndex, title, body);

        public static void RaiseBossEncounterStateChanged(
            bool active,
            string title,
            string subtitle,
            float currentHp,
            float maxHp,
            float shieldHp,
            bool isPhase2)
            => OnBossEncounterStateChanged?.Invoke(active, title, subtitle, currentHp, maxHp, shieldHp, isPhase2);

        public static void RaiseCutsceneRequested(CutsceneId id, bool onlyIfVideoClipReady = false)
            => OnCutsceneRequested?.Invoke(id, onlyIfVideoClipReady);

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
            OnGamePausedChanged = null;
            OnKillStreakChanged = null;
            OnPlayerKilledBy = null;
            OnFloatingStatusRequested = null;
            OnInputDeviceChanged = null;
            OnRunMetaSettled = null;
            OnLoreTabletOpened = null;
            OnBossEncounterStateChanged = null;
            OnCutsceneRequested = null;
            IsLightingComparisonModeActive = false;
            IsGamePaused = false;
            IsUsingGamepad = false;
        }
    }
}
