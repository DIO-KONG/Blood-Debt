using System.Collections.Generic;
using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Zero-GC prefab object pool manager for door debris shards, projectiles, and VFX instances.
    /// </summary>
    public sealed class PoolManager : MonoBehaviour
    {
        private static PoolManager _instance;

        public static PoolManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<PoolManager>();
                }
                return _instance;
            }
        }

        [System.Serializable]
        public struct PrewarmEntry
        {
            public GameObject prefab;
            public int count;
        }

        [SerializeField] private List<PrewarmEntry> prewarmEntries = new List<PrewarmEntry>();

        private readonly Dictionary<GameObject, Queue<GameObject>> _poolsByPrefab = new Dictionary<GameObject, Queue<GameObject>>(16);
        private readonly Dictionary<GameObject, GameObject> _instanceToPrefab = new Dictionary<GameObject, GameObject>(128);
        private readonly List<TimedDespawn> _timedDespawns = new List<TimedDespawn>(64);

        private struct TimedDespawn
        {
            public GameObject Instance;
            public float Remaining;
            public bool WorldScaled;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            for (int i = 0; i < prewarmEntries.Count; i++)
            {
                if (prewarmEntries[i].prefab != null && prewarmEntries[i].count > 0)
                {
                    Prewarm(prewarmEntries[i].prefab, prewarmEntries[i].count);
                }
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
            _poolsByPrefab.Clear();
            _instanceToPrefab.Clear();
            _timedDespawns.Clear();
        }

        public void SetPrewarmEntries(List<PrewarmEntry> entries)
        {
            prewarmEntries = entries ?? new List<PrewarmEntry>();
        }

        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null || count <= 0) return;

            if (!_poolsByPrefab.TryGetValue(prefab, out Queue<GameObject> q))
            {
                q = new Queue<GameObject>(count);
                _poolsByPrefab[prefab] = q;
            }

            while (q.Count < count)
            {
                GameObject inst = CreatePooledInstance(prefab);
                inst.SetActive(false);
                q.Enqueue(inst);
            }
        }

        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null) return null;

            if (!_poolsByPrefab.TryGetValue(prefab, out Queue<GameObject> q))
            {
                q = new Queue<GameObject>(8);
                _poolsByPrefab[prefab] = q;
            }

            GameObject inst = null;
            while (q.Count > 0 && inst == null)
            {
                inst = q.Dequeue();
            }

            if (inst == null)
            {
                inst = CreatePooledInstance(prefab);
            }

            Transform tr = inst.transform;
            tr.SetParent(parent != null ? parent : transform, false);
            tr.SetPositionAndRotation(position, rotation);
            inst.SetActive(true);

            var poolable = inst.GetComponent<IPoolable>();
            poolable?.OnSpawned();
            return inst;
        }

        public void Despawn(GameObject instance)
        {
            if (instance == null) return;

            var poolable = instance.GetComponent<IPoolable>();
            poolable?.OnDespawned();

            instance.SetActive(false);
            instance.transform.SetParent(transform, false);

            if (_instanceToPrefab.TryGetValue(instance, out GameObject prefab) && prefab != null)
            {
                if (!_poolsByPrefab.TryGetValue(prefab, out Queue<GameObject> q))
                {
                    q = new Queue<GameObject>(8);
                    _poolsByPrefab[prefab] = q;
                }
                q.Enqueue(instance);
            }
            else
            {
                Destroy(instance);
            }
        }

        public void DespawnAfter(GameObject instance, float delaySeconds, bool worldTimeScaled = true)
        {
            if (instance == null) return;
            _timedDespawns.Add(new TimedDespawn
            {
                Instance = instance,
                Remaining = Mathf.Max(0f, delaySeconds),
                WorldScaled = worldTimeScaled
            });
        }

        public void DespawnAllActive()
        {
            _timedDespawns.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (child.activeSelf)
                {
                    Despawn(child);
                }
            }
        }

        private void Update()
        {
            if (_timedDespawns.Count == 0) return;

            float worldScale = LocalTimeScaleService.Instance != null ? LocalTimeScaleService.Instance.WorldTimeScale : 1f;
            for (int i = _timedDespawns.Count - 1; i >= 0; i--)
            {
                TimedDespawn entry = _timedDespawns[i];
                if (entry.Instance == null || !entry.Instance.activeSelf)
                {
                    _timedDespawns.RemoveAt(i);
                    continue;
                }

                float dt = entry.WorldScaled ? Time.deltaTime * worldScale : Time.deltaTime;
                entry.Remaining -= dt;
                if (entry.Remaining <= 0f)
                {
                    _timedDespawns.RemoveAt(i);
                    Despawn(entry.Instance);
                }
                else
                {
                    _timedDespawns[i] = entry;
                }
            }
        }

        private GameObject CreatePooledInstance(GameObject prefab)
        {
            GameObject inst = Instantiate(prefab, transform);
            inst.name = prefab.name;
            _instanceToPrefab[inst] = prefab;
            return inst;
        }
    }
}
