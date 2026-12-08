using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Controls theme-exclusive foreground weather particles (T01 diagonal pixel rain,
    /// T02 rising furnace embers/ash, T03 low-altitude alchemical green mist) synchronized
    /// to LocalTimeScaleService.WorldTimeScale during door-breach slow-mo.
    /// </summary>
    public class ThemeWeatherDirector : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private ParticleSystem rainSystem;
        [SerializeField] private ParticleSystem emberSystem;
        [SerializeField] private ParticleSystem mistSystem;

        public ThemeId ActiveWeatherTheme { get; private set; } = ThemeId.T01_OuterWall;

        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            ApplyWeatherTheme(ActiveWeatherTheme);
        }

        public void Configure(Camera cam, ParticleSystem rain, ParticleSystem embers, ParticleSystem mist)
        {
            targetCamera = cam;
            rainSystem = rain;
            emberSystem = embers;
            mistSystem = mist;
            ApplyWeatherTheme(ActiveWeatherTheme);
        }

        private void OnEnable()
        {
            GameEventBus.OnThemeStageStarted += HandleThemeStageStarted;
        }

        private void OnDisable()
        {
            GameEventBus.OnThemeStageStarted -= HandleThemeStageStarted;
        }

        private void HandleThemeStageStarted(ThemeId themeId, int stageIndex, int totalStages, int seed)
        {
            ApplyWeatherTheme(themeId);
        }

        public void ApplyWeatherTheme(ThemeId themeId)
        {
            ActiveWeatherTheme = themeId;
            SetSystemActive(rainSystem, themeId == ThemeId.T01_OuterWall);
            SetSystemActive(emberSystem, themeId == ThemeId.T02_BloodFortress);
            SetSystemActive(mistSystem, themeId == ThemeId.T03_AlchemicalCrypt);
        }

        public ParticleSystem GetActiveParticleSystem()
        {
            if (ActiveWeatherTheme == ThemeId.T01_OuterWall) return rainSystem;
            if (ActiveWeatherTheme == ThemeId.T02_BloodFortress) return emberSystem;
            return mistSystem;
        }

        private static void SetSystemActive(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            ps.gameObject.SetActive(active);
            if (active)
            {
                if (!ps.isPlaying) ps.Play();
            }
            else
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null)
            {
                Vector3 cPos = targetCamera.transform.position;
                float yOffset = ActiveWeatherTheme == ThemeId.T01_OuterWall ? 5.2f : -2.6f;
                transform.position = new Vector3(cPos.x, cPos.y + yOffset, 0f);
            }

            float worldScale = LocalTimeScaleService.WorldTimeScale;
            ApplySimSpeed(rainSystem, worldScale);
            ApplySimSpeed(emberSystem, worldScale);
            ApplySimSpeed(mistSystem, worldScale);
        }

        private static void ApplySimSpeed(ParticleSystem ps, float worldScale)
        {
            if (ps == null || !ps.gameObject.activeSelf) return;
            var main = ps.main;
            main.simulationSpeed = worldScale;
        }
    }
}
