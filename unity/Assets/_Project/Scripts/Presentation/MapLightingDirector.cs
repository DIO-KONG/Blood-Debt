using System;
using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Directs URP 2D dark-horror dynamic lighting, Mordecai lantern sway &amp; shatter shockwave,
    /// Theme 01 periodic pale lightning silhouettes, deduplicated chunk prop light flicker,
    /// ACES dark-gothic Post-Processing Volume (exposure/contrast/grain/split-toning/HP vignette/chromatic pulses),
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
        [SerializeField] private ParallaxController parallaxController;

        [Header("Theme 01 Lightning")]
        [SerializeField] private float lightningMinIntervalSec = 12f;
        [SerializeField] private float lightningMaxIntervalSec = 18f;

        private struct PropLightEntry
        {
            public Light2D Light;
            public float BaseIntensity;
            public float PhaseOffset;
            public bool IsCorridorFiller;
        }

        private readonly List<PropLightEntry> _chunkPropLights = new List<PropLightEntry>(16);

        private Bloom _bloom;
        private ColorAdjustments _colorAdj;
        private Vignette _vignette;
        private ChromaticAberration _chromatic;
        private FilmGrain _filmGrain;
        private SplitToning _splitToning;
        private LiftGammaGain _liftGammaGain;

        private ThemeId _activeTheme = ThemeId.T01_OuterWall;
        private PlayerForm _currentForm = PlayerForm.Mordecai;
        private RunPhase _runPhase = RunPhase.Playing;
        private float _hpFraction = 1f;
        private float _viegoLightBlend;

        private Color _mordecaiAmbientCol = new Color(0.58f, 0.65f, 0.80f, 1f);
        private float _mordecaiAmbientInt = 0.115f;
        private Color _viegoAmbientCol = new Color(0.62f, 0.22f, 0.30f, 1f);
        private float _viegoAmbientInt = 0.085f;

        private float _lanternBaseIntensity = 2.35f;
        private Vector3 _lanternRestLocalPos = new Vector3(0.32f, 1.05f, 0f);
        private float _chromaticTimerSec;
        private float _chromaticDurationSec = 0.08f;
        private float _chromaticPeakIntensity;
        private float _breachFlashTimerSec;
        private float _lightningPulseTimerSec;
        private float _nextLightningCountdownSec = 14f;
        private System.Random _lightningRng;
        private bool _flatComparisonMode;
        private Light2D _playerBloodAuraLight;

        public float CurrentChromaticAberration { get; private set; }
        public float CurrentVignetteIntensity { get; private set; }
        public float CurrentGlobalBloodScent { get; private set; }
        public bool IsLightningFlashing => _lightningPulseTimerSec > 0f;
        public bool IsFlatComparisonViewActive => _flatComparisonMode;
        public event Action OnLightningFlashed;

        private static readonly int GlobalBloodScentShaderId = Shader.PropertyToID("_GlobalBloodScent");

        private void Awake()
        {
            _lightningRng = new System.Random(202604);
            _nextLightningCountdownSec = NextLightningInterval();
            ResolveReferences();
            CacheVolumeOverrides();
        }

        private void Start()
        {
            if (_chunkPropLights.Count == 0)
            {
                CollectChunkPropLights();
            }
        }

        private void OnEnable()
        {
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
            GameEventBus.OnThemeLightingChanged += HandleThemeLightingChanged;
            GameEventBus.OnFormChanged += HandleFormChanged;
            GameEventBus.OnHealthChanged += HandleHealthChanged;
            GameEventBus.OnLanternShattered += HandleLanternShattered;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            GameEventBus.OnLightingComparisonModeChanged += HandleLightingComparisonModeChanged;
            CombatFeedbackBus.OnCombatHit += HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached += HandleDoorBreached;
            CombatFeedbackBus.OnFlintlockFired += HandleFlintlockFired;
            _flatComparisonMode = GameEventBus.IsLightingComparisonModeActive;
        }

        private void OnDisable()
        {
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
            GameEventBus.OnThemeLightingChanged -= HandleThemeLightingChanged;
            GameEventBus.OnFormChanged -= HandleFormChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnLanternShattered -= HandleLanternShattered;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            GameEventBus.OnLightingComparisonModeChanged -= HandleLightingComparisonModeChanged;
            CombatFeedbackBus.OnCombatHit -= HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached -= HandleDoorBreached;
            CombatFeedbackBus.OnFlintlockFired -= HandleFlintlockFired;
            if (parallaxController != null)
            {
                parallaxController.SetLightningFlashFactor(0f);
                parallaxController.SetViegoFormBlend(0f);
            }
            if (postProcessVolume != null)
            {
                postProcessVolume.weight = 1f;
            }
            Shader.SetGlobalFloat(GlobalBloodScentShaderId, 0f);
        }

        private void HandleLightingComparisonModeChanged(bool flatComparisonActive)
        {
            _flatComparisonMode = flatComparisonActive;
            ApplyFlatComparisonToggleState();
        }

        private void ApplyFlatComparisonToggleState()
        {
            if (postProcessVolume != null)
            {
                postProcessVolume.weight = _flatComparisonMode ? 0f : 1f;
            }

            if (playerLanternLight != null)
            {
                playerLanternLight.enabled = !_flatComparisonMode && _currentForm == PlayerForm.Mordecai;
            }
            if (_playerBloodAuraLight != null)
            {
                _playerBloodAuraLight.enabled = !_flatComparisonMode && _currentForm == PlayerForm.Viego;
            }

            for (int i = 0; i < _chunkPropLights.Count; i++)
            {
                if (_chunkPropLights[i].Light != null)
                {
                    _chunkPropLights[i].Light.enabled = !_flatComparisonMode;
                }
            }

            if (_flatComparisonMode)
            {
                if (globalLight2D != null)
                {
                    globalLight2D.intensity = 1.0f;
                    globalLight2D.color = Color.white;
                }
                CurrentGlobalBloodScent = 0f;
                Shader.SetGlobalFloat(GlobalBloodScentShaderId, 0f);
                if (parallaxController != null)
                {
                    parallaxController.SetLightningFlashFactor(0f);
                    parallaxController.SetViegoFormBlend(0f);
                }
            }
        }

        public void Configure(Light2D globalLight, Volume volume, DualFormHFSM playerHfsm, ParallaxController parallax = null)
        {
            globalLight2D = globalLight;
            postProcessVolume = volume;
            player = playerHfsm;
            if (parallax != null) parallaxController = parallax;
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
            if (parallaxController == null)
            {
                parallaxController = FindAnyObjectByType<ParallaxController>();
            }
            if (playerLanternLight == null && player != null)
            {
                Transform lanternTf = player.transform.Find("MordecaiVisual/LanternLight2D");
                if (lanternTf != null)
                {
                    playerLanternLight = lanternTf.GetComponent<Light2D>();
                }
            }
            if (_playerBloodAuraLight == null && player != null)
            {
                Transform auraTf = player.transform.Find("ViegoVisual/BloodAuraLight2D");
                if (auraTf != null)
                {
                    _playerBloodAuraLight = auraTf.GetComponent<Light2D>();
                }
            }
            if (playerLanternLight != null)
            {
                _lanternBaseIntensity = Mathf.Max(1.20f, playerLanternLight.intensity);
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
            profile.TryGet(out _filmGrain);
            profile.TryGet(out _splitToning);
            profile.TryGet(out _liftGammaGain);
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            _activeTheme = themeId;
            _lightningPulseTimerSec = 0f;
            if (parallaxController != null)
            {
                parallaxController.SetLightningFlashFactor(0f);
                parallaxController.SetViegoFormBlend(0f);
            }
            _lightningRng = new System.Random(unchecked(seed ^ ((stageIndex + 1) * 919)));
            _nextLightningCountdownSec = NextLightningInterval();
            CollectChunkPropLights();
            ApplyFlatComparisonToggleState();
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
            TriggerChromaticPulse(0.34f, 0.12f);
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
            TriggerChromaticPulse(0.32f, 0.14f);
            _breachFlashTimerSec = 0.22f;
        }

        private void HandleFlintlockFired(Vector2 muzzlePos, Vector2 dir)
        {
            TriggerChromaticPulse(0.16f, 0.07f);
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

        private bool HasNearbyChunkLight(Vector3 pos, float minDist)
        {
            for (int i = 0; i < _chunkPropLights.Count; i++)
            {
                Light2D existing = _chunkPropLights[i].Light;
                if (existing == null) continue;
                if (Vector2.Distance(existing.transform.position, pos) <= minDist)
                {
                    return true;
                }
            }
            return false;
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

            // Ensure unlit wall_lantern / brazier / phosphor_lantern / alchemy_stand props cast strong local pools without tight stacking
            SpriteRenderer[] propSrs = activeChunks.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < propSrs.Length; i++)
            {
                SpriteRenderer sr = propSrs[i];
                if (sr == null) continue;
                string n = sr.gameObject.name;
                bool isLantern = n.IndexOf("wall_lantern", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isBrazier = n.IndexOf("brazier", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isPhosphor = n.IndexOf("phosphor_lantern", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isAlchemy = n.IndexOf("alchemy_stand", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isLantern && !isBrazier && !isPhosphor && !isAlchemy) continue;
                if (sr.GetComponentInChildren<Light2D>(true) != null) continue;

                Vector3 localOff = isBrazier
                    ? new Vector3(0f, 0.72f, 0f)
                    : (isAlchemy ? new Vector3(0f, 0.80f, 0f) : new Vector3(0f, -0.30f, 0f));
                Vector3 worldPos = sr.transform.TransformPoint(localOff);
                if (HasNearbyChunkLight(worldPos, 1.8f)) continue;

                var lGo = new GameObject("AutoPropLight2D");
                lGo.transform.SetParent(sr.transform, false);
                lGo.transform.localPosition = localOff;
                var l2d = lGo.AddComponent<Light2D>();
                l2d.lightType = Light2D.LightType.Point;
                l2d.pointLightOuterRadius = isBrazier ? 6.8f : (isAlchemy ? 5.4f : 6.0f);
                l2d.pointLightInnerRadius = 1.05f;
                l2d.intensity = isBrazier ? 2.05f : (isAlchemy ? 1.65f : 1.85f);
                l2d.falloffIntensity = 0.42f;
                l2d.color = (isPhosphor || isAlchemy)
                    ? new Color(0.45f, 0.96f, 0.70f, 1f)
                    : (isBrazier ? new Color(1.0f, 0.62f, 0.28f, 1f) : new Color(1.0f, 0.76f, 0.40f, 1f));
                _chunkPropLights.Add(new PropLightEntry
                {
                    Light = l2d,
                    BaseIntensity = l2d.intensity,
                    PhaseOffset = (sr.transform.position.x * 1.13f) % 6.28f
                });
            }

            // Fill long unlit ground-corridor stretches (>8.2u dead zones) inside each active chunk
            ChunkDescriptor[] chunks = activeChunks.GetComponentsInChildren<ChunkDescriptor>(false);
            for (int c = 0; c < chunks.Length; c++)
            {
                ChunkDescriptor chunk = chunks[c];
                if (chunk == null || chunk.widthCells <= 0) continue;

                Transform lightsParent = chunk.transform.Find("_Lights");
                if (lightsParent == null) lightsParent = chunk.transform;

                float[] candidateXs = chunk.widthCells >= 26
                    ? new[] { 6.5f, chunk.widthCells * 0.5f, chunk.widthCells - 6.5f }
                    : new[] { 6.0f, chunk.widthCells - 6.0f };
                float localY = chunk.socketFloorY + 2.3f;

                Color corridorCol = chunk.themeId == ThemeId.T03_AlchemicalCrypt
                    ? new Color(0.46f, 0.94f, 0.70f, 1f)
                    : (chunk.themeId == ThemeId.T02_BloodFortress
                        ? new Color(1.0f, 0.60f, 0.30f, 1f)
                        : new Color(1.0f, 0.76f, 0.42f, 1f));

                for (int k = 0; k < candidateXs.Length; k++)
                {
                    Vector3 worldPos = chunk.transform.TransformPoint(new Vector3(candidateXs[k], localY, 0f));
                    if (HasNearbyChunkLight(worldPos, 11.5f)) continue;

                    var corrGo = new GameObject("AutoCorridorLight2D");
                    corrGo.transform.SetParent(lightsParent, false);
                    corrGo.transform.position = worldPos;
                    var corrLight = corrGo.AddComponent<Light2D>();
                    corrLight.lightType = Light2D.LightType.Point;
                    corrLight.pointLightOuterRadius = 6.2f;
                    corrLight.pointLightInnerRadius = 0.90f;
                    corrLight.intensity = 1.35f;
                    corrLight.falloffIntensity = 0.48f;
                    corrLight.color = corridorCol;

                    _chunkPropLights.Add(new PropLightEntry
                    {
                        Light = corrLight,
                        BaseIntensity = corrLight.intensity,
                        PhaseOffset = (worldPos.x * 0.61f) % 6.28f,
                        IsCorridorFiller = true
                    });
                }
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

            if (_flatComparisonMode)
            {
                ApplyFlatComparisonToggleState();
                return;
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
                float formScale = entry.IsCorridorFiller
                    ? (1f - _viegoLightBlend)
                    : Mathf.Lerp(1.0f, 0.32f, _viegoLightBlend);
                entry.Light.intensity = entry.BaseIntensity * wave * formScale;
            }
        }

        private void UpdateGlobalLightAndVolume()
        {
            _viegoLightBlend = Mathf.MoveTowards(
                _viegoLightBlend,
                _currentForm == PlayerForm.Viego ? 1f : 0f,
                Time.deltaTime * 6f);

            float baseInt = _currentForm == PlayerForm.Mordecai ? _mordecaiAmbientInt : _viegoAmbientInt;
            Color baseCol = _currentForm == PlayerForm.Mordecai ? _mordecaiAmbientCol : _viegoAmbientCol;

            float lightningFactor = 0f;
            if (_lightningPulseTimerSec > 0f)
            {
                float norm = _lightningPulseTimerSec / 0.24f;
                // Double-stroke silhouette lightning curve
                lightningFactor = (norm > 0.65f || (norm < 0.40f && norm > 0.08f)) ? 1f : 0.25f;
            }

            if (parallaxController != null)
            {
                parallaxController.SetLightningFlashFactor(lightningFactor);
                parallaxController.SetViegoFormBlend(_viegoLightBlend);
            }

            float brightnessOffset = SettingsService.BrightnessOffset;
            float oathAmbientMult = BloodOathCatalog.GetModifiers(RunLaunchConfig.OathTier).AmbientDarknessMultiplier;
            float ambientBrightnessMult = Mathf.Clamp(1f + brightnessOffset * 0.85f, 0.45f, 2.2f) * oathAmbientMult;

            if (globalLight2D != null)
            {
                float breachBoost = _breachFlashTimerSec > 0f ? 0.08f : 0f;
                globalLight2D.intensity = Mathf.Lerp(baseInt + breachBoost, 0.60f, lightningFactor) * ambientBrightnessMult;
                globalLight2D.color = Color.Lerp(baseCol, new Color(0.84f, 0.90f, 0.99f, 1f), lightningFactor);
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

            float lowHp = 1f - _hpFraction;

            if (_colorAdj != null)
            {
                _colorAdj.postExposure.overrideState = true;
                _colorAdj.contrast.overrideState = true;
                _colorAdj.saturation.overrideState = true;
                _colorAdj.colorFilter.overrideState = true;
                _colorAdj.postExposure.value = (_currentForm == PlayerForm.Viego ? -0.20f : 0.02f) + brightnessOffset * 0.75f;
                _colorAdj.contrast.value = _currentForm == PlayerForm.Viego ? 34f : 17f;
                _colorAdj.saturation.value = _currentForm == PlayerForm.Viego ? -20f : -25f;
                _colorAdj.colorFilter.value = _currentForm == PlayerForm.Viego
                    ? new Color(0.98f, 0.84f, 0.88f, 1f)
                    : new Color(0.94f, 0.96f, 1.0f, 1f);
            }

            if (_splitToning != null)
            {
                _splitToning.shadows.overrideState = true;
                _splitToning.highlights.overrideState = true;
                _splitToning.balance.overrideState = true;
                _splitToning.shadows.value = new Color(0.34f, 0.40f, 0.52f, 1f);
                _splitToning.highlights.value = _currentForm == PlayerForm.Viego
                    ? new Color(0.68f, 0.36f, 0.40f, 1f)
                    : new Color(0.62f, 0.50f, 0.44f, 1f);
                _splitToning.balance.value = -18f;
            }

            if (_bloom != null)
            {
                _bloom.threshold.overrideState = true;
                _bloom.intensity.overrideState = true;
                _bloom.scatter.overrideState = true;
                _bloom.threshold.value = _currentForm == PlayerForm.Viego ? 0.92f : 1.04f;
                _bloom.intensity.value = _currentForm == PlayerForm.Viego ? 0.38f : 0.25f;
                _bloom.scatter.value = 0.58f;
            }

            if (_filmGrain != null)
            {
                _filmGrain.type.overrideState = true;
                _filmGrain.intensity.overrideState = true;
                _filmGrain.response.overrideState = true;
                _filmGrain.type.value = FilmGrainLookup.Medium3;
                _filmGrain.intensity.value = _currentForm == PlayerForm.Viego
                    ? Mathf.Lerp(0.38f, 0.54f, lowHp)
                    : 0.30f;
                _filmGrain.response.value = 0.80f;
            }

            if (_liftGammaGain != null)
            {
                _liftGammaGain.lift.overrideState = true;
                _liftGammaGain.gamma.overrideState = true;
                _liftGammaGain.gain.overrideState = true;
                if (_currentForm == PlayerForm.Viego)
                {
                    _liftGammaGain.lift.value = new Vector4(0.96f, 0.97f, 1.02f, -0.012f);
                    _liftGammaGain.gamma.value = new Vector4(0.98f, 0.97f, 1.00f, -0.018f + brightnessOffset * 0.12f);
                    _liftGammaGain.gain.value = new Vector4(1.02f, 0.98f, 0.95f, 0.0f);
                }
                else
                {
                    _liftGammaGain.lift.value = new Vector4(0.97f, 0.98f, 1.02f, 0.004f);
                    _liftGammaGain.gamma.value = new Vector4(1.00f, 0.99f, 1.01f, 0.010f + brightnessOffset * 0.12f);
                    _liftGammaGain.gain.value = new Vector4(1.04f, 1.00f, 0.96f, 0.03f);
                }
            }

            if (_vignette != null)
            {
                _vignette.color.overrideState = true;
                _vignette.intensity.overrideState = true;
                _vignette.smoothness.overrideState = true;
                _vignette.smoothness.value = 0.44f;

                if (_currentForm == PlayerForm.Mordecai)
                {
                    _vignette.color.value = Color.Lerp(
                        new Color(0.02f, 0.01f, 0.03f, 1f),
                        new Color(0.24f, 0.01f, 0.03f, 1f),
                        lowHp);
                    CurrentVignetteIntensity = Mathf.Lerp(0.38f, 0.48f, lowHp);
                }
                else
                {
                    float breathSpeed = Mathf.Lerp(4.5f, 8.5f, lowHp);
                    float breath = 0.045f * Mathf.Sin(Time.time * breathSpeed);
                    float breach = _breachFlashTimerSec > 0f ? 0.09f : 0f;
                    _vignette.color.value = new Color(0.42f, 0.015f, 0.045f, 1f);
                    CurrentVignetteIntensity = Mathf.Clamp(0.50f + lowHp * 0.15f + breath + breach, 0.46f, 0.68f);
                }
                _vignette.intensity.value = CurrentVignetteIntensity;
            }

            float pulseChrom = (_chromaticTimerSec > 0f && _chromaticDurationSec > 0.001f)
                ? _chromaticPeakIntensity * (_chromaticTimerSec / _chromaticDurationSec)
                : 0f;
            float baseChrom = _currentForm == PlayerForm.Viego ? (0.075f + lowHp * 0.06f) : 0.035f;
            CurrentChromaticAberration = Mathf.Max(baseChrom, pulseChrom);
            if (_chromatic != null)
            {
                _chromatic.intensity.overrideState = true;
                _chromatic.intensity.value = CurrentChromaticAberration;
            }
        }
    }
}
