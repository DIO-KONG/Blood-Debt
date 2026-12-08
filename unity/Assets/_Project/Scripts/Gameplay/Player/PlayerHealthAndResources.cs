using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// Owns player HP, Silver Bullets (3 max), Gold, and Survival Valve #4 (Last Stand Shatter).
    /// </summary>
    public sealed class PlayerHealthAndResources : MonoBehaviour, IDamageable, IPlayerRewardReceiver
    {
        [SerializeField] private PlayerFormConfigSO formConfig;
        [SerializeField] private BloodDebtFormulaConfigSO formulaConfig;

        private DualFormHFSM _hfsm;
        private PlayerController2D _controller;
        private float _currentHealth;
        private int _currentAmmo;
        private int _gold;
        private float _hurtInvulnRemaining;
        private bool _isDead;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => formConfig != null ? formConfig.maxHealth : 100f;
        public int CurrentAmmo => _currentAmmo;
        public int MaxAmmo => formConfig != null ? formConfig.maxAmmo : 3;
        public int Gold => _gold;
        public float HurtInvulnRemaining => _hurtInvulnRemaining;
        public bool LastStandTriggeredThisRun { get; private set; }

        public bool IsAlive => !_isDead && _currentHealth > 0f;
        public bool IsElite => false;
        public bool IsHeavyArmor => false;

        private void Awake()
        {
            _hfsm = GetComponent<DualFormHFSM>();
            _controller = GetComponent<PlayerController2D>();
            InitializeDefaults();
        }

        private void Start()
        {
            BroadcastAllVitals();
        }

        public void SetConfigs(PlayerFormConfigSO formCfg, BloodDebtFormulaConfigSO debtCfg)
        {
            formConfig = formCfg;
            formulaConfig = debtCfg;
        }

        public void InitializeDefaults()
        {
            _currentHealth = MaxHealth;
            _currentAmmo = MaxAmmo;
            _gold = 0;
            _hurtInvulnRemaining = 0f;
            _isDead = false;
            LastStandTriggeredThisRun = false;
        }

        public void ResetForRun()
        {
            InitializeDefaults();
            BroadcastAllVitals();
        }

        public void BroadcastAllVitals()
        {
            GameEventBus.RaiseHealthChanged(_currentHealth, MaxHealth);
            GameEventBus.RaiseAmmoChanged(_currentAmmo, MaxAmmo);
            GameEventBus.RaiseGoldChanged(_gold, 0);
        }

        private void Update()
        {
            if (_hurtInvulnRemaining > 0f)
            {
                _hurtInvulnRemaining = Mathf.Max(0f, _hurtInvulnRemaining - Time.deltaTime);
            }
        }

        public DamageResult ApplyDamage(in DamageInfo info)
        {
            if (!IsAlive || _hurtInvulnRemaining > 0f || gameObject.layer == BloodDebtConstants.LayerPlayerDodge)
            {
                return default;
            }

            float incoming = Mathf.Max(0f, info.Amount);
            PlayerForm currentForm = _hfsm != null ? _hfsm.CurrentForm : PlayerForm.Mordecai;

            // Valve #4: Last Stand Shatter — lethal hit while Mordecai clamps to 20% HP, forces Viego, +5 overflow debt.
            if (currentForm == PlayerForm.Mordecai && _currentHealth - incoming <= 0f)
            {
                float clampPct = formulaConfig != null ? formulaConfig.lastStandMinHpPct : 0.20f;
                int bonusDebt = formulaConfig != null ? formulaConfig.lastStandBonusDebt : 5;
                float lastStandInvuln = formulaConfig != null ? formulaConfig.lastStandInvulnDuration : 0.55f;

                _currentHealth = MaxHealth * clampPct;
                _hurtInvulnRemaining = lastStandInvuln;
                LastStandTriggeredThisRun = true;

                if (BloodDebtSystem.Instance != null)
                {
                    BloodDebtSystem.Instance.AddStacks(bonusDebt, allowOverflow: true);
                }

                _hfsm?.ForceLastStandShatter();
                GameEventBus.RaiseHealthChanged(_currentHealth, MaxHealth);

                CombatFeedbackBus.RaiseHit(new HitContext
                {
                    Point = info.HitPoint,
                    Direction = info.HitDirection,
                    Kind = info.Kind,
                    Killed = false,
                    HitstopSec = 0.05f,
                    ImpulseStrength = 0.65f
                });

                return new DamageResult
                {
                    WasHit = true,
                    Killed = false,
                    ActualDamage = incoming
                };
            }

            float prevHp = _currentHealth;
            _currentHealth = Mathf.Max(0f, _currentHealth - incoming);
            _hurtInvulnRemaining = formConfig != null ? formConfig.hurtInvulnDuration : 0.55f;
            GameEventBus.RaiseHealthChanged(_currentHealth, MaxHealth);

            CombatFeedbackBus.RaiseHit(new HitContext
            {
                Point = info.HitPoint,
                Direction = info.HitDirection,
                Kind = info.Kind,
                Killed = _currentHealth <= 0f,
                HitstopSec = 0.04f,
                ImpulseStrength = 0.45f
            });

            if (_currentHealth <= 0f)
            {
                HandleDeath();
                return new DamageResult
                {
                    WasHit = true,
                    Killed = true,
                    ActualDamage = prevHp
                };
            }

            if (info.Knockback.sqrMagnitude > 0.01f)
            {
                _controller?.ApplyExternalKnockback(info.Knockback);
            }
            _hfsm?.NotifyHurt();

            return new DamageResult
            {
                WasHit = true,
                Killed = false,
                ActualDamage = prevHp - _currentHealth
            };
        }

        /// <summary>
        /// Continuous Blood Debt drain in Viego form (bypasses hurt i-frames, does not trigger Last Stand).
        /// </summary>
        public void ApplyDrainDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            GameEventBus.RaiseHealthChanged(_currentHealth, MaxHealth);

            if (_currentHealth <= 0f)
            {
                HandleDeath();
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            float next = Mathf.Min(MaxHealth, _currentHealth + amount);
            if (!Mathf.Approximately(next, _currentHealth))
            {
                _currentHealth = next;
                GameEventBus.RaiseHealthChanged(_currentHealth, MaxHealth);
            }
        }

        public void HealFraction(float fraction)
        {
            Heal(MaxHealth * Mathf.Max(0f, fraction));
        }

        public void SetHealthForTest(float hp)
        {
            _isDead = hp <= 0f;
            _currentHealth = Mathf.Clamp(hp, 0f, MaxHealth);
            GameEventBus.RaiseHealthChanged(_currentHealth, MaxHealth);
        }

        public bool ConsumeAmmo(int count = 1)
        {
            if (_currentAmmo < count) return false;
            _currentAmmo -= count;
            GameEventBus.RaiseAmmoChanged(_currentAmmo, MaxAmmo);
            return true;
        }

        public void RefundAmmo(int count)
        {
            if (count <= 0) return;
            int next = Mathf.Min(MaxAmmo, _currentAmmo + count);
            if (next != _currentAmmo)
            {
                _currentAmmo = next;
                GameEventBus.RaiseAmmoChanged(_currentAmmo, MaxAmmo);
            }
        }

        public void RefillAmmo()
        {
            if (_currentAmmo != MaxAmmo)
            {
                _currentAmmo = MaxAmmo;
                GameEventBus.RaiseAmmoChanged(_currentAmmo, MaxAmmo);
            }
        }

        public void SetAmmoForTest(int ammo)
        {
            _currentAmmo = Mathf.Clamp(ammo, 0, MaxAmmo);
            GameEventBus.RaiseAmmoChanged(_currentAmmo, MaxAmmo);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            _gold += amount;
            GameEventBus.RaiseGoldChanged(_gold, amount);
        }

        public void GrantChestReward(int gold, float healFraction, bool refillAmmo)
        {
            AddGold(gold);
            HealFraction(healFraction);
            if (refillAmmo)
            {
                RefillAmmo();
            }
        }

        public void OnAltarRekindle(float minHealthFraction)
        {
            float floorHp = MaxHealth * Mathf.Clamp01(minHealthFraction);
            if (_currentHealth < floorHp)
            {
                _currentHealth = floorHp;
                GameEventBus.RaiseHealthChanged(_currentHealth, MaxHealth);
            }

            if (BloodDebtSystem.Instance != null)
            {
                BloodDebtSystem.Instance.ClearStacks();
            }
            _hfsm?.RestoreMordecaiAtAltar();
        }

        private void HandleDeath()
        {
            if (_isDead) return;
            _isDead = true;
            _hfsm?.NotifyDeath();
            RunManager.Instance?.NotifyPlayerDefeated();
        }
    }
}
