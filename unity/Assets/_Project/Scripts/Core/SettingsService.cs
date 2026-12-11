using System;
using System.IO;
using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Atomic JSON persistence and runtime settings hub for audio, display,
    /// brightness calibration, screen shake, language, and tutorial completion.
    /// </summary>
    public static class SettingsService
    {
        [Serializable]
        public sealed class GameSettingsData
        {
            public int schemaVersion = 1;
            public float masterVolume = 1f;
            public float bgmVolume = 1f;
            public float sfxVolume = 1f;
            public float brightnessOffset = 0f;
            public bool screenShakeEnabled = true;
            public bool fullScreen = false;
            public int resolutionIndex = 0; // 0: 1280x720, 1: 1600x900, 2: 1920x1080
            public int language = 0; // 0: ZhHans, 1: En
            public bool tutorialCompleted = false;
        }

        private const string DefaultFileName = "blood_debt_settings.json";
        private static readonly int[] ResolutionWidths = { 1280, 1600, 1920 };
        private static readonly int[] ResolutionHeights = { 720, 900, 1080 };

        private static GameSettingsData _data = new GameSettingsData();
        private static bool _loaded;
        private static bool _diskPersistenceEnabled = true;
        private static string _overrideFilePath;
        private static bool _subscribedToLocalization;

        public static event Action OnSettingsChanged;

        public static float MasterVolume { get { LoadIfNeeded(); return _data.masterVolume; } }
        public static float BgmVolume { get { LoadIfNeeded(); return _data.bgmVolume; } }
        public static float SfxVolume { get { LoadIfNeeded(); return _data.sfxVolume; } }
        public static float BrightnessOffset { get { LoadIfNeeded(); return _data.brightnessOffset; } }
        public static bool ScreenShakeEnabled { get { LoadIfNeeded(); return _data.screenShakeEnabled; } }
        public static bool FullScreen { get { LoadIfNeeded(); return _data.fullScreen; } }
        public static int ResolutionIndex { get { LoadIfNeeded(); return _data.resolutionIndex; } }
        public static GameLanguage Language { get { LoadIfNeeded(); return (GameLanguage)_data.language; } }
        public static bool TutorialCompleted { get { LoadIfNeeded(); return _data.tutorialCompleted; } }
        public static int ResolutionCount => ResolutionWidths.Length;

        public static string ActiveFilePath =>
            !string.IsNullOrEmpty(_overrideFilePath)
                ? _overrideFilePath
                : Path.Combine(Application.persistentDataPath, DefaultFileName);

        public static void SetDiskPersistenceEnabledForTests(bool enabled)
        {
            _diskPersistenceEnabled = enabled;
        }

        public static void OverrideFilePathForTests(string path)
        {
            _overrideFilePath = path;
            _loaded = false;
        }

        public static void LoadIfNeeded()
        {
            if (_loaded) return;
            _loaded = true;
            _data = new GameSettingsData();
            EnsureLocalizationSyncHook();

            if (!_diskPersistenceEnabled)
            {
                return;
            }

            try
            {
                string path = ActiveFilePath;
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        GameSettingsData parsed = JsonUtility.FromJson<GameSettingsData>(json);
                        if (parsed != null)
                        {
                            _data = parsed;
                            SanitizeInPlace(_data);
                        }
                    }
                }
            }
            catch (Exception)
            {
                _data = new GameSettingsData();
            }
        }

        public static void Save()
        {
            LoadIfNeeded();
            if (!_diskPersistenceEnabled) return;

            try
            {
                string path = ActiveFilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tmpPath = path + ".tmp";
                string json = JsonUtility.ToJson(_data, true);
                File.WriteAllText(tmpPath, json);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tmpPath, path);
            }
            catch (Exception)
            {
                // Ignore IO failures gracefully so runtime gameplay never breaks
            }
        }

        public static void ResetToDefaults(bool applyDisplay = true)
        {
            LoadIfNeeded();
            bool prevTut = _data.tutorialCompleted;
            _data = new GameSettingsData { tutorialCompleted = prevTut };
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            if (applyDisplay)
            {
                ApplyDisplaySettings();
            }
            Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetMasterVolume(float value, bool save = false)
        {
            LoadIfNeeded();
            _data.masterVolume = Mathf.Clamp01(value);
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetBgmVolume(float value, bool save = false)
        {
            LoadIfNeeded();
            _data.bgmVolume = Mathf.Clamp01(value);
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetSfxVolume(float value, bool save = false)
        {
            LoadIfNeeded();
            _data.sfxVolume = Mathf.Clamp01(value);
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetBrightnessOffset(float offset, bool save = false)
        {
            LoadIfNeeded();
            _data.brightnessOffset = Mathf.Clamp(offset, -0.5f, 1.0f);
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetScreenShakeEnabled(bool enabled, bool save = true)
        {
            LoadIfNeeded();
            _data.screenShakeEnabled = enabled;
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetFullScreen(bool fullScreen, bool applyNow = true, bool save = true)
        {
            LoadIfNeeded();
            _data.fullScreen = fullScreen;
            if (applyNow) ApplyDisplaySettings();
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetResolutionIndex(int index, bool applyNow = true, bool save = true)
        {
            LoadIfNeeded();
            _data.resolutionIndex = Mathf.Clamp(index, 0, ResolutionWidths.Length - 1);
            if (applyNow) ApplyDisplaySettings();
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void CycleDisplayMode(bool save = true)
        {
            LoadIfNeeded();
            if (!_data.fullScreen && _data.resolutionIndex < ResolutionWidths.Length - 1)
            {
                _data.resolutionIndex++;
            }
            else if (!_data.fullScreen)
            {
                _data.fullScreen = true;
            }
            else
            {
                _data.fullScreen = false;
                _data.resolutionIndex = 0;
            }

            ApplyDisplaySettings();
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetLanguage(GameLanguage lang, bool save = true)
        {
            LoadIfNeeded();
            _data.language = (int)lang;
            if (LocalizationService.CurrentLanguage != lang)
            {
                LocalizationService.SetLanguage(lang);
            }
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void MarkTutorialCompleted(bool completed = true, bool save = true)
        {
            LoadIfNeeded();
            if (_data.tutorialCompleted == completed) return;
            _data.tutorialCompleted = completed;
            if (save) Save();
            OnSettingsChanged?.Invoke();
        }

        public static void GetResolution(int index, out int width, out int height)
        {
            int clamped = Mathf.Clamp(index, 0, ResolutionWidths.Length - 1);
            width = ResolutionWidths[clamped];
            height = ResolutionHeights[clamped];
        }

        public static void ApplyDisplaySettings()
        {
            LoadIfNeeded();
            if (Application.isBatchMode || Application.isEditor)
            {
                return;
            }

            GetResolution(_data.resolutionIndex, out int w, out int h);
            FullScreenMode mode = _data.fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.SetResolution(w, h, mode);
        }

        private static void EnsureLocalizationSyncHook()
        {
            if (_subscribedToLocalization) return;
            _subscribedToLocalization = true;
            LocalizationService.OnLanguageChanged += HandleLocalizationChanged;
        }

        private static void HandleLocalizationChanged(GameLanguage lang)
        {
            if (!_loaded) return;
            int code = (int)lang;
            if (_data.language != code)
            {
                _data.language = code;
                Save();
            }
        }

        private static void SanitizeInPlace(GameSettingsData d)
        {
            d.schemaVersion = Mathf.Max(1, d.schemaVersion);
            d.masterVolume = Mathf.Clamp01(d.masterVolume);
            d.bgmVolume = Mathf.Clamp01(d.bgmVolume);
            d.sfxVolume = Mathf.Clamp01(d.sfxVolume);
            d.brightnessOffset = Mathf.Clamp(d.brightnessOffset, -0.5f, 1.0f);
            d.resolutionIndex = Mathf.Clamp(d.resolutionIndex, 0, ResolutionWidths.Length - 1);
            d.language = d.language == (int)GameLanguage.En ? (int)GameLanguage.En : (int)GameLanguage.ZhHans;
        }
    }
}
