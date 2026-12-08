using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// Controls Dual-Form state transitions (Mordecai <-> Viego), single-body visual swapping,
    /// combat hitboxes, flintlock raycast + muzzle flash, and Viego's continuous drain tick.
    /// </summary>
    public sealed class DualFormHFSM : MonoBehaviour, IPlayerFormProvider
    {
        public enum ActionState
        {
            Locomotion = 0,
            Roll = 1,
            Dash = 2,
            SwordA = 3,
            SwordB = 4,
            Shoot = 5,
            Claw1 = 6,
            Claw2 = 7,
            Claw3 = 8,
            Transform = 9,
            Interact = 10,
            Hurt = 11,
            Dead = 12
        }

        [Header("Configs & Visual Hierarchy")]
        [SerializeField] private PlayerFormConfigSO formConfig;
        [SerializeField] private GameObject mordecaiVisual;
        [SerializeField] private GameObject viegoVisual;
        [SerializeField] private Animator mordecaiAnimator;
        [SerializeField] private Animator viegoAnimator;
        [SerializeField] private Light2D lanternLight;
        [SerializeField] private Light2D muzzleFlashLight;
        [SerializeField] private Light2D bloodAuraLight;

        private PlayerInputHandler _input;
        private PlayerController2D _controller;
        private PlayerHealthAndResources _vitals;

        private readonly Dictionary<string, float> _clipLengths = new Dictionary<string, float>(32);
        private readonly List<Collider2D> _meleeHits = new List<Collider2D>(16);
        private readonly RaycastHit2D[] _shootHits = new RaycastHit2D[16];
        private readonly List<Collider2D> _interactHits = new List<Collider2D>(8);

        private ContactFilter2D _enemyFilter;
        private ContactFilter2D _flintlockFilter;
        private ContactFilter2D _interactableFilter;

        private ActionState _state = ActionState.Locomotion;
        private PlayerForm _form = PlayerForm.Mordecai;

        private float _stateTimer;
        private float _hitstopTimer;
        private float _muzzleFlashTimer;
        private float _shootCooldownTimer;
        private float _comboWindowTimer;
        private int _nextMordecaiComboStep;
        private int _nextViegoComboStep;
        private bool _attackImpactDone;
        private float _attackImpactDelay;
        private string _activeLocomotionClip = string.Empty;
        private string _lastInteractPrompt = string.Empty;
        private float _lanternFlickerPhase;

        public PlayerForm CurrentForm => _form;
        public ActionState CurrentActionState => _state;

        private void Awake()
        {
            _input = GetComponent<PlayerInputHandler>();
            _controller = GetComponent<PlayerController2D>();
            _vitals = GetComponent<PlayerHealthAndResources>();

            CacheClipLengths(mordecaiAnimator);
            CacheClipLengths(viegoAnimator);

            _enemyFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << BloodDebtConstants.LayerEnemy,
                useTriggers = false
            };
            _flintlockFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = (1 << BloodDebtConstants.LayerEnemy) | (1 << BloodDebtConstants.LayerTerrainSolid),
                useTriggers = false
            };
            _interactableFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << BloodDebtConstants.LayerInteractable,
                useTriggers = true
            };

            ApplyFormVisuals(PlayerForm.Mordecai, playIntroClip: false);
        }

        private void Start()
        {
            GameEventBus.RaiseFormChanged(_form);
        }

        public void SetReferences(
            PlayerFormConfigSO cfg,
            GameObject mordVis, Animator mordAnim,
            GameObject viegoVis, Animator viegoAnim,
            Light2D lantern, Light2D muzzle, Light2D aura)
        {
            formConfig = cfg;
            mordecaiVisual = mordVis;
            mordecaiAnimator = mordAnim;
            viegoVisual = viegoVis;
            viegoAnimator = viegoAnim;
            lanternLight = lantern;
            muzzleFlashLight = muzzle;
            bloodAuraLight = aura;

            _clipLengths.Clear();
            CacheClipLengths(mordecaiAnimator);
            CacheClipLengths(viegoAnimator);
        }

        public void ResetToMordecaiForRun()
        {
            _hitstopTimer = 0f;
            _muzzleFlashTimer = 0f;
            _shootCooldownTimer = 0f;
            _comboWindowTimer = 0f;
            _nextMordecaiComboStep = 0;
            _nextViegoComboStep = 0;
            _state = ActionState.Locomotion;
            _stateTimer = 0f;
            ApplyFormVisuals(PlayerForm.Mordecai, playIntroClip: false);
            _controller?.ResetMovementState(PlayerForm.Mordecai);
            _controller?.SetActionSpeedMultiplier(1f);
            GameEventBus.RaiseFormChanged(PlayerForm.Mordecai);
        }

        public void RestoreMordecaiAtAltar()
        {
            if (_form == PlayerForm.Mordecai) return;
            _state = ActionState.Locomotion;
            _stateTimer = 0f;
            _nextMordecaiComboStep = 0;
            _nextViegoComboStep = 0;
            ApplyFormVisuals(PlayerForm.Mordecai, playIntroClip: false);
            _controller?.ResetMovementState(PlayerForm.Mordecai);
            _controller?.SetActionSpeedMultiplier(1f);
            GameEventBus.RaiseFormChanged(PlayerForm.Mordecai);
        }

        public void ForceLastStandShatter()
        {
            if (_form == PlayerForm.Viego) return;
            CompleteLanternShatter(isForcedLastStand: true);
        }

        public void TriggerShatterForTest(bool isForcedLastStand = false)
        {
            if (_form == PlayerForm.Viego) return;
            CompleteLanternShatter(isForcedLastStand);
        }

        public void OnJumpExecuted(bool isDoubleJump)
        {
            if (_state != ActionState.Locomotion) return;
            string clip = _form == PlayerForm.Mordecai ? "mordecai_anim_jump" : "viego_anim_jump";
            PlayTimedClip(clip, 0.45f, loopOverride: false);
        }

        public void NotifyDodgeFinished()
        {
            if (_state == ActionState.Roll)
            {
                _state = ActionState.Locomotion;
                _controller?.SetActionSpeedMultiplier(1f);
                _activeLocomotionClip = string.Empty;
            }
        }

        public void NotifyDashFinished()
        {
            if (_state == ActionState.Dash)
            {
                _state = ActionState.Locomotion;
                _controller?.SetActionSpeedMultiplier(1f);
                _activeLocomotionClip = string.Empty;
            }
        }

        public void NotifyHurt()
        {
            if (_state == ActionState.Dead || _state == ActionState.Roll || _state == ActionState.Dash) return;
            _state = ActionState.Hurt;
            _stateTimer = 0.16f;
            _controller?.SetActionSpeedMultiplier(0.35f);
            PlayTimedClip(_form == PlayerForm.Mordecai ? "mordecai_anim_hit" : "viego_anim_hit", 0.25f, false);
        }

        public void NotifyDeath()
        {
            _state = ActionState.Dead;
            _stateTimer = 999f;
            _controller?.SetActionSpeedMultiplier(0f);
            PlayTimedClip(_form == PlayerForm.Mordecai ? "mordecai_anim_death" : "viego_anim_death", 1.25f, false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            UpdateLightsAndFlash(dt);

            if (_shootCooldownTimer > 0f) _shootCooldownTimer = Mathf.Max(0f, _shootCooldownTimer - dt);
            if (_comboWindowTimer > 0f)
            {
                _comboWindowTimer -= dt;
                if (_comboWindowTimer <= 0f)
                {
                    _nextMordecaiComboStep = 0;
                    _nextViegoComboStep = 0;
                }
            }

            // Active Animator Hitstop freeze (retains hand-drawn feel)
            Animator activeAnim = GetActiveAnimator();
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer -= dt;
                if (activeAnim != null) activeAnim.speed = 0f;
                return;
            }

            if (_state == ActionState.Dead) return;

            RunState runState = RunManager.Instance != null ? RunManager.Instance.State : RunState.Playing;
            if (runState != RunState.Playing)
            {
                if (_input != null && _input.ConsumeRestartBuffer())
                {
                    RunManager.Instance?.RestartRun();
                }
                UpdateLocomotionAnimation();
                return;
            }

            // Viego continuous Blood Debt health drain
            if (_form == PlayerForm.Viego && _vitals != null && _vitals.IsAlive && BloodDebtSystem.Instance != null)
            {
                float worldScale = LocalTimeScaleService.Instance != null ? LocalTimeScaleService.Instance.WorldTimeScale : 1f;
                float drain = BloodDebtSystem.Instance.TickDrain(dt, worldScale, _vitals.MaxHealth);
                if (drain > 0f)
                {
                    _vitals.ApplyDrainDamage(drain);
                    if (!_vitals.IsAlive) return;
                }
            }

            UpdateInteractablePrompt();
            HandleGlobalInterrupts();

            if (_state != ActionState.Locomotion)
            {
                TickActiveActionState(dt);
                return;
            }

            ProcessLocomotionActions();
            UpdateLocomotionAnimation();
        }

        private void HandleGlobalInterrupts()
        {
            if (_input == null) return;

            // Mordecai can shatter lantern [F] from almost any non-dead state
            if (_form == PlayerForm.Mordecai && _state != ActionState.Transform && _input.ConsumeShatterBuffer())
            {
                BeginActiveTransform();
                return;
            }

            // Dodge/Dash cancel out of melee attacks or hurt
            if (_input.HasBufferedDodge)
            {
                if (_form == PlayerForm.Mordecai && _state != ActionState.Roll && _state != ActionState.Transform && _controller.CanStartRoll())
                {
                    _input.ConsumeDodgeBuffer();
                    StartRoll();
                }
                else if (_form == PlayerForm.Viego && _state != ActionState.Dash && _controller.CanStartDash())
                {
                    _input.ConsumeDodgeBuffer();
                    StartDash();
                }
            }
        }

        private void ProcessLocomotionActions()
        {
            if (_input == null || _controller == null) return;

            _controller.TryDropThroughOrJump(_form);

            if (_input.HasBufferedInteract && _form == PlayerForm.Mordecai)
            {
                var interactable = FindClosestInteractable();
                if (interactable != null && interactable.CanInteract(_form))
                {
                    _input.ConsumeInteractBuffer();
                    interactable.Interact(gameObject, _form);
                    _state = ActionState.Interact;
                    _stateTimer = 0.16f;
                    _controller.SetActionSpeedMultiplier(0.15f);
                    PlayTimedClip("mordecai_anim_interact", 0.28f, false);
                    return;
                }
            }

            if (_input.ConsumeDodgeBuffer())
            {
                if (_form == PlayerForm.Mordecai && _controller.CanStartRoll())
                {
                    StartRoll();
                    return;
                }
                if (_form == PlayerForm.Viego && _controller.CanStartDash())
                {
                    StartDash();
                    return;
                }
            }

            if (_form == PlayerForm.Mordecai)
            {
                if (_shootCooldownTimer <= 0f && _vitals != null && _vitals.CurrentAmmo > 0 && _input.ConsumeSecondaryBuffer())
                {
                    StartFlintlockShoot();
                    return;
                }
                if (_input.ConsumePrimaryBuffer())
                {
                    StartMordecaiSword();
                    return;
                }
            }
            else
            {
                if (_input.ConsumePrimaryBuffer())
                {
                    StartViegoClaw();
                    return;
                }
            }
        }

        private void StartRoll()
        {
            int dir = GetDesiredMoveDirection();
            _state = ActionState.Roll;
            _stateTimer = formConfig != null ? formConfig.rollDuration : 0.32f;
            _controller.BeginRoll(dir);
            string clip = _controller.IsGrounded ? "mordecai_anim_roll" : "mordecai_anim_fall_to_roll";
            PlayTimedClip(clip, _stateTimer, false);
        }

        private void StartDash()
        {
            int dir = GetDesiredMoveDirection();
            _state = ActionState.Dash;
            _stateTimer = formConfig != null ? formConfig.dashDuration : 0.22f;
            _controller.BeginDash(dir);
            PlayTimedClip("viego_anim_dash", _stateTimer, true);
        }

        private void StartMordecaiSword()
        {
            bool useB = _nextMordecaiComboStep == 1;
            _state = useB ? ActionState.SwordB : ActionState.SwordA;
            float dur = useB
                ? (formConfig != null ? formConfig.swordSlashBDuration : 0.32f)
                : (formConfig != null ? formConfig.swordSlashADuration : 0.30f);

            _stateTimer = dur;
            _attackImpactDone = false;
            _attackImpactDelay = formConfig != null ? formConfig.swordHitDelay : 0.11f;
            _nextMordecaiComboStep = useB ? 0 : 1;
            _comboWindowTimer = formConfig != null ? formConfig.swordComboWindow : 0.45f;

            _controller.SetActionSpeedMultiplier(0.35f);
            PlayTimedClip(useB ? "mordecai_anim_slash_b" : "mordecai_anim_slash_a", dur, false);
        }

        private void StartFlintlockShoot()
        {
            if (_vitals == null || !_vitals.ConsumeAmmo(1)) return;

            _state = ActionState.Shoot;
            float dur = formConfig != null ? formConfig.flintlockDuration : 0.34f;
            _stateTimer = dur;
            _shootCooldownTimer = formConfig != null ? formConfig.flintlockCooldown : 0.42f;
            _attackImpactDone = false;
            _attackImpactDelay = formConfig != null ? formConfig.flintlockFireDelay : 0.08f;

            _controller.SetActionSpeedMultiplier(0.15f);
            PlayTimedClip("mordecai_anim_shoot", dur, false);
        }

        private void StartViegoClaw()
        {
            int step = _nextViegoComboStep;
            _state = step == 0 ? ActionState.Claw1 : (step == 1 ? ActionState.Claw2 : ActionState.Claw3);
            float dur = step == 0
                ? (formConfig != null ? formConfig.claw1Duration : 0.24f)
                : (step == 1 ? (formConfig != null ? formConfig.claw2Duration : 0.24f) : (formConfig != null ? formConfig.claw3Duration : 0.30f));

            _stateTimer = dur;
            _attackImpactDone = false;
            _attackImpactDelay = formConfig != null ? formConfig.clawHitDelay : 0.08f;
            _nextViegoComboStep = (step + 1) % 3;
            _comboWindowTimer = formConfig != null ? formConfig.clawComboWindow : 0.48f;

            float lungeSpd = formConfig != null ? formConfig.clawLungeSpeed : 4.8f;
            float lungeDur = formConfig != null ? formConfig.clawLungeDuration : 0.07f;
            _controller.ApplyHorizontalImpulseOverride(_controller.FacingDir * lungeSpd, lungeDur);
            _controller.SetActionSpeedMultiplier(0.55f);

            string clip = step == 0 ? "viego_anim_claw_1" : (step == 1 ? "viego_anim_claw_2" : "viego_anim_claw_3");
            PlayTimedClip(clip, dur, false);
        }

        private void BeginActiveTransform()
        {
            _state = ActionState.Transform;
            float dur = formConfig != null ? formConfig.transformDuration : 0.24f;
            _stateTimer = dur;
            _attackImpactDone = false;
            _controller?.SetActionSpeedMultiplier(0f);
            PlayTimedClip("mordecai_anim_transform", dur, false);
        }

        private void CompleteLanternShatter(bool isForcedLastStand)
        {
            ApplyFormVisuals(PlayerForm.Viego, playIntroClip: true);
            _state = ActionState.Locomotion;
            _stateTimer = 0f;
            _nextViegoComboStep = 0;
            _controller?.SetActionSpeedMultiplier(1f);
            _controller?.RefillViegoAirCharges();

            int stacks = BloodDebtSystem.Instance != null ? BloodDebtSystem.Instance.CurrentStacks : 0;
            GameEventBus.RaiseLanternShattered(stacks, isForcedLastStand);
            GameEventBus.RaiseFormChanged(PlayerForm.Viego);
        }

        private void TickActiveActionState(float dt)
        {
            _stateTimer -= dt;

            if (!_attackImpactDone && _attackImpactDelay >= 0f)
            {
                _attackImpactDelay -= dt;
                if (_attackImpactDelay <= 0f)
                {
                    _attackImpactDone = true;
                    ExecuteCurrentStateImpact();
                }
            }

            // Allow chaining melee combos slightly early if next button buffered
            bool isMelee = _state == ActionState.SwordA || _state == ActionState.SwordB ||
                           _state == ActionState.Claw1 || _state == ActionState.Claw2 || _state == ActionState.Claw3;
            if (isMelee && _attackImpactDone && _stateTimer <= 0.09f && _input != null && _input.ConsumePrimaryBuffer())
            {
                if (_form == PlayerForm.Mordecai) StartMordecaiSword();
                else StartViegoClaw();
                return;
            }

            if (_stateTimer <= 0f)
            {
                if (_state == ActionState.Transform)
                {
                    CompleteLanternShatter(isForcedLastStand: false);
                    return;
                }

                if (_state != ActionState.Roll && _state != ActionState.Dash)
                {
                    _state = ActionState.Locomotion;
                    _controller?.SetActionSpeedMultiplier(1f);
                    _activeLocomotionClip = string.Empty;
                }
            }
        }

        private void ExecuteCurrentStateImpact()
        {
            switch (_state)
            {
                case ActionState.SwordA:
                    PerformMordecaiSwordHit(AttackKind.MordecaiSwordA, formConfig != null ? formConfig.swordSlashADamage : 18f);
                    break;
                case ActionState.SwordB:
                    PerformMordecaiSwordHit(AttackKind.MordecaiSwordB, formConfig != null ? formConfig.swordSlashBDamage : 24f);
                    break;
                case ActionState.Shoot:
                    PerformFlintlockShot();
                    break;
                case ActionState.Claw1:
                    PerformViegoClawHit(AttackKind.ViegoClaw1, formConfig != null ? formConfig.claw1BaseDamage : 32f, formConfig != null ? formConfig.clawHitstop1 : 0.04f);
                    break;
                case ActionState.Claw2:
                    PerformViegoClawHit(AttackKind.ViegoClaw2, formConfig != null ? formConfig.claw2BaseDamage : 36f, formConfig != null ? formConfig.clawHitstop2 : 0.05f);
                    break;
                case ActionState.Claw3:
                    PerformViegoClawHit(AttackKind.ViegoClaw3, formConfig != null ? formConfig.claw3BaseDamage : 48f, formConfig != null ? formConfig.clawHitstop3 : 0.07f);
                    break;
            }
        }

        private void PerformMordecaiSwordHit(AttackKind kind, float damage)
        {
            float range = formConfig != null ? formConfig.swordRange : 1.95f;
            Vector2 boxSize = formConfig != null ? formConfig.swordBoxSize : new Vector2(1.75f, 1.45f);
            Vector2 origin = (Vector2)transform.position + new Vector2(_controller.FacingDir * (range * 0.55f), 0.95f);

            int count = Physics2D.OverlapBox(origin, boxSize, 0f, _enemyFilter, _meleeHits);
            float hitstop = formConfig != null ? formConfig.swordHitstop : 0.04f;
            int refundPerKill = formConfig != null ? formConfig.swordKillAmmoRefund : 1;

            bool anyHit = false;
            bool anyKill = false;
            bool anyBlocked = false;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _meleeHits[i];
                if (col == null) continue;
                var target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                DamageResult res = target.ApplyDamage(new DamageInfo
                {
                    Amount = damage,
                    HitPoint = col.bounds.center,
                    HitDirection = Vector2.right * _controller.FacingDir,
                    Knockback = new Vector2(_controller.FacingDir * 4.5f, 2.0f),
                    Kind = kind,
                    BreaksShield = false,
                    IsPlayerSource = true,
                    FromViego = false,
                    Instigator = gameObject
                });

                if (res.WasHit)
                {
                    anyHit = true;
                    if (res.WasBlocked) anyBlocked = true;
                    if (res.Killed)
                    {
                        anyKill = true;
                        _vitals?.RefundAmmo(refundPerKill);
                        BloodDebtSystem.Instance?.AddStacks(res.BloodDebtReward);
                    }
                }
            }

            if (anyHit)
            {
                TriggerHitstop(hitstop);
                CombatFeedbackBus.RaiseHit(new HitContext
                {
                    Point = origin,
                    Direction = Vector2.right * _controller.FacingDir,
                    Kind = kind,
                    Killed = anyKill,
                    Blocked = anyBlocked,
                    HitstopSec = hitstop,
                    ImpulseStrength = anyKill ? 0.35f : 0.22f
                });
            }
        }

        private void PerformFlintlockShot()
        {
            Vector2 dir = Vector2.right * _controller.FacingDir;
            Vector2 origin = (Vector2)transform.position + new Vector2(_controller.FacingDir * 0.65f, 1.15f);
            float range = formConfig != null ? formConfig.flintlockRange : 15f;
            float dmg = formConfig != null ? formConfig.flintlockDamage : 48f;
            float recoilSpd = formConfig != null ? formConfig.flintlockRecoilSpeed : 4.5f;
            float recoilDur = formConfig != null ? formConfig.flintlockRecoilDuration : 0.09f;

            // Recoil (-0.4u) & Muzzle Flash light
            _controller.ApplyHorizontalImpulseOverride(-_controller.FacingDir * recoilSpd, recoilDur);
            TriggerMuzzleFlash(origin, dir, range);

            int hits = Physics2D.Raycast(origin, dir, _flintlockFilter, _shootHits, range);
            System.Array.Sort(_shootHits, 0, hits, RaycastDistanceComparer.Instance);

            float actualTracerLen = range;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit2D h = _shootHits[i];
                if (h.collider == null) continue;
                if (h.collider.gameObject.layer == BloodDebtConstants.LayerTerrainSolid)
                {
                    actualTracerLen = h.distance;
                    break;
                }

                var target = h.collider.GetComponent<IDamageable>() ?? h.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    actualTracerLen = h.distance;
                    DamageResult res = target.ApplyDamage(new DamageInfo
                    {
                        Amount = dmg,
                        HitPoint = h.point,
                        HitDirection = dir,
                        Knockback = new Vector2(_controller.FacingDir * 7.0f, 2.5f),
                        Kind = AttackKind.MordecaiFlintlock,
                        BreaksShield = true,
                        IsPlayerSource = true,
                        FromViego = false,
                        Instigator = gameObject
                    });

                    if (res.Killed)
                    {
                        BloodDebtSystem.Instance?.AddStacks(res.BloodDebtReward);
                    }

                    float hs = formConfig != null ? formConfig.flintlockHitstop : 0.05f;
                    TriggerHitstop(hs);
                    CombatFeedbackBus.RaiseHit(new HitContext
                    {
                        Point = h.point,
                        Direction = dir,
                        Kind = AttackKind.MordecaiFlintlock,
                        Killed = res.Killed,
                        IsElite = res.TargetIsElite,
                        HitstopSec = hs,
                        ImpulseStrength = 0.55f
                    });
                    break; // Standard M2 flintlock stops on first target (Piercing Silver comes in M3)
                }
            }

            GameEventBus.RaiseMuzzleFlash(origin, dir, actualTracerLen);
        }

        private void PerformViegoClawHit(AttackKind kind, float baseDamage, float hitstop)
        {
            float atkMult = BloodDebtSystem.Instance != null ? BloodDebtSystem.Instance.GetAttackMultiplier() : 0.35f;
            bool canBreakShield = BloodDebtSystem.Instance != null && BloodDebtSystem.Instance.CanBreakShield;
            float finalDamage = baseDamage * atkMult;

            float range = formConfig != null ? formConfig.clawRange : 2.35f;
            Vector2 boxSize = formConfig != null ? formConfig.clawBoxSize : new Vector2(2.15f, 1.65f);
            Vector2 origin = (Vector2)transform.position + new Vector2(_controller.FacingDir * (range * 0.55f), 0.95f);

            int count = Physics2D.OverlapBox(origin, boxSize, 0f, _enemyFilter, _meleeHits);
            bool anyHit = false;
            bool anyKill = false;
            bool anyBlocked = false;
            bool anyElite = false;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _meleeHits[i];
                if (col == null) continue;
                var target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                DamageResult res = target.ApplyDamage(new DamageInfo
                {
                    Amount = finalDamage,
                    HitPoint = col.bounds.center,
                    HitDirection = Vector2.right * _controller.FacingDir,
                    Knockback = new Vector2(_controller.FacingDir * 5.8f, 2.2f),
                    Kind = kind,
                    BreaksShield = canBreakShield,
                    IsPlayerSource = true,
                    FromViego = true,
                    Instigator = gameObject
                });

                if (res.WasHit)
                {
                    anyHit = true;
                    if (res.WasBlocked) anyBlocked = true;
                    if (res.TargetIsElite) anyElite = true;

                    if (res.Killed)
                    {
                        anyKill = true;
                        if (BloodDebtSystem.Instance != null)
                        {
                            // Valve #1: Kill Grace Period (+12% or +20% HP & 0.65s freeze)
                            float healPct = BloodDebtSystem.Instance.NotifyViegoKill(res.TargetIsElite);
                            _vitals?.HealFraction(healPct);
                            BloodDebtSystem.Instance.AddStacks(res.BloodDebtReward);
                        }
                    }
                    else if (!res.WasBlocked && (res.TargetIsElite || res.TargetIsHeavyArmor))
                    {
                        // Valve #2: Hit Stanch (0.30s drain freeze on heavy/elite hit)
                        BloodDebtSystem.Instance?.NotifyViegoHeavyHit();
                    }
                }
            }

            if (anyHit)
            {
                TriggerHitstop(hitstop);
                CombatFeedbackBus.RaiseHit(new HitContext
                {
                    Point = origin,
                    Direction = Vector2.right * _controller.FacingDir,
                    Kind = kind,
                    Killed = anyKill,
                    Blocked = anyBlocked,
                    IsElite = anyElite,
                    ShieldBroken = canBreakShield && !anyBlocked,
                    HitstopSec = hitstop,
                    ImpulseStrength = anyKill ? 0.50f : 0.30f
                });
            }
        }

        private void TriggerMuzzleFlash(Vector2 origin, Vector2 dir, float range)
        {
            if (muzzleFlashLight != null)
            {
                muzzleFlashLight.enabled = true;
                muzzleFlashLight.intensity = 2.6f;
                muzzleFlashLight.pointLightOuterRadius = 10f;
            }
            _muzzleFlashTimer = formConfig != null ? formConfig.flintlockMuzzleLightSec : 0.06f;
        }

        private void UpdateLightsAndFlash(float dt)
        {
            if (_muzzleFlashTimer > 0f)
            {
                _muzzleFlashTimer -= dt;
                if (_muzzleFlashTimer <= 0f && muzzleFlashLight != null)
                {
                    muzzleFlashLight.enabled = false;
                }
            }

            if (lanternLight != null && _form == PlayerForm.Mordecai)
            {
                _lanternFlickerPhase += dt * 7.5f;
                lanternLight.intensity = 1.12f + Mathf.Sin(_lanternFlickerPhase) * 0.08f;
            }
        }

        private void UpdateInteractablePrompt()
        {
            var interactable = FindClosestInteractable();
            string nextPrompt = (interactable != null && interactable.CanInteract(_form))
                ? interactable.PromptText
                : string.Empty;

            if (nextPrompt != _lastInteractPrompt)
            {
                _lastInteractPrompt = nextPrompt;
                GameEventBus.RaiseInteractPromptChanged(nextPrompt);
            }
        }

        private IInteractable FindClosestInteractable()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.9f);
            int count = Physics2D.OverlapBox(center, new Vector2(1.7f, 2.0f), 0f, _interactableFilter, _interactHits);
            IInteractable best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _interactHits[i];
                if (col == null) continue;
                var inter = col.GetComponent<IInteractable>() ?? col.GetComponentInParent<IInteractable>();
                if (inter == null) continue;
                float d = Vector2.SqrMagnitude((Vector2)col.transform.position - (Vector2)transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = inter;
                }
            }
            return best;
        }

        private void UpdateLocomotionAnimation()
        {
            Animator anim = GetActiveAnimator();
            if (anim == null || _controller == null) return;

            string prefix = _form == PlayerForm.Mordecai ? "mordecai_anim_" : "viego_anim_";
            string targetClip;
            float targetSpeed = 1f;

            if (!_controller.IsGrounded)
            {
                targetClip = _controller.Velocity.y > 0.4f ? prefix + "jump" : prefix + "fall_idle";
                targetSpeed = 1.4f;
            }
            else if (Mathf.Abs(_controller.Velocity.x) > 0.35f)
            {
                targetClip = prefix + "run";
                targetSpeed = _form == PlayerForm.Mordecai ? 1.45f : 1.25f;
            }
            else
            {
                targetClip = prefix + "idle";
                targetSpeed = 1.0f;
            }

            if (_activeLocomotionClip != targetClip)
            {
                _activeLocomotionClip = targetClip;
                anim.SetBool("IsRunning", targetClip.EndsWith("_run"));
                anim.Play(targetClip, 0, 0f);
            }
            anim.speed = targetSpeed;
        }

        private void PlayTimedClip(string clipName, float desiredDuration, bool loopOverride)
        {
            Animator anim = GetActiveAnimator();
            if (anim == null) return;

            _activeLocomotionClip = string.Empty;
            float rawLen = _clipLengths.TryGetValue(clipName, out float len) ? len : 0.4f;
            float spd = desiredDuration > 0.01f ? Mathf.Clamp(rawLen / desiredDuration, 0.2f, 10f) : 1f;
            anim.speed = spd;
            anim.Play(clipName, 0, 0f);
        }

        private void TriggerHitstop(float seconds)
        {
            if (seconds > _hitstopTimer)
            {
                _hitstopTimer = seconds;
            }
        }

        private void ApplyFormVisuals(PlayerForm targetForm, bool playIntroClip)
        {
            _form = targetForm;
            bool isMord = targetForm == PlayerForm.Mordecai;

            if (mordecaiVisual != null) mordecaiVisual.SetActive(isMord);
            if (viegoVisual != null) viegoVisual.SetActive(!isMord);
            if (lanternLight != null) lanternLight.enabled = isMord;
            if (muzzleFlashLight != null) muzzleFlashLight.enabled = false;
            if (bloodAuraLight != null) bloodAuraLight.enabled = !isMord;

            _activeLocomotionClip = string.Empty;
            if (!isMord && playIntroClip && viegoAnimator != null)
            {
                viegoAnimator.speed = 2.5f;
                viegoAnimator.Play("viego_anim_roar", 0, 0f);
            }
        }

        private Animator GetActiveAnimator()
        {
            return _form == PlayerForm.Mordecai ? mordecaiAnimator : viegoAnimator;
        }

        private int GetDesiredMoveDirection()
        {
            if (_input != null && Mathf.Abs(_input.MoveInput.x) > 0.1f)
            {
                return _input.MoveInput.x > 0f ? 1 : -1;
            }
            return _controller != null ? _controller.FacingDir : 1;
        }

        private void CacheClipLengths(Animator anim)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            foreach (AnimationClip clip in anim.runtimeAnimatorController.animationClips)
            {
                if (clip != null && !_clipLengths.ContainsKey(clip.name))
                {
                    _clipLengths[clip.name] = clip.length;
                }
            }
        }

        private sealed class RaycastDistanceComparer : IComparer<RaycastHit2D>
        {
            public static readonly RaycastDistanceComparer Instance = new RaycastDistanceComparer();
            public int Compare(RaycastHit2D a, RaycastHit2D b) => a.distance.CompareTo(b.distance);
        }
    }
}
