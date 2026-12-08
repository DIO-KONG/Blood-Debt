using System;

namespace BloodDebt.Core
{
    /// <summary>
    /// Dispatches hit events from combat and doors to presentation systems (Hitstop, Camera Impulse, VFX).
    /// </summary>
    public static class CombatFeedbackBus
    {
        public static event Action<HitContext> OnHit;

        public static void RaiseHit(in HitContext ctx) => OnHit?.Invoke(ctx);

        public static void ResetAllListeners()
        {
            OnHit = null;
        }
    }
}
