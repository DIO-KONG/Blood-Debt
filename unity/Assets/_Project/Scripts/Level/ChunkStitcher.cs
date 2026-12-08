using System;
using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    [Serializable]
    public struct EnemyPrefabBinding
    {
        public string entityId;
        public GameObject prefab;
    }

    /// <summary>
    /// Stitches all 7 Theme 01 modular chunk prefabs end-to-end by EntrySocketLocal/ExitSocketLocal,
    /// instantiates mapped P0 enemies, creates world bounds, and places the player at player_start.
    /// </summary>
    public sealed class ChunkStitcher : MonoBehaviour, IStageController
    {
        [SerializeField] private Transform chunksParent;
        [SerializeField] private Transform enemiesParent;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private List<GameObject> stageChunkPrefabs = new List<GameObject>();
        [SerializeField] private List<EnemyPrefabBinding> enemyBindings = new List<EnemyPrefabBinding>();
        [SerializeField] private bool buildOnStart = true;

        private readonly Dictionary<string, GameObject> _prefabById = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private readonly List<ChunkDescriptor> _spawnedChunks = new List<ChunkDescriptor>(8);

        public float TotalStageWidth { get; private set; }
        public Vector3 PlayerStartWorldPosition { get; private set; } = new Vector3(4.5f, 4.0f, 0f);
        public IReadOnlyList<ChunkDescriptor> SpawnedChunks => _spawnedChunks;

        private void Awake()
        {
            RebuildLookup();
        }

        private void Start()
        {
            if (buildOnStart)
            {
                BuildStage();
            }
        }

        public void SetReferences(
            Transform activeChunksRoot,
            Transform enemiesRoot,
            Transform player,
            List<GameObject> chunkPrefabs,
            List<EnemyPrefabBinding> bindings)
        {
            chunksParent = activeChunksRoot;
            enemiesParent = enemiesRoot;
            playerTransform = player;
            stageChunkPrefabs = chunkPrefabs ?? new List<GameObject>();
            enemyBindings = bindings ?? new List<EnemyPrefabBinding>();
            RebuildLookup();
        }

        private void RebuildLookup()
        {
            _prefabById.Clear();
            foreach (EnemyPrefabBinding b in enemyBindings)
            {
                if (!string.IsNullOrEmpty(b.entityId) && b.prefab != null)
                {
                    _prefabById[b.entityId] = b.prefab;
                }
            }
        }

        public void RestartStage()
        {
            BuildStage();
        }

        public void BuildStage()
        {
            if (chunksParent == null) chunksParent = transform;
            if (enemiesParent == null)
            {
                var eGo = GameObject.Find("_Actors/Enemies");
                if (eGo == null) eGo = new GameObject("Enemies");
                enemiesParent = eGo.transform;
            }
            if (playerTransform == null)
            {
                var pGo = GameObject.Find("PlayerRoot");
                if (pGo != null) playerTransform = pGo.transform;
            }

            ClearChildren(chunksParent);
            ClearChildren(enemiesParent);
            _spawnedChunks.Clear();
            RebuildLookup();

            Vector3 cursor = new Vector3(0f, 4f, 0f);
            float totalW = 0f;
            float maxH = 22f;
            bool foundStart = false;

            for (int i = 0; i < stageChunkPrefabs.Count; i++)
            {
                GameObject chunkPrefab = stageChunkPrefabs[i];
                if (chunkPrefab == null) continue;

                GameObject chunkGo = Instantiate(chunkPrefab, chunksParent);
                chunkGo.name = $"Chunk_{i:00}_{chunkPrefab.name}";

                var desc = chunkGo.GetComponent<ChunkDescriptor>();
                if (desc == null) continue;

                Vector3 rootPos = cursor - desc.EntrySocketLocal;
                chunkGo.transform.position = rootPos;
                cursor = rootPos + desc.ExitSocketLocal;
                totalW += desc.widthCells;
                maxH = Mathf.Max(maxH, desc.heightCells);
                _spawnedChunks.Add(desc);

                foreach (ChunkSpawnPoint sp in desc.spawns)
                {
                    Vector3 worldPos = rootPos + new Vector3(sp.gridPosition.x + 0.5f, sp.gridPosition.y, 0f);
                    if (sp.spawnType == "player_start" && !foundStart)
                    {
                        PlayerStartWorldPosition = worldPos;
                        foundStart = true;
                    }
                    else if (sp.spawnType == "enemy" && !string.IsNullOrEmpty(sp.entityId))
                    {
                        if (_prefabById.TryGetValue(sp.entityId, out GameObject enemyPrefab) && enemyPrefab != null)
                        {
                            GameObject eInst = Instantiate(enemyPrefab, worldPos, Quaternion.identity, enemiesParent);
                            eInst.name = $"{sp.entityId}_{i}_{sp.gridPosition.x}_{sp.gridPosition.y}";
                        }
                    }
                }
            }

            TotalStageWidth = totalW;
            CreateWorldBoundaries(totalW, maxH + 10f);

            if (playerTransform != null)
            {
                playerTransform.position = PlayerStartWorldPosition;
                var rb = playerTransform.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                GameEventBus.RaisePlayerSpawned(playerTransform);
            }
        }

        private void CreateWorldBoundaries(float totalW, float totalH)
        {
            if (totalW <= 0f) return;

            var boundsGo = new GameObject("_WorldBounds");
            boundsGo.transform.SetParent(chunksParent, false);
            boundsGo.layer = BloodDebtConstants.LayerTerrainSolid;

            var leftWall = new GameObject("LeftWall");
            leftWall.transform.SetParent(boundsGo.transform, false);
            leftWall.layer = BloodDebtConstants.LayerTerrainSolid;
            leftWall.transform.position = new Vector3(-0.5f, totalH * 0.5f, 0f);
            var lc = leftWall.AddComponent<BoxCollider2D>();
            lc.size = new Vector2(1f, totalH + 12f);

            var rightWall = new GameObject("RightWall");
            rightWall.transform.SetParent(boundsGo.transform, false);
            rightWall.layer = BloodDebtConstants.LayerTerrainSolid;
            rightWall.transform.position = new Vector3(totalW + 0.5f, totalH * 0.5f, 0f);
            var rc = rightWall.AddComponent<BoxCollider2D>();
            rc.size = new Vector2(1f, totalH + 12f);
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}
