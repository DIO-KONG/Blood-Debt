using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Enemies;
using BloodDebt.Level;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Executes zero-GC melee hitboxes, Mordecai flintlock (with Piercing Silver Lv.1-Lv.3),
    /// Overload Shatter (Lv.1-Lv.3), and Boiling Bloodwave (Lv.1-Lv.3).
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private PlayerFormConfigSO config;
        [SerializeField] private Light2D muzzleFlashLight;
        [SerializeField] private LineRenderer bulletTracerLine;
        [SerializeField] private BloodwaveProjectile bloodwavePrefab;
        [SerializeField] private RelicHazardZone relicZonePrefab;

        private readonly Collider2D[] _overlapBuffer = new Collider2D[16];
        private readonly Collider2D[] _shatterBuffer = new Collider2D[32];
        private readonly Collider2D[] _shrapnelBuffer = new Collider2D[16];
        private readonly RaycastHit2D[] _rayBuffer = new RaycastHit2D[16];
        private readonly HashSet<EntityId> _swingHitIds = new HashSet<EntityId>(16);
        private readonly HashSet<EntityId> _shotHitIds = new HashSet<EntityId>(16);
        private readonly HashSet<EntityId> _shatterHitIds = new HashSet<EntityId>(32);
        private readonly HashSet<EntityId> _shrapnelHitIds = new HashSet<EntityId>(16);

        private ContactFilter2D _enemyAndInteractableFilter;
        private ContactFilter2D _enemyOnlyRayFilter;
        private ContactFilter2D _enemyBoxFilter;
        private ContactFilter2D _interactableRayFilter;
        private PoolManager _pool;
        private float _muzzleLightTimerSec;
        private float _tracerTimerSec;

        public int CurrentAmmo { get; private set; }
        public int MaxAmmo => (config != null ? config.maxSilverBullets : 5) + MetaSaveService.BonusMaxAmmo;

        private void Awake()
        {
            _enemyAndInteractableFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true };
            _enemyAndInteractableFilter.SetLayerMask((1 << BloodDebtConstants.LayerEnemy) | (1 << BloodDebtConstants.LayerInteractable));

            _enemyOnlyRayFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _enemyOnlyRayFilter.SetLayerMask((1 << BloodDebtConstants.LayerEnemy) | (1 << BloodDebtConstants.LayerTerrainSolid));

            _enemyBoxFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            _enemyBoxFilter.SetLayerMask(1 << BloodDebtConstants.LayerEnemy);

            _interactableRayFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true };
            _interactableRayFilter.SetLayerMask(1 << BloodDebtConstants.LayerInteractable);

            EnsurePoolAndVisuals();
            RefillAmmoToFull();
        }

        public void SetConfig(PlayerFormConfigSO cfg, Light2D muzzleLight = null, LineRenderer tracer = null)
        {
            config = cfg;
            if (muzzleLight != null) muzzleFlashLight = muzzleLight;
            if (tracer != null) bulletTracerLine = tracer;
            EnsurePoolAndVisuals();
            RefillAmmoToFull();
        }

        public void SetRelicPrefabs(BloodwaveProjectile wavePrefab, RelicHazardZone zonePrefab)
        {
            if (wavePrefab != null) bloodwavePrefab = wavePrefab;
            if (zonePrefab != null) relicZonePrefab = zonePrefab;
        }

        private void EnsurePoolAndVisuals()
        {
            if (_pool == null) _pool = FindAnyObjectByType<PoolManager>();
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

        public bool RefundBullets(int amount)
        {
            if (amount <= 0) return false;
            int next = Mathf.Min(MaxAmmo, CurrentAmmo + amount);
            if (next != CurrentAmmo)
            {
                CurrentAmmo = next;
                GameEventBus.RaiseAmmoChanged(CurrentAmmo, MaxAmmo);
                return true;
            }
            return false;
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

                if (col.gameObject.layer == BloodDebtConstants.LayerInteractable)
                {
                    if (form == PlayerForm.Viego)
                    {
                        HunterChest chest = col.GetComponentInParent<HunterChest>();
                        if (chest != null && chest.State == HunterChestState.Closed)
                        {
                            chest.TrySmash();
                        }
                    }
                    TryTriggerHazardInteractable(col, form == PlayerForm.Viego, debtSystem, ref playerHp, playerMaxHp, ref goldEarned, ref refundedBullet);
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
                                report.GrantsMajorKillHeal,
                                report.BloodDebtReward,
                                playerHp,
                                playerMaxHp);
                        }

                        if (report.AmmoReward > 0 && RefundBullets(report.AmmoReward))
                        {
                            refundedBullet = true;
                        }
                    }

                    if (report.Outcome == DamageOutcome.Killed && form == PlayerForm.Viego)
                    {
                        GameEventBus.RaiseFloatingStatus(
                            (Vector2)transform.position + new Vector2(0f, 2.2f),
                            LocalizationService.Get("FCT_STANCHED"),
                            5);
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
                        ImpulseForce = report.Outcome == DamageOutcome.Killed ? 0.50f : 0.32f,
                        AppliedDamage = report.AppliedDamage,
                        BloodDebtReward = report.Outcome == DamageOutcome.Killed ? report.BloodDebtReward : 0
                    });
                }
            }
        }

        public void ExecuteFlintlockShot(
            int facingDir,
            BloodDebtSystem debtSystem,
            PlayerRelicInventory relics,
            DualFormHFSM owner,
            ref float playerHp,
            float playerMaxHp,
            out int goldEarned)
        {
            goldEarned = 0;
            EnsurePoolAndVisuals();

            float range = config != null ? config.flintlockRange : 13.5f;
            float dmg = config != null ? config.flintlockDamage : 36f;
            int silverLv = relics != null ? relics.GetLevel(RelicId.PiercingSilver) : 0;
            RelicConfigSO silverCfg = silverLv > 0 ? relics.GetConfig(RelicId.PiercingSilver) : null;
            RelicLevelParams silverParams = silverCfg != null ? silverCfg.GetParamsForLevel(silverLv) : default;
            if (silverLv >= 2 && silverParams.damageMultiplier > 0f)
            {
                dmg *= silverParams.damageMultiplier;
            }
            else if (silverLv >= 2)
            {
                dmg *= 1.35f;
            }

            Vector2 muzzlePos = (Vector2)transform.position + new Vector2(0.75f * facingDir, 1.15f);
            Vector2 dir = new Vector2(facingDir, 0f);

            TriggerMuzzleVisual(muzzlePos, muzzlePos + dir * range);

            int hitCount = Physics2D.BoxCast(muzzlePos, new Vector2(0.32f, 0.55f), 0f, dir, _enemyOnlyRayFilter, _rayBuffer, range);
            Vector2 endPoint = muzzlePos + dir * range;
            int enemiesHitCount = 0;

            if (hitCount > 0)
            {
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

                _shotHitIds.Clear();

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

                    EntityId targetKey = ((Component)target).GetEntityId();
                    if (!_shotHitIds.Add(targetKey)) continue;

                    enemiesHitCount++;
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

                    if (silverLv >= 1)
                    {
                        // Piercing Silver grants +2 Blood Debt per enemy pierced!
                        int stacksPerHit = silverParams.stackDamageScale > 0f ? Mathf.RoundToInt(silverParams.stackDamageScale) : 2;
                        if (debtSystem != null)
                        {
                            debtSystem.AddStacks(stacksPerHit, allowOverflow: false);
                        }

                        if (report.Outcome == DamageOutcome.Killed)
                        {
                            goldEarned += report.GoldReward;
                            if (report.AmmoReward > 0 && RefundBullets(report.AmmoReward))
                            {
                                GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
                            }
                            if (silverLv >= 3)
                            {
                                float shrapnelRadius = silverParams.shrapnelRadius > 0f ? silverParams.shrapnelRadius : 2.5f;
                                int shrapnelStacks = silverParams.shrapnelBonusStacks > 0 ? silverParams.shrapnelBonusStacks : 3;
                                TriggerSilverShrapnelBurst(hit.point, shrapnelRadius, shrapnelStacks, targetKey, debtSystem, ref goldEarned);
                            }
                        }
                    }
                    else
                    {
                        if (report.Outcome == DamageOutcome.Killed)
                        {
                            goldEarned += report.GoldReward;
                            if (report.AmmoReward > 0 && RefundBullets(report.AmmoReward))
                            {
                                GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
                            }
                            if (debtSystem != null)
                            {
                                playerHp = debtSystem.NotifyEnemyKilled(
                                    false,
                                    report.GrantsMajorKillHeal,
                                    report.BloodDebtReward,
                                    playerHp,
                                    playerMaxHp);
                            }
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
                        ImpulseForce = 0.65f,
                        AppliedDamage = report.AppliedDamage,
                        BloodDebtReward = report.Outcome == DamageOutcome.Killed
                            ? (silverLv >= 1 ? (silverParams.stackDamageScale > 0f ? Mathf.RoundToInt(silverParams.stackDamageScale) : 2) : report.BloodDebtReward)
                            : 0
                    });

                    // Standard flintlock stops on first enemy; Piercing Silver pierces every enemy along the line!
                    if (relics != null && relics.GetLevel(RelicId.BlackpowderShrapnel) > 0)
                    {
                        int bpLv = relics.GetLevel(RelicId.BlackpowderShrapnel);
                        RelicConfigSO bpCfg = relics.GetConfig(RelicId.BlackpowderShrapnel);
                        TriggerBlackpowderShrapnelSplash(hit.point, bpLv, bpCfg, targetKey, debtSystem, ref goldEarned, ref playerHp, playerMaxHp);
                    }

                    if (silverLv <= 0)
                    {
                        break;
                    }
                }
            }

            if (silverLv >= 2)
            {
                int threshold = silverParams.multiHitRefundThreshold > 0 ? silverParams.multiHitRefundThreshold : 2;
                if (enemiesHitCount >= threshold)
                {
                    if (debtSystem != null)
                    {
                        debtSystem.AddStacks(3, allowOverflow: false);
                    }
                    GameEventBus.RaisePromptChanged(LocalizationService.Format("PROMPT_PIERCE_REFUND", enemiesHitCount), 1.8f);
                }
            }

            if (silverLv >= 3 && relicZonePrefab != null)
            {
                float span = Mathf.Max(1.0f, Vector2.Distance(muzzlePos, endPoint));
                Vector2 center = (muzzlePos + endPoint) * 0.5f;
                float trailDur = silverParams.zoneDurationSec > 0f ? silverParams.zoneDurationSec : 1.5f;
                float tickDmg = silverParams.zoneTickDamage > 0f ? silverParams.zoneTickDamage : 12f;
                RelicHazardZone zone = _pool != null
                    ? _pool.Spawn(relicZonePrefab, center, Quaternion.identity)
                    : Instantiate(relicZonePrefab, center, Quaternion.identity);
                if (zone != null)
                {
                    zone.ActivateZone(
                        center,
                        new Vector2(span, 0.85f),
                        trailDur,
                        tickDmg,
                        0.45f,
                        new Color(0.82f, 0.94f, 1.0f, 0.50f),
                        AttackKind.RelicBurningZone,
                        owner,
                        _pool,
                        relicZonePrefab);
                }
            }

            // Allow flintlock rounds to detonate explosive barrels or shatter alchemy vats along the line of fire (including point-blank at muzzle)
            bool unusedRefund = false;
            int pointBlankHazards = Physics2D.OverlapBox(muzzlePos, new Vector2(0.55f, 0.95f), 0f, _interactableRayFilter, _overlapBuffer);
            for (int i = 0; i < pointBlankHazards; i++)
            {
                TryTriggerHazardInteractable(_overlapBuffer[i], isViego: false, debtSystem, ref playerHp, playerMaxHp, ref goldEarned, ref unusedRefund);
            }
            float shotDist = Mathf.Max(0.5f, Vector2.Distance(muzzlePos, endPoint) + 0.35f);
            int hazardHits = Physics2D.BoxCast(muzzlePos, new Vector2(0.32f, 0.85f), 0f, dir, _interactableRayFilter, _rayBuffer, shotDist);
            for (int i = 0; i < hazardHits; i++)
            {
                TryTriggerHazardInteractable(_rayBuffer[i].collider, isViego: false, debtSystem, ref playerHp, playerMaxHp, ref goldEarned, ref unusedRefund);
            }

            if (bulletTracerLine != null)
            {
                bulletTracerLine.SetPosition(0, muzzlePos);
                bulletTracerLine.SetPosition(1, endPoint);
            }

            CombatFeedbackBus.RaiseFlintlockFired(muzzlePos, dir);
        }

        private void TriggerSilverShrapnelBurst(
            Vector2 center,
            float radius,
            int bonusStacks,
            EntityId killedId,
            BloodDebtSystem debtSystem,
            ref int goldEarned)
        {
            if (debtSystem != null && bonusStacks > 0)
            {
                debtSystem.AddStacks(bonusStacks, allowOverflow: false);
            }

            int hits = Physics2D.OverlapBox(center, new Vector2(radius * 2f, radius * 2f), 0f, _enemyBoxFilter, _shrapnelBuffer);
            _shrapnelHitIds.Clear();
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = _shrapnelBuffer[i];
                if (col == null) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                EntityId id = ((Component)target).GetEntityId();
                if (id == killedId || !_shrapnelHitIds.Add(id)) continue;

                if (Vector2.Distance(center, col.ClosestPoint(center)) > radius) continue;

                DamageReport rep = target.ReceiveDamage(new DamageRequest
                {
                    Amount = 26f,
                    HitPoint = col.ClosestPoint(center),
                    HitDirection = ((Vector2)col.transform.position - center).normalized,
                    Kind = AttackKind.MordecaiFlintlock,
                    BloodDebtStacks = debtSystem != null ? debtSystem.CurrentStacks : 0,
                    CanBreakFrontShield = false,
                    HitstopSec = 0f,
                    KnockbackSpeed = 3.0f
                });
                if (rep.Outcome == DamageOutcome.Killed)
                {
                    goldEarned += rep.GoldReward;
                    if (rep.AmmoReward > 0 && RefundBullets(rep.AmmoReward))
                    {
                        GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
                    }
                    if (debtSystem != null) debtSystem.AddStacks(Mathf.Max(1, rep.BloodDebtReward));
                }

                if (rep.Outcome == DamageOutcome.Hit || rep.Outcome == DamageOutcome.Killed)
                {
                    if (goldEarned > 0 || rep.Outcome == DamageOutcome.Killed)
                    {
                        if (debtSystem != null && rep.Outcome == DamageOutcome.Killed)
                        {
                            // Already added stacks above
                        }
                    }
                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = col.ClosestPoint(center),
                        Direction = ((Vector2)col.transform.position - center).normalized,
                        Kind = AttackKind.MordecaiFlintlock,
                        Outcome = rep.Outcome,
                        IsElite = rep.TargetIsElite,
                        ShieldBroken = rep.ShieldWasBroken,
                        HitstopSec = 0f,
                        ImpulseForce = 0.18f,
                        AppliedDamage = rep.AppliedDamage,
                        BloodDebtReward = rep.Outcome == DamageOutcome.Killed ? Mathf.Max(1, rep.BloodDebtReward) : 0
                    });
                }
            }
        }

        private void TriggerBlackpowderShrapnelSplash(
            Vector2 center,
            int relicLevel,
            RelicConfigSO cfg,
            EntityId primaryTargetId,
            BloodDebtSystem debtSystem,
            ref int goldEarned,
            ref float playerHp,
            float playerMaxHp)
        {
            RelicLevelParams p = cfg != null ? cfg.GetParamsForLevel(relicLevel) : default;
            float radius = p.radiusOrRange > 0f ? p.radiusOrRange : (relicLevel >= 3 ? 3.5f : (relicLevel == 2 ? 2.8f : 2.2f));
            float dmg = p.baseDamage > 0f ? p.baseDamage : (relicLevel >= 3 ? 52f : (relicLevel == 2 ? 36f : 24f));

            int hits = Physics2D.OverlapBox(center, new Vector2(radius * 2f, radius * 2f), 0f, _enemyBoxFilter, _shrapnelBuffer);
            _shrapnelHitIds.Clear();
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = _shrapnelBuffer[i];
                if (col == null) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                EntityId id = ((Component)target).GetEntityId();
                if (id == primaryTargetId || !_shrapnelHitIds.Add(id)) continue;

                Vector2 hitPt = col.ClosestPoint(center);
                if (Vector2.Distance(center, hitPt) > radius) continue;

                DamageReport rep = target.ReceiveDamage(new DamageRequest
                {
                    Amount = dmg,
                    HitPoint = hitPt,
                    HitDirection = ((Vector2)col.transform.position - center).normalized,
                    Kind = AttackKind.RelicOverloadShatter,
                    BloodDebtStacks = debtSystem != null ? debtSystem.CurrentStacks : 0,
                    CanBreakFrontShield = relicLevel >= 3,
                    HitstopSec = 0.015f,
                    KnockbackSpeed = 4.2f
                });

                if (rep.Outcome == DamageOutcome.Hit || rep.Outcome == DamageOutcome.Killed)
                {
                    if (rep.Outcome == DamageOutcome.Killed)
                    {
                        goldEarned += rep.GoldReward;
                        if (rep.AmmoReward > 0 && RefundBullets(rep.AmmoReward))
                        {
                            GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
                        }
                        if (debtSystem != null)
                        {
                            playerHp = debtSystem.NotifyEnemyKilled(false, rep.GrantsMajorKillHeal, rep.BloodDebtReward, playerHp, playerMaxHp);
                        }
                    }

                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = hitPt,
                        Direction = ((Vector2)col.transform.position - center).normalized,
                        Kind = AttackKind.RelicOverloadShatter,
                        Outcome = rep.Outcome,
                        IsElite = rep.TargetIsElite,
                        ShieldBroken = rep.ShieldWasBroken,
                        HitstopSec = 0.015f,
                        ImpulseForce = 0.25f,
                        AppliedDamage = rep.AppliedDamage,
                        BloodDebtReward = rep.Outcome == DamageOutcome.Killed ? Mathf.Max(1, rep.BloodDebtReward) : 0
                    });
                }
            }
        }

        public void ExecuteDashHazardSweep(
            Vector2 center,
            BloodDebtSystem debtSystem,
            ref float playerHp,
            float playerMaxHp,
            out int goldEarned)
        {
            goldEarned = 0;
            bool unusedRefund = false;
            int count = Physics2D.OverlapBox(center, new Vector2(1.55f, 1.85f), 0f, _interactableRayFilter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                TryTriggerHazardInteractable(_overlapBuffer[i], isViego: true, debtSystem, ref playerHp, playerMaxHp, ref goldEarned, ref unusedRefund);
            }
        }

        private void TryTriggerHazardInteractable(
            Collider2D col,
            bool isViego,
            BloodDebtSystem debtSystem,
            ref float playerHp,
            float playerMaxHp,
            ref int goldEarned,
            ref bool refundedBullet)
        {
            if (col == null) return;

            HazardBurstResult burst = default;
            ExplosiveBarrelHazard barrel = col.GetComponentInParent<ExplosiveBarrelHazard>();
            if (barrel != null && !barrel.IsDetonated)
            {
                burst = barrel.TryDetonate();
            }
            else
            {
                AlchemyPoolHazard alchemy = col.GetComponentInParent<AlchemyPoolHazard>();
                if (alchemy != null && !alchemy.IsVialSplashed)
                {
                    burst = alchemy.TrySplashVial();
                }
            }

            if (!burst.Triggered || burst.EnemiesKilled <= 0) return;

            goldEarned += burst.GoldReward;
            if (burst.AmmoReward > 0 && RefundBullets(burst.AmmoReward))
            {
                refundedBullet = true;
                GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
            }
            if (debtSystem != null)
            {
                playerHp = debtSystem.NotifyEnemyKilled(
                    isViego,
                    burst.GrantsMajorKillHeal,
                    burst.BloodDebtReward,
                    playerHp,
                    playerMaxHp);
            }
        }

        public void ExecuteDashImpaleSweep(
            Vector2 center,
            int facingDir,
            int spikesLevel,
            RelicConfigSO cfg,
            BloodDebtSystem debtSystem,
            HashSet<EntityId> dashHitIds,
            ref float playerHp,
            float playerMaxHp,
            out int goldEarned,
            out bool gotDashKill)
        {
            goldEarned = 0;
            gotDashKill = false;
            if (spikesLevel <= 0 || dashHitIds == null) return;

            RelicLevelParams p = cfg != null ? cfg.GetParamsForLevel(spikesLevel) : default;
            float dmg = p.baseDamage > 0f ? p.baseDamage : (spikesLevel >= 3 ? 64f : (spikesLevel == 2 ? 44f : 28f));
            float mult = debtSystem != null ? debtSystem.AttackMultiplier : 1f;
            float finalDmg = dmg * mult;

            int count = Physics2D.OverlapBox(center, new Vector2(1.45f, 1.85f), 0f, _enemyBoxFilter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlapBuffer[i];
                if (col == null) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                EntityId id = ((Component)target).GetEntityId();
                if (!dashHitIds.Add(id)) continue;

                Vector2 hitPt = col.ClosestPoint(center);
                DamageReport rep = target.ReceiveDamage(new DamageRequest
                {
                    Amount = finalDmg,
                    HitPoint = hitPt,
                    HitDirection = new Vector2(facingDir, 0f),
                    Kind = AttackKind.ViegoClaw,
                    BloodDebtStacks = debtSystem != null ? debtSystem.CurrentStacks : 0,
                    CanBreakFrontShield = spikesLevel >= 2,
                    HitstopSec = 0f,
                    KnockbackSpeed = 3.5f
                });

                if (rep.Outcome == DamageOutcome.Hit || rep.Outcome == DamageOutcome.Killed)
                {
                    if (debtSystem != null)
                    {
                        debtSystem.NotifyMeleeHit(true, rep.TargetIsElite || rep.TargetIsHighArmor);
                    }
                    if (rep.Outcome == DamageOutcome.Killed)
                    {
                        gotDashKill = true;
                        goldEarned += rep.GoldReward;
                        if (debtSystem != null)
                        {
                            playerHp = debtSystem.NotifyEnemyKilled(true, rep.GrantsMajorKillHeal, rep.BloodDebtReward, playerHp, playerMaxHp);
                        }
                    }

                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = hitPt,
                        Direction = new Vector2(facingDir, 0f),
                        Kind = AttackKind.ViegoClaw,
                        Outcome = rep.Outcome,
                        IsElite = rep.TargetIsElite,
                        ShieldBroken = rep.ShieldWasBroken,
                        HitstopSec = 0f,
                        ImpulseForce = rep.Outcome == DamageOutcome.Killed ? 0.35f : 0.16f,
                        AppliedDamage = rep.AppliedDamage,
                        BloodDebtReward = rep.Outcome == DamageOutcome.Killed ? Mathf.Max(1, rep.BloodDebtReward) : 0
                    });
                }
            }
        }

        public void ExecuteOverloadShatter(
            Vector2 center,
            int stacks,
            int relicLevel,
            RelicConfigSO cfg,
            BloodDebtSystem debtSystem,
            DualFormHFSM owner,
            ref float shieldHp,
            float maxHp,
            out int goldEarned,
            out float pendingDrainImmunitySec)
        {
            goldEarned = 0;
            pendingDrainImmunitySec = 0f;
            EnsurePoolAndVisuals();

            RelicLevelParams p = cfg != null ? cfg.GetParamsForLevel(relicLevel) : default;
            float radius = p.radiusOrRange > 0f ? p.radiusOrRange : (relicLevel >= 2 ? 18f : 14f);
            float baseDmg = p.baseDamage > 0f ? p.baseDamage : (relicLevel >= 2 ? 110f : 80f);
            float scaleDmg = p.stackDamageScale > 0f ? p.stackDamageScale : (relicLevel >= 2 ? 24f : 18f);
            float nonEliteDamage = baseDmg + scaleDmg * stacks;
            float shieldPerHitFrac = p.shieldPerHitFrac > 0f ? p.shieldPerHitFrac : 0.08f;
            float shieldCapFrac = p.shieldCapFrac > 0f
                ? p.shieldCapFrac
                : (relicLevel >= 3 ? 0.70f : (relicLevel == 2 ? 0.55f : 0.40f));

            int count = Physics2D.OverlapBox(center, new Vector2(radius * 2f, 10.0f), 0f, _enemyBoxFilter, _shatterBuffer);
            _shatterHitIds.Clear();
            int enemiesHit = 0;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _shatterBuffer[i];
                if (col == null) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                EntityId key = ((Component)target).GetEntityId();
                if (!_shatterHitIds.Add(key)) continue;

                Vector2 closest = col.ClosestPoint(center);
                if (Vector2.Distance(center, closest) > radius) continue;

                enemiesHit++;
                EnemyBase eb = target as EnemyBase;
                bool isElite = eb != null && eb.IsElite;

                if (isElite)
                {
                    if (relicLevel >= 2)
                    {
                        float staggerSec = p.eliteStaggerSec > 0f ? p.eliteStaggerSec : 1.0f;
                        eb.ForceStagger(staggerSec);
                    }
                    DamageReport chipReport = target.ReceiveDamage(new DamageRequest
                    {
                        Amount = relicLevel >= 2 ? 40f : 20f,
                        HitPoint = closest,
                        HitDirection = (closest - center).normalized,
                        Kind = AttackKind.RelicOverloadShatter,
                        BloodDebtStacks = stacks,
                        CanBreakFrontShield = relicLevel >= 2,
                        HitstopSec = 0.02f,
                        KnockbackSpeed = 0f
                    });
                    if (chipReport.Outcome == DamageOutcome.Killed)
                    {
                        goldEarned += chipReport.GoldReward;
                        if (chipReport.AmmoReward > 0 && RefundBullets(chipReport.AmmoReward))
                        {
                            GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
                        }
                        if (debtSystem != null) debtSystem.AddStacks(Mathf.Max(1, chipReport.BloodDebtReward));
                    }
                    if (chipReport.Outcome == DamageOutcome.Hit || chipReport.Outcome == DamageOutcome.Killed)
                    {
                        CombatFeedbackBus.RaiseCombatHit(new HitContext
                        {
                            Point = closest,
                            Direction = (closest - center).normalized,
                            Kind = AttackKind.RelicOverloadShatter,
                            Outcome = chipReport.Outcome,
                            IsElite = chipReport.TargetIsElite,
                            ShieldBroken = chipReport.ShieldWasBroken,
                            HitstopSec = 0.02f,
                            ImpulseForce = 0.25f,
                            AppliedDamage = chipReport.AppliedDamage,
                            BloodDebtReward = chipReport.Outcome == DamageOutcome.Killed ? Mathf.Max(1, chipReport.BloodDebtReward) : 0
                        });
                    }
                }
                else
                {
                    DamageReport nukeReport = target.ReceiveDamage(new DamageRequest
                    {
                        Amount = nonEliteDamage,
                        HitPoint = closest,
                        HitDirection = ((closest - center).sqrMagnitude > 0.01f ? (closest - center).normalized : Vector2.right),
                        Kind = AttackKind.RelicOverloadShatter,
                        BloodDebtStacks = stacks,
                        CanBreakFrontShield = true,
                        HitstopSec = 0.03f,
                        KnockbackSpeed = 5.5f
                    });
                    if (nukeReport.Outcome == DamageOutcome.Killed)
                    {
                        goldEarned += nukeReport.GoldReward;
                        if (nukeReport.AmmoReward > 0 && RefundBullets(nukeReport.AmmoReward))
                        {
                            GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
                        }
                        if (debtSystem != null) debtSystem.AddStacks(Mathf.Max(1, nukeReport.BloodDebtReward));
                    }
                    if (nukeReport.Outcome == DamageOutcome.Hit || nukeReport.Outcome == DamageOutcome.Killed)
                    {
                        CombatFeedbackBus.RaiseCombatHit(new HitContext
                        {
                            Point = closest,
                            Direction = (closest - center).sqrMagnitude > 0.01f ? (closest - center).normalized : Vector2.right,
                            Kind = AttackKind.RelicOverloadShatter,
                            Outcome = nukeReport.Outcome,
                            IsElite = nukeReport.TargetIsElite,
                            ShieldBroken = nukeReport.ShieldWasBroken,
                            HitstopSec = 0.02f,
                            ImpulseForce = 0.22f,
                            AppliedDamage = nukeReport.AppliedDamage,
                            BloodDebtReward = nukeReport.Outcome == DamageOutcome.Killed ? Mathf.Max(1, nukeReport.BloodDebtReward) : 0
                        });
                    }
                }
            }

            if (enemiesHit > 0)
            {
                float gainedShield = maxHp * shieldPerHitFrac * enemiesHit;
                shieldHp = Mathf.Min(maxHp * shieldCapFrac, shieldHp + gainedShield);
            }

            if (relicLevel >= 3)
            {
                pendingDrainImmunitySec = p.drainImmunitySec > 0f ? p.drainImmunitySec : 3.0f;
                if (relicZonePrefab != null)
                {
                    float zoneDur = p.zoneDurationSec > 0f ? p.zoneDurationSec : 4.0f;
                    float tickDmg = p.zoneTickDamage > 0f ? p.zoneTickDamage : 16f;
                    RelicHazardZone domain = _pool != null
                        ? _pool.Spawn(relicZonePrefab, center + new Vector2(0f, 0.8f), Quaternion.identity)
                        : Instantiate(relicZonePrefab, center + new Vector2(0f, 0.8f), Quaternion.identity);
                    if (domain != null)
                    {
                        domain.ActivateZone(
                            center + new Vector2(0f, 0.8f),
                            new Vector2(10.0f, 3.6f),
                            zoneDur,
                            tickDmg,
                            0.50f,
                            new Color(0.95f, 0.14f, 0.24f, 0.45f),
                            AttackKind.RelicBurningZone,
                            owner,
                            _pool,
                            relicZonePrefab);
                    }
                }
            }
        }

        public void SpawnBoilingBloodwave(
            int facingDir,
            int relicLevel,
            RelicConfigSO cfg,
            float clawBaseDamage,
            BloodDebtSystem debtSystem,
            DualFormHFSM owner)
        {
            EnsurePoolAndVisuals();
            if (bloodwavePrefab == null || relicLevel <= 0) return;

            RelicLevelParams p = cfg != null ? cfg.GetParamsForLevel(relicLevel) : default;
            float debtMult = debtSystem != null ? debtSystem.AttackMultiplier : 1f;
            float dmgMult = p.damageMultiplier > 0f ? p.damageMultiplier : (relicLevel >= 2 ? 0.85f : 0.65f);
            float waveDamage = clawBaseDamage * debtMult * dmgMult;
            float maxRange = p.radiusOrRange > 0f ? p.radiusOrRange : (relicLevel >= 2 ? 10.0f : 7.5f);
            float killGraceSec = relicLevel >= 3 ? (p.killGraceOverrideSec > 0f ? p.killGraceOverrideSec : 0.90f) : -1f;
            float trailDur = relicLevel >= 3 ? (p.zoneDurationSec > 0f ? p.zoneDurationSec : 2.0f) : 0f;
            float trailTick = p.zoneTickDamage > 0f ? p.zoneTickDamage : 10f;

            Vector2 origin = (Vector2)transform.position + new Vector2(facingDir * 0.95f, 1.05f);
            BloodwaveProjectile wave = _pool != null
                ? _pool.Spawn(bloodwavePrefab, origin, Quaternion.identity)
                : Instantiate(bloodwavePrefab, origin, Quaternion.identity);
            if (wave != null)
            {
                wave.Launch(
                    origin,
                    facingDir,
                    relicLevel,
                    waveDamage,
                    maxRange,
                    killGraceSec,
                    trailDur,
                    trailTick,
                    owner,
                    _pool,
                    bloodwavePrefab,
                    relicZonePrefab);
                CombatFeedbackBus.RaiseBloodwaveLaunched(origin, facingDir);
            }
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
