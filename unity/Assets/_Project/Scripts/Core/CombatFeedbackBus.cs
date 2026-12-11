using System;
using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Static zero-allocation event bus for combat hitstop, camera impulse, and muzzle flash feedback.
    /// </summary>
    public static class CombatFeedbackBus
    {
        public static event Action<HitContext> OnCombatHit;
        public static event Action<DoorBreachContext> OnDoorBreached;
        public static event Action<Vector2, Vector2> OnFlintlockFired;
        public static event Action<PlayerForm, PlayerActionState, Vector2, int> OnPlayerAttackStarted;
        public static event Action<Vector2, int> OnBloodwaveLaunched;
        public static event Action<Vector2, float> OnEnemyTelegraphStarted;

        public static void RaiseCombatHit(in HitContext ctx)
            => OnCombatHit?.Invoke(ctx);

        public static void RaiseDoorBreached(in DoorBreachContext ctx)
            => OnDoorBreached?.Invoke(ctx);

        public static void RaiseFlintlockFired(Vector2 muzzlePos, Vector2 dir)
            => OnFlintlockFired?.Invoke(muzzlePos, dir);

        public static void RaisePlayerAttackStarted(PlayerForm form, PlayerActionState state, Vector2 playerPos, int facingDir)
            => OnPlayerAttackStarted?.Invoke(form, state, playerPos, facingDir);

        public static void RaiseBloodwaveLaunched(Vector2 origin, int facingDir)
            => OnBloodwaveLaunched?.Invoke(origin, facingDir);

        public static void RaiseEnemyTelegraphStarted(Vector2 worldPos, float durationSec)
            => OnEnemyTelegraphStarted?.Invoke(worldPos, durationSec);

        public static void ClearAll()
        {
            OnCombatHit = null;
            OnDoorBreached = null;
            OnFlintlockFired = null;
            OnPlayerAttackStarted = null;
            OnBloodwaveLaunched = null;
            OnEnemyTelegraphStarted = null;
        }
    }
}
