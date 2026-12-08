using System;
using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    [Serializable]
    public class ChunkSpawnPoint
    {
        public string spawnType;
        public string entityId;
        public string tier;
        public Vector2Int gridPosition;
        public float lightRadius;
        public float lightIntensity;
        public string lightColorHex;
    }

    /// <summary>
    /// Baked metadata attached to every modular roguelike chunk prefab root.
    /// </summary>
    public class ChunkDescriptor : MonoBehaviour
    {
        public string chunkId;
        public ThemeId themeId;
        public ChunkSlotType slotType;
        public int variant = 1;
        public int widthCells;
        public int heightCells;
        public int socketFloorY = 4;
        public int socketOpenHeight = 5;
        public bool isOutdoor;
        public List<ChunkSpawnPoint> spawns = new List<ChunkSpawnPoint>();

        public Vector3 EntrySocketLocal => new Vector3(0f, socketFloorY, 0f);
        public Vector3 ExitSocketLocal => new Vector3(widthCells, socketFloorY, 0f);
    }
}
