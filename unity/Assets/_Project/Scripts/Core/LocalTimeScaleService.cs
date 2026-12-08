using System.Collections.Generic;
using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Provides world-scaled time dilation (0.25x for 0.80s on door breach) while keeping Time.timeScale = 1.0f
    /// so player physics, movement, and collision detection never lose fixed-step fidelity.
    /// </summary>
    public sealed class LocalTimeScaleService : MonoBehaviour
    {
        private static LocalTimeScaleService _instance;

        public static LocalTimeScaleService Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<LocalTimeScaleService>();
                }
                return _instance;
            }
        }

        private readonly List<ITimeScalable> _listeners = new List<ITimeScalable>(32);
        private float _dilationRemaining;
        private float _worldTimeScale = 1f;

        public float WorldTimeScale => _worldTimeScale;
        public bool IsBreachDilationActive => _dilationRemaining > 0f;
        public float BreachDilationRemaining => _dilationRemaining;
        public float WorldDeltaTime => Time.deltaTime * _worldTimeScale;
        public float WorldFixedDeltaTime => Time.fixedDeltaTime * _worldTimeScale;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            Time.timeScale = 1f;
            _worldTimeScale = 1f;
            _dilationRemaining = 0f;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
            _listeners.Clear();
        }

        public void Register(ITimeScalable listener)
        {
            if (listener != null && !_listeners.Contains(listener))
            {
                _listeners.Add(listener);
                listener.OnLocalTimeScaleChanged(_worldTimeScale);
            }
        }

        public void Unregister(ITimeScalable listener)
        {
            if (listener != null)
            {
                _listeners.Remove(listener);
            }
        }

        /// <summary>
        /// Triggers localized world slowdown (default 0.80s at 0.25x) without touching Unity global Time.timeScale.
        /// </summary>
        public void TriggerBreachDilation(float duration = 0.80f, float scale = 0.25f)
        {
            Time.timeScale = 1f;
            _dilationRemaining = Mathf.Max(_dilationRemaining, Mathf.Max(0.01f, duration));
            float clampedScale = Mathf.Clamp(scale, 0.05f, 1f);
            if (!Mathf.Approximately(_worldTimeScale, clampedScale))
            {
                _worldTimeScale = clampedScale;
                NotifyListeners();
            }
        }

        public void ResetTimeScale()
        {
            Time.timeScale = 1f;
            _dilationRemaining = 0f;
            if (!Mathf.Approximately(_worldTimeScale, 1f))
            {
                _worldTimeScale = 1f;
                NotifyListeners();
            }
        }

        private void Update()
        {
            if (_dilationRemaining <= 0f)
            {
                return;
            }

            _dilationRemaining -= Time.deltaTime;
            if (_dilationRemaining <= 0f)
            {
                _dilationRemaining = 0f;
                _worldTimeScale = 1f;
                NotifyListeners();
            }
        }

        private void NotifyListeners()
        {
            for (int i = _listeners.Count - 1; i >= 0; i--)
            {
                ITimeScalable item = _listeners[i];
                if (item == null || (item is UnityEngine.Object uo && uo == null))
                {
                    _listeners.RemoveAt(i);
                    continue;
                }
                item.OnLocalTimeScaleChanged(_worldTimeScale);
            }
        }
    }
}
