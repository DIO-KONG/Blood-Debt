using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Gatekeeper Heavy Blood Knight Elite / Act I Crypt Boss (Gavin): 340/440/550 HP (+3 Blood Debt, 20% Viego heal on kill),
    /// Super Armor against normal hitstun (vulnerable to Overload Shatter Lv.2 ForceStagger),
    /// menacing greatsword Cleave (30 dmg) with enraged combo cleave under 70% HP and Phase II ground shockwave under 55% HP.
    /// </summary>
    public class BloodKnightAI : EnemyBase
    {
        public enum KnightState
        {
            PatrolAdvance = 0,
            CleaveWindup = 1,
            CleaveStrike = 2,
            Recovery = 3,
            ShockwaveWindup = 4,
            ShockwaveSlam = 5
        }

        private KnightState _state = KnightState.PatrolAdvance;
        private float _stateTimerSec;
        private float _activeWindupSec;
        private bool _didCleaveHit;
        private int _comboSwingCount;
        private int _attackCycleCount;
        private readonly Collider2D[] _cleaveHits = new Collider2D[4];

        private SpriteRenderer _shockWaveLeftSr;
        private SpriteRenderer _shockWaveRightSr;
        private float _shockWaveVisualTimerSec;
        private const float ShockWaveVisualDuration = 0.28f;
        private static Sprite _sharedWhiteSprite;

        public KnightState CurrentKnightState => _state;

        protected override void InitializeFromConfig()
        {
            base.InitializeFromConfig();
            _state = KnightState.PatrolAdvance;
            _stateTimerSec = 0f;
            _comboSwingCount = 0;
            _attackCycleCount = 0;
            CleanupShockwaveVisuals();
        }

        protected override void Update()
        {
            base.Update();
            TickShockwaveVisuals(Time.deltaTime);
        }

        protected override void Die()
        {
            CleanupShockwaveVisuals();
            base.Die();
        }

        private void OnDestroy()
        {
            CleanupShockwaveVisuals();
        }

        public override void ForceStagger(float durationSec)
        {
            if (!IsAlive || durationSec <= 0f) return;
            _state = KnightState.PatrolAdvance;
            _stateTimerSec = 0f;
            _comboSwingCount = 0;
            base.ForceStagger(durationSec);
        }

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            float vy = IntegrateVerticalVelocity(dtWorld);

            switch (_state)
            {
                case KnightState.PatrolAdvance:
                    if (TargetPlayer != null && HorizontalDistToPlayer() <= config.aggroRange &&
                        Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 3.8f && HasLineOfSightToPlayer())
                    {
                        float dx = TargetPlayer.position.x - transform.position.x;
                        int dir = dx >= 0f ? 1 : -1;
                        SetFacing(dir);

                        bool useShockwave = CurrentHp <= CurrentMaxHp * 0.55f &&
                                            (_attackCycleCount % 2 == 1) &&
                                            Mathf.Abs(dx) <= 5.2f &&
                                            Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 2.6f;

                        if (CooldownTimerSec <= 0f && useShockwave)
                        {
                            BeginShockwaveWindup(0.62f * OathWindupMultiplier);
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                            break;
                        }

                        if (Mathf.Abs(dx) <= config.attackRange && Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 2.4f && CooldownTimerSec <= 0f)
                        {
                            BeginCleaveWindup(config.windupSec * OathWindupMultiplier, comboIndex: 0);
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                            break;
                        }

                        if (HasGroundAhead(dir) && !HasWallAhead(dir))
                        {
                            AnimDriver.PlayLoop("walk", HasSpeedBuff ? 1.25f : 1.0f);
                            Rb.linearVelocity = new Vector2(dir * EffectiveMoveSpeed * worldScale, vy * worldScale);
                        }
                        else
                        {
                            AnimDriver.PlayLoop("idle");
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                        }
                    }
                    else
                    {
                        if (Mathf.Abs(transform.position.x - SpawnOrigin.x) > config.patrolRadius)
                        {
                            PatrolDir = transform.position.x > SpawnOrigin.x ? -1f : 1f;
                        }
                        if (!HasGroundAhead(PatrolDir) || HasWallAhead(PatrolDir))
                        {
                            PatrolDir = -PatrolDir;
                        }
                        SetFacing((int)PatrolDir);
                        AnimDriver.PlayLoop("walk", 0.85f);
                        Rb.linearVelocity = new Vector2(PatrolDir * EffectivePatrolSpeed * worldScale, vy * worldScale);
                    }
                    break;

                case KnightState.CleaveWindup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= _activeWindupSec)
                    {
                        _state = KnightState.CleaveStrike;
                        _stateTimerSec = 0f;
                    }
                    break;

                case KnightState.CleaveStrike:
                    float lungeVx = HasGroundAhead(FacingDir) && !HasWallAhead(FacingDir) ? FacingDir * 5.4f : 0f;
                    Rb.linearVelocity = new Vector2(lungeVx * worldScale, vy * worldScale);
                    if (!_didCleaveHit)
                    {
                        _didCleaveHit = true;
                        ExecuteGreatswordCleave();
                    }

                    if (_stateTimerSec >= config.activeSec)
                    {
                        // Enraged 2-hit cleave follow-up when under 70% HP and target remains close
                        if (_comboSwingCount == 0 && CurrentHp <= CurrentMaxHp * 0.70f &&
                            TargetPlayer != null && Mathf.Abs(TargetPlayer.position.x - transform.position.x) <= config.attackRange * 1.25f)
                        {
                            SetFacing(TargetPlayer.position.x >= transform.position.x ? 1 : -1);
                            BeginCleaveWindup(Mathf.Max(0.26f, config.windupSec * OathWindupMultiplier * 0.68f), comboIndex: 1);
                        }
                        else
                        {
                            _attackCycleCount++;
                            _state = KnightState.Recovery;
                            _stateTimerSec = 0f;
                        }
                    }
                    break;

                case KnightState.ShockwaveWindup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= _activeWindupSec)
                    {
                        _state = KnightState.ShockwaveSlam;
                        _stateTimerSec = 0f;
                    }
                    break;

                case KnightState.ShockwaveSlam:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (!_didCleaveHit)
                    {
                        _didCleaveHit = true;
                        ExecuteGroundShockwave();
                    }
                    if (_stateTimerSec >= Mathf.Max(0.22f, config.activeSec))
                    {
                        _attackCycleCount++;
                        _state = KnightState.Recovery;
                        _stateTimerSec = 0f;
                    }
                    break;

                case KnightState.Recovery:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= config.recoverySec)
                    {
                        CooldownTimerSec = config.cooldownSec;
                        _comboSwingCount = 0;
                        _state = KnightState.PatrolAdvance;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private void BeginCleaveWindup(float windupSec, int comboIndex)
        {
            _state = KnightState.CleaveWindup;
            _stateTimerSec = 0f;
            _activeWindupSec = windupSec;
            _didCleaveHit = false;
            _comboSwingCount = comboIndex;
            float totalDur = windupSec + config.activeSec + config.recoverySec;
            AnimDriver.PlayOneShot("cleave", totalDur, forceRestart: true);
            BeginAttackTelegraph(windupSec);
            TriggerFlash(new Color(1f, 0.25f, 0.28f, 1f), 0.14f);
        }

        private void BeginShockwaveWindup(float windupSec)
        {
            _state = KnightState.ShockwaveWindup;
            _stateTimerSec = 0f;
            _activeWindupSec = windupSec;
            _didCleaveHit = false;
            _comboSwingCount = 0;
            float totalDur = windupSec + 0.22f + config.recoverySec;
            AnimDriver.PlayOneShot("cleave", totalDur, forceRestart: true);
            BeginAttackTelegraph(windupSec);
            TriggerFlash(new Color(1f, 0.14f, 0.18f, 1f), 0.22f);
        }

        private void ExecuteGreatswordCleave()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(FacingDir * 1.50f, 1.15f);
            int hits = Physics2D.OverlapBox(center, new Vector2(2.65f, 2.40f), 0f, PlayerFilter, _cleaveHits);
            for (int i = 0; i < hits; i++)
            {
                IDamageable dmg = _cleaveHits[i] != null ? _cleaveHits[i].GetComponentInParent<IDamageable>() : null;
                if (dmg != null && dmg.IsAlive)
                {
                    dmg.ReceiveDamage(new DamageRequest
                    {
                        Amount = config.attackDamage * OathDamageMultiplier,
                        HitPoint = _cleaveHits[i].ClosestPoint(center),
                        HitDirection = new Vector2(FacingDir, 0f),
                        Kind = AttackKind.EnemyMelee,
                        HitstopSec = 0.06f,
                        KnockbackSpeed = 7.5f
                    });
                    break;
                }
            }
        }

        private void ExecuteGroundShockwave()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.65f);
            int hits = Physics2D.OverlapBox(center, new Vector2(9.60f, 1.35f), 0f, PlayerFilter, _cleaveHits);
            for (int i = 0; i < hits; i++)
            {
                IDamageable dmg = _cleaveHits[i] != null ? _cleaveHits[i].GetComponentInParent<IDamageable>() : null;
                if (dmg != null && dmg.IsAlive)
                {
                    float pushDir = _cleaveHits[i].transform.position.x >= transform.position.x ? 1f : -1f;
                    dmg.ReceiveDamage(new DamageRequest
                    {
                        Amount = 26f * OathDamageMultiplier,
                        HitPoint = _cleaveHits[i].ClosestPoint(center),
                        HitDirection = new Vector2(pushDir, 0.15f).normalized,
                        Kind = AttackKind.EnemyMelee,
                        HitstopSec = 0.06f,
                        KnockbackSpeed = 8.5f
                    });
                    break;
                }
            }
            SpawnShockwaveVisuals();
        }

        private void SpawnShockwaveVisuals()
        {
            CleanupShockwaveVisuals();
            Sprite sp = GetOrCreateWhiteSprite();
            _shockWaveLeftSr = CreateWaveBar("GavinShockwaveLeft", sp);
            _shockWaveRightSr = CreateWaveBar("GavinShockwaveRight", sp);
            _shockWaveVisualTimerSec = ShockWaveVisualDuration;
        }

        private SpriteRenderer CreateWaveBar(string name, Sprite sp)
        {
            var go = new GameObject(name);
            go.transform.position = transform.position + new Vector3(0f, 0.25f, 0f);
            go.transform.localScale = new Vector3(0.8f, 0.45f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = new Color(0.96f, 0.16f, 0.24f, 0.90f);
            sr.sortingLayerName = "Fg_Weather_VFX";
            sr.sortingOrder = 6;
            return sr;
        }

        private void TickShockwaveVisuals(float dt)
        {
            if (_shockWaveVisualTimerSec <= 0f) return;
            _shockWaveVisualTimerSec = Mathf.Max(0f, _shockWaveVisualTimerSec - dt);
            float t = 1f - (_shockWaveVisualTimerSec / ShockWaveVisualDuration);
            float dist = Mathf.Lerp(0.6f, 4.6f, t);
            float width = Mathf.Lerp(0.8f, 1.5f, t);
            float height = Mathf.Lerp(0.45f, 0.12f, t);
            Color col = new Color(0.96f, 0.16f, 0.24f, Mathf.Lerp(0.90f, 0f, t));

            if (_shockWaveLeftSr != null)
            {
                _shockWaveLeftSr.transform.position = transform.position + new Vector3(-dist, 0.22f, 0f);
                _shockWaveLeftSr.transform.localScale = new Vector3(width, height, 1f);
                _shockWaveLeftSr.color = col;
            }
            if (_shockWaveRightSr != null)
            {
                _shockWaveRightSr.transform.position = transform.position + new Vector3(dist, 0.22f, 0f);
                _shockWaveRightSr.transform.localScale = new Vector3(width, height, 1f);
                _shockWaveRightSr.color = col;
            }

            if (_shockWaveVisualTimerSec <= 0f)
            {
                CleanupShockwaveVisuals();
            }
        }

        private void CleanupShockwaveVisuals()
        {
            _shockWaveVisualTimerSec = 0f;
            if (_shockWaveLeftSr != null)
            {
                Destroy(_shockWaveLeftSr.gameObject);
                _shockWaveLeftSr = null;
            }
            if (_shockWaveRightSr != null)
            {
                Destroy(_shockWaveRightSr.gameObject);
                _shockWaveRightSr = null;
            }
        }

        private static Sprite GetOrCreateWhiteSprite()
        {
            if (_sharedWhiteSprite != null) return _sharedWhiteSprite;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply(false, true);
            _sharedWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return _sharedWhiteSprite;
        }
    }
}
