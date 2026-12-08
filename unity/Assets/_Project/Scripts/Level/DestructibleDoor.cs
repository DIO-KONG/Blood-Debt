using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// Cracked heavy door (1x2u) that blocks Mordecai and shatters on Viego Dash into 8 debris shards,
    /// activating 0.80s 0.25x Breach Time Dilation without slowing the player.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class DestructibleDoor : MonoBehaviour, IBreakableDoor
    {
        [SerializeField] private BoxCollider2D solidCollider;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private GameObject debrisPrefab;
        [SerializeField] private Sprite[] debrisSprites;
        [SerializeField] private float breachDilationDuration = 0.80f;
        [SerializeField] private float breachWorldScale = 0.25f;

        private float _lastBlockedPromptTime = -10f;

        public bool IsBroken { get; private set; }
        public int SpawnedDebrisCount { get; private set; }

        private void Awake()
        {
            if (solidCollider == null) solidCollider = GetComponent<BoxCollider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            gameObject.layer = BloodDebtConstants.LayerDestructibleDoor;
        }

        public void SetDebrisAssets(GameObject prefab, Sprite[] sprites)
        {
            debrisPrefab = prefab;
            debrisSprites = sprites;
        }

        public bool TryShatter(Vector2 dashDirection)
        {
            if (IsBroken) return false;
            IsBroken = true;

            if (solidCollider != null) solidCollider.enabled = false;
            if (spriteRenderer != null) spriteRenderer.enabled = false;

            LocalTimeScaleService.Instance?.TriggerBreachDilation(breachDilationDuration, breachWorldScale);

            SpawnDebrisBurst(dashDirection.sqrMagnitude > 0.01f ? dashDirection.normalized : Vector2.right);

            GameEventBus.RaiseDoorShattered(transform.position);
            CombatFeedbackBus.RaiseHit(new HitContext
            {
                Point = transform.position + Vector3.up,
                Direction = dashDirection.normalized,
                Kind = AttackKind.ViegoDashBreach,
                Killed = false,
                HitstopSec = 0f,
                ImpulseStrength = 0.75f
            });
            return true;
        }

        public void NotifyBlockedByMordecai()
        {
            if (IsBroken) return;
            if (Time.unscaledTime - _lastBlockedPromptTime >= 0.60f)
            {
                _lastBlockedPromptTime = Time.unscaledTime;
                GameEventBus.RaiseDoorBlockedPrompt(transform.position);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsBroken || collision == null) return;
            if (collision.gameObject.layer == BloodDebtConstants.LayerPlayer)
            {
                NotifyBlockedByMordecai();
            }
        }

        private void SpawnDebrisBurst(Vector2 dir)
        {
            if (debrisPrefab == null)
            {
                SpawnedDebrisCount = 0;
                return;
            }

            float signX = dir.x >= 0f ? 1f : -1f;
            int count = 8;
            SpawnedDebrisCount = count;

            for (int i = 0; i < count; i++)
            {
                float rowY = 0.25f + (i % 4) * 0.45f;
                float offX = (i < 4 ? -0.15f : 0.15f);
                Vector3 spawnPos = transform.position + new Vector3(offX, rowY, 0f);

                GameObject shardGo = PoolManager.Instance != null
                    ? PoolManager.Instance.Spawn(debrisPrefab, spawnPos, Quaternion.identity)
                    : Instantiate(debrisPrefab, spawnPos, Quaternion.identity);

                Sprite sp = (debrisSprites != null && debrisSprites.Length > 0)
                    ? debrisSprites[i % debrisSprites.Length]
                    : null;

                float vx = signX * Mathf.Lerp(5.5f, 11.5f, (i * 0.37f) % 1f);
                float vy = Mathf.Lerp(1.5f, 7.0f, ((i + 2) * 0.29f) % 1f);
                float ang = signX * Mathf.Lerp(-420f, 420f, (i * 0.53f) % 1f);

                var piece = shardGo.GetComponent<DoorDebrisPiece>();
                piece?.Launch(sp, new Vector2(vx, vy), ang);
            }
        }
    }
}
