using System;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    [Serializable]
    public struct ChunkSlotPool
    {
        public ChunkSlotType slotType;
        public GameObject[] variantPrefabs;
    }

    [Serializable]
    public struct ThemeEnemyHpEntry
    {
        public string entityId;
        public float maxHp;
    }

    /// <summary>
    /// Data-driven per-theme stage configuration: 7 slot variant pools, parallax layers,
    /// ambient lighting palettes, and GDD Vol.2 Theme 1/2/3 enemy HP scaling table.
    /// </summary>
    [CreateAssetMenu(fileName = "ThemeConfig", menuName = "Blood Debt/Configs/Theme Config")]
    public class ThemeConfigSO : ScriptableObject
    {
        public ThemeId themeId = ThemeId.T01_OuterWall;
        public string displayNameZh = "第一幕 · 雨夜外城";
        public string displayNameEn = "Act I · Rain-Swept Outer Wall";

        [Header("Parallax & Lighting")]
        public Sprite parallaxFarSprite;
        public Sprite parallaxMidSprite;
        public Color cameraBackgroundColor = new Color(12f / 255f, 16f / 255f, 24f / 255f, 1f);
        public Color mordecaiAmbientColor = new Color(0.60f, 0.68f, 0.80f, 1f);
        public float mordecaiAmbientIntensity = 0.24f;
        public Color viegoAmbientColor = new Color(0.76f, 0.42f, 0.50f, 1f);
        public float viegoAmbientIntensity = 0.35f;

        [Header("7-Slot Chunk Variant Pools")]
        public ChunkSlotPool[] slotPools;

        [Header("Per-Theme Enemy Max HP Table (GDD Vol.2 §5)")]
        public ThemeEnemyHpEntry[] enemyHpTable;

        public bool TryGetEnemyMaxHp(string entityId, out float maxHp)
        {
            if (enemyHpTable != null && !string.IsNullOrEmpty(entityId))
            {
                for (int i = 0; i < enemyHpTable.Length; i++)
                {
                    if (string.Equals(enemyHpTable[i].entityId, entityId, StringComparison.Ordinal))
                    {
                        maxHp = enemyHpTable[i].maxHp;
                        return true;
                    }
                }
            }

            maxHp = 0f;
            return false;
        }
    }
}
