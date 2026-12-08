using System.Collections.Generic;
using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Lightweight dictionary-backed object pool keyed by prefab instance ID.
    /// </summary>
    public class PoolManager : MonoBehaviour
    {
        [SerializeField] private Transform poolRoot;

        private readonly Dictionary<EntityId, Stack<Component>> _availableByPrefab = new Dictionary<EntityId, Stack<Component>>();
        private readonly Dictionary<EntityId, EntityId> _prefabIdByInstance = new Dictionary<EntityId, EntityId>();
        private readonly List<Component> _activeInstances = new List<Component>(64);
        private readonly HashSet<EntityId> _activeIds = new HashSet<EntityId>();

        private void Awake()
        {
            if (poolRoot == null)
            {
                var go = GameObject.Find("_VFX_Pools");
                poolRoot = go != null ? go.transform : transform;
            }
        }

        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, Transform parentOverride = null) where T : Component
        {
            if (prefab == null)
            {
                return null;
            }

            EntityId key = prefab.GetEntityId();
            if (!_availableByPrefab.TryGetValue(key, out Stack<Component> stack))
            {
                stack = new Stack<Component>(16);
                _availableByPrefab[key] = stack;
            }

            T instance = null;
            while (stack.Count > 0 && instance == null)
            {
                instance = stack.Pop() as T;
            }

            Transform targetParent = parentOverride != null ? parentOverride : poolRoot;
            if (instance == null)
            {
                instance = Instantiate(prefab, position, rotation, targetParent);
            }
            else
            {
                Transform tr = instance.transform;
                if (tr.parent != targetParent)
                {
                    tr.SetParent(targetParent, false);
                }
                tr.SetPositionAndRotation(position, rotation);
                instance.gameObject.SetActive(true);
            }

            EntityId instId = instance.GetEntityId();
            _prefabIdByInstance[instId] = key;
            if (_activeIds.Add(instId))
            {
                _activeInstances.Add(instance);
            }
            return instance;
        }

        public void Despawn(Component instance, Component prefabKey = null)
        {
            if (instance == null)
            {
                return;
            }

            EntityId instId = instance.GetEntityId();
            EntityId key = EntityId.None;
            if (prefabKey != null)
            {
                key = prefabKey.GetEntityId();
            }
            else if (!_prefabIdByInstance.TryGetValue(instId, out key))
            {
                Destroy(instance.gameObject);
                return;
            }

            if (!_availableByPrefab.TryGetValue(key, out Stack<Component> stack))
            {
                stack = new Stack<Component>(16);
                _availableByPrefab[key] = stack;
            }

            if (_activeIds.Remove(instId))
            {
                _activeInstances.Remove(instance);
            }

            instance.gameObject.SetActive(false);
            if (poolRoot != null && instance.transform.parent != poolRoot)
            {
                instance.transform.SetParent(poolRoot, false);
            }
            stack.Push(instance);
        }

        public void ReclaimAllActive()
        {
            for (int i = _activeInstances.Count - 1; i >= 0; i--)
            {
                Component comp = _activeInstances[i];
                if (comp != null && comp.gameObject != null)
                {
                    Despawn(comp);
                }
            }
            _activeInstances.Clear();
            _activeIds.Clear();
        }

        public void ClearAllPools()
        {
            ReclaimAllActive();
            foreach (var kv in _availableByPrefab)
            {
                while (kv.Value.Count > 0)
                {
                    Component comp = kv.Value.Pop();
                    if (comp != null)
                    {
                        Destroy(comp.gameObject);
                    }
                }
            }
            _availableByPrefab.Clear();
            _prefabIdByInstance.Clear();
        }
    }
}
