using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// P0 Enemy: Church Inquisitor (45 HP). Holds perches, displays 0.85s red laser telegraph, fires 22-dmg lead projectile.
    /// </summary>
    public sealed class InquisitorAI : EnemyBase
    {
        private enum State { Idle, AimTelegraph, Recoil, Cooldown }

        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private LineRenderer telegraphLine;

        private State _state = State.Idle;
        private float _stateTimer;
        private float _cooldownTimer;
        private Vector2 _lockedAimDir = Vector2.left;

        protected override string HitClipName => "inquisitor_anim_hit";
        protected override string DeathClipName => "inquisitor_anim_death";

        public void SetProjectileAssets(GameObject projPrefab, LineRenderer line)
        {
            projectilePrefab = projPrefab;
            telegraphLine = line;
            if (telegraphLine != null) telegraphLine.enabled = false;
        }

        public override void InitializeStats()
        {
            base.InitializeStats();
            _state = State.Idle;
            _stateTimer = 0f;
            _cooldownTimer = 0.25f;
            if (telegraphLine != null) telegraphLine.enabled = false;
        }

        protected override void Die()
        {
            if (telegraphLine != null) telegraphLine.enabled = false;
            base.Die();
        }

        protected override void TickAI(float scaledDt)
        {
            if (_cooldownTimer > 0f) _cooldownTimer = Mathf.Max(0f, _cooldownTimer - scaledDt);

            float aggroRange = config != null ? config.aggroRange : 11.0f;
            float windup = config != null ? config.attackWindup : 0.85f;
            float projSpd = config != null ? config.projectileSpeed : 16.0f;
            float atkDmg = config != null ? config.attackDamage : 22f;
            float cd = config != null ? config.attackCooldown : 1.8f;

            float distToPlayer = _playerTarget != null ? Vector2.Distance(transform.position, _playerTarget.position) : float.MaxValue;
            float dx = _playerTarget != null ? _playerTarget.position.x - transform.position.x : -1f;

            switch (_state)
            {
                case State.Idle:
                    MoveHorizontal(0f);
                    PlayClipScaled("inquisitor_anim_idle", 1.2f, _worldTimeScale);
                    if (_playerTarget != null && distToPlayer <= aggroRange)
                    {
                        SetFacing(dx >= 0f ? 1 : -1);
                        if (_cooldownTimer <= 0f)
                        {
                            _state = State.AimTelegraph;
                            _stateTimer = windup;
                            UpdateAimDirection();
                            ForcePlayClipScaled("inquisitor_anim_shoot", windup + 0.3f, _worldTimeScale);
                        }
                    }
                    break;

                case State.AimTelegraph:
                    MoveHorizontal(0f);
                    if (_playerTarget == null || !_playerTarget.gameObject.activeInHierarchy)
                    {
                        if (telegraphLine != null) telegraphLine.enabled = false;
                        _state = State.Idle;
                        break;
                    }

                    // Track target during first 70% of aim windup, then lock aim
                    if (_stateTimer > windup * 0.30f)
                    {
                        SetFacing(dx >= 0f ? 1 : -1);
                        UpdateAimDirection();
                    }

                    if (telegraphLine != null)
                    {
                        telegraphLine.enabled = true;
                        Vector3 muzzle = transform.position + new Vector3(_facingDir * 0.6f, 1.15f, 0f);
                        telegraphLine.SetPosition(0, muzzle);
                        telegraphLine.SetPosition(1, muzzle + (Vector3)(_lockedAimDir * 10.5f));
                    }

                    _stateTimer -= scaledDt;
                    if (_stateTimer <= 0f)
                    {
                        if (telegraphLine != null) telegraphLine.enabled = false;
                        FireProjectile(projSpd, atkDmg);
                        _state = State.Recoil;
                        _stateTimer = 0.25f;
                    }
                    break;

                case State.Recoil:
                    int backDir = -_facingDir;
                    if (!HasWallAhead(backDir) && HasGroundAhead(backDir))
                    {
                        MoveHorizontal(backDir * (config != null ? config.moveSpeed : 2.6f));
                        PlayClipScaled("inquisitor_anim_walk", 0.7f, _worldTimeScale);
                    }
                    else
                    {
                        MoveHorizontal(0f);
                    }
                    _stateTimer -= scaledDt;
                    if (_stateTimer <= 0f)
                    {
                        MoveHorizontal(0f);
                        _cooldownTimer = cd;
                        _state = State.Cooldown;
                        _stateTimer = 0.35f;
                    }
                    break;

                case State.Cooldown:
                    MoveHorizontal(0f);
                    PlayClipScaled("inquisitor_anim_idle", 1.2f, _worldTimeScale);
                    _stateTimer -= scaledDt;
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Idle;
                    }
                    break;
            }
        }

        private void UpdateAimDirection()
        {
            if (_playerTarget == null) return;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(_facingDir * 0.6f, 1.15f);
            Vector2 targetChest = (Vector2)_playerTarget.position + new Vector2(0f, 0.9f);
            Vector2 delta = targetChest - muzzle;
            _lockedAimDir = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector2.right * _facingDir;
        }

        private void FireProjectile(float speed, float damage)
        {
            if (projectilePrefab == null) return;
            Vector3 muzzle = transform.position + new Vector3(_facingDir * 0.65f, 1.15f, 0f);
            GameObject projGo = PoolManager.Instance != null
                ? PoolManager.Instance.Spawn(projectilePrefab, muzzle, Quaternion.identity)
                : Instantiate(projectilePrefab, muzzle, Quaternion.identity);

            var proj = projGo.GetComponent<EnemyProjectile>();
            proj?.Launch(_lockedAimDir, speed, damage);
        }
    }
}
