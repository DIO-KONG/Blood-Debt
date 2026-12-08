using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Level;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Executes zero-GC melee hitboxes (Mordecai short sword 2-hit + Viego blood claw 3-hit)
    /// and Mordecai 3-round flintlock hitscan with muzzle flash illumination.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private PlayerFormConfigSO config;
        [SerializeField] private Light2D muzzleFlashLight;
        [SerializeField] private LineRenderer bulletTracerLine;

        private readonly Collider2D[] _overlapBuffer = new Collider2D[16];
        private readonly RaycastHit2D[] _rayBuffer = new RaycastHit2D[16];
        private readonly HashSet<EntityId> _swingHitIds = new HashSet<EntityId>(16);

        private ContactFilter2D _enemyAndInteractableFilter;
        private ContactFilter2D _enemyOnlyFilter;
        private float _muzzleLightTimerSec;
        private float _tracerTimerSec;

        public int CurrentAmmo { get; private set; }
        public int MaxAmmo => config != null ? config.maxSilverBullets : 3;

        private void Awake()
        {
            _enemyAndInteractableFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true };
            _enemyAndInteractableFilter.SetLayerMask((1 << BloodDebtConstants.LayerEnemy) | (1 << BloodDebtConstants.LayerInteractable));

            _enemyOnlyFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _enemyOnlyFilter.SetLayerMask((1 << BloodDebtConstants.LayerEnemy) | (1 << BloodDebtConstants.LayerTerrainSolid));

            EnsureMuzzleAndTracer();
            RefillAmmoToFull();
        }

        public void SetConfig(PlayerFormConfigSO cfg, Light2D muzzleLight = null, LineRenderer tracer = null)
        {
            config = cfg;
            if (muzzleLight != null) muzzleFlashLight = muzzleLight;
            if (tracer != null) bulletTracerLine = tracer;
            EnsureMuzzleAndTracer();
            RefillAmmoToFull();
        }

        private void EnsureMuzzleAndTracer()
        {
            if (muzzleFlashLight != null)
            {
                muzzleFlashLight.enabled = false;
            }
            if (bulletTracerLine != null)
            {
                bulletTracerLine.enabled = false;
            }
        }

        public void RefillAmmoToFull()
        {
            CurrentAmmo = MaxAmmo;
            GameEventBus.RaiseAmmoChanged(CurrentAmmo, MaxAmmo);
        }

        public bool TrySpendBullet()
        {
            if (CurrentAmmo <= 0)
            {
                return false;
            }
            CurrentAmmo--;
            GameEventBus.RaiseAmmoChanged(CurrentAmmo, MaxAmmo);
            return true;
        }

        public void RefundBullets(int amount)
        {
            if (amount <= 0) return;
            int next = Mathf.Min(MaxAmmo, CurrentAmmo + amount);
            if (next != CurrentAmmo)
            {
                CurrentAmmo = next;
                GameEventBus.RaiseAmmoChanged(CurrentAmmo, MaxAmmo);
            }
        }

        public void BeginNewSwing()
        {
            _swingHitIds.Clear();
        }

        public void TickVisualFlashes(float realDeltaTime)
        {
            if (_muzzleLightTimerSec > 0f)
            {
                _muzzleLightTimerSec -= realDeltaTime;
                if (_muzzleLightTimerSec <= 0f && muzzleFlashLight != null)
                {
                    muzzleFlashLight.enabled = false;
                }
            }

            if (_tracerTimerSec > 0f)
            {
                _tracerTimerSec -= realDeltaTime;
                if (_tracerTimerSec <= 0f && bulletTracerLine != null)
                {
                    bulletTracerLine.enabled = false;
                }
            }
        }

        /// <summary>
        /// Evaluates melee overlap during an attack's active frames, returning true if any kill occurred.
        /// </summary>
        public void ExecuteMeleeActiveWindow(
            PlayerForm form,
            AttackKind kind,
            float baseDamage,
            int facingDir,
            BloodDebtSystem debtSystem,
            ref float playerHp,
            float playerMaxHp,
            out int goldEarned,
            out bool refundedBullet)
        {
            goldEarned = 0;
            refundedBullet = false;

            Vector2 hbSize = form == PlayerForm.Viego
                ? (config != null ? config.clawHitboxSize : new Vector2(2.15f, 1.75f))
                : (config != null ? config.swordHitboxSize : new Vector2(1.75f, 1.45f));
            Vector2 hbOffset = form == PlayerForm.Viego
                ? (config != null ? config.clawHitboxOffset : new Vector2(1.18f, 1.0f))
                : (config != null ? config.swordHitboxOffset : new Vector2(1.05f, 0.95f));

            Vector2 center = (Vector2)transform.position + new Vector2(hbOffset.x * facingDir, hbOffset.y);
            int count = Physics2D.OverlapBox(center, hbSize, 0f, _enemyAndInteractableFilter, _overlapBuffer);

            float damageMult = form == PlayerForm.Viego && debtSystem != null ? debtSystem.AttackMultiplier : 1.0f;
            float hitstopSec = form == PlayerForm.Viego ? 0.055f : 0.04f;
            float finalAmount = baseDamage * damageMult;
            bool canBreakFrontShield = form == PlayerForm.Viego && debtSystem != null && debtSystem.IsAwakened;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlapBuffer[i];
                if (col == null) continue;

                // Viego claws smash closed chests immediately!
                if (form == PlayerForm.Viego && col.gameObject.layer == BloodDebtConstants.LayerInteractable)
                {
                    HunterChest chest = col.GetComponentInParent<HunterChest>();
                    if (chest != null && chest.State == HunterChestState.Closed)
                    {
                        chest.TrySmash();
                    }
                    continue;
                }

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                EntityId targetKey = ((Component)target).GetEntityId();
                if (!_swingHitIds.Add(targetKey)) continue;

                Vector2 hitPt = col.ClosestPoint(center);
                DamageReport report = target.ReceiveDamage(new DamageRequest
                {
                    Amount = finalAmount,
                    HitPoint = hitPt,
                    HitDirection = new Vector2(facingDir, 0f),
                    Kind = kind,
                    BloodDebtStacks = debtSystem != null ? debtSystem.CurrentStacks : 0,
                    CanBreakFrontShield = canBreakFrontShield,
                    HitstopSec = hitstopSec,
                    KnockbackSpeed = form == PlayerForm.Viego ? 6.2f : 4.2f
                });

                if (report.Outcome == DamageOutcome.BlockedClang)
                {
                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = hitPt,
                        Direction = new Vector2(facingDir, 0f),
                        Kind = kind,
                        Outcome = DamageOutcome.BlockedClang,
                        IsElite = report.TargetIsElite,
                        ShieldBroken = false,
                        HitstopSec = 0.03f,
                        ImpulseForce = 0.25f
                    });
                    continue;
                }

                if (report.Outcome == DamageOutcome.Hit || report.Outcome == DamageOutcome.Killed)
                {
                    if (debtSystem != null)
                    {
                        debtSystem.NotifyMeleeHit(form == PlayerForm.Viego, report.TargetIsElite || report.TargetIsHighArmor);
                    }

                    if (report.Outcome == DamageOutcome.Killed)
                    {
                        goldEarned += report.GoldReward;
                        if (debtSystem != null)
                        {
                            playerHp = debtSystem.NotifyEnemyKilled(
                                form == PlayerForm.Viego,
                                report.TargetIsElite,
                                report.BloodDebtReward,
                                playerHp,
                                playerMaxHp);
                        }

                        if (form == PlayerForm.Mordecai && CurrentAmmo < MaxAmmo)
                        {
                            RefundBullets(1);
                            refundedBullet = true;
                        }
                    }

                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = hitPt,
                        Direction = new Vector2(facingDir, 0f),
                        Kind = kind,
                        Outcome = report.Outcome,
                        IsElite = report.TargetIsElite,
                        ShieldBroken = report.ShieldWasBroken,
                        HitstopSec = hitstopSec,
                        ImpulseForce = report.Outcome == DamageOutcome.Killed ? 0.50f : 0.32f
                    });
                }
            }
        }

        public void ExecuteFlintlockShot(
            int facingDir,
            BloodDebtSystem debtSystem,
            ref float playerHp,
            float playerMaxHp,
            out int goldEarned)
        {
            goldEarned = 0;
            float range = config != null ? config.flintlockRange : 13.5f;
            float dmg = config != null ? config.flintlockDamage : 50f;
            Vector2 muzzlePos = (Vector2)transform.position + new Vector2(0.75f * facingDir, 1.15f);
            Vector2 dir = new Vector2(facingDir, 0f);

            TriggerMuzzleVisual(muzzlePos, muzzlePos + dir * range);

            int hitCount = Physics2D.BoxCast(muzzlePos, new Vector2(0.32f, 0.55f), 0f, dir, _enemyOnlyFilter, _rayBuffer, range);
            Vector2 endPoint = muzzlePos + dir * range;

            if (hitCount > 0)
            {
                // Sort nearest distance first (tiny <= 16 insertion sort, zero GC)
                for (int i = 1; i < hitCount; i++)
                {
                    RaycastHit2D cur = _rayBuffer[i];
                    int j = i - 1;
                    while (j >= 0 && _rayBuffer[j].distance > cur.distance)
                    {
                        _rayBuffer[j + 1] = _rayBuffer[j];
                        j--;
                    }
                    _rayBuffer[j + 1] = cur;
                }

                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit2D hit = _rayBuffer[i];
                    if (hit.collider == null) continue;

                    if (hit.collider.gameObject.layer == BloodDebtConstants.LayerTerrainSolid)
                    {
                        endPoint = hit.point;
                        break;
                    }

                    IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                    if (target == null || !target.IsAlive) continue;

                    endPoint = hit.point;
                    DamageReport report = target.ReceiveDamage(new DamageRequest
                    {
                        Amount = dmg,
                        HitPoint = hit.point,
                        HitDirection = dir,
                        Kind = AttackKind.MordecaiFlintlock,
                        BloodDebtStacks = debtSystem != null ? debtSystem.CurrentStacks : 0,
                        CanBreakFrontShield = true,
                        HitstopSec = 0.05f,
                        KnockbackSpeed = 6.5f
                    });

                    if (report.Outcome == DamageOutcome.Killed)
                    {
                        goldEarned += report.GoldReward;
                        if (debtSystem != null)
                        {
                            playerHp = debtSystem.NotifyEnemyKilled(
                                false,
                                report.TargetIsElite,
                                report.BloodDebtReward,
                                playerHp,
                                playerMaxHp);
                        }
                    }

                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = hit.point,
                        Direction = dir,
                        Kind = AttackKind.MordecaiFlintlock,
                        Outcome = report.Outcome,
                        IsElite = report.TargetIsElite,
                        ShieldBroken = report.ShieldWasBroken,
                        HitstopSec = 0.05f,
                        ImpulseForce = 0.65f
                    });
                    break;
                }
            }

            if (bulletTracerLine != null)
            {
                bulletTracerLine.SetPosition(0, muzzlePos);
                bulletTracerLine.SetPosition(1, endPoint);
            }

            CombatFeedbackBus.RaiseFlintlockFired(muzzlePos, dir);
        }

        private void TriggerMuzzleVisual(Vector2 start, Vector2 defaultEnd)
        {
            float flashDur = config != null ? config.muzzleFlashDurationSec : 0.06f;
            if (muzzleFlashLight != null)
            {
                muzzleFlashLight.transform.position = new Vector3(start.x, start.y, 0f);
                muzzleFlashLight.enabled = true;
                _muzzleLightTimerSec = flashDur;
            }
            if (bulletTracerLine != null)
            {
                bulletTracerLine.positionCount = 2;
                bulletTracerLine.SetPosition(0, start);
                bulletTracerLine.SetPosition(1, defaultEnd);
                bulletTracerLine.enabled = true;
                _tracerTimerSec = Mathf.Max(flashDur, 0.09f);
            }
        }
    }
}
