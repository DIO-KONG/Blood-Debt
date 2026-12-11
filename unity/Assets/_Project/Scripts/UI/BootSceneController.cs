using BloodDebt.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloodDebt.UI
{
    /// <summary>
    /// Boot scene initializer: locks fixed timestep & timescale, resets buses, and loads MainMenu.
    /// </summary>
    public class BootSceneController : MonoBehaviour
    {
        [SerializeField] private bool autoLoadMainMenu = true;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private void Awake()
        {
            SettingsService.LoadIfNeeded();
            SettingsService.ApplyDisplaySettings();
            Time.fixedDeltaTime = 1f / 60f;
            Time.timeScale = 1.0f;
            LocalTimeScaleService.Reset();
            GameEventBus.ClearAll();
            CombatFeedbackBus.ClearAll();
        }

        private void Start()
        {
            if (autoLoadMainMenu)
            {
                SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
            }
        }
    }
}
