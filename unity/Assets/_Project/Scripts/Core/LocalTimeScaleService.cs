using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Tracks local world time dilation without ever mutating UnityEngine.Time.timeScale,
    /// keeping FixedUpdate physics deterministic and player velocity at 1.0x.
    /// </summary>
    public static class LocalTimeScaleService
    {
        private static float _worldTimeScale = 1f;
        private static float _remainingSec;

        public static float WorldTimeScale => _worldTimeScale;
        public static bool IsDilationActive => _remainingSec > 0f && _worldTimeScale < 0.999f;
        public static float RemainingDilationSec => _remainingSec;
        public static float WorldDeltaTime => Time.deltaTime * _worldTimeScale;
        public static float WorldFixedDeltaTime => Time.fixedDeltaTime * _worldTimeScale;

        public static void TriggerDilation(float scale = 0.25f, float durationSec = 0.80f)
        {
            float clampedScale = Mathf.Clamp(scale, 0.05f, 1f);
            float clampedDur = Mathf.Max(0f, durationSec);
            if (clampedDur <= 0f)
            {
                return;
            }

            // Preserve the stronger slowdown or extend remaining duration cleanly.
            if (!IsDilationActive || clampedScale <= _worldTimeScale)
            {
                _worldTimeScale = clampedScale;
            }
            _remainingSec = Mathf.Max(_remainingSec, clampedDur);
        }

        public static void Tick(float realDeltaTime)
        {
            if (_remainingSec <= 0f)
            {
                _worldTimeScale = 1f;
                _remainingSec = 0f;
                return;
            }

            _remainingSec -= Mathf.Max(0f, realDeltaTime);
            if (_remainingSec <= 0f)
            {
                _remainingSec = 0f;
                _worldTimeScale = 1f;
            }
        }

        public static void Reset()
        {
            _worldTimeScale = 1f;
            _remainingSec = 0f;
        }
    }
}
