using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace BloodDebt.Level
{
    /// <summary>
    /// Attached to Terrain_Spikes tilemap colliders to inflict hazard damage on contact
    /// and render clear crimson warning glows + bobbing danger diamonds above each spike run.
    /// </summary>
    public class SpikeHazardZone : MonoBehaviour
    {
        [SerializeField] private float hazardDamage = 11f;

        private readonly List<SpriteRenderer> _stripVisuals = new List<SpriteRenderer>(4);
        private readonly List<Transform> _markerVisuals = new List<Transform>(4);
        private readonly List<float> _markerBaseY = new List<float>(4);
        private bool _warningsBuilt;

        private void Awake()
        {
            EnsureWarningsBuilt();
        }

        private void Start()
        {
            EnsureWarningsBuilt();
        }

        public void EnsureWarningsBuilt()
        {
            if (_warningsBuilt) return;
            Tilemap tm = GetComponent<Tilemap>();
            if (tm == null || tm.GetUsedTilesCount() <= 0) return;

            Transform old = transform.Find("_SpikeWarnings");
            if (old != null) Destroy(old.gameObject);

            var root = new GameObject("_SpikeWarnings");
            root.transform.SetParent(transform, false);

            BoundsInt bounds = tm.cellBounds;
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                int x = bounds.xMin;
                while (x < bounds.xMax)
                {
                    if (!tm.HasTile(new Vector3Int(x, y, 0)))
                    {
                        x++;
                        continue;
                    }

                    int startX = x;
                    while (x + 1 < bounds.xMax && tm.HasTile(new Vector3Int(x + 1, y, 0)))
                    {
                        x++;
                    }
                    int endX = x;
                    int count = endX - startX + 1;
                    float centerX = (startX + endX + 1) * 0.5f;
                    float runWidth = count;

                    SpriteRenderer strip = HazardDamageUtility.CreateVisualQuad(
                        root.transform,
                        $"SpikeGlow_{startX}_{y}",
                        new Vector3(centerX, y + 0.16f, 0f),
                        new Vector3(runWidth * 0.94f, 0.22f, 1f),
                        new Color(1.0f, 0.28f, 0.16f, 0.65f),
                        sortingOrder: 15);
                    _stripVisuals.Add(strip);

                    float markerY = y + 0.95f;
                    SpriteRenderer marker = HazardDamageUtility.CreateVisualQuad(
                        root.transform,
                        $"SpikeMarker_{startX}_{y}",
                        new Vector3(centerX, markerY, 0f),
                        new Vector3(0.24f, 0.24f, 1f),
                        new Color(1.0f, 0.52f, 0.22f, 0.85f),
                        sortingOrder: 16,
                        rotationZ: 45f);
                    _markerVisuals.Add(marker.transform);
                    _markerBaseY.Add(markerY);

                    var lightGo = new GameObject($"SpikeWarnLight_{startX}_{y}");
                    lightGo.transform.SetParent(root.transform, false);
                    lightGo.transform.localPosition = new Vector3(centerX, y + 0.55f, 0f);
                    var light2d = lightGo.AddComponent<Light2D>();
                    light2d.lightType = Light2D.LightType.Point;
                    light2d.pointLightInnerRadius = 0.2f;
                    light2d.pointLightOuterRadius = Mathf.Max(2.2f, runWidth * 0.9f);
                    light2d.intensity = 0.85f;
                    light2d.falloffIntensity = 0.45f;
                    light2d.color = new Color(1.0f, 0.28f, 0.18f, 1f);

                    x++;
                }
            }

            _warningsBuilt = true;
        }

        private void Update()
        {
            if (_stripVisuals.Count == 0) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f);
            for (int i = 0; i < _stripVisuals.Count; i++)
            {
                SpriteRenderer sr = _stripVisuals[i];
                if (sr != null)
                {
                    sr.color = new Color(1.0f, 0.28f + 0.14f * pulse, 0.16f, 0.48f + 0.32f * pulse);
                }
            }
            for (int i = 0; i < _markerVisuals.Count; i++)
            {
                Transform tf = _markerVisuals[i];
                if (tf != null)
                {
                    Vector3 p = tf.localPosition;
                    p.y = _markerBaseY[i] + Mathf.Sin(Time.time * 4.5f + i) * 0.08f;
                    tf.localPosition = p;
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryDamage(other);

        private void OnTriggerStay2D(Collider2D other) => TryDamage(other);

        private void TryDamage(Collider2D other)
        {
            if (other == null || other.gameObject.layer != BloodDebtConstants.LayerPlayer)
            {
                return;
            }

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive)
            {
                return;
            }

            Vector2 pt = other.bounds.center;
            damageable.ReceiveDamage(new DamageRequest
            {
                Amount = hazardDamage,
                HitPoint = pt,
                HitDirection = Vector2.up,
                Kind = AttackKind.HazardSpike,
                BloodDebtStacks = 0,
                CanBreakFrontShield = false,
                HitstopSec = 0.03f,
                KnockbackSpeed = 4.5f
            });
        }
    }
}
