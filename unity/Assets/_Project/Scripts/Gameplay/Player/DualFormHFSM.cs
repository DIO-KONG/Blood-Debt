using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Animation;
using BloodDebt.Gameplay.Input;
using BloodDebt.Level;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Authoritative Dual-Form Hierarchical Finite State Machine governing Mordecai (15 clips)
    /// and Viego (12 clips), deterministic animation synchronization, combat combos,
    /// interactable triggers, and all survival valves.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [RequireComponent(typeof(PlayerInputStateMachine))]
    [RequireComponent(typeof(BloodDebtSystem))]
    [RequireComponent(typeof(PlayerCombat))]
    public class DualFormHFSM : MonoBehaviour, IDamageable, IPlayerInteractionContext
    {
        [Header("Core Dependencies")]
        [SerializeField] private PlayerFormConfigSO config;
        [SerializeField] private GameObject mordecaiVisual;
        [SerializeField] private GameObject viegoVisual;
        [SerializeField] private ActorAnimatorDriver mordecaiAnimator;
        [SerializeField] private ActorAnimatorDriver viegoAnimator;
        [SerializeField] private Light2D lanternLight;
        [SerializeField] private Light2D bloodAuraLight;

        private PlayerController2D _motor;
        private PlayerInputStateMachine _input;
        private BloodDebtSystem _debt;
        private PlayerCombat _combat;
        private PlayerRelicInventory _relics;
        private SpriteRenderer _mordecaiSr;
        private SpriteRenderer _viegoSr;
        private MaterialPropertyBlock _playerMpb;
        private float _playerFlashTimerSec;

        private static readonly int PlayerFlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int PlayerFlashColorId = Shader.PropertyToID("_FlashColor");

        private ContactFilter2D _interactFilter;
        private readonly Collider2D[] _interactHits = new Collider2D[8];

        private float _stateElapsedSec;
        private float _stateDurationSec;
        private float _dodgeCooldownTimerSec;
        private float _mordecaiMeleeFatigueTimerSec;
        private float _mordecaiShootFatigueTimerSec;
        private float _postHitInvulnSec;
        private float _hitstopRemainingSec;
        private float _interactPromptCooldownSec;
        private float _pendingPostShatterDrainImmunitySec;
        private bool _hasFiredThisAttack;
        private bool _hasFiredWaveThisSwing;

        // Post-swing combo chain tracking (allows brief idle/run gap without breaking combo feel)
        private int _comboStepIndex;
        private float _comboExpireAtUnscaled;
        private float _aegisCooldownTimerSec;
        private readonly HashSet<EntityId> _dashImpaledIds = new HashSet<EntityId>(8);

        private float _lanternBaseIntensity = 2.35f;

        public PlayerForm CurrentForm { get; private set; } = PlayerForm.Mordecai;
        public PlayerActionState CurrentState { get; private set; } = PlayerActionState.Idle;
        public RunPhase CurrentRunPhase { get; private set; } = RunPhase.Playing;
        public float CurrentHp { get; private set; } = 100f;
        public float MaxHp => (config != null ? config.maxHp : 100f) + MetaSaveService.BonusMaxHp;
        public float CurrentShieldHp { get; private set; }
        public int Gold { get; private set; }
        public PlayerRelicInventory RelicInventory => _relics;
        public bool IsAlive => CurrentState != PlayerActionState.Death && CurrentHp > 0f;
        public bool IsViegoDashing => CurrentForm == PlayerForm.Viego && CurrentState == PlayerActionState.Dash;
        public float HitstopRemainingSec => _hitstopRemainingSec;
        public float MordecaiMeleeFatigueRemainingSec => _mordecaiMeleeFatigueTimerSec;
        public float MordecaiShootFatigueRemainingSec => _mordecaiShootFatigueTimerSec;
        public ActorAnimatorDriver ActiveAnimator => CurrentForm == PlayerForm.Viego ? viegoAnimator : mordecaiAnimator;

        private void Awake()
        {
            _motor = GetComponent<PlayerController2D>();
            _input = GetComponent<PlayerInputStateMachine>();
            _debt = GetComponent<BloodDebtSystem>();
            _combat = GetComponent<PlayerCombat>();
            _relics = GetComponent<PlayerRelicInventory>();

            if (mordecaiVisual != null) _mordecaiSr = mordecaiVisual.GetComponent<SpriteRenderer>();
            if (viegoVisual != null) _viegoSr = viegoVisual.GetComponent<SpriteRenderer>();
            if (lanternLight != null) _lanternBaseIntensity = lanternLight.intensity;

            _interactFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true };
            _interactFilter.SetLayerMask(1 << BloodDebtConstants.LayerInteractable);
        }

        public void WireReferences(
            PlayerFormConfigSO formCfg,
            BloodDebtFormulaConfigSO debtCfg,
            GameObject mordecaiObj,
            GameObject viegoObj,
            ActorAnimatorDriver mordAnim,
            ActorAnimatorDriver viegAnim,
            Light2D lantern,
            Light2D bloodAura,
            Light2D muzzleLight,
            LineRenderer tracerLine)
        {
            config = formCfg;
            mordecaiVisual = mordecaiObj;
            viegoVisual = viegoObj;
            mordecaiAnimator = mordAnim;
            viegoAnimator = viegAnim;
            lanternLight = lantern;
            bloodAuraLight = bloodAura;
            if (lantern != null) _lanternBaseIntensity = lantern.intensity;
            if (mordecaiObj != null) _mordecaiSr = mordecaiObj.GetComponent<SpriteRenderer>();
            if (viegoObj != null) _viegoSr = viegoObj.GetComponent<SpriteRenderer>();

            if (_motor == null) _motor = GetComponent<PlayerController2D>();
            if (_debt == null) _debt = GetComponent<BloodDebtSystem>();
            if (_combat == null) _combat = GetComponent<PlayerCombat>();
            if (_relics == null) _relics = GetComponent<PlayerRelicInventory>();

            _motor.SetConfigAndVisuals(formCfg, new[]
            {
                mordecaiObj != null ? mordecaiObj.transform : null,
                viegoObj != null ? viegoObj.transform : null
            });
            _debt.SetConfig(debtCfg);
            _combat.SetConfig(formCfg, muzzleLight, tracerLine);
        }

        public void ResetRunAtSpawn(Vector3 spawnPos)
        {
            CurrentRunPhase = RunPhase.Playing;
            CurrentForm = PlayerForm.Mordecai;
            CurrentHp = MaxHp;
            CurrentShieldHp = 0f;
            Gold = 0;
            _dodgeCooldownTimerSec = 0f;
            _mordecaiMeleeFatigueTimerSec = 0f;
            _mordecaiShootFatigueTimerSec = 0f;
            _postHitInvulnSec = 0f;
            _hitstopRemainingSec = 0f;
            _pendingPostShatterDrainImmunitySec = 0f;
            _comboStepIndex = 0;
            _comboExpireAtUnscaled = 0f;

            _motor.ResetMotor(spawnPos, facing: 1);
            _debt.ResetDebt();
            if (MetaSaveService.StartingBloodDebtPerStage > 0)
            {
                _debt.AddStacks(MetaSaveService.StartingBloodDebtPerStage, allowOverflow: false);
            }
            CurrentShieldHp = MetaSaveService.StageStartShieldHp;
            _aegisCooldownTimerSec = 2.0f;
            _combat.RefillAmmoToFull();
            if (_relics != null) _relics.ResetAll();
            _input.FlushAllBuffers();

            SwitchVisualRoot(PlayerForm.Mordecai, "idle", isLoop: true);
            EnterState(PlayerActionState.Idle, 0f);

            GameEventBus.RaiseFormChanged(CurrentForm);
            GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, false);
            GameEventBus.RaiseShieldChanged(CurrentShieldHp, MaxHp);
            GameEventBus.RaiseGoldChanged(Gold, 0);
            GameEventBus.RaiseRunPhaseChanged(RunPhase.Playing);
        }

        public void PlaceAtNewThemeStageStart(Vector3 spawnPos)
        {
            CurrentRunPhase = RunPhase.Playing;
            CurrentForm = PlayerForm.Mordecai;
            CurrentShieldHp = MetaSaveService.StageStartShieldHp;
            _aegisCooldownTimerSec = 2.0f;
            _dodgeCooldownTimerSec = 0f;
            _mordecaiMeleeFatigueTimerSec = 0f;
            _mordecaiShootFatigueTimerSec = 0f;
            _postHitInvulnSec = 0f;
            _hitstopRemainingSec = 0f;
            _pendingPostShatterDrainImmunitySec = 0f;
            _comboStepIndex = 0;
            _comboExpireAtUnscaled = 0f;

            _motor.ResetMotor(spawnPos, facing: 1);
            _debt.ResetDebt();
            if (MetaSaveService.StartingBloodDebtPerStage > 0)
            {
                _debt.AddStacks(MetaSaveService.StartingBloodDebtPerStage, allowOverflow: false);
            }
            GameEventBus.RaiseAmmoChanged(_combat.CurrentAmmo, _combat.MaxAmmo);
            _input.FlushAllBuffers();

            SwitchVisualRoot(PlayerForm.Mordecai, "idle", isLoop: true);
            EnterState(PlayerActionState.Idle, 0f);

            GameEventBus.RaiseFormChanged(CurrentForm);
            GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, false);
            GameEventBus.RaiseShieldChanged(CurrentShieldHp, MaxHp);
            GameEventBus.RaiseGoldChanged(Gold, 0);
            GameEventBus.RaiseRelicsChanged();
            GameEventBus.RaiseRunPhaseChanged(RunPhase.Playing);
        }

        public void CompleteFinalVictory()
        {
            CurrentRunPhase = RunPhase.Victory;
            _motor.ClearHorizontalOverride();
            GameEventBus.RaiseRunPhaseChanged(RunPhase.Victory);
            GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_VICTORY"), 8.0f);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0) return true;
            if (Gold < amount) return false;
            Gold -= amount;
            GameEventBus.RaiseGoldChanged(Gold, -amount);
            return true;
        }

        public void HealToFull()
        {
            CurrentHp = MaxHp;
            GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
        }

        private void Update()
        {
            if (GameEventBus.IsGamePaused)
            {
                return;
            }

            _combat.TickVisualFlashes(Time.deltaTime);

            if (_playerFlashTimerSec > 0f)
            {
                _playerFlashTimerSec = Mathf.Max(0f, _playerFlashTimerSec - Time.deltaTime);
                if (_playerFlashTimerSec <= 0f)
                {
                    SetPlayerFlash(0f, Color.white);
                }
            }

            // Subtle lantern breathing flicker for Mordecai
            if (CurrentForm == PlayerForm.Mordecai && lanternLight != null && CurrentRunPhase == RunPhase.Playing)
            {
                lanternLight.intensity = _lanternBaseIntensity * (0.94f + 0.08f * Mathf.Sin(Time.time * 7.5f));
            }

            if (_postHitInvulnSec > 0f)
            {
                _postHitInvulnSec = Mathf.Max(0f, _postHitInvulnSec - Time.deltaTime);
                UpdateInvulnTint(true);
            }
            else
            {
                UpdateInvulnTint(false);
            }

            if (CurrentRunPhase != RunPhase.Playing || !IsAlive)
            {
                return;
            }

            if (_hitstopRemainingSec > 0f)
            {
                _hitstopRemainingSec = Mathf.Max(0f, _hitstopRemainingSec - Time.deltaTime);
                if (ActiveAnimator != null) ActiveAnimator.SetWorldScaleAndHitstop(_hitstopRemainingSec > 0f, 1f);
                return;
            }

            // Viego continuous bleed scaled by LocalTimeScaleService (breach dilation cuts drain by 75%)
            if (CurrentForm == PlayerForm.Viego && CurrentState != PlayerActionState.Death)
            {
                bool wasFrozen = _debt.IsDrainFrozen;
                CurrentHp = _debt.TickDrain(Time.deltaTime, LocalTimeScaleService.WorldDeltaTime, CurrentHp, MaxHp);
                GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen || wasFrozen);
                if (CurrentHp <= 0f)
                {
                    DieFromBleedOrDamage("CAUSE_BLOOD_DRAIN");
                    return;
                }
            }

            // Relic #6: Consecrated Oil Aegis periodically grants protective Shield in Mordecai form
            if (CurrentForm == PlayerForm.Mordecai && _relics != null && CurrentState != PlayerActionState.Death)
            {
                int aegisLv = _relics.GetLevel(RelicId.ConsecratedOilAegis);
                if (aegisLv > 0)
                {
                    RelicConfigSO aCfg = _relics.GetConfig(RelicId.ConsecratedOilAegis);
                    RelicLevelParams aParams = aCfg != null ? aCfg.GetParamsForLevel(aegisLv) : default;
                    float interval = aParams.zoneDurationSec > 0f ? aParams.zoneDurationSec : (aegisLv >= 3 ? 10f : (aegisLv == 2 ? 14f : 18f));
                    float shieldAdd = aParams.baseDamage > 0f ? aParams.baseDamage : (aegisLv >= 3 ? 40f : (aegisLv == 2 ? 28f : 18f));
                    float shieldCap = MaxHp * (aParams.shieldCapFrac > 0f ? aParams.shieldCapFrac : 0.45f);

                    _aegisCooldownTimerSec -= Time.deltaTime;
                    if (_aegisCooldownTimerSec <= 0f)
                    {
                        _aegisCooldownTimerSec = interval;
                        if (CurrentShieldHp < shieldCap - 0.5f)
                        {
                            CurrentShieldHp = Mathf.Min(shieldCap, CurrentShieldHp + shieldAdd);
                            GameEventBus.RaiseShieldChanged(CurrentShieldHp, MaxHp);
                            GameEventBus.RaiseFloatingStatus(
                                (Vector2)transform.position + new Vector2(0f, 2.2f),
                                LocalizationService.Get("FCT_AEGIS_SHIELD"),
                                5);
                        }
                    }
                }
            }

            UpdateNearbyInteractablePrompt();
        }

        private void FixedUpdate()
        {
            if (GameEventBus.IsGamePaused)
            {
                return;
            }

            if (CurrentRunPhase != RunPhase.Playing)
            {
                _motor.IntegrateMovementStep(0f, suspendGravity: true);
                return;
            }

            if (_hitstopRemainingSec > 0f)
            {
                _motor.Rb.linearVelocity = Vector2.zero;
                return;
            }

            _dodgeCooldownTimerSec = Mathf.Max(0f, _dodgeCooldownTimerSec - Time.fixedDeltaTime);
            _mordecaiMeleeFatigueTimerSec = Mathf.Max(0f, _mordecaiMeleeFatigueTimerSec - Time.fixedDeltaTime);
            _mordecaiShootFatigueTimerSec = Mathf.Max(0f, _mordecaiShootFatigueTimerSec - Time.fixedDeltaTime);
            _stateElapsedSec += Time.fixedDeltaTime;

            _motor.SampleGroundState(CurrentForm);

            if (CurrentState == PlayerActionState.Death)
            {
                _motor.IntegrateMovementStep(0f, suspendGravity: false);
                if (_stateElapsedSec >= _stateDurationSec)
                {
                    CurrentRunPhase = RunPhase.Defeat;
                    GameEventBus.RaiseRunPhaseChanged(RunPhase.Defeat);
                    GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_DEFEAT"), 6.0f);
                }
                return;
            }

            // 1. Universal priority interrupt: Lantern Shatter [F] from any live Mordecai state
            if (CurrentForm == PlayerForm.Mordecai &&
                CurrentState != PlayerActionState.Transform &&
                _input.TryConsume(PlayerInputCommand.ShatterLantern))
            {
                BeginLanternShatter(isForcedLastStand: false);
                _motor.IntegrateMovementStep(0f, suspendGravity: false);
                return;
            }

            // 2. Transform -> Roar handoff
            if (CurrentState == PlayerActionState.Transform)
            {
                _motor.SetDodgeLayer(true);
                _motor.IntegrateMovementStep(0f, suspendGravity: false);
                if (_stateElapsedSec >= _stateDurationSec)
                {
                    CompleteTransformIntoViego();
                }
                return;
            }

            // 3. Viego contact chest smashing check on trigger overlap
            if (CurrentForm == PlayerForm.Viego)
            {
                TrySmashOverlappingChests();
            }

            // 4. Process current state kinematics & transitions
            StepActiveState(Time.fixedDeltaTime);

            // Sync running/idle animation clip speed continuously with Blood Debt speed multiplier
            if (CurrentForm == PlayerForm.Viego && CurrentState == PlayerActionState.Run)
            {
                if (ActiveAnimator != null) ActiveAnimator.SetWorldScaleAndHitstop(false, 1f);
                if (viegoAnimator != null) viegoAnimator.PlayLoop("run", _debt.SpeedMultiplier);
            }
        }

        private void StepActiveState(float dt)
        {
            float moveX = _input.HorizontalAxis;
            float moveSpeed = CurrentForm == PlayerForm.Mordecai
                ? config.mordecaiMoveSpeed
                : Mathf.Min(config.viegoMaxMoveSpeedCap, config.viegoBaseMoveSpeed * _debt.SpeedMultiplier);

            // Handle variable jump cut when ascending in locomotion states
            if (!_motor.IsGrounded && _motor.VerticalVelocity > 0f && _input.TryConsumeJumpCut())
            {
                if (CurrentState == PlayerActionState.Jump || CurrentState == PlayerActionState.Idle ||
                    CurrentState == PlayerActionState.Run || CurrentState == PlayerActionState.FallIdle)
                {
                    _motor.ApplyJumpCut();
                }
            }

            switch (CurrentState)
            {
                case PlayerActionState.Idle:
                case PlayerActionState.Run:
                case PlayerActionState.Land:
                case PlayerActionState.Reload:
                case PlayerActionState.Jump:
                case PlayerActionState.FallIdle:
                    StepLocomotionAndActions(moveX, moveSpeed);
                    break;

                case PlayerActionState.Roar:
                    _motor.ClearHorizontalOverride();
                    if (_stateElapsedSec >= config.roarCancelAfterSec && TryConsumeLocomotionInterrupt(moveX))
                    {
                        return;
                    }
                    _motor.IntegrateMovementStep(moveX * moveSpeed * 0.45f, suspendGravity: false);
                    if (_stateElapsedSec >= _stateDurationSec)
                    {
                        TransitionToIdleOrFall();
                    }
                    break;

                case PlayerActionState.Roll:
                case PlayerActionState.FallToRoll:
                    _motor.SetDodgeLayer(_stateElapsedSec <= config.rollIFrameSec);
                    _motor.IntegrateMovementStep(0f, suspendGravity: false);
                    if (_stateElapsedSec >= _stateDurationSec)
                    {
                        _motor.SetDodgeLayer(false);
                        _motor.ClearHorizontalOverride();
                        TransitionToIdleOrFall();
                    }
                    break;

                case PlayerActionState.Dash:
                    float dashSpeed = config.dashDistance / Mathf.Max(0.05f, config.dashDurationSec);
                    if (_stateElapsedSec >= _stateDurationSec - 0.0005f)
                    {
                        _motor.SetDodgeLayer(false);
                        _motor.ClearHorizontalOverride();
                        _motor.Rb.linearVelocity = Vector2.zero;
                        TransitionToIdleOrFall();
                        break;
                    }
                    _motor.SetDodgeLayer(true);
                    _motor.SweepForwardDoorBreach(_motor.FacingDirection, dashSpeed);
                    float hpBeforeHazardDash = CurrentHp;
                    _combat.ExecuteDashHazardSweep(
                        (Vector2)transform.position + new Vector2(_motor.FacingDirection * 0.45f, 1.0f),
                        _debt,
                        ref hpBeforeHazardDash,
                        MaxHp,
                        out int hazardDashGold);
                    if (!Mathf.Approximately(hpBeforeHazardDash, CurrentHp))
                    {
                        CurrentHp = hpBeforeHazardDash;
                        GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
                    }
                    AddGold(hazardDashGold);
                    if (_relics != null)
                    {
                        int spikesLv = _relics.GetLevel(RelicId.CrimsonPhantomSpikes);
                        if (spikesLv > 0)
                        {
                            float hpBeforeDash = CurrentHp;
                            _combat.ExecuteDashImpaleSweep(
                                (Vector2)transform.position + new Vector2(_motor.FacingDirection * 0.45f, 1.0f),
                                _motor.FacingDirection,
                                spikesLv,
                                _relics.GetConfig(RelicId.CrimsonPhantomSpikes),
                                _debt,
                                _dashImpaledIds,
                                ref hpBeforeDash,
                                MaxHp,
                                out int dashGold,
                                out bool gotDashKill);
                            if (!Mathf.Approximately(hpBeforeDash, CurrentHp))
                            {
                                CurrentHp = hpBeforeDash;
                                GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
                            }
                            AddGold(dashGold);
                            if (gotDashKill && spikesLv >= 3)
                            {
                                _dodgeCooldownTimerSec *= 0.65f;
                            }
                        }
                    }
                    _motor.SetHorizontalOverride(_motor.FacingDirection * dashSpeed);
                    _motor.IntegrateMovementStep(0f, suspendGravity: true);
                    break;

                case PlayerActionState.SlashA:
                case PlayerActionState.SlashB:
                    StepMeleeState(
                        isMordecai: true,
                        kind: AttackKind.MordecaiSword,
                        dmg: CurrentState == PlayerActionState.SlashA ? config.slashADamage : config.slashBDamage,
                        actStart: CurrentState == PlayerActionState.SlashA ? config.slashAActiveStartSec : config.slashBActiveStartSec,
                        actEnd: CurrentState == PlayerActionState.SlashA ? config.slashAActiveEndSec : config.slashBActiveEndSec,
                        cancelAfter: CurrentState == PlayerActionState.SlashA ? config.slashACancelSec : config.slashBCancelSec,
                        nextCombo: CurrentState == PlayerActionState.SlashA ? PlayerActionState.SlashB : (PlayerActionState?)null,
                        lungeSpeed: 1.8f,
                        moveX: moveX);
                    break;

                case PlayerActionState.Claw1:
                case PlayerActionState.Claw2:
                case PlayerActionState.Claw3:
                    float cDmg = CurrentState == PlayerActionState.Claw1 ? config.claw1Damage
                        : (CurrentState == PlayerActionState.Claw2 ? config.claw2Damage : config.claw3Damage);
                    float cStart = CurrentState == PlayerActionState.Claw1 ? config.claw1ActiveStartSec
                        : (CurrentState == PlayerActionState.Claw2 ? config.claw2ActiveStartSec : config.claw3ActiveStartSec);
                    float cEnd = CurrentState == PlayerActionState.Claw1 ? config.claw1ActiveEndSec
                        : (CurrentState == PlayerActionState.Claw2 ? config.claw2ActiveEndSec : config.claw3ActiveEndSec);
                    float cCancel = CurrentState == PlayerActionState.Claw1 ? config.claw1CancelSec
                        : (CurrentState == PlayerActionState.Claw2 ? config.claw2CancelSec : config.claw3CancelSec);
                    float cLunge = CurrentState == PlayerActionState.Claw1 ? config.claw1LungeSpeed
                        : (CurrentState == PlayerActionState.Claw2 ? config.claw2LungeSpeed : config.claw3LungeSpeed);
                    PlayerActionState? nextClaw = CurrentState == PlayerActionState.Claw1 ? PlayerActionState.Claw2
                        : (CurrentState == PlayerActionState.Claw2 ? PlayerActionState.Claw3 : (PlayerActionState?)null);

                    StepMeleeState(false, AttackKind.ViegoClaw, cDmg, cStart, cEnd, cCancel, nextClaw, cLunge, moveX);
                    break;

                case PlayerActionState.Shoot:
                    if (!_hasFiredThisAttack && _stateElapsedSec >= config.shootFireAtSec)
                    {
                        _hasFiredThisAttack = true;
                        float hpBeforeShot = CurrentHp;
                        _combat.ExecuteFlintlockShot(_motor.FacingDirection, _debt, _relics, this, ref hpBeforeShot, MaxHp, out int g);
                        if (!Mathf.Approximately(hpBeforeShot, CurrentHp))
                        {
                            CurrentHp = hpBeforeShot;
                            GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
                        }
                        AddGold(g);
                        float recoilVel = -_motor.FacingDirection * (config.flintlockRecoilDistance / Mathf.Max(0.04f, config.flintlockRecoilDurationSec));
                        _motor.ApplyRecoil(recoilVel, config.flintlockRecoilDurationSec);
                    }
                    _motor.IntegrateMovementStep(0f, suspendGravity: false);
                    if (_stateElapsedSec >= _stateDurationSec)
                    {
                        _mordecaiShootFatigueTimerSec = config.mordecaiShootFatigueSec;
                        if (_combat.CurrentAmmo > 0 && _combat.CurrentAmmo < _combat.MaxAmmo && mordecaiAnimator != null && mordecaiAnimator.HasAction("reload"))
                        {
                            EnterOneShotState(PlayerActionState.Reload, "reload", config.reloadAnimDurationSec * 0.65f);
                        }
                        else
                        {
                            TransitionToIdleOrFall();
                        }
                    }
                    break;

                case PlayerActionState.Interact:
                    _motor.IntegrateMovementStep(0f, suspendGravity: false);
                    if (_stateElapsedSec >= _stateDurationSec)
                    {
                        TransitionToIdleOrFall();
                    }
                    break;

                case PlayerActionState.Hit:
                    _motor.IntegrateMovementStep(0f, suspendGravity: false);
                    if (_stateElapsedSec >= _stateDurationSec)
                    {
                        _motor.ClearHorizontalOverride();
                        TransitionToIdleOrFall();
                    }
                    break;
            }
        }

        private void StepLocomotionAndActions(float moveX, float moveSpeed)
        {
            if (Mathf.Abs(moveX) > 0.05f)
            {
                _motor.SetFacing(moveX > 0f ? 1 : -1);
            }

            // 1. S + Space One-Way Drop-Through BEFORE Jump
            if (_input.TryConsumeDropThrough(_motor.IsGroundedOnOneWayOnly))
            {
                _motor.ExecuteDropThroughOneWay();
                EnterState(PlayerActionState.FallIdle, 0f);
                if (ActiveAnimator != null) ActiveAnimator.PlayLoop("fall_idle");
                _motor.IntegrateMovementStep(moveX * moveSpeed, suspendGravity: false);
                return;
            }

            // 2. Interact [E] (Mordecai chests/altar, Viego altar)
            if (_motor.IsGrounded && _input.TryConsume(PlayerInputCommand.Interact))
            {
                if (TryExecuteNearestInteractable())
                {
                    if (CurrentForm == PlayerForm.Mordecai && CurrentRunPhase == RunPhase.Playing)
                    {
                        EnterOneShotState(PlayerActionState.Interact, "interact", config.interactAnimDurationSec);
                    }
                    _motor.IntegrateMovementStep(0f, suspendGravity: false);
                    return;
                }
            }

            // 3. Roll / Viego Blood-Shadow Dash (only consume buffer when movement can execute!)
            bool canMordecaiRoll = CurrentForm == PlayerForm.Mordecai && _motor.IsGrounded;
            bool canViegoDash = CurrentForm == PlayerForm.Viego && (_motor.IsGrounded || _motor.HasAirDashAvailable);
            if (_dodgeCooldownTimerSec <= 0f && (canMordecaiRoll || canViegoDash) && _input.TryConsume(PlayerInputCommand.DodgeDash))
            {
                if (canMordecaiRoll)
                {
                    StartMordecaiRoll(isFallToRoll: false);
                    return;
                }
                if (_motor.TryConsumeAirDash())
                {
                    StartViegoDash();
                    return;
                }
            }

            // 4. Secondary Attack: Mordecai 5-round Flintlock (respects post-shot fatigue)
            if (CurrentForm == PlayerForm.Mordecai && _mordecaiShootFatigueTimerSec <= 0f && _input.TryConsume(PlayerInputCommand.SecondaryAttack))
            {
                if (_combat.TrySpendBullet())
                {
                    _hasFiredThisAttack = false;
                    EnterOneShotState(PlayerActionState.Shoot, "shoot", config.shootDurationSec);
                    _motor.IntegrateMovementStep(0f, suspendGravity: false);
                    return;
                }

                GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_NO_AMMO"), 1.8f);
            }

            // 5. Primary Attack: Sword 2-hit (with Mordecai inter-attack fatigue) / Blood Claw 3-hit
            bool canPrimaryAttack = CurrentForm == PlayerForm.Viego || _mordecaiMeleeFatigueTimerSec <= 0f;
            if (canPrimaryAttack && _input.TryConsume(PlayerInputCommand.PrimaryAttack))
            {
                BeginPrimaryAttackFromComboMemory();
                return;
            }

            // 6. Jump (Ground/Coyote OR Viego Air Double Jump — never consume buffer while airborne without an eligible jump!)
            bool canGroundOrCoyoteJump = _motor.IsGrounded || _motor.CanUseCoyoteJump;
            bool canViegoDoubleJump = !canGroundOrCoyoteJump && CurrentForm == PlayerForm.Viego && _motor.RemainingAirJumps > 0;
            if ((canGroundOrCoyoteJump || canViegoDoubleJump) && _input.TryConsume(PlayerInputCommand.Jump))
            {
                if (canGroundOrCoyoteJump)
                {
                    float h = CurrentForm == PlayerForm.Mordecai ? config.mordecaiJumpHeight : config.viegoFirstJumpHeight;
                    _motor.ExecuteGroundOrCoyoteJump(h);
                    EnterOneShotState(PlayerActionState.Jump, "jump", 0.28f);
                    _motor.IntegrateMovementStep(moveX * moveSpeed, suspendGravity: false);
                    return;
                }

                if (_motor.TryExecuteDoubleJump(config.viegoDoubleJumpHeight))
                {
                    EnterOneShotState(PlayerActionState.Jump, "jump", 0.26f);
                    _motor.IntegrateMovementStep(moveX * moveSpeed, suspendGravity: false);
                    return;
                }
            }

            // 7. Landing transitions (only play land after noticeable downward fall, not initial spawn)
            if (_motor.IsGrounded && !_motor.WasGroundedLastStep)
            {
                if (CurrentForm == PlayerForm.Mordecai &&
                    (_motor.LastAirVelocityY <= config.highFallRollThresholdVelY || _input.Peek(PlayerInputCommand.DodgeDash)) &&
                    _dodgeCooldownTimerSec <= 0f)
                {
                    _input.TryConsume(PlayerInputCommand.DodgeDash);
                    StartMordecaiRoll(isFallToRoll: true);
                    return;
                }

                if (_motor.LastAirVelocityY <= -2.2f)
                {
                    EnterOneShotState(PlayerActionState.Land, "land", config.landAnimDurationSec);
                    _motor.IntegrateMovementStep(moveX * moveSpeed, suspendGravity: false);
                    return;
                }
            }

            // 8. Non-interruptible brief landing/reload stays until elapsed unless canceled above
            if ((CurrentState == PlayerActionState.Land || CurrentState == PlayerActionState.Reload) &&
                _stateElapsedSec < _stateDurationSec)
            {
                if (CurrentState == PlayerActionState.Reload && Mathf.Abs(moveX) > 0.1f)
                {
                    // Reload animation is immediately cancelable by movement!
                }
                else
                {
                    _motor.IntegrateMovementStep(moveX * moveSpeed * 0.5f, suspendGravity: false);
                    return;
                }
            }

            // 9. Standard ground & airborne locomotion animation states
            _motor.IntegrateMovementStep(moveX * moveSpeed, suspendGravity: false);

            if (_motor.IsGrounded)
            {
                if (Mathf.Abs(moveX) > 0.05f)
                {
                    if (CurrentState != PlayerActionState.Run)
                    {
                        EnterState(PlayerActionState.Run, 0f);
                    }
                    if (ActiveAnimator != null) ActiveAnimator.PlayLoop("run", CurrentForm == PlayerForm.Viego ? _debt.SpeedMultiplier : 1f);
                }
                else
                {
                    if (CurrentState != PlayerActionState.Idle)
                    {
                        EnterState(PlayerActionState.Idle, 0f);
                    }
                    if (ActiveAnimator != null) ActiveAnimator.PlayLoop("idle");
                }
            }
            else
            {
                if (_motor.VerticalVelocity > 0.4f)
                {
                    if (CurrentState != PlayerActionState.Jump)
                    {
                        EnterOneShotState(PlayerActionState.Jump, "jump", 0.28f);
                    }
                }
                else if (CurrentState != PlayerActionState.FallIdle)
                {
                    EnterState(PlayerActionState.FallIdle, 0f);
                    if (ActiveAnimator != null) ActiveAnimator.PlayLoop("fall_idle");
                }
            }
        }

        private void StepMeleeState(
            bool isMordecai,
            AttackKind kind,
            float dmg,
            float actStart,
            float actEnd,
            float cancelAfter,
            PlayerActionState? nextCombo,
            float lungeSpeed,
            float moveX)
        {
            float lunge = (_stateElapsedSec >= 0.03f && _stateElapsedSec <= actEnd)
                ? _motor.FacingDirection * lungeSpeed
                : moveX * (isMordecai ? config.mordecaiMoveSpeed * 0.25f : config.viegoBaseMoveSpeed * 0.35f);
            _motor.IntegrateMovementStep(lunge, suspendGravity: false);

            if (_stateElapsedSec >= actStart && _stateElapsedSec <= actEnd)
            {
                if (!isMordecai && !_hasFiredWaveThisSwing)
                {
                    _hasFiredWaveThisSwing = true;
                    TryTriggerBoilingBloodwave(dmg);
                }

                float hpBeforeSwing = CurrentHp;
                _combat.ExecuteMeleeActiveWindow(
                    CurrentForm,
                    kind,
                    dmg,
                    _motor.FacingDirection,
                    _debt,
                    ref hpBeforeSwing,
                    MaxHp,
                    out int gold,
                    out bool refundedBullet);
                if (!Mathf.Approximately(hpBeforeSwing, CurrentHp))
                {
                    CurrentHp = hpBeforeSwing;
                    GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
                }

                if (gold > 0) AddGold(gold);
                if (refundedBullet) GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
            }

            if (_stateElapsedSec >= cancelAfter)
            {
                if (CurrentForm == PlayerForm.Mordecai && _dodgeCooldownTimerSec <= 0f && _input.TryConsume(PlayerInputCommand.DodgeDash))
                {
                    StartMordecaiRoll(false);
                    return;
                }
                if (CurrentForm == PlayerForm.Viego && _dodgeCooldownTimerSec <= 0f && _input.TryConsume(PlayerInputCommand.DodgeDash) && _motor.TryConsumeAirDash())
                {
                    StartViegoDash();
                    return;
                }
                if (nextCombo.HasValue && _input.TryConsume(PlayerInputCommand.PrimaryAttack))
                {
                    if (Mathf.Abs(moveX) > 0.1f) _motor.SetFacing(moveX > 0f ? 1 : -1);
                    StartAttackState(nextCombo.Value);
                    return;
                }
            }

            if (_stateElapsedSec >= _stateDurationSec)
            {
                if (isMordecai)
                {
                    _mordecaiMeleeFatigueTimerSec = CurrentState == PlayerActionState.SlashB
                        ? config.mordecaiSlashBFatigueSec
                        : config.mordecaiSlashAFatigueSec;
                }
                _comboExpireAtUnscaled = Time.unscaledTime + config.comboChainWindowSec;
                TransitionToIdleOrFall();
            }
        }

        private bool TryConsumeLocomotionInterrupt(float moveX)
        {
            if (Mathf.Abs(moveX) > 0.1f)
            {
                _motor.SetFacing(moveX > 0f ? 1 : -1);
            }
            if (_dodgeCooldownTimerSec <= 0f && _input.TryConsume(PlayerInputCommand.DodgeDash) && _motor.TryConsumeAirDash())
            {
                StartViegoDash();
                return true;
            }
            if (_input.TryConsume(PlayerInputCommand.PrimaryAttack))
            {
                BeginPrimaryAttackFromComboMemory();
                return true;
            }
            return false;
        }

        private void BeginPrimaryAttackFromComboMemory()
        {
            bool chainAlive = Time.unscaledTime <= _comboExpireAtUnscaled;
            if (CurrentForm == PlayerForm.Mordecai)
            {
                PlayerActionState next = (chainAlive && _comboStepIndex == 1)
                    ? PlayerActionState.SlashB
                    : PlayerActionState.SlashA;
                StartAttackState(next);
            }
            else
            {
                PlayerActionState next = PlayerActionState.Claw1;
                if (chainAlive && _comboStepIndex == 1) next = PlayerActionState.Claw2;
                else if (chainAlive && _comboStepIndex == 2) next = PlayerActionState.Claw3;
                StartAttackState(next);
            }
        }

        private void TryTriggerBoilingBloodwave(float clawBaseDamage)
        {
            if (_relics == null) return;
            int waveLv = _relics.GetLevel(RelicId.BoilingBloodwave);
            if (waveLv <= 0) return;

            RelicConfigSO cfg = _relics.GetConfig(RelicId.BoilingBloodwave);
            RelicLevelParams p = cfg != null ? cfg.GetParamsForLevel(waveLv) : default;
            float threshold = p.hpThreshold > 0f
                ? p.hpThreshold
                : (waveLv >= 3 ? 0.80f : (waveLv == 2 ? 0.65f : 0.50f));

            if (CurrentHp < MaxHp * threshold)
            {
                _combat.SpawnBoilingBloodwave(_motor.FacingDirection, waveLv, cfg, clawBaseDamage, _debt, this);
            }
        }

        private void StartAttackState(PlayerActionState attackState)
        {
            _combat.BeginNewSwing();
            _hasFiredThisAttack = false;
            _hasFiredWaveThisSwing = false;
            switch (attackState)
            {
                case PlayerActionState.SlashA:
                    _comboStepIndex = 1;
                    EnterOneShotState(PlayerActionState.SlashA, "slash_a", config.slashADurationSec);
                    break;
                case PlayerActionState.SlashB:
                    _comboStepIndex = 0;
                    _comboExpireAtUnscaled = 0f;
                    EnterOneShotState(PlayerActionState.SlashB, "slash_b", config.slashBDurationSec);
                    break;
                case PlayerActionState.Claw1:
                    _comboStepIndex = 1;
                    EnterOneShotState(PlayerActionState.Claw1, "claw_1", config.claw1DurationSec);
                    break;
                case PlayerActionState.Claw2:
                    _comboStepIndex = 2;
                    EnterOneShotState(PlayerActionState.Claw2, "claw_2", config.claw2DurationSec);
                    break;
                case PlayerActionState.Claw3:
                    _comboStepIndex = 0;
                    _comboExpireAtUnscaled = 0f;
                    EnterOneShotState(PlayerActionState.Claw3, "claw_3", config.claw3DurationSec);
                    break;
            }
            CombatFeedbackBus.RaisePlayerAttackStarted(CurrentForm, attackState, transform.position, _motor.FacingDirection);
        }

        private void StartMordecaiRoll(bool isFallToRoll)
        {
            float dur = isFallToRoll ? config.fallToRollDurationSec : config.rollDurationSec;
            float speed = config.rollDistance / Mathf.Max(0.05f, dur);
            _dodgeCooldownTimerSec = config.rollCooldownSec;
            _motor.SetDodgeLayer(true);
            _motor.SetHorizontalOverride(_motor.FacingDirection * speed);
            _motor.IntegrateMovementStep(0f, suspendGravity: false);
            EnterOneShotState(
                isFallToRoll ? PlayerActionState.FallToRoll : PlayerActionState.Roll,
                isFallToRoll ? "fall_to_roll" : "roll",
                dur);
        }

        private void StartViegoDash()
        {
            _dashImpaledIds.Clear();
            float dur = config.dashDurationSec;
            float speed = config.dashDistance / Mathf.Max(0.05f, dur);
            _dodgeCooldownTimerSec = config.dashCooldownSec;
            _motor.SetDodgeLayer(true);
            _motor.ZeroVerticalVelocity();
            _motor.SweepForwardDoorBreach(_motor.FacingDirection, speed);
            _motor.SetHorizontalOverride(_motor.FacingDirection * speed);
            _motor.IntegrateMovementStep(0f, suspendGravity: true);
            EnterOneShotState(PlayerActionState.Dash, "dash", dur);
            if (ActiveAnimator != null) ActiveAnimator.PlayLoop("dash", 1f, forceRestart: true);
        }

        private void BeginLanternShatter(bool isForcedLastStand)
        {
            _motor.ClearHorizontalOverride();
            _motor.SetDodgeLayer(true);
            _mordecaiMeleeFatigueTimerSec = 0f;
            _mordecaiShootFatigueTimerSec = 0f;
            _comboStepIndex = 0;
            _comboExpireAtUnscaled = 0f;
            _pendingPostShatterDrainImmunitySec = 0f;

            if (lanternLight != null)
            {
                lanternLight.enabled = false;
            }

            EnterOneShotState(PlayerActionState.Transform, "transform", config.transformAnimDurationSec);
            GameEventBus.RaiseLanternShattered(_debt.CurrentStacks, isForcedLastStand);

            // Relic #1: Overload Shatter detonates on active Lantern Shatter [F]
            if (!isForcedLastStand && _relics != null)
            {
                int shatterLv = _relics.GetLevel(RelicId.OverloadShatter);
                if (shatterLv > 0)
                {
                    RelicConfigSO cfg = _relics.GetConfig(RelicId.OverloadShatter);
                    float shield = CurrentShieldHp;
                    _combat.ExecuteOverloadShatter(
                        transform.position,
                        _debt.CurrentStacks,
                        shatterLv,
                        cfg,
                        _debt,
                        this,
                        ref shield,
                        MaxHp,
                        out int goldEarned,
                        out float drainImmunitySec);
                    CurrentShieldHp = shield;
                    _pendingPostShatterDrainImmunitySec = drainImmunitySec;
                    AddGold(goldEarned);
                    GameEventBus.RaiseShieldChanged(CurrentShieldHp, MaxHp);
                }
            }

            GameEventBus.RaisePromptChanged(
                isForcedLastStand
                    ? LocalizationService.Get("PROMPT_LAST_STAND")
                    : (_debt.IsAwakened
                        ? LocalizationService.Format("PROMPT_SHATTER_AWAKENED", _debt.CurrentStacks)
                        : LocalizationService.Format("PROMPT_SHATTER_WEAK", _debt.CurrentStacks)),
                3.0f);
        }

        private void CompleteTransformIntoViego()
        {
            CurrentForm = PlayerForm.Viego;
            _motor.SetDodgeLayer(false);
            _motor.ResetAirResources(PlayerForm.Viego);

            if (_pendingPostShatterDrainImmunitySec > 0f)
            {
                _debt.GrantDrainImmunity(_pendingPostShatterDrainImmunitySec);
                _pendingPostShatterDrainImmunitySec = 0f;
            }

            SwitchVisualRoot(PlayerForm.Viego, "roar", isLoop: false, config.roarAnimDurationSec);
            EnterState(PlayerActionState.Roar, config.roarAnimDurationSec);
            GameEventBus.RaiseFormChanged(PlayerForm.Viego);
            GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
        }

        private void SwitchVisualRoot(PlayerForm targetForm, string initialAction, bool isLoop, float oneShotDur = 0f)
        {
            if (targetForm == PlayerForm.Mordecai)
            {
                if (mordecaiVisual != null) mordecaiVisual.SetActive(true);
                if (mordecaiAnimator != null) mordecaiAnimator.OnViewActivated(initialAction, isLoop, oneShotDur, 1f);
                if (viegoVisual != null) viegoVisual.SetActive(false);
                if (lanternLight != null) lanternLight.enabled = true;
                if (bloodAuraLight != null) bloodAuraLight.enabled = false;
            }
            else
            {
                if (viegoVisual != null) viegoVisual.SetActive(true);
                if (viegoAnimator != null) viegoAnimator.OnViewActivated(initialAction, isLoop, oneShotDur, 1f);
                if (mordecaiVisual != null) mordecaiVisual.SetActive(false);
                if (lanternLight != null) lanternLight.enabled = false;
                if (bloodAuraLight != null) bloodAuraLight.enabled = true;
            }

            _motor.SetFacing(_motor.FacingDirection);
        }

        public DamageReport ReceiveDamage(in DamageRequest request)
        {
            if (!IsAlive || CurrentRunPhase != RunPhase.Playing)
            {
                return new DamageReport { Outcome = DamageOutcome.IgnoredInvulnerable };
            }

            // Rolling / Dashing / Transforming / Roaring / Post-hit invulnerable frames ignore damage
            if (_postHitInvulnSec > 0f ||
                CurrentState == PlayerActionState.Transform ||
                CurrentState == PlayerActionState.Roar ||
                CurrentState == PlayerActionState.Dash ||
                (CurrentState == PlayerActionState.Roll && _stateElapsedSec <= config.rollIFrameSec) ||
                (CurrentState == PlayerActionState.FallToRoll && _stateElapsedSec <= config.rollIFrameSec))
            {
                return new DamageReport { Outcome = DamageOutcome.IgnoredInvulnerable };
            }

            float incomingAmount = Mathf.Max(0f, request.Amount);
            if (CurrentShieldHp > 0f)
            {
                float absorbed = Mathf.Min(CurrentShieldHp, incomingAmount);
                CurrentShieldHp -= absorbed;
                incomingAmount -= absorbed;
                GameEventBus.RaiseShieldChanged(CurrentShieldHp, MaxHp);
                if (incomingAmount <= 0f)
                {
                    _postHitInvulnSec = 0.22f;
                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = request.HitPoint,
                        Direction = request.HitDirection,
                        Kind = request.Kind,
                        Outcome = DamageOutcome.Hit,
                        HitstopSec = 0.02f,
                        ImpulseForce = 0.25f,
                        AppliedDamage = request.Amount
                    });
                    return new DamageReport { Outcome = DamageOutcome.Hit, AppliedDamage = request.Amount };
                }
            }

            float nextHp = CurrentHp - incomingAmount;

            // Valve #4: Last Stand Shatter in Mordecai form
            if (nextHp <= 0f && CurrentForm == PlayerForm.Mordecai)
            {
                CurrentHp = _debt.ApplyLastStandShatter(MaxHp);
                if (MetaSaveService.HasLastStandStageRefresh)
                {
                    CurrentShieldHp = Mathf.Max(CurrentShieldHp, MaxHp * 0.15f);
                    GameEventBus.RaiseShieldChanged(CurrentShieldHp, MaxHp);
                }
                _postHitInvulnSec = config.transformAnimDurationSec + 0.35f;
                GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
                BeginLanternShatter(isForcedLastStand: true);
                CombatFeedbackBus.RaiseCombatHit(new HitContext
                {
                    Point = request.HitPoint,
                    Direction = request.HitDirection,
                    Kind = request.Kind,
                    Outcome = DamageOutcome.Hit,
                    HitstopSec = 0.06f,
                    ImpulseForce = 0.85f,
                    AppliedDamage = Mathf.Max(1f, request.Amount)
                });
                return new DamageReport { Outcome = DamageOutcome.Hit, AppliedDamage = Mathf.Max(1f, request.Amount) };
            }

            CurrentHp = Mathf.Max(0f, nextHp);
            GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);

            if (CurrentHp <= 0f)
            {
                string causeKey;
                switch (request.Kind)
                {
                    case AttackKind.HazardSpike: causeKey = "CAUSE_SPIKES"; break;
                    case AttackKind.HazardFlame: causeKey = "CAUSE_FLAME"; break;
                    case AttackKind.HazardAcid: causeKey = "CAUSE_ACID"; break;
                    case AttackKind.HazardExplosion: causeKey = "CAUSE_EXPLOSION"; break;
                    case AttackKind.EnemyProjectile: causeKey = "CAUSE_ENEMY_SHOT"; break;
                    default: causeKey = "CAUSE_ENEMY_MELEE"; break;
                }
                DieFromBleedOrDamage(causeKey);
                return new DamageReport { Outcome = DamageOutcome.Killed, AppliedDamage = request.Amount };
            }

            _postHitInvulnSec = CurrentForm == PlayerForm.Mordecai ? config.mordecaiPostHitInvulnSec : config.viegoPostHitInvulnSec;
            float hitstun = CurrentForm == PlayerForm.Mordecai ? config.mordecaiHitstunSec : config.viegoHitstunSec;
            float kbDir = Mathf.Abs(request.HitDirection.x) > 0.01f ? Mathf.Sign(request.HitDirection.x) : -_motor.FacingDirection;
            _motor.SetHorizontalOverride(kbDir * Mathf.Max(2.5f, request.KnockbackSpeed));
            EnterOneShotState(PlayerActionState.Hit, "hit", hitstun);
            _playerFlashTimerSec = 0.07f;
            SetPlayerFlash(1f, new Color(1.35f, 0.35f, 0.35f, 1f));

            CombatFeedbackBus.RaiseCombatHit(new HitContext
            {
                Point = request.HitPoint,
                Direction = request.HitDirection,
                Kind = request.Kind,
                Outcome = DamageOutcome.Hit,
                HitstopSec = 0.04f,
                ImpulseForce = 0.45f,
                AppliedDamage = request.Amount
            });

            return new DamageReport { Outcome = DamageOutcome.Hit, AppliedDamage = request.Amount };
        }

        private void DieFromBleedOrDamage(string causeKey)
        {
            CurrentHp = 0f;
            _motor.ClearHorizontalOverride();
            _motor.SetDodgeLayer(false);
            EnterOneShotState(PlayerActionState.Death, "death", config.deathAnimDurationSec);
            GameEventBus.RaisePlayerKilledBy(causeKey);
            GameEventBus.RaiseHealthChanged(0f, MaxHp, false);
        }

        public void GrantChestRewards(int gold, float healFraction, bool refillAmmo)
        {
            if (gold > 0) AddGold(gold);
            if (healFraction > 0f)
            {
                CurrentHp = Mathf.Min(MaxHp, CurrentHp + MaxHp * healFraction);
                GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
            }
            if (refillAmmo)
            {
                _combat.RefillAmmoToFull();
            }
        }

        public void GrantGreedChestRelicOrGold(int deterministicRollSeed, int fallbackBonusGold)
        {
            var rng = new System.Random(deterministicRollSeed);
            if (_relics != null && !_relics.AllOwned && rng.NextDouble() < 0.80 && _relics.TryUnlockRandomUnowned(rng, out RelicId unlocked))
            {
                RelicConfigSO rCfg = _relics.GetConfig(unlocked);
                string rName = rCfg != null ? rCfg.GetDisplayName(LocalizationService.CurrentLanguage) : unlocked.ToString();
                GameEventBus.RaisePromptChanged(LocalizationService.Format("PROMPT_GREED_RELIC", rName), 3.2f);
                return;
            }

            AddGold(fallbackBonusGold);
            GameEventBus.RaisePromptChanged(LocalizationService.Format("PROMPT_GREED_GOLD", fallbackBonusGold), 2.8f);
        }

        public void ReportRelicHitOrKill(in DamageReport report, float killGraceOverrideSec, bool addBloodDebtStacks)
        {
            if (report.Outcome == DamageOutcome.Hit || report.Outcome == DamageOutcome.Killed)
            {
                _debt.NotifyMeleeHit(CurrentForm == PlayerForm.Viego, report.TargetIsElite || report.TargetIsHighArmor);
            }

            if (report.Outcome == DamageOutcome.Killed)
            {
                AddGold(report.GoldReward);
                if (report.AmmoReward > 0 && _combat.RefundBullets(report.AmmoReward))
                {
                    GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_BULLET_REFUND"), 1.5f);
                }
                float nextHp = _debt.NotifyEnemyKilled(
                    CurrentForm == PlayerForm.Viego,
                    report.GrantsMajorKillHeal,
                    report.BloodDebtReward,
                    CurrentHp,
                    MaxHp,
                    killGraceOverrideSec,
                    addBloodDebtStacks);
                if (!Mathf.Approximately(nextHp, CurrentHp))
                {
                    CurrentHp = nextHp;
                }
                GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
            }
        }

        public void RekindleAtAltar(ThemeId completedTheme)
        {
            if (CurrentRunPhase != RunPhase.Playing)
            {
                return;
            }

            CurrentForm = PlayerForm.Mordecai;
            CurrentShieldHp = 0f;
            _debt.ClearStacks();

            BloodOathModifiers oath = BloodOathCatalog.GetModifiers(RunLaunchConfig.OathTier);
            float baseFloor = oath.AltarHealFloorOverride > 0f
                ? oath.AltarHealFloorOverride
                : (_debt.Config != null ? _debt.Config.altarRekindleHpFloorFraction : 0.70f);
            float floorFrac = Mathf.Min(0.95f, baseFloor + MetaSaveService.BonusAltarHpFloor);
            CurrentHp = Mathf.Max(CurrentHp, MaxHp * floorFrac);
            _mordecaiMeleeFatigueTimerSec = 0f;
            _mordecaiShootFatigueTimerSec = 0f;
            _motor.ClearHorizontalOverride();
            _motor.SetDodgeLayer(false);

            SwitchVisualRoot(PlayerForm.Mordecai, "interact", isLoop: false, config.interactAnimDurationSec);
            EnterState(PlayerActionState.Idle, 0f);
            CurrentRunPhase = RunPhase.AltarSanctuary;

            GameEventBus.RaiseFormChanged(PlayerForm.Mordecai);
            GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, false);
            GameEventBus.RaiseShieldChanged(0f, MaxHp);
            GameEventBus.RaiseAltarReached(completedTheme);
            GameEventBus.RaiseRunPhaseChanged(RunPhase.AltarSanctuary);
            GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_ALTAR_REKINDLE"), 4.0f);
        }

        private void SetPlayerFlash(float flashAmount, Color flashColor)
        {
            if (_playerMpb == null) _playerMpb = new MaterialPropertyBlock();
            SpriteRenderer activeSr = CurrentForm == PlayerForm.Viego ? _viegoSr : _mordecaiSr;
            if (activeSr == null) return;
            activeSr.GetPropertyBlock(_playerMpb);
            _playerMpb.SetFloat(PlayerFlashAmountId, flashAmount);
            _playerMpb.SetColor(PlayerFlashColorId, flashColor);
            activeSr.SetPropertyBlock(_playerMpb);
        }

        public void GrantGoldForTest(int delta) => AddGold(delta);

        /// <summary>
        /// Demo/Showcase F3 helper: rekindles lantern back into Mordecai form in-place,
        /// clears Blood Debt &amp; fatigue, restores full vitality, and refills all 5 Silver Bullets.
        /// </summary>
        public void DebugResetLanternAndRefillAll()
        {
            CurrentRunPhase = RunPhase.Playing;
            CurrentForm = PlayerForm.Mordecai;
            CurrentHp = MaxHp;
            CurrentShieldHp = 0f;
            _dodgeCooldownTimerSec = 0f;
            _mordecaiMeleeFatigueTimerSec = 0f;
            _mordecaiShootFatigueTimerSec = 0f;
            _postHitInvulnSec = 0f;
            _hitstopRemainingSec = 0f;
            _pendingPostShatterDrainImmunitySec = 0f;
            _comboStepIndex = 0;
            _comboExpireAtUnscaled = 0f;

            _motor.ClearHorizontalOverride();
            _motor.SetDodgeLayer(false);
            _debt.ResetDebt();
            _combat.RefillAmmoToFull();
            _input.FlushAllBuffers();

            SwitchVisualRoot(PlayerForm.Mordecai, "idle", isLoop: true);
            EnterState(PlayerActionState.Idle, 0f);

            GameEventBus.RaiseFormChanged(CurrentForm);
            GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, false);
            GameEventBus.RaiseShieldChanged(0f, MaxHp);
            GameEventBus.RaiseRunPhaseChanged(RunPhase.Playing);
        }

        private void AddGold(int delta)
        {
            if (delta <= 0) return;
            Gold += delta;
            GameEventBus.RaiseGoldChanged(Gold, delta);
        }

        private bool TryExecuteNearestInteractable()
        {
            Vector2 center = (Vector2)transform.position + config.capsuleOffset;
            int count = Physics2D.OverlapBox(center, new Vector2(2.2f, 2.2f), 0f, _interactFilter, _interactHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _interactHits[i];
                if (col == null) continue;
                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract(CurrentForm))
                {
                    interactable.Interact(this);
                    return true;
                }
            }
            return false;
        }

        private void TrySmashOverlappingChests()
        {
            Vector2 center = (Vector2)transform.position + config.capsuleOffset;
            int count = Physics2D.OverlapBox(center, new Vector2(1.4f, 1.8f), 0f, _interactFilter, _interactHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _interactHits[i];
                if (col == null) continue;
                HunterChest chest = col.GetComponentInParent<HunterChest>();
                if (chest != null && chest.State == HunterChestState.Closed)
                {
                    chest.TrySmash();
                }
            }
        }

        private void UpdateNearbyInteractablePrompt()
        {
            _interactPromptCooldownSec -= Time.deltaTime;
            if (_interactPromptCooldownSec > 0f) return;

            Vector2 center = (Vector2)transform.position + config.capsuleOffset;
            int count = Physics2D.OverlapBox(center, new Vector2(2.4f, 2.2f), 0f, _interactFilter, _interactHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _interactHits[i];
                if (col == null) continue;
                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract(CurrentForm))
                {
                    string prompt = interactable.GetPromptText(CurrentForm);
                    if (!string.IsNullOrEmpty(prompt))
                    {
                        _interactPromptCooldownSec = 1.2f;
                        GameEventBus.RaisePromptChanged(prompt, 1.3f);
                    }
                    break;
                }
            }
        }

        private void TransitionToIdleOrFall()
        {
            if (_motor.IsGrounded)
            {
                if (Mathf.Abs(_input.HorizontalAxis) > 0.05f)
                {
                    EnterState(PlayerActionState.Run, 0f);
                    if (ActiveAnimator != null) ActiveAnimator.PlayLoop("run", CurrentForm == PlayerForm.Viego ? _debt.SpeedMultiplier : 1f);
                }
                else
                {
                    EnterState(PlayerActionState.Idle, 0f);
                    if (ActiveAnimator != null) ActiveAnimator.PlayLoop("idle");
                }
            }
            else
            {
                EnterState(PlayerActionState.FallIdle, 0f);
                if (ActiveAnimator != null) ActiveAnimator.PlayLoop("fall_idle");
            }
        }

        private void EnterState(PlayerActionState state, float durationSec)
        {
            CurrentState = state;
            _stateElapsedSec = 0f;
            _stateDurationSec = durationSec;
        }

        private void EnterOneShotState(PlayerActionState state, string actionName, float durationSec)
        {
            EnterState(state, durationSec);
            if (ActiveAnimator != null) ActiveAnimator.PlayOneShot(actionName, durationSec, forceRestart: true);
        }

        private void UpdateInvulnTint(bool invuln)
        {
            float alpha = invuln ? (Mathf.PingPong(Time.unscaledTime * 16f, 1f) > 0.5f ? 0.45f : 1f) : 1f;
            if (_mordecaiSr != null)
            {
                Color c = _mordecaiSr.color;
                c.a = alpha;
                _mordecaiSr.color = c;
            }
            if (_viegoSr != null)
            {
                Color c = _viegoSr.color;
                c.a = alpha;
                _viegoSr.color = c;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!IsViegoDashing || collision == null || collision.collider == null)
            {
                return;
            }

            DestructibleDoor door = collision.collider.GetComponentInParent<DestructibleDoor>();
            if (door != null && !door.IsShattered)
            {
                float dashSpeed = config.dashDistance / Mathf.Max(0.05f, config.dashDurationSec);
                door.Shatter(_motor.FacingDirection);
                _motor.Rb.linearVelocity = new Vector2(_motor.FacingDirection * dashSpeed, 0f);
            }
        }

        /// <summary>
        /// Deterministic test helper to apply exact Blood Debt stacks or HP in automated PlayMode verification.
        /// </summary>
        public void ForceSetStateForTest(int debtStacks, float? hpOverride = null)
        {
            _postHitInvulnSec = 0f;
            _hitstopRemainingSec = 0f;
            _debt.ResetDebt();
            if (debtStacks > 0) _debt.AddStacks(debtStacks, allowOverflow: true);
            if (hpOverride.HasValue)
            {
                CurrentHp = Mathf.Clamp(hpOverride.Value, 1f, MaxHp);
                GameEventBus.RaiseHealthChanged(CurrentHp, MaxHp, _debt.IsDrainFrozen);
            }
        }
    }
}
