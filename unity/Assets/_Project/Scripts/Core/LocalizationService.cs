using System;
using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Static runtime localization hub delivering bilingual ZH/EN lookup and live switch notifications.
    /// </summary>
    public static class LocalizationService
    {
        public const string DefaultAssetPath = "Assets/_Project/Configs/Localization/LocalizationTable.asset";

        public static GameLanguage CurrentLanguage { get; private set; } = GameLanguage.ZhHans;
        public static LocalizationTableSO ActiveTable { get; private set; }

        public static event Action<GameLanguage> OnLanguageChanged;

        public static void SetTable(LocalizationTableSO table)
        {
            if (table == null) return;
            ActiveTable = table;
            ActiveTable.RebuildLookup();
        }

        public static void SetLanguage(GameLanguage language)
        {
            if (CurrentLanguage == language)
            {
                OnLanguageChanged?.Invoke(CurrentLanguage);
                return;
            }
            CurrentLanguage = language;
            OnLanguageChanged?.Invoke(CurrentLanguage);
        }

        public static void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == GameLanguage.ZhHans ? GameLanguage.En : GameLanguage.ZhHans);
        }

        public static string Get(string key)
        {
            EnsureTableLoaded();
            if (ActiveTable == null)
            {
                return $"[{key}]";
            }
            return ActiveTable.GetText(key, CurrentLanguage);
        }

        public static string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            if (args == null || args.Length == 0)
            {
                return pattern;
            }
            try
            {
                return string.Format(pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        public static bool TryGetEntry(string key, out LocalizationEntry entry)
        {
            EnsureTableLoaded();
            if (ActiveTable == null)
            {
                entry = default;
                return false;
            }
            return ActiveTable.TryGetEntry(key, out entry);
        }

        public static void ClearListeners()
        {
            OnLanguageChanged = null;
        }

        private static void EnsureTableLoaded()
        {
            if (ActiveTable != null) return;

#if UNITY_EDITOR
            ActiveTable = UnityEditor.AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(DefaultAssetPath);
            if (ActiveTable != null)
            {
                ActiveTable.RebuildLookup();
            }
#endif
        }
    }
}
