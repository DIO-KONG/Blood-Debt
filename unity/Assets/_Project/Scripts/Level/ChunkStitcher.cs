using System;
using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BloodDebt.Level
{
    /// <summary>
    /// Seeded 7-slot roguelike ChunkStitcher supporting deterministic multi-theme variant selection,
    /// exact EntrySocketLocal / ExitSocketLocal alignment, themed enemy HP scaling, and deterministic chests.
    /// </summary>
    public class ChunkStitcher : MonoBehaviour
    {
        [SerializeField] private ThemeConfigSO defaultThemeConfig;
        [SerializeField] private GameObject[] theme01ChunkPrefabs;
        [SerializeField] private EnemySpawnCatalogSO enemySpawnCatalog;
        [SerializeField] private Transform chunksParent;
        [SerializeField] private Transform enemiesParent;

        private readonly List<GameObject> _activeChunks = new List<GameObject>();
        private readonly List<GameObject> _spawnedEnemies = new List<GameObject>();
        private readonly List<string> _selectedChunkIds = new List<string>(7);
        private readonly List<GameObject> _buildListBuffer = new List<GameObject>(7);

        public Vector3 PlayerSpawnPosition { get; private set; } = new Vector3(4.5f, 4.0f, 0f);
        public float StageMinX { get; private set; }
        public float StageMaxX { get; private set; } = 196f;
        public ThemeId CurrentThemeId { get; private set; } = ThemeId.T01_OuterWall;
        public ThemeConfigSO CurrentThemeConfig { get; private set; }
        public int CurrentStageSeed { get; private set; }
        public IReadOnlyList<GameObject> ActiveChunks => _activeChunks;
        public IReadOnlyList<GameObject> SpawnedEnemies => _spawnedEnemies;
        public IReadOnlyList<string> SelectedChunkIds => _selectedChunkIds;

        public void Configure(
            GameObject[] prefabs,
            EnemySpawnCatalogSO catalog,
            Transform chunksRoot,
            Transform actorsRoot,
            ThemeConfigSO defaultTheme = null)
        {
            theme01ChunkPrefabs = prefabs;
            enemySpawnCatalog = catalog;
            chunksParent = chunksRoot;
            enemiesParent = actorsRoot;
            if (defaultTheme != null)
            {
                defaultThemeConfig = defaultTheme;
            }
        }

        public void BuildStage()
        {
            if (defaultThemeConfig != null)
            {
                BuildThemeStage(defaultThemeConfig, RunLaunchConfig.DefaultSeed);
                return;
            }

            ClearStage();
            ResolveParentTransforms();

            if (theme01ChunkPrefabs == null || theme01ChunkPrefabs.Length == 0)
            {
                Debug.LogWarning("[ChunkStitcher] No chunk prefabs or ThemeConfigSO assigned.");
                return;
            }

            CurrentThemeId = ThemeId.T01_OuterWall;
            CurrentThemeConfig = null;
            CurrentStageSeed = RunLaunchConfig.DefaultSeed;
            _buildListBuffer.Clear();
            for (int i = 0; i < theme01ChunkPrefabs.Length; i++)
            {
                if (theme01ChunkPrefabs[i] != null)
                {
                    _buildListBuffer.Add(theme01ChunkPrefabs[i]);
                }
            }

            StitchSelectedList(_buildListBuffer, null, new System.Random(CurrentStageSeed));
        }

        public void BuildThemeStage(ThemeConfigSO themeConfig, int runSeed)
        {
            if (themeConfig == null)
            {
                BuildStage();
                return;
            }

            ClearStage();
            ResolveParentTransforms();

            CurrentThemeId = themeConfig.themeId;
            CurrentThemeConfig = themeConfig;
            int stageSeed = unchecked(runSeed * 73856093 ^ (((int)themeConfig.themeId + 1) * 19349663));
            CurrentStageSeed = stageSeed;
            var rng = new System.Random(stageSeed);

            _buildListBuffer.Clear();
            if (themeConfig.slotPools != null)
            {
                for (int i = 0; i < themeConfig.slotPools.Length; i++)
                {
                    ChunkSlotPool pool = themeConfig.slotPools[i];
                    if (pool.variantPrefabs == null || pool.variantPrefabs.Length == 0)
                    {
                        continue;
                    }

                    int pickIdx = pool.variantPrefabs.Length == 1
                        ? 0
                        : rng.Next(0, pool.variantPrefabs.Length);
                    GameObject chosen = pool.variantPrefabs[pickIdx];
                    if (chosen != null)
                    {
                        _buildListBuffer.Add(chosen);
                    }
                }
            }

            StitchSelectedList(_buildListBuffer, themeConfig, rng);
        }

        private void ResolveParentTransforms()
        {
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
        }

        private void StitchSelectedList(List<GameObject> chunkPrefabs, ThemeConfigSO themeConfig, System.Random rng)
        {
            Vector3 cursorWorld = Vector3.zero;
            StageMinX = 0f;
            bool foundStart = false;

            for (int i = 0; i < chunkPrefabs.Count; i++)
            {
                GameObject chunkPrefab = chunkPrefabs[i];
                if (chunkPrefab == null) continue;

                GameObject chunkGo = Instantiate(chunkPrefab, chunksParent);
                chunkGo.name = chunkPrefab.name;

                ChunkDescriptor desc = chunkGo.GetComponent<ChunkDescriptor>();
                _selectedChunkIds.Add(desc != null && !string.IsNullOrEmpty(desc.chunkId) ? desc.chunkId : chunkPrefab.name);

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
                WireChunkHazardsAndInteractables(chunkGo, desc, rng);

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
                            SpawnEnemyFromPoint(sp.entityId, worldPos, desc.chunkId, s, themeConfig);
                        }
                    }
                }
            }

            StageMaxX = cursorWorld.x;
        }

        private void WireChunkHazardsAndInteractables(GameObject chunkGo, ChunkDescriptor desc, System.Random rng)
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

            HunterChest[] chests = chunkGo.GetComponentsInChildren<HunterChest>(true);
            for (int c = 0; c < chests.Length; c++)
            {
                chests[c].ResetChest();
                int chestSeed = rng.Next(1, int.MaxValue);
                Vector3 localPos = chests[c].transform.localPosition;
                bool greed = false;
                for (int s = 0; s < desc.spawns.Count; s++)
                {
                    ChunkSpawnPoint sp = desc.spawns[s];
                    if (string.Equals(sp.spawnType, "chest", StringComparison.Ordinal) &&
                        Mathf.Abs(localPos.x - (sp.gridPosition.x + 0.5f)) < 0.25f &&
                        Mathf.Abs(localPos.y - sp.gridPosition.y) < 0.25f)
                    {
                        greed = string.Equals(sp.tier, "greed", StringComparison.OrdinalIgnoreCase);
                        break;
                    }
                }
                chests[c].ConfigureTierAndSeed(greed, chestSeed);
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

            bool allowBarrelSlot = desc.slotType >= ChunkSlotType.CombatFork && desc.slotType <= ChunkSlotType.BloodHighway;
            bool allowEnvironmentalHazardSlot = desc.slotType >= ChunkSlotType.CombatFork && desc.slotType <= ChunkSlotType.BastionMid;
            if (allowBarrelSlot || allowEnvironmentalHazardSlot)
            {
                Transform propsRoot = chunkGo.transform.Find("_Props");
                if (propsRoot != null)
                {
                    int barrelCount = 0;
                    int brazierCount = 0;
                    int acidCount = 0;
                    for (int p = 0; p < propsRoot.childCount; p++)
                    {
                        GameObject propGo = propsRoot.GetChild(p).gameObject;
                        string pname = propGo.name;
                        if (allowBarrelSlot && barrelCount < 1 && pname.StartsWith("prop_t01_barrels_barricade", StringComparison.Ordinal))
                        {
                            var barrel = propGo.GetComponent<ExplosiveBarrelHazard>();
                            if (barrel == null) barrel = propGo.AddComponent<ExplosiveBarrelHazard>();
                            barrel.Configure();
                            barrelCount++;
                        }
                        else if (allowEnvironmentalHazardSlot && brazierCount < 1 && pname.StartsWith("prop_t02_brazier", StringComparison.Ordinal))
                        {
                            var brazier = propGo.GetComponent<BrazierFlameHazard>();
                            if (brazier == null) brazier = propGo.AddComponent<BrazierFlameHazard>();
                            brazier.Configure(brazierCount * 0.9f);
                            brazierCount++;
                        }
                        else if (allowEnvironmentalHazardSlot && acidCount < 1 && pname.StartsWith("prop_t03_alchemy_stand", StringComparison.Ordinal))
                        {
                            var acid = propGo.GetComponent<AlchemyPoolHazard>();
                            if (acid == null) acid = propGo.AddComponent<AlchemyPoolHazard>();
                            acid.Configure();
                            acidCount++;
                        }
                    }
                }
            }

            if (desc.slotType == ChunkSlotType.StartPorch)
            {
                Transform tabletTf = chunkGo.transform.Find("LoreTablet_Point");
                GameObject tabletGo = tabletTf != null ? tabletTf.gameObject : new GameObject("LoreTablet_Point");
                tabletGo.transform.SetParent(chunkGo.transform, false);
                tabletGo.transform.localPosition = new Vector3(11.5f, desc.socketFloorY, 0f);

                TilemapRenderer solidTmr = chunkGo.transform.Find("Terrain_Solid")?.GetComponent<TilemapRenderer>();
                Material litMat = solidTmr != null ? solidTmr.sharedMaterial : null;

                int tabIdx = (int)desc.themeId;
                string suffix = tabIdx == 0 ? "T01" : (tabIdx == 1 ? "T02" : "T03");
                var tablet = tabletGo.GetComponent<LoreTabletInteractable>();
                if (tablet == null) tablet = tabletGo.AddComponent<LoreTabletInteractable>();
                tablet.Configure(tabIdx, $"LORE_{suffix}_TITLE", $"LORE_{suffix}_BODY", steleSprite: null, litMat);
            }
        }

        public GameObject SpawnReinforcementEnemy(string entityId, Vector3 worldPos, ThemeConfigSO themeOverride = null)
        {
            ResolveParentTransforms();
            ThemeConfigSO cfg = themeOverride != null ? themeOverride : (CurrentThemeConfig != null ? CurrentThemeConfig : defaultThemeConfig);
            return SpawnEnemyFromPointInternal(entityId, worldPos, "boss_summon", _spawnedEnemies.Count, cfg);
        }

        private void SpawnEnemyFromPoint(string entityId, Vector3 worldPos, string chunkId, int index, ThemeConfigSO themeConfig)
        {
            SpawnEnemyFromPointInternal(entityId, worldPos, chunkId, index, themeConfig);
        }

        private GameObject SpawnEnemyFromPointInternal(string entityId, Vector3 worldPos, string chunkId, int index, ThemeConfigSO themeConfig)
        {
            if (enemySpawnCatalog == null)
            {
                return null;
            }

            if (!enemySpawnCatalog.TryResolve(entityId, out GameObject prefab, out EnemyConfigSO configOverride))
            {
                return null;
            }

            GameObject enemyGo = Instantiate(prefab, worldPos, Quaternion.identity, enemiesParent);
            enemyGo.name = $"{entityId}_{chunkId}_{index}";
            IEnemySpawnInitializable initializable = enemyGo.GetComponent<IEnemySpawnInitializable>();
            if (initializable != null)
            {
                if (configOverride != null)
                {
                    initializable.ApplyConfigOverride(configOverride);
                }
                if (themeConfig != null && themeConfig.TryGetEnemyMaxHp(entityId, out float themedHp))
                {
                    initializable.ApplyThemeMaxHp(themedHp);
                }
                BloodOathModifiers oath = BloodOathCatalog.GetModifiers(RunLaunchConfig.OathTier);
                if (oath.OathTier > 0)
                {
                    initializable.ApplyOathModifiers(oath.EnemyHpMultiplier, oath.EnemyDamageMultiplier, oath.EnemyWindupMultiplier);
                }
            }
            _spawnedEnemies.Add(enemyGo);
            return enemyGo;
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
            _selectedChunkIds.Clear();
        }

        private static void DestroyImmediateSafe(GameObject go)
        {
            if (Application.isPlaying)
            {
                go.SetActive(false);
                Destroy(go);
            }
            else
            {
                DestroyImmediate(go);
            }
        }
    }
}
