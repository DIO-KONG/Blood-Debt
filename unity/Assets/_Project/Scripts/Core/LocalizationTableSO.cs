using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloodDebt.Core
{
    public enum GameLanguage
    {
        ZhHans = 0,
        En = 1
    }

    public enum BarkSpeaker
    {
        None = 0,
        Mordecai = 1,
        Viego = 2,
        Mirror = 3
    }

    [Serializable]
    public struct LocalizationEntry
    {
        public string key;
        public BarkSpeaker speaker;
        [TextArea(1, 4)] public string zh;
        [TextArea(1, 4)] public string en;
    }

    /// <summary>
    /// Authoritative bilingual (ZH/EN) localization table storing all narrative Vol.1 Sec.7 keys,
    /// micro-barks, relic lore footnotes, and HUD/Menu/Altar UI copy.
    /// </summary>
    [CreateAssetMenu(fileName = "LocalizationTable", menuName = "Blood Debt/Configs/Localization Table")]
    public class LocalizationTableSO : ScriptableObject
    {
        public LocalizationEntry[] entries;

        private Dictionary<string, int> _lookup;

        private void OnEnable()
        {
            RebuildLookup();
        }

        public void RebuildLookup()
        {
            _lookup = new Dictionary<string, int>(entries != null ? entries.Length : 16, StringComparer.Ordinal);
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                string k = entries[i].key;
                if (!string.IsNullOrEmpty(k) && !_lookup.ContainsKey(k))
                {
                    _lookup.Add(k, i);
                }
            }
        }

        public bool TryGetEntry(string key, out LocalizationEntry entry)
        {
            if (string.IsNullOrEmpty(key) || entries == null)
            {
                entry = default;
                return false;
            }

            if (_lookup == null || _lookup.Count == 0)
            {
                RebuildLookup();
            }

            if (_lookup.TryGetValue(key, out int idx) && idx >= 0 && idx < entries.Length)
            {
                entry = entries[idx];
                return true;
            }

            entry = default;
            return false;
        }

        public string GetText(string key, GameLanguage lang)
        {
            if (!TryGetEntry(key, out LocalizationEntry entry))
            {
                return $"[MISSING:{key}]";
            }

            return lang == GameLanguage.En ? (entry.en ?? string.Empty) : (entry.zh ?? string.Empty);
        }

        public bool ValidateCompleteness(out string errorReport)
        {
            if (entries == null || entries.Length == 0)
            {
                errorReport = "LocalizationTableSO has no entries.";
                return false;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var issues = new System.Text.StringBuilder();
            for (int i = 0; i < entries.Length; i++)
            {
                string k = entries[i].key;
                if (string.IsNullOrWhiteSpace(k))
                {
                    issues.AppendLine($"Entry[{i}] has empty key.");
                    continue;
                }
                if (!seen.Add(k))
                {
                    issues.AppendLine($"Duplicate key '{k}'.");
                }
                if (string.IsNullOrWhiteSpace(entries[i].zh))
                {
                    issues.AppendLine($"Key '{k}' missing ZH text.");
                }
                if (string.IsNullOrWhiteSpace(entries[i].en))
                {
                    issues.AppendLine($"Key '{k}' missing EN text.");
                }
            }

            errorReport = issues.Length == 0 ? "OK" : issues.ToString();
            return issues.Length == 0;
        }
    }
}
