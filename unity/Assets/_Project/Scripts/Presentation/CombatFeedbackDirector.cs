using BloodDebt.Core;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Subscribes to CombatFeedbackBus and GameEventBus to drive Cinemachine impulses,
    /// dual-form ambient lighting, and runtime PostProcessVolume vignette surges.
    /// </summary>
    public class CombatFeedbackDirector : MonoBehaviour
    {
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private Light2D globalLight2D;
        [SerializeField] private Volume postProcessVolume;

        private Vignette _runtimeVignette;
        private PlayerForm _currentForm = PlayerForm.Mordecai;
        private float _hpFraction = 1f;
        private float _breachPulseTimerSec;
        private Color _mordecaiAmbientCol = new Color(0.58f, 0.65f, 0.80f, 1f);
        private float _mordecaiAmbientInt = 0.115f;
        private Color _viegoAmbientCol = new Color(0.62f, 0.22f, 0.30f, 1f);
        private float _viegoAmbientInt = 0.085f;

        private MapLightingDirector _lightingDirector;

        private void Awake()
        {
            if (impulseSource == null) impulseSource = FindAnyObjectByType<CinemachineImpulseSource>();
            if (globalLight2D == null)
            {
                var lightGo = GameObject.Find("GlobalLight2D");
                if (lightGo != null) globalLight2D = lightGo.GetComponent<Light2D>();
            }
            if (postProcessVolume == null)
            {
                postProcessVolume = FindAnyObjectByType<Volume>();
            }
            _lightingDirector = FindAnyObjectByType<MapLightingDirector>();
            if (_lightingDirector == null && postProcessVolume != null && Application.isPlaying)
            {
                postProcessVolume.profile.TryGet(out _runtimeVignette);
            }
        }

        public void Configure(CinemachineImpulseSource impulse, Light2D globalLight, Volume volume)
        {
            impulseSource = impulse;
            globalLight2D = globalLight;
            postProcessVolume = volume;
        }

        private void OnEnable()
        {
            CombatFeedbackBus.OnCombatHit += HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached += HandleDoorBreached;
            CombatFeedbackBus.OnFlintlockFired += HandleFlintlockFired;
            GameEventBus.OnFormChanged += HandleFormChanged;
            GameEventBus.OnHealthChanged += HandleHealthChanged;
            GameEventBus.OnThemeLightingChanged += ApplyThemeLighting;
        }

        private void OnDisable()
        {
            CombatFeedbackBus.OnCombatHit -= HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached -= HandleDoorBreached;
            CombatFeedbackBus.OnFlintlockFired -= HandleFlintlockFired;
            GameEventBus.OnFormChanged -= HandleFormChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnThemeLightingChanged -= ApplyThemeLighting;
        }

        private void HandleCombatHit(HitContext ctx)
        {
            if (impulseSource == null || !SettingsService.ScreenShakeEnabled || ctx.ImpulseForce <= 0.001f) return;
            Vector2 dir = ctx.Direction.sqrMagnitude > 0.001f ? ctx.Direction.normalized : Vector2.right;
            Vector3 velocity = new Vector3(dir.x, -0.35f, 0f).normalized * Mathf.Max(0.15f, ctx.ImpulseForce);
            impulseSource.GenerateImpulseAtPositionWithVelocity(ctx.Point, velocity);
        }

        private void HandleDoorBreached(DoorBreachContext ctx)
        {
            _breachPulseTimerSec = ctx.DilationDurationSec;
            if (impulseSource != null && SettingsService.ScreenShakeEnabled)
            {
                Vector3 velocity = new Vector3(ctx.DirectionX * 0.9f, -0.45f, 0f);
                impulseSource.GenerateImpulseAtPositionWithVelocity(ctx.Position, velocity);
            }
        }

        private void HandleFlintlockFired(Vector2 muzzlePos, Vector2 dir)
        {
            if (impulseSource == null || !SettingsService.ScreenShakeEnabled) return;
            Vector3 velocity = new Vector3(-dir.x * 0.65f, 0.25f, 0f);
            impulseSource.GenerateImpulseAtPositionWithVelocity(muzzlePos, velocity);
        }

        public void ApplyThemeLighting(Color mordCol, float mordInt, Color viegCol, float viegInt, Color camBg, PlayerForm activeForm)
        {
            _mordecaiAmbientCol = mordCol;
            _mordecaiAmbientInt = mordInt;
            _viegoAmbientCol = viegCol;
            _viegoAmbientInt = viegInt;
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = camBg;
            }
            HandleFormChanged(activeForm);
        }

        private void HandleFormChanged(PlayerForm form)
        {
            _currentForm = form;
            if (globalLight2D != null)
            {
                if (form == PlayerForm.Mordecai)
                {
                    globalLight2D.intensity = _mordecaiAmbientInt;
                    globalLight2D.color = _mordecaiAmbientCol;
                }
                else
                {
                    globalLight2D.intensity = _viegoAmbientInt;
                    globalLight2D.color = _viegoAmbientCol;
                }
            }
        }

        private void HandleHealthChanged(float current, float max, bool drainFrozen)
        {
            _hpFraction = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void Update()
        {
            if (_lightingDirector == null)
            {
                _lightingDirector = FindAnyObjectByType<MapLightingDirector>();
            }
            if (_lightingDirector != null)
            {
                return;
            }

            if (_breachPulseTimerSec > 0f)
            {
                _breachPulseTimerSec = Mathf.Max(0f, _breachPulseTimerSec - Time.deltaTime);
            }

            if (_runtimeVignette == null && postProcessVolume != null && Application.isPlaying)
            {
                postProcessVolume.profile.TryGet(out _runtimeVignette);
            }

            if (_runtimeVignette != null)
            {
                _runtimeVignette.intensity.overrideState = true;
                _runtimeVignette.color.overrideState = true;

                if (_currentForm == PlayerForm.Mordecai)
                {
                    _runtimeVignette.color.value = Color.black;
                    _runtimeVignette.intensity.value = 0.28f;
                }
                else
                {
                    float lowHpFactor = 1f - _hpFraction;
                    float pulse = 0.05f * Mathf.Sin(Time.time * 6.5f);
                    float breachBoost = _breachPulseTimerSec > 0f ? 0.10f : 0f;
                    _runtimeVignette.color.value = new Color(0.55f, 0.04f, 0.08f, 1f);
                    _runtimeVignette.intensity.value = Mathf.Clamp(0.36f + lowHpFactor * 0.20f + pulse + breachBoost, 0.30f, 0.62f);
                }
            }
        }
    }
}
