using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Act II Outer Wall Boss: Archbishop Valerius Borgia (boss_valerius).
    /// Ranged Inquisition prelate casting pale-silver judgment pillars and fanning silver-bolt volleys,
    /// escalating at <=55% HP to twin pillars and 5-bolt fan volleys.
    /// </summary>
    public class ValeriusBossAI : EnemyBase
    {
        public enum ValeriusState
        {
            Reposition = 0,
            PillarWindup = 1,
            PillarStrike = 2,
            VolleyWindup = 3,
            VolleyFire = 4,
            Recovery = 5
        }

        [SerializeField] private EnemyProjectile silverBoltPrefab;

        private ValeriusState _state = ValeriusState.Reposition;
        private float _stateTimerSec;
        private float _activeWindupSec;
        private bool _castAltPattern;
        private bool _didStrike;
        private PoolManager _pool;

        private readonly List<float> _pillarXs = new List<float>(2);
        private readonly List<SpriteRenderer> _pillarBeams = new List<SpriteRenderer>(2);
        private readonly Collider2D[] _pillarHits = new Collider2D[4];
        private float _arenaMinX;
        private float _arenaMaxX;
        private static Sprite _sharedBeamSprite;

        public ValeriusState CurrentValeriusState => _state;
        public bool IsPhase2 => CurrentHp <= CurrentMaxHp * 0.55f;

        protected override void Awake()
        {
            base.Awake();
            _pool = FindAnyObjectByType<PoolManager>();
        }

        protected override void InitializeFromConfig()
        {
            base.InitializeFromConfig();
            _state = ValeriusState.Reposition;
            _stateTimerSec = 0f;
            _castAltPattern = false;
            _didStrike = false;
            _arenaMinX = SpawnOrigin.x - 11.5f;
            _arenaMaxX = SpawnOrigin.x + 11.5f;
            CleanupPillarBeams();
        }

        protected override void Start()
        {
            base.Start();
            _arenaMinX = SpawnOrigin.x - 11.5f;
            _arenaMaxX = SpawnOrigin.x + 11.5f;
        }

        public void SetProjectilePrefab(EnemyProjectile prefab)
        {
            silverBoltPrefab = prefab;
        }

        public override void ForceStagger(float durationSec)
        {
            if (!IsAlive || durationSec <= 0f) return;
            CleanupPillarBeams();
            _state = ValeriusState.Reposition;
            _stateTimerSec = 0f;
            _didStrike = false;
            base.ForceStagger(durationSec);
        }

        protected override void Die()
        {
            CleanupPillarBeams();
            base.Die();
        }

        private void OnDestroy()
        {
            CleanupPillarBeams();
        }

        protected override void TickAI(float dtWorld, float worldScale)
        {
            _stateTimerSec += dtWorld;
            float vy = IntegrateVerticalVelocity(dtWorld);

            switch (_state)
            {
                case ValeriusState.Reposition:
                    if (TargetPlayer != null && HorizontalDistToPlayer() <= config.aggroRange &&
                        Mathf.Abs(TargetPlayer.position.y - transform.position.y) <= 6.5f && HasLineOfSightToPlayer())
                    {
                        float dx = TargetPlayer.position.x - transform.position.x;
                        int dir = dx >= 0f ? 1 : -1;
                        SetFacing(dir);

                        if (CooldownTimerSec <= 0f)
                        {
                            _castAltPattern = !_castAltPattern;
                            if (_castAltPattern)
                            {
                                BeginPillarWindup(0.72f * OathWindupMultiplier);
                            }
                            else
                            {
                                BeginVolleyWindup(0.50f * OathWindupMultiplier);
                            }
                            Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                            break;
                        }

                        float absDx = Mathf.Abs(dx);
                        float moveDir = 0f;
                        if (absDx < 4.5f)
                        {
                            moveDir = -dir;
                        }
                        else if (absDx > 10.5f)
                        {
                            moveDir = dir;
                        }

                        if (moveDir != 0f && HasGroundAhead(moveDir) && !HasWallAhead(moveDir))
                        {
                            AnimDriver.PlayLoop("walk", HasSpeedBuff ? 1.25f : 1.0f);
                            Rb.linearVelocity = new Vector2(moveDir * EffectiveMoveSpeed * worldScale, vy * worldScale);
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

                case ValeriusState.PillarWindup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= _activeWindupSec)
                    {
                        _state = ValeriusState.PillarStrike;
                        _stateTimerSec = 0f;
                    }
                    break;

                case ValeriusState.PillarStrike:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (!_didStrike)
                    {
                        _didStrike = true;
                        ExecutePillarStrike();
                    }
                    UpdatePillarStrikeFade(Mathf.Clamp01(_stateTimerSec / 0.24f));
                    if (_stateTimerSec >= 0.24f)
                    {
                        CleanupPillarBeams();
                        _state = ValeriusState.Recovery;
                        _stateTimerSec = 0f;
                    }
                    break;

                case ValeriusState.VolleyWindup:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= _activeWindupSec)
                    {
                        _state = ValeriusState.VolleyFire;
                        _stateTimerSec = 0f;
                    }
                    break;

                case ValeriusState.VolleyFire:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (!_didStrike)
                    {
                        _didStrike = true;
                        FireSilverBoltVolley();
                    }
                    if (_stateTimerSec >= 0.20f)
                    {
                        _state = ValeriusState.Recovery;
                        _stateTimerSec = 0f;
                    }
                    break;

                case ValeriusState.Recovery:
                    Rb.linearVelocity = new Vector2(0f, vy * worldScale);
                    if (_stateTimerSec >= config.recoverySec)
                    {
                        CooldownTimerSec = IsPhase2 ? Mathf.Max(0.75f, config.cooldownSec * 0.80f) : config.cooldownSec;
                        _state = ValeriusState.Reposition;
                        _stateTimerSec = 0f;
                    }
                    break;
            }
        }

        private void BeginPillarWindup(float windupSec)
        {
            CleanupPillarBeams();
            _pillarXs.Clear();
            float primaryX = TargetPlayer != null ? TargetPlayer.position.x : transform.position.x + FacingDir * 5.0f;
            _pillarXs.Add(primaryX);
            if (IsPhase2)
            {
                float secondX = Mathf.Clamp(primaryX + FacingDir * 3.2f, _arenaMinX, _arenaMaxX);
                if (Mathf.Abs(secondX - primaryX) < 1.6f)
                {
                    secondX = Mathf.Clamp(primaryX - FacingDir * 3.2f, _arenaMinX, _arenaMaxX);
                }
                _pillarXs.Add(secondX);
            }

            Sprite beamSp = GetOrCreateBeamSprite();
            for (int i = 0; i < _pillarXs.Count; i++)
            {
                var beamGo = new GameObject($"ValeriusSilverPillar_{i}");
                beamGo.transform.position = new Vector3(_pillarXs[i], transform.position.y + 3.25f, 0f);
                beamGo.transform.localScale = new Vector3(0.45f, 6.5f, 1f);
                var sr = beamGo.AddComponent<SpriteRenderer>();
                sr.sprite = beamSp;
                sr.color = new Color(0.72f, 0.89f, 1.0f, 0.38f);
                sr.sortingLayerName = "Fg_Weather_VFX";
                sr.sortingOrder = 6;
                _pillarBeams.Add(sr);
            }

            _state = ValeriusState.PillarWindup;
            _stateTimerSec = 0f;
            _activeWindupSec = windupSec;
            _didStrike = false;
            AnimDriver.PlayOneShot("cast", windupSec + 0.24f + config.recoverySec, forceRestart: true);
            BeginAttackTelegraph(windupSec);
            TriggerFlash(new Color(0.75f, 0.90f, 1.0f, 1f), 0.16f);
        }

        private void ExecutePillarStrike()
        {
            for (int i = 0; i < _pillarBeams.Count; i++)
            {
                if (_pillarBeams[i] != null)
                {
                    _pillarBeams[i].transform.localScale = new Vector3(1.40f, 6.8f, 1f);
                    _pillarBeams[i].color = new Color(0.92f, 0.98f, 1.0f, 0.96f);
                }
            }

            for (int i = 0; i < _pillarXs.Count; i++)
            {
                Vector2 center = new Vector2(_pillarXs[i], transform.position.y + 3.1f);
                int hits = Physics2D.OverlapBox(center, new Vector2(1.65f, 6.2f), 0f, PlayerFilter, _pillarHits);
                for (int h = 0; h < hits; h++)
                {
                    IDamageable dmg = _pillarHits[h] != null ? _pillarHits[h].GetComponentInParent<IDamageable>() : null;
                    if (dmg != null && dmg.IsAlive)
                    {
                        float pushDir = _pillarHits[h].transform.position.x >= _pillarXs[i] ? 1f : -1f;
                        dmg.ReceiveDamage(new DamageRequest
                        {
                            Amount = config.attackDamage * OathDamageMultiplier,
                            HitPoint = _pillarHits[h].ClosestPoint(center),
                            HitDirection = new Vector2(pushDir, 0.1f).normalized,
                            Kind = AttackKind.EnemyProjectile,
                            HitstopSec = 0.05f,
                            KnockbackSpeed = 5.5f
                        });
                        return;
                    }
                }
            }
        }

        private void UpdatePillarStrikeFade(float progress)
        {
            float alpha = Mathf.Lerp(0.96f, 0f, progress);
            float width = Mathf.Lerp(1.40f, 0.45f, progress);
            for (int i = 0; i < _pillarBeams.Count; i++)
            {
                if (_pillarBeams[i] != null)
                {
                    _pillarBeams[i].transform.localScale = new Vector3(width, 6.8f, 1f);
                    _pillarBeams[i].color = new Color(0.92f, 0.98f, 1.0f, alpha);
                }
            }
        }

        private void BeginVolleyWindup(float windupSec)
        {
            _state = ValeriusState.VolleyWindup;
            _stateTimerSec = 0f;
            _activeWindupSec = windupSec;
            _didStrike = false;
            AnimDriver.PlayOneShot("cast", windupSec + 0.20f + config.recoverySec, forceRestart: true);
            BeginAttackTelegraph(windupSec);
            TriggerFlash(new Color(0.78f, 0.92f, 1.0f, 1f), 0.14f);
        }

        private void FireSilverBoltVolley()
        {
            if (silverBoltPrefab == null) return;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(FacingDir * 0.9f, 1.75f);
            Vector2 baseDir = TargetPlayer != null
                ? ((Vector2)TargetPlayer.position + new Vector2(0f, 1.0f) - muzzle).normalized
                : new Vector2(FacingDir, 0f);
            if (Mathf.Abs(baseDir.x) < 0.2f)
            {
                baseDir = new Vector2(FacingDir * 0.92f, Mathf.Clamp(baseDir.y, -0.45f, 0.45f)).normalized;
            }

            float[] angles = IsPhase2
                ? new[] { -22f, -11f, 0f, 11f, 22f }
                : new[] { -14f, 0f, 14f };

            float dmg = config.attackDamage * 0.85f * OathDamageMultiplier;
            float speed = config.projectileSpeed > 0.5f ? config.projectileSpeed : 13.5f;

            for (int i = 0; i < angles.Length; i++)
            {
                Vector2 dir = (Quaternion.Euler(0f, 0f, angles[i]) * baseDir).normalized;
                EnemyProjectile bolt = _pool != null
                    ? _pool.Spawn(silverBoltPrefab, muzzle, Quaternion.identity)
                    : Instantiate(silverBoltPrefab, muzzle, Quaternion.identity);
                if (bolt != null)
                {
                    bolt.Launch(muzzle, dir, speed, dmg, _pool, silverBoltPrefab);
                }
            }
        }

        private void CleanupPillarBeams()
        {
            for (int i = 0; i < _pillarBeams.Count; i++)
            {
                if (_pillarBeams[i] != null)
                {
                    Destroy(_pillarBeams[i].gameObject);
                }
            }
            _pillarBeams.Clear();
            _pillarXs.Clear();
        }

        private static Sprite GetOrCreateBeamSprite()
        {
            if (_sharedBeamSprite != null) return _sharedBeamSprite;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply(false, true);
            _sharedBeamSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return _sharedBeamSprite;
        }
    }
}
