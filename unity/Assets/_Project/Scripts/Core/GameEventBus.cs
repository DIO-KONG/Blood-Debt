using System;
using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Zero-GC strongly-typed static event bus decoupling Gameplay, Level, Presentation, and UI.
    /// </summary>
    public static class GameEventBus
    {
        public static event Action<PlayerForm> OnFormChanged;
        public static event Action<int, int, bool> OnBloodDebtChanged;
        public static event Action<int, bool> OnLanternShattered;
        public static event Action<float, float> OnHealthChanged;
        public static event Action<int, int> OnAmmoChanged;
        public static event Action<int, int> OnGoldChanged;
        public static event Action<Vector2, int, bool> OnChestOpened;
        public static event Action<Vector2> OnChestSmashed;
        public static event Action<Vector2> OnDoorBlockedPrompt;
        public static event Action<Vector2> OnDoorShattered;
        public static event Action<ThemeId> OnAltarReached;
        public static event Action<RunState> OnRunStateChanged;
        public static event Action<string> OnInteractPromptChanged;
        public static event Action<float, bool> OnDrainStatusChanged;
        public static event Action<Vector2, Vector2, float> OnMuzzleFlash;
        public static event Action<Transform> OnPlayerSpawned;

        public static void RaiseFormChanged(PlayerForm form) => OnFormChanged?.Invoke(form);
        public static void RaiseBloodDebtChanged(int current, int delta, bool isAwakened) => OnBloodDebtChanged?.Invoke(current, delta, isAwakened);
        public static void RaiseLanternShattered(int stacks, bool isForcedLastStand) => OnLanternShattered?.Invoke(stacks, isForcedLastStand);
        public static void RaiseHealthChanged(float currentHp, float maxHp) => OnHealthChanged?.Invoke(currentHp, maxHp);
        public static void RaiseAmmoChanged(int current, int max) => OnAmmoChanged?.Invoke(current, max);
        public static void RaiseGoldChanged(int current, int delta) => OnGoldChanged?.Invoke(current, delta);
        public static void RaiseChestOpened(Vector2 pos, int gold, bool isGreedVault) => OnChestOpened?.Invoke(pos, gold, isGreedVault);
        public static void RaiseChestSmashed(Vector2 pos) => OnChestSmashed?.Invoke(pos);
        public static void RaiseDoorBlockedPrompt(Vector2 pos) => OnDoorBlockedPrompt?.Invoke(pos);
        public static void RaiseDoorShattered(Vector2 pos) => OnDoorShattered?.Invoke(pos);
        public static void RaiseAltarReached(ThemeId completedTheme) => OnAltarReached?.Invoke(completedTheme);
        public static void RaiseRunStateChanged(RunState state) => OnRunStateChanged?.Invoke(state);
        public static void RaiseInteractPromptChanged(string prompt) => OnInteractPromptChanged?.Invoke(prompt ?? string.Empty);
        public static void RaiseDrainStatusChanged(float freezeRemaining, bool isBreachSlowMoActive) => OnDrainStatusChanged?.Invoke(freezeRemaining, isBreachSlowMoActive);
        public static void RaiseMuzzleFlash(Vector2 origin, Vector2 dir, float range) => OnMuzzleFlash?.Invoke(origin, dir, range);
        public static void RaisePlayerSpawned(Transform playerTransform) => OnPlayerSpawned?.Invoke(playerTransform);

        public static void ResetAllListeners()
        {
            OnFormChanged = null;
            OnBloodDebtChanged = null;
            OnLanternShattered = null;
            OnHealthChanged = null;
            OnAmmoChanged = null;
            OnGoldChanged = null;
            OnChestOpened = null;
            OnChestSmashed = null;
            OnDoorBlockedPrompt = null;
            OnDoorShattered = null;
            OnAltarReached = null;
            OnRunStateChanged = null;
            OnInteractPromptChanged = null;
            OnDrainStatusChanged = null;
            OnMuzzleFlash = null;
            OnPlayerSpawned = null;
        }
    }
}
