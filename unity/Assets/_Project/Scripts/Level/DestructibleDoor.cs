using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// Destructible 1x2u wooden barricade door: blocks Mordecai, shatters on Viego Dash
    /// triggering 0.80s 0.25x LocalTimeScale dilation and spawning 8 pooled debris shards.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class DestructibleDoor : MonoBehaviour
    {
        [SerializeField] private Sprite intactSprite;
        [SerializeField] private Sprite[] debrisSprites;
        [SerializeField] private DoorDebrisShard debrisPrefab;
        [SerializeField] private float dilationScale = 0.25f;
        [SerializeField] private float dilationDurationSec = 0.80f;

        private BoxCollider2D _boxCollider;
        private SpriteRenderer _spriteRenderer;
        private MaterialPropertyBlock _mpb;
        private float _lastPromptTime = -10f;

        private static readonly int BloodScentTargetId = Shader.PropertyToID("_BloodScentTarget");

        public bool IsShattered { get; private set; }

        private void Awake()
        {
            _boxCollider = GetComponent<BoxCollider2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            gameObject.layer = BloodDebtConstants.LayerDestructibleDoor;
            SetBloodScentTarget(1f);
        }

        public void ConfigureAssets(Sprite intact, Sprite[] debris, DoorDebrisShard shardPrefab)
        {
            intactSprite = intact;
            debrisSprites = debris;
            debrisPrefab = shardPrefab;
        }

        public void ResetDoor()
        {
            if (_boxCollider == null) _boxCollider = GetComponent<BoxCollider2D>();
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();

            IsShattered = false;
            _boxCollider.enabled = true;
            _spriteRenderer.enabled = true;
            if (intactSprite != null)
            {
                _spriteRenderer.sprite = intactSprite;
            }
            SetBloodScentTarget(1f);
        }

        private void SetBloodScentTarget(float val)
        {
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _spriteRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(BloodScentTargetId, val);
            _spriteRenderer.SetPropertyBlock(_mpb);
        }

        public void Shatter(float hitDirectionX, PoolManager pool = null)
        {
            if (IsShattered)
            {
                return;
            }

            IsShattered = true;
            if (_boxCollider == null) _boxCollider = GetComponent<BoxCollider2D>();
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();

            // Disable collider BEFORE physics response or immediately on cast so dash velocity stays 1.0x.
            _boxCollider.enabled = false;
            _spriteRenderer.enabled = false;
            SetBloodScentTarget(0f);

            float dirX = hitDirectionX >= 0f ? 1f : -1f;
            if (pool == null)
            {
                pool = FindAnyObjectByType<PoolManager>();
            }

            SpawnEightDebrisShards(dirX, pool);

            LocalTimeScaleService.TriggerDilation(dilationScale, dilationDurationSec);
            CombatFeedbackBus.RaiseDoorBreached(new DoorBreachContext
            {
                Position = (Vector2)transform.position + Vector2.up,
                DirectionX = dirX,
                DilationScale = dilationScale,
                DilationDurationSec = dilationDurationSec
            });
            GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_DOOR_BREACHED"), 1.8f);
        }

        private void SpawnEightDebrisShards(float dirX, PoolManager pool)
        {
            if (debrisPrefab == null)
            {
                return;
            }

            Vector3 basePos = transform.position;
            for (int i = 0; i < 8; i++)
            {
                int row = i / 2;
                int col = i % 2;
                Vector3 spawnPos = new Vector3(
                    basePos.x + (col == 0 ? -0.22f : 0.22f),
                    basePos.y + 0.25f + row * 0.48f,
                    0f);

                DoorDebrisShard shard = pool != null
                    ? pool.Spawn(debrisPrefab, spawnPos, Quaternion.identity)
                    : Instantiate(debrisPrefab, spawnPos, Quaternion.identity);

                if (shard == null) continue;

                Sprite sp = (debrisSprites != null && debrisSprites.Length > 0)
                    ? debrisSprites[i % debrisSprites.Length]
                    : null;

                float vx = dirX * Random.Range(6.5f, 13.5f) + Random.Range(-1.5f, 1.5f);
                float vy = Random.Range(2.0f, 8.5f);
                float angVel = Random.Range(-420f, 420f);
                shard.Launch(sp, new Vector2(vx, vy), angVel, pool, debrisPrefab);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsShattered || collision == null || collision.collider == null)
            {
                return;
            }

            if (collision.collider.GetComponentInParent<IPlayerInteractionContext>() != null)
            {
                if (Time.unscaledTime - _lastPromptTime > 1.5f)
                {
                    _lastPromptTime = Time.unscaledTime;
                    GameEventBus.RaisePromptChanged(LocalizationService.Get("UI_PROMPT_SHATTER_HINT"), 2.8f);
                }
            }
        }
    }
}
