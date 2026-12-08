using System;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    [Serializable]
    public struct EnemySpawnCatalogEntry
    {
        public string entityId;
        public GameObject prefab;
        public EnemyConfigSO configOverride;
    }

    /// <summary>
    /// Maps JSON spawn entity IDs to enemy prefabs and optional ScriptableObject overrides.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemySpawnCatalog", menuName = "Blood Debt/Configs/Enemy Spawn Catalog")]
    public class EnemySpawnCatalogSO : ScriptableObject
    {
        public EnemySpawnCatalogEntry[] entries;

        public bool TryResolve(string entityId, out GameObject prefab, out EnemyConfigSO configOverride)
        {
            if (entries != null && !string.IsNullOrEmpty(entityId))
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    if (string.Equals(entries[i].entityId, entityId, StringComparison.Ordinal))
                    {
                        prefab = entries[i].prefab;
                        configOverride = entries[i].configOverride;
                        return prefab != null;
                    }
                }
            }

            prefab = null;
            configOverride = null;
            return false;
        }
    }
}
