using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Crimson Blood Priest: 75/95/120 HP (+3 Blood Debt, 20% Viego heal on kill),
    /// keeps 7-10u standoff distance and periodically channels 1.0s 'cast' to grant nearby 8u allies
    /// a +35% MaxHP Blood Shield and +25% Speed Buff.
    /// Uses only existing 'idle' and 'cast' clips plus tint stagger and crimson fade dissolve on death.
    /// </summary>
    public class BloodPriestAI : EnemyBase
    {
        public enum PriestState { KeepDistance = 0, ChantCast = 1 }

        [SerializeField] private float buffRadius = 8.0f;
        [SerializeField] private float shieldFraction = 0.28f;
        [SerializeField] private float allySpeedMultiplier = 1.25f;
        [SerializeField] private float buffDurationSec = 5.0f;

        private PriestState _state = PriestState.KeepDistance;
        private float _stateTimerSec;
        private float _castCycleTimerSec;

        public PriestState CurrentPriestState => _state;
        public int CastCompletedCount { get; private set; }

        protected override void InitializeFromConfig()
        {
            base.InitializeFromConfig();
            _state = PriestState.KeepDistance;
            _stateTimerSec = 0f;
            // Pre-charge cycle slightly so priest can open with a visible chant ~0.9s after spotting battle
            _castCycleTimerSec = Mathf.Max(0f, (config != null ? config.cooldownSec : 4.5f) - 0.9f);
            CastCompletedCount = 0;
        }

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            float vy = IntegrateVerticalVelocity(dtWorld);

            switch (_state)
            {
                case PriestState.KeepDistance:
                    _castCycleTimerSec += dtWorld;

                    float moveVx = 0f;
                    bool playerInSightRange = TargetPlayer != null && HorizontalDistToPlayer() <= config.aggroRange && HasLineOfSightToPlayer();
                    if (TargetPlayer != null && playerInSightRange)
                    {
                        float dx = TargetPlayer.position.x - transform.position.x;
                        float absDx = Mathf.Abs(dx);
                        SetFacing(dx >= 0f ? 1 : -1);

                        if (absDx < 6.8f)
                        {
                            int retreatDir = dx >= 0f ? -1 : 1;
                            if (HasGroundAhead(retreatDir) && !HasWallAhead(retreatDir))
                            {
                                moveVx = retreatDir * EffectiveMoveSpeed;
                            }
                        }
                        else if (absDx > 10.2f)
                        {
                            int approachDir = dx >= 0f ? 1 : -1;
                            if (HasGroundAhead(approachDir) && !HasWallAhead(approachDir))
                            {
                                moveVx = approachDir * EffectiveMoveSpeed * 0.8f;
                            }
                        }
                    }

                    AnimDriver.PlayLoop("idle", Mathf.Abs(moveVx) > 0.1f ? 1.30f : 1.0f);
                    Rb.linearVelocity = new Vector2(moveVx * worldScale, vy * worldScale);

                    if (_castCycleTimerSec >= config.cooldownSec && HasNearbyLivingAllyOrPlayerInAggro())
                    {
                        _state = PriestState.ChantCast;
                        _stateTimerSec = 0f;
                        Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                        AnimDriver.PlayOneShot("cast", config.windupSec, forceRestart: true);
                    }
                    break;

                case PriestState.ChantCast:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= config.windupSec)
                    {
                        ApplyBuffToNearbyAllies();
                        CastCompletedCount++;
                        _castCycleTimerSec = 0f;
                        _state = PriestState.KeepDistance;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private bool HasNearbyLivingAllyOrPlayerInAggro()
        {
            if (TargetPlayer != null && HorizontalDistToPlayer() <= config.aggroRange && HasLineOfSightToPlayer())
            {
                return true;
            }
            EnemyBase[] all = Object.FindObjectsByType<EnemyBase>();
            for (int i = 0; i < all.Length; i++)
            {
                EnemyBase ally = all[i];
                if (ally == null || ally == this || !ally.IsAlive) continue;
                if (Vector2.Distance(transform.position, ally.transform.position) <= buffRadius)
                {
                    return true;
                }
            }
            return false;
        }

        private void ApplyBuffToNearbyAllies()
        {
            EnemyBase[] all = Object.FindObjectsByType<EnemyBase>();
            int buffed = 0;
            for (int i = 0; i < all.Length; i++)
            {
                EnemyBase ally = all[i];
                if (ally == null || ally == this || !ally.IsAlive) continue;
                if (Vector2.Distance(transform.position, ally.transform.position) <= buffRadius)
                {
                    ally.ApplyBloodPriestBuff(shieldFraction, allySpeedMultiplier, buffDurationSec);
                    buffed++;
                }
            }

            TriggerFlash(new Color(0.96f, 0.22f, 0.34f, 1f), 0.18f);
            if (buffed > 0)
            {
                GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_PRIEST_BUFF"), 1.8f);
            }
        }

        protected override void Die()
        {
            IsAlive = false;
            Capsule.enabled = false;
            Rb.linearVelocity = Vector2.zero;
            DeathCleanupTimerSec = 0.45f;
            TriggerFlash(new Color(0.95f, 0.14f, 0.24f, 1f), 0.14f);
        }

        protected override void TickDying(float dtWorld)
        {
            if (Sr != null)
            {
                float alpha = Mathf.Clamp01(DeathCleanupTimerSec / 0.45f);
                Sr.color = new Color(0.85f, 0.16f, 0.24f, alpha);
            }
        }
    }
}
