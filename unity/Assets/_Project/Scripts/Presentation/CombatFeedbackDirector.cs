using BloodDebt.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Subscribes to CombatFeedbackBus and GameEventBus to emit directional Cinemachine impulses
    /// and brief crisp flintlock tracer beams.
    /// </summary>
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public sealed class CombatFeedbackDirector : MonoBehaviour
    {
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private Material unlitMaterial;

        private LineRenderer _tracerLine;
        private float _tracerTimer;

        private void Awake()
        {
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            EnsureTracerLine();
        }

        public void SetReferences(Material unlitMat)
        {
            unlitMaterial = unlitMat;
            if (_tracerLine != null && unlitMaterial != null)
            {
                _tracerLine.sharedMaterial = unlitMaterial;
            }
        }

        private void OnEnable()
        {
            CombatFeedbackBus.OnHit += HandleHit;
            GameEventBus.OnLanternShattered += HandleLanternShattered;
            GameEventBus.OnMuzzleFlash += HandleMuzzleFlash;
        }

        private void OnDisable()
        {
            CombatFeedbackBus.OnHit -= HandleHit;
            GameEventBus.OnLanternShattered -= HandleLanternShattered;
            GameEventBus.OnMuzzleFlash -= HandleMuzzleFlash;
        }

        private void Update()
        {
            if (_tracerTimer > 0f)
            {
                _tracerTimer -= Time.deltaTime;
                if (_tracerTimer <= 0f && _tracerLine != null)
                {
                    _tracerLine.enabled = false;
                }
            }
        }

        private void HandleHit(HitContext ctx)
        {
            if (impulseSource == null || ctx.ImpulseStrength <= 0.01f) return;
            Vector2 dir = ctx.Direction.sqrMagnitude > 0.01f ? ctx.Direction.normalized : Vector2.right;
            Vector3 velocity = new Vector3(dir.x, dir.y * 0.4f + 0.15f, 0f) * (ctx.ImpulseStrength * 0.5f);
            impulseSource.GenerateImpulseWithVelocity(velocity);
        }

        private void HandleLanternShattered(int stacks, bool isForcedLastStand)
        {
            if (impulseSource == null) return;
            impulseSource.GenerateImpulseWithVelocity(new Vector3(0.35f, -0.45f, 0f));
        }

        private void HandleMuzzleFlash(Vector2 origin, Vector2 dir, float range)
        {
            EnsureTracerLine();
            if (_tracerLine == null) return;

            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            _tracerLine.enabled = true;
            _tracerLine.SetPosition(0, new Vector3(origin.x, origin.y, 0f));
            _tracerLine.SetPosition(1, new Vector3(origin.x + d.x * range, origin.y + d.y * range, 0f));
            _tracerTimer = 0.07f;
        }

        private void EnsureTracerLine()
        {
            if (_tracerLine != null) return;
            var go = new GameObject("FlintlockTracer");
            go.transform.SetParent(transform, false);
            _tracerLine = go.AddComponent<LineRenderer>();
            _tracerLine.useWorldSpace = true;
            _tracerLine.positionCount = 2;
            _tracerLine.startWidth = 0.07f;
            _tracerLine.endWidth = 0.03f;
            _tracerLine.sortingLayerName = "Fg_Weather_VFX";
            _tracerLine.sortingOrder = 10;
            _tracerLine.startColor = new Color(1f, 0.94f, 0.65f, 1f);
            _tracerLine.endColor = new Color(1f, 0.72f, 0.25f, 0.4f);
            if (unlitMaterial != null) _tracerLine.sharedMaterial = unlitMaterial;
            _tracerLine.enabled = false;
        }
    }
}
