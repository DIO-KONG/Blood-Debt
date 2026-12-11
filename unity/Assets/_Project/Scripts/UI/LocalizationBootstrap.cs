using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.UI
{
    /// <summary>
    /// Early-execution bootstrap registering the serialized LocalizationTableSO onto LocalizationService.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class LocalizationBootstrap : MonoBehaviour
    {
        [SerializeField] private LocalizationTableSO localizationTable;

        private void Awake()
        {
            SettingsService.LoadIfNeeded();
            if (localizationTable != null)
            {
                LocalizationService.SetTable(localizationTable);
            }
            if (LocalizationService.CurrentLanguage != SettingsService.Language)
            {
                LocalizationService.SetLanguage(SettingsService.Language);
            }
        }

        public void Configure(LocalizationTableSO table)
        {
            localizationTable = table;
            if (table != null)
            {
                LocalizationService.SetTable(table);
            }
        }
    }
}
