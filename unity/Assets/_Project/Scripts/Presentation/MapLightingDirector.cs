using System;
using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Directs URP 2D dynamic lighting, Mordecai lantern sway & shatter shockwave,
    /// Theme 01 periodic pale lightning silhouettes, chunk prop light flicker,
    /// Berserk Volume (Contrast/Bloom/HP-breathing Crimson Vignette/0.08s ChromaticAberration pulses),
    /// and the global _GlobalBloodScent rim-outline shader uniform.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public class MapLightingDirector : MonoBehaviour
    {
        [Header("Scene Lighting & Volume")]
        [SerializeField] private Light2D globalLight2D;
        [SerializeField] private Volume postProcessVolume;
        [SerializeField] private DualFormHFSM player;
        [SerializeField] private Light2D playerLanternLight;

        [Header("Theme 01 Lightning")]
        [SerializeField] private float lightningMinIntervalSec = 12f;
        [SerializeField] private float lightningMaxIntervalSec = 18f;

        private struct PropLightEntry
        {
            public Light2D Light;
            public float BaseIntensity;
            public float PhaseOffset;
        }

        private readonly List<PropLightEntry> _chunkPropLights = new List<PropLightEntry>(16);

        private Bloom _bloom;
        private ColorAdjustments _colorAdj;
        private Vignette _vignette;
        private ChromaticAberration _chromatic;

        private ThemeId _activeTheme = ThemeId.T01_OuterWall;
        private PlayerForm _currentForm = PlayerForm.Mordecai;
        private RunPhase _runPhase = RunPhase.Playing;
        private float _hpFraction = 1f;

        private Color _mordecaiAmbientCol = new Color(0.60f, 0.68f, 0.80f, 1f);
        private float _mordecaiAmbientInt = 0.24f;
        private Color _viegoAmbientCol = new Color(0.76f, 0.42f, 0.50f, 1f);
        private float _viegoAmbientInt = 0.35f;

        private float _lanternBaseIntensity = 1.15f;
        private Vector3 _lanternRestLocalPos = new Vector3(0.32f, 1.05f, 0f);
        private float _chromaticTimerSec;
        private float _chromaticDurationSec = 0.08f;
        private float _chromaticPeakIntensity;
        private float _breachFlashTimerSec;
        private float _lightningPulseTimerSec;
        private float _nextLightningCountdownSec = 14f;
        private System.Random _lightningRng;

        public float CurrentChromaticAberration { get; private set; }
        public float CurrentVignetteIntensity { get; private set; }
        public float CurrentGlobalBloodScent { get; private set; }
        public bool IsLightningFlashing => _lightningPulseTimerSec > 0f;
        public event Action OnLightningFlashed;

        private static readonly int GlobalBloodScentShaderId = Shader.PropertyToID("_GlobalBloodScent");

        private void Awake()
        {
            _lightningRng = new System.Random(202604);
            _nextLightningCountdownSec = NextLightningInterval();
            ResolveReferences();
            CacheVolumeOverrides();
        }

        private void OnEnable()
        {
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
            GameEventBus.OnThemeLightingChanged += HandleThemeLightingChanged;
            GameEventBus.OnFormChanged += HandleFormChanged;
            GameEventBus.OnHealthChanged += HandleHealthChanged;
            GameEventBus.OnLanternShattered += HandleLanternShattered;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            CombatFeedbackBus.OnCombatHit += HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached += HandleDoorBreached;
            CombatFeedbackBus.OnFlintlockFired += HandleFlintlockFired;
        }

        private void OnDisable()
        {
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
            GameEventBus.OnThemeLightingChanged -= HandleThemeLightingChanged;
            GameEventBus.OnFormChanged -= HandleFormChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnLanternShattered -= HandleLanternShattered;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            CombatFeedbackBus.OnCombatHit -= HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached -= HandleDoorBreached;
            CombatFeedbackBus.OnFlintlockFired -= HandleFlintlockFired;
            Shader.SetGlobalFloat(GlobalBloodScentShaderId, 0f);
        }

        public void Configure(Light2D globalLight, Volume volume, DualFormHFSM playerHfsm)
        {
            globalLight2D = globalLight;
            postProcessVolume = volume;
            player = playerHfsm;
            ResolveReferences();
            CacheVolumeOverrides();
        }

        public void TriggerLightningFlashNow()
        {
            _lightningPulseTimerSec = 0.24f;
            _nextLightningCountdownSec = NextLightningInterval();
            OnLightningFlashed?.Invoke();
        }

        private void ResolveReferences()
        {
            if (globalLight2D == null)
            {
                var lightGo = GameObject.Find("GlobalLight2D");
                if (lightGo != null) globalLight2D = lightGo.GetComponent<Light2D>();
            }
            if (postProcessVolume == null)
            {
                postProcessVolume = FindAnyObjectByType<Volume>();
            }
            if (player == null)
            {
                player = FindAnyObjectByType<DualFormHFSM>();
            }
            if (playerLanternLight == null && player != null)
            {
                Transform lanternTf = player.transform.Find("MordecaiVisual/LanternLight2D");
                if (lanternTf != null)
                {
                    playerLanternLight = lanternTf.GetComponent<Light2D>();
                }
            }
            if (playerLanternLight != null)
            {
                _lanternBaseIntensity = Mathf.Max(0.5f, playerLanternLight.intensity);
                _lanternRestLocalPos = playerLanternLight.transform.localPosition;
            }
        }

        private void CacheVolumeOverrides()
        {
            if (postProcessVolume == null || !Application.isPlaying) return;
            VolumeProfile profile = postProcessVolume.profile;
            if (profile == null) return;
            profile.TryGet(out _bloom);
            profile.TryGet(out _colorAdj);
            profile.TryGet(out _vignette);
            profile.TryGet(out _chromatic);
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            _activeTheme = themeId;
            _lightningPulseTimerSec = 0f;
            _lightningRng = new System.Random(unchecked(seed ^ ((stageIndex + 1) * 919)));
            _nextLightningCountdownSec = NextLightningInterval();
            CollectChunkPropLights();
        }

        private void HandleThemeLightingChanged(
            Color mordCol,
            float mordInt,
            Color viegoCol,
            float viegoInt,
            Color camBg,
            PlayerForm activeForm)
        {
            _mordecaiAmbientCol = mordCol;
            _mordecaiAmbientInt = mordInt;
            _viegoAmbientCol = viegoCol;
            _viegoAmbientInt = viegoInt;
            _currentForm = activeForm;
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = camBg;
            }
        }

        private void HandleFormChanged(PlayerForm form)
        {
            _currentForm = form;
        }

        private void HandleHealthChanged(float current, float max, bool drainFrozen)
        {
            _hpFraction = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            _runPhase = phase;
        }

        private void HandleLanternShattered(int stacks, bool isForcedLastStand)
        {
            TriggerChromaticPulse(0.32f, 0.11f);
            _breachFlashTimerSec = 0.16f;
        }

        private void HandleCombatHit(HitContext ctx)
        {
            if (ctx.Outcome == DamageOutcome.Hit || ctx.Outcome == DamageOutcome.Killed)
            {
                float peak = ctx.Outcome == DamageOutcome.Killed || ctx.IsElite ? 0.28f : 0.20f;
                TriggerChromaticPulse(peak, 0.08f);
            }
        }

        private void HandleDoorBreached(DoorBreachContext ctx)
        {
            TriggerChromaticPulse(0.30f, 0.14f);
            _breachFlashTimerSec = 0.22f;
        }

        private void HandleFlintlockFired(Vector2 muzzlePos, Vector2 dir)
        {
            TriggerChromaticPulse(0.14f, 0.06f);
        }

        private void TriggerChromaticPulse(float peak, float durationSec)
        {
            if (peak >= _chromaticPeakIntensity || _chromaticTimerSec <= 0.01f)
            {
                _chromaticPeakIntensity = peak;
                _chromaticDurationSec = Mathf.Max(0.04f, durationSec);
                _chromaticTimerSec = _chromaticDurationSec;
            }
        }

        private void CollectChunkPropLights()
        {
            _chunkPropLights.Clear();
            GameObject activeChunks = GameObject.Find("_WorldRoot/ActiveChunks");
            if (activeChunks == null) return;

            Light2D[] existing = activeChunks.GetComponentsInChildren<Light2D>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null) continue;
                _chunkPropLights.Add(new PropLightEntry
                {
                    Light = existing[i],
                    BaseIntensity = existing[i].intensity,
                    PhaseOffset = (existing[i].transform.position.x * 0.73f) % 6.28f
                });
            }

            // Ensure wall_lantern / brazier / phosphor_lantern props cast atmospheric point pools if none came from JSON
            SpriteRenderer[] propSrs = activeChunks.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < propSrs.Length; i++)
            {
                SpriteRenderer sr = propSrs[i];
                if (sr == null) continue;
                string n = sr.gameObject.name;
                bool isLantern = n.IndexOf("wall_lantern", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isBrazier = n.IndexOf("brazier", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isPhosphor = n.IndexOf("phosphor_lantern", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isLantern && !isBrazier && !isPhosphor) continue;
                if (sr.GetComponentInChildren<Light2D>(true) != null) continue;

                var lGo = new GameObject("AutoPropLight2D");
                lGo.transform.SetParent(sr.transform, false);
                lGo.transform.localPosition = new Vector3(0f, isBrazier ? 0.65f : -0.35f, 0f);
                var l2d = lGo.AddComponent<Light2D>();
                l2d.lightType = Light2D.LightType.Point;
                l2d.pointLightOuterRadius = isBrazier ? 4.2f : 3.4f;
                l2d.pointLightInnerRadius = 0.45f;
                l2d.intensity = isBrazier ? 0.88f : 0.72f;
                l2d.color = isPhosphor
                    ? new Color(0.45f, 0.96f, 0.68f, 1f)
                    : (isBrazier ? new Color(1.0f, 0.56f, 0.24f, 1f) : new Color(1.0f, 0.72f, 0.36f, 1f));
                _chunkPropLights.Add(new PropLightEntry
                {
                    Light = l2d,
                    BaseIntensity = l2d.intensity,
                    PhaseOffset = (sr.transform.position.x * 1.13f) % 6.28f
                });
            }
        }

        private float NextLightningInterval()
        {
            if (_lightningRng == null) return 14f;
            float t = (float)_lightningRng.NextDouble();
            return Mathf.Lerp(lightningMinIntervalSec, lightningMaxIntervalSec, t);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_chromaticTimerSec > 0f)
            {
                _chromaticTimerSec = Mathf.Max(0f, _chromaticTimerSec - dt);
            }
            if (_breachFlashTimerSec > 0f)
            {
                _breachFlashTimerSec = Mathf.Max(0f, _breachFlashTimerSec - dt);
            }

            // Theme 01 periodic pale lightning (12-18s)
            if (_activeTheme == ThemeId.T01_OuterWall && _runPhase == RunPhase.Playing)
            {
                if (_lightningPulseTimerSec > 0f)
                {
                    _lightningPulseTimerSec = Mathf.Max(0f, _lightningPulseTimerSec - dt);
                }
                else
                {
                    _nextLightningCountdownSec -= dt;
                    if (_nextLightningCountdownSec <= 0f)
                    {
                        TriggerLightningFlashNow();
                    }
                }
            }
            else
            {
                _lightningPulseTimerSec = 0f;
            }

            UpdateLanternSwayAndFlicker();
            UpdatePropLights();
            UpdateGlobalLightAndVolume();
        }

        private void UpdateLanternSwayAndFlicker()
        {
            if (playerLanternLight == null) return;
            if (_currentForm != PlayerForm.Mordecai || _runPhase != RunPhase.Playing) return;

            float speedX = 0f;
            if (player != null && player.TryGetComponent(out Rigidbody2D rb))
            {
                speedX = rb.linearVelocity.x;
            }

            float time = Time.time;
            float swayX = Mathf.Sin(time * 4.2f) * 0.035f - Mathf.Clamp(speedX * 0.012f, -0.09f, 0.09f);
            float swayY = Mathf.Cos(time * 6.1f) * 0.025f;
            playerLanternLight.transform.localPosition = _lanternRestLocalPos + new Vector3(swayX, swayY, 0f);
            float flicker = 0.93f + 0.07f * Mathf.Sin(time * 7.3f) + 0.03f * Mathf.Sin(time * 17.1f);
            playerLanternLight.intensity = _lanternBaseIntensity * flicker;
        }

        private void UpdatePropLights()
        {
            float t = Time.time;
            for (int i = 0; i < _chunkPropLights.Count; i++)
            {
                PropLightEntry entry = _chunkPropLights[i];
                if (entry.Light == null) continue;
                float wave = 0.90f + 0.10f * Mathf.Sin(t * 6.5f + entry.PhaseOffset) + 0.04f * Mathf.Sin(t * 15.0f + entry.PhaseOffset);
                entry.Light.intensity = entry.BaseIntensity * wave;
            }
        }

        private void UpdateGlobalLightAndVolume()
        {
            float baseInt = _currentForm == PlayerForm.Mordecai ? _mordecaiAmbientInt : _viegoAmbientInt;
            Color baseCol = _currentForm == PlayerForm.Mordecai ? _mordecaiAmbientCol : _viegoAmbientCol;

            if (globalLight2D != null)
            {
                float lightningFactor = 0f;
                if (_lightningPulseTimerSec > 0f)
                {
                    float norm = _lightningPulseTimerSec / 0.24f;
                    // Double-stroke silhouette lightning curve
                    lightningFactor = (norm > 0.65f || (norm < 0.40f && norm > 0.08f)) ? 1f : 0.25f;
                }

                float breachBoost = _breachFlashTimerSec > 0f ? 0.18f : 0f;
                globalLight2D.intensity = Mathf.Lerp(baseInt + breachBoost, 1.15f, lightningFactor);
                globalLight2D.color = Color.Lerp(baseCol, new Color(0.86f, 0.93f, 1.0f, 1f), lightningFactor);
            }

            float targetScent = _currentForm == PlayerForm.Viego
                ? (0.85f + 0.15f * Mathf.Sin(Time.time * 5.5f))
                : 0f;
            CurrentGlobalBloodScent = Mathf.MoveTowards(CurrentGlobalBloodScent, targetScent, Time.deltaTime * 6f);
            Shader.SetGlobalFloat(GlobalBloodScentShaderId, CurrentGlobalBloodScent);

            if (_bloom == null && postProcessVolume != null && Application.isPlaying)
            {
                CacheVolumeOverrides();
            }

            if (_colorAdj != null)
            {
                _colorAdj.contrast.overrideState = true;
                _colorAdj.saturation.overrideState = true;
                _colorAdj.contrast.value = _currentForm == PlayerForm.Viego ? 20f : 6f;
                _colorAdj.saturation.value = _currentForm == PlayerForm.Viego ? -14f : -6f;
            }

            if (_bloom != null)
            {
                _bloom.threshold.overrideState = true;
                _bloom.intensity.overrideState = true;
                _bloom.threshold.value = _currentForm == PlayerForm.Viego ? 0.84f : 0.95f;
                _bloom.intensity.value = _currentForm == PlayerForm.Viego ? 0.68f : 0.40f;
            }

            if (_vignette != null)
            {
                _vignette.color.overrideState = true;
                _vignette.intensity.overrideState = true;
                _vignette.smoothness.overrideState = true;
                _vignette.smoothness.value = 0.35f;

                if (_currentForm == PlayerForm.Mordecai)
                {
                    _vignette.color.value = Color.black;
                    CurrentVignetteIntensity = 0.28f;
                }
                else
                {
                    float lowHp = 1f - _hpFraction;
                    float breathSpeed = Mathf.Lerp(4.5f, 8.5f, lowHp);
                    float breath = 0.045f * Mathf.Sin(Time.time * breathSpeed);
                    float breach = _breachFlashTimerSec > 0f ? 0.09f : 0f;
                    _vignette.color.value = new Color(0.58f, 0.03f, 0.08f, 1f);
                    CurrentVignetteIntensity = Mathf.Clamp(0.38f + lowHp * 0.18f + breath + breach, 0.36f, 0.60f);
                }
                _vignette.intensity.value = CurrentVignetteIntensity;
            }

            float chromVal = (_chromaticTimerSec > 0f && _chromaticDurationSec > 0.001f)
                ? _chromaticPeakIntensity * (_chromaticTimerSec / _chromaticDurationSec)
                : 0f;
            CurrentChromaticAberration = chromVal;
            if (_chromatic != null)
            {
                _chromatic.intensity.overrideState = true;
                _chromatic.intensity.value = chromVal;
            }
        }
    }
}
