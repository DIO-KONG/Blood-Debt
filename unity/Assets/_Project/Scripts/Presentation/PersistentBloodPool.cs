using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// 300-slot zero-GC RingBuffer persistent blood decal pool.
    /// Raycasts hit impacts onto nearby TerrainSolid/TerrainOneWay surfaces and transitions each decal
    /// from bright fresh arterial crimson (0..0.25s) to dark coagulated crimson-brown (0.25..1.25s),
    /// clearing cleanly across theme transitions.
    /// </summary>
    public class PersistentBloodPool : MonoBehaviour
    {
        public const int MaxDecals = 300;

        [SerializeField] private Sprite[] decalSprites;
        [SerializeField] private Material decalMaterial;

        private struct DecalSlot
        {
            public SpriteRenderer Renderer;
            public float AgeSec;
            public bool Coagulated;
        }

        private DecalSlot[] _slots;
        private int _writeHead;
        private int _activeCount;
        private int _surfaceMask;
        private System.Random _rng;

        private static readonly Color FreshArterialColor = new Color(0.92f, 0.10f, 0.18f, 0.94f);
        private static readonly Color DriedClotColor = new Color(0.28f, 0.05f, 0.08f, 0.82f);

        public int Capacity => MaxDecals;
        public int ActiveCount => _activeCount;
        public int WriteHeadIndex => _writeHead;
        public int TotalSpawnedCount { get; private set; }

        private void Awake()
        {
            _surfaceMask = (1 << BloodDebtConstants.LayerTerrainSolid) | (1 << BloodDebtConstants.LayerTerrainOneWay);
            _rng = new System.Random(4041);
            EnsurePoolAllocated();
        }

        public void Configure(Sprite[] sprites, Material mat)
        {
            decalSprites = sprites;
            decalMaterial = mat;
            if (_slots != null)
            {
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i].Renderer != null && mat != null)
                    {
                        _slots[i].Renderer.sharedMaterial = mat;
                    }
                }
            }
        }

        private void OnEnable()
        {
            CombatFeedbackBus.OnCombatHit += HandleCombatHit;
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
        }

        private void OnDisable()
        {
            CombatFeedbackBus.OnCombatHit -= HandleCombatHit;
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
        }

        private void EnsurePoolAllocated()
        {
            if (_slots != null || !Application.isPlaying) return;
            _slots = new DecalSlot[MaxDecals];
            for (int i = 0; i < MaxDecals; i++)
            {
                var go = new GameObject($"BloodDecal_{i:D3}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = "Gameplay_Actors";
                sr.sortingOrder = -1;
                if (decalMaterial != null) sr.sharedMaterial = decalMaterial;
                go.SetActive(false);
                _slots[i] = new DecalSlot
                {
                    Renderer = sr,
                    AgeSec = 0f,
                    Coagulated = true
                };
            }
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            ClearAllDecals();
        }

        private void HandleCombatHit(HitContext ctx)
        {
            if (ctx.Outcome == DamageOutcome.BlockedClang || ctx.Outcome == DamageOutcome.IgnoredInvulnerable)
            {
                return;
            }
            if (ctx.Kind == AttackKind.EnemyMelee || ctx.Kind == AttackKind.EnemyProjectile)
            {
                SpawnBloodSplatter(ctx.Point, ctx.Direction, 1);
                return;
            }
            int count = ctx.Outcome == DamageOutcome.Killed ? 3 : 1;
            SpawnBloodSplatter(ctx.Point, ctx.Direction, count);
        }

        public void SpawnBloodSplatter(Vector2 hitPoint, Vector2 hitDirection, int count = 1)
        {
            EnsurePoolAllocated();
            if (_slots == null || decalSprites == null || decalSprites.Length == 0) return;
            if (_rng == null) _rng = new System.Random(4041);

            Vector2 dir = hitDirection.sqrMagnitude > 0.001f ? hitDirection.normalized : Vector2.right;
            int n = Mathf.Clamp(count, 1, 8);
            for (int i = 0; i < n; i++)
            {
                Vector2 spread = new Vector2((float)(_rng.NextDouble() * 1.4 - 0.7), (float)(_rng.NextDouble() * 0.6 - 0.2));
                Vector2 rayOrigin = hitPoint + spread * 0.35f;
                Vector2 rayDir = (dir * 0.7f + Vector2.down * 0.7f).normalized;

                Vector3 spawnPos = new Vector3(rayOrigin.x, rayOrigin.y, 0f);
                float rotDeg = 0f;

                RaycastHit2D hit = Physics2D.Raycast(rayOrigin, rayDir, 3.5f, _surfaceMask);
                if (hit.collider == null)
                {
                    hit = Physics2D.Raycast(rayOrigin, Vector2.down, 7.0f, _surfaceMask);
                }

                if (hit.collider != null)
                {
                    spawnPos = new Vector3(hit.point.x, hit.point.y + 0.02f, 0f);
                    // Align decal bottom onto surface normal (up = (0,1) -> angle 0)
                    rotDeg = Mathf.Clamp(Vector2.SignedAngle(Vector2.up, hit.normal), -80f, 80f);
                }

                int slotIdx = _writeHead;
                _writeHead = (_writeHead + 1) % MaxDecals;
                if (_activeCount < MaxDecals)
                {
                    _activeCount++;
                }
                TotalSpawnedCount++;

                SpriteRenderer sr = _slots[slotIdx].Renderer;
                if (sr == null) continue;
                sr.sprite = decalSprites[_rng.Next(0, decalSprites.Length)];
                sr.color = FreshArterialColor;
                sr.transform.position = spawnPos;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, rotDeg);
                float scaleX = ((_rng.Next(0, 2) == 0) ? 1f : -1f) * (0.85f + (float)_rng.NextDouble() * 0.45f);
                float scaleY = 0.85f + (float)_rng.NextDouble() * 0.35f;
                sr.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                sr.gameObject.SetActive(true);

                _slots[slotIdx].AgeSec = 0f;
                _slots[slotIdx].Coagulated = false;
            }
        }

        public Color GetDecalColor(int slotIndex)
        {
            if (_slots == null || slotIndex < 0 || slotIndex >= _slots.Length || _slots[slotIndex].Renderer == null)
            {
                return Color.clear;
            }
            return _slots[slotIndex].Renderer.color;
        }

        public void ClearAllDecals()
        {
            _writeHead = 0;
            _activeCount = 0;
            if (_slots == null) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].Renderer != null)
                {
                    _slots[i].Renderer.gameObject.SetActive(false);
                }
                _slots[i].AgeSec = 0f;
                _slots[i].Coagulated = true;
            }
        }

        private void Update()
        {
            if (_slots == null || _activeCount == 0) return;
            float dt = LocalTimeScaleService.WorldDeltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < MaxDecals; i++)
            {
                if (_slots[i].Coagulated) continue;
                SpriteRenderer sr = _slots[i].Renderer;
                if (sr == null || !sr.gameObject.activeSelf)
                {
                    _slots[i].Coagulated = true;
                    continue;
                }

                float age = _slots[i].AgeSec + dt;
                _slots[i].AgeSec = age;
                if (age <= 0.25f)
                {
                    sr.color = FreshArterialColor;
                }
                else if (age < 1.25f)
                {
                    float t = (age - 0.25f) / 1.00f;
                    sr.color = Color.Lerp(FreshArterialColor, DriedClotColor, t);
                }
                else
                {
                    sr.color = DriedClotColor;
                    _slots[i].Coagulated = true;
                }
            }
        }
    }
}
