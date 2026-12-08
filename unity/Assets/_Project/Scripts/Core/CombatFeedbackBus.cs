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

        public static void RaiseCombatHit(in HitContext ctx)
            => OnCombatHit?.Invoke(ctx);

        public static void RaiseDoorBreached(in DoorBreachContext ctx)
            => OnDoorBreached?.Invoke(ctx);

        public static void RaiseFlintlockFired(Vector2 muzzlePos, Vector2 dir)
            => OnFlintlockFired?.Invoke(muzzlePos, dir);

        public static void ClearAll()
        {
            OnCombatHit = null;
            OnDoorBreached = null;
            OnFlintlockFired = null;
        }
    }
}
