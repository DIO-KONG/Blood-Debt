using System;
using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BloodDebt.Level
{
    /// <summary>
    /// Stitches all 7 Theme 01 Chunk Prefabs end-to-end via EntrySocketLocal / ExitSocketLocal
    /// and spawns P0 enemies, chest tiers, and spike hazard zones.
    /// </summary>
    public class ChunkStitcher : MonoBehaviour
    {
        [SerializeField] private GameObject[] theme01ChunkPrefabs;
        [SerializeField] private EnemySpawnCatalogSO enemySpawnCatalog;
        [SerializeField] private Transform chunksParent;
        [SerializeField] private Transform enemiesParent;

        private readonly List<GameObject> _activeChunks = new List<GameObject>();
        private readonly List<GameObject> _spawnedEnemies = new List<GameObject>();

        public Vector3 PlayerSpawnPosition { get; private set; } = new Vector3(4.5f, 4.0f, 0f);
        public float StageMinX { get; private set; }
        public float StageMaxX { get; private set; } = 196f;
        public IReadOnlyList<GameObject> ActiveChunks => _activeChunks;
        public IReadOnlyList<GameObject> SpawnedEnemies => _spawnedEnemies;

        public void Configure(GameObject[] prefabs, EnemySpawnCatalogSO catalog, Transform chunksRoot, Transform actorsRoot)
        {
            theme01ChunkPrefabs = prefabs;
            enemySpawnCatalog = catalog;
            chunksParent = chunksRoot;
            enemiesParent = actorsRoot;
        }

        public void BuildStage()
        {
            ClearStage();

            if (chunksParent == null)
            {
                var activeGo = GameObject.Find("_WorldRoot/ActiveChunks");
                chunksParent = activeGo != null ? activeGo.transform : transform;
            }
            if (enemiesParent == null)
            {
                var actorsGo = GameObject.Find("_Actors");
                enemiesParent = actorsGo != null ? actorsGo.transform : transform;
            }

            if (theme01ChunkPrefabs == null || theme01ChunkPrefabs.Length == 0)
            {
                Debug.LogWarning("[ChunkStitcher] No Theme 01 chunk prefabs assigned.");
                return;
            }

            Vector3 cursorWorld = Vector3.zero;
            StageMinX = 0f;
            bool foundStart = false;

            for (int i = 0; i < theme01ChunkPrefabs.Length; i++)
            {
                GameObject chunkPrefab = theme01ChunkPrefabs[i];
                if (chunkPrefab == null) continue;

                GameObject chunkGo = Instantiate(chunkPrefab, chunksParent);
                chunkGo.name = chunkPrefab.name;

                ChunkDescriptor desc = chunkGo.GetComponent<ChunkDescriptor>();
                Vector3 entryOffset = desc != null ? desc.EntrySocketLocal : new Vector3(0f, 4f, 0f);
                if (i == 0)
                {
                    chunkGo.transform.position = Vector3.zero;
                    cursorWorld = desc != null ? desc.ExitSocketLocal : new Vector3(18f, 4f, 0f);
                }
                else
                {
                    chunkGo.transform.position = cursorWorld - entryOffset;
                    cursorWorld = chunkGo.transform.position + (desc != null ? desc.ExitSocketLocal : new Vector3(28f, 4f, 0f));
                }

                _activeChunks.Add(chunkGo);
                WireChunkHazardsAndInteractables(chunkGo, desc);

                if (desc != null)
                {
                    Vector3 origin = chunkGo.transform.position;
                    for (int s = 0; s < desc.spawns.Count; s++)
                    {
                        ChunkSpawnPoint sp = desc.spawns[s];
                        Vector3 worldPos = origin + new Vector3(sp.gridPosition.x + 0.5f, sp.gridPosition.y, 0f);

                        if (string.Equals(sp.spawnType, "player_start", StringComparison.Ordinal) && !foundStart)
                        {
                            PlayerSpawnPosition = worldPos;
                            foundStart = true;
                        }
                        else if (string.Equals(sp.spawnType, "enemy", StringComparison.Ordinal))
                        {
                            SpawnEnemyFromPoint(sp.entityId, worldPos, desc.chunkId, s);
                        }
                    }
                }
            }

            StageMaxX = cursorWorld.x;
        }

        private void WireChunkHazardsAndInteractables(GameObject chunkGo, ChunkDescriptor desc)
        {
            Transform spikes = chunkGo.transform.Find("Terrain_Spikes");
            if (spikes != null)
            {
                Tilemap tm = spikes.GetComponent<Tilemap>();
                if (tm != null && tm.GetUsedTilesCount() > 0 && spikes.GetComponent<SpikeHazardZone>() == null)
                {
                    spikes.gameObject.AddComponent<SpikeHazardZone>();
                }
            }

            if (desc == null) return;

            // Match chest tier metadata by local coordinates
            HunterChest[] chests = chunkGo.GetComponentsInChildren<HunterChest>(true);
            for (int c = 0; c < chests.Length; c++)
            {
                chests[c].ResetChest();
                Vector3 localPos = chests[c].transform.localPosition;
                for (int s = 0; s < desc.spawns.Count; s++)
                {
                    ChunkSpawnPoint sp = desc.spawns[s];
                    if (string.Equals(sp.spawnType, "chest", StringComparison.Ordinal) &&
                        Mathf.Abs(localPos.x - (sp.gridPosition.x + 0.5f)) < 0.25f &&
                        Mathf.Abs(localPos.y - sp.gridPosition.y) < 0.25f)
                    {
                        chests[c].ConfigureTier(string.Equals(sp.tier, "greed", StringComparison.OrdinalIgnoreCase));
                        break;
                    }
                }
            }

            DestructibleDoor[] doors = chunkGo.GetComponentsInChildren<DestructibleDoor>(true);
            for (int d = 0; d < doors.Length; d++)
            {
                doors[d].ResetDoor();
            }

            SacredAltar[] altars = chunkGo.GetComponentsInChildren<SacredAltar>(true);
            for (int a = 0; a < altars.Length; a++)
            {
                altars[a].ConfigureTheme(desc.themeId);
                altars[a].ResetAltar();
            }
        }

        private void SpawnEnemyFromPoint(string entityId, Vector3 worldPos, string chunkId, int index)
        {
            if (enemySpawnCatalog == null)
            {
                return;
            }

            if (!enemySpawnCatalog.TryResolve(entityId, out GameObject prefab, out EnemyConfigSO configOverride))
            {
                // P1 flying/caster enemies intentionally omitted in M2 when not mapped in catalog
                return;
            }

            GameObject enemyGo = Instantiate(prefab, worldPos, Quaternion.identity, enemiesParent);
            enemyGo.name = $"{entityId}_{chunkId}_{index}";
            if (configOverride != null)
            {
                IEnemySpawnInitializable initializable = enemyGo.GetComponent<IEnemySpawnInitializable>();
                initializable?.ApplyConfigOverride(configOverride);
            }
            _spawnedEnemies.Add(enemyGo);
        }

        public void ClearStage()
        {
            for (int i = 0; i < _spawnedEnemies.Count; i++)
            {
                if (_spawnedEnemies[i] != null)
                {
                    DestroyImmediateSafe(_spawnedEnemies[i]);
                }
            }
            _spawnedEnemies.Clear();

            for (int i = 0; i < _activeChunks.Count; i++)
            {
                if (_activeChunks[i] != null)
                {
                    DestroyImmediateSafe(_activeChunks[i]);
                }
            }
            _activeChunks.Clear();
        }

        private static void DestroyImmediateSafe(GameObject go)
        {
            if (Application.isPlaying)
            {
                Destroy(go);
            }
            else
            {
                DestroyImmediate(go);
            }
        }
    }
}
