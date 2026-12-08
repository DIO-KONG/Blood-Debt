using System;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Tracks Lv.1-Lv.3 ownership for the 3 core transformative relics on PlayerRoot
    /// with deterministic Altar draft and Greed Chest unlock helpers.
    /// </summary>
    public class PlayerRelicInventory : MonoBehaviour
    {
        public const int RelicSlotCount = 3;

        [SerializeField] private RelicConfigSO[] relicConfigs;

        private readonly int[] _levels = new int[RelicSlotCount];

        public int OwnedCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _levels.Length; i++)
                {
                    if (_levels[i] > 0) c++;
                }
                return c;
            }
        }

        public bool AllOwned => OwnedCount >= RelicSlotCount;

        public bool AllMaxed
        {
            get
            {
                for (int i = 0; i < _levels.Length; i++)
                {
                    if (_levels[i] < 3) return false;
                }
                return true;
            }
        }

        public void SetConfigs(RelicConfigSO[] configs)
        {
            relicConfigs = configs;
        }

        public RelicConfigSO GetConfig(RelicId id)
        {
            if (relicConfigs == null) return null;
            for (int i = 0; i < relicConfigs.Length; i++)
            {
                if (relicConfigs[i] != null && relicConfigs[i].relicId == id)
                {
                    return relicConfigs[i];
                }
            }
            return null;
        }

        public int GetLevel(RelicId id)
        {
            int idx = (int)id;
            return idx >= 0 && idx < _levels.Length ? _levels[idx] : 0;
        }

        public bool HasRelic(RelicId id) => GetLevel(id) > 0;

        public int GetUpgradeCost(RelicId id)
        {
            int lv = GetLevel(id);
            if (lv <= 0 || lv >= 3) return 0;
            RelicConfigSO cfg = GetConfig(id);
            if (cfg != null)
            {
                return cfg.GetUpgradeCostToNextLevel(lv);
            }
            return lv == 1 ? 60 : 110;
        }

        public void ResetAll()
        {
            for (int i = 0; i < _levels.Length; i++)
            {
                _levels[i] = 0;
            }
            GameEventBus.RaiseRelicsChanged();
        }

        public bool TryUnlock(RelicId id)
        {
            int idx = (int)id;
            if (idx < 0 || idx >= _levels.Length || _levels[idx] > 0)
            {
                return false;
            }
            _levels[idx] = 1;
            GameEventBus.RaiseRelicsChanged();
            return true;
        }

        public bool TryUpgrade(RelicId id)
        {
            int idx = (int)id;
            if (idx < 0 || idx >= _levels.Length || _levels[idx] <= 0 || _levels[idx] >= 3)
            {
                return false;
            }
            _levels[idx]++;
            GameEventBus.RaiseRelicsChanged();
            return true;
        }

        public bool TryUnlockRandomUnowned(System.Random rng, out RelicId unlockedId)
        {
            Span<int> candidates = stackalloc int[RelicSlotCount];
            int count = 0;
            for (int i = 0; i < _levels.Length; i++)
            {
                if (_levels[i] == 0)
                {
                    candidates[count++] = i;
                }
            }

            if (count == 0)
            {
                unlockedId = RelicId.OverloadShatter;
                return false;
            }

            int picked = rng != null ? candidates[rng.Next(0, count)] : candidates[0];
            unlockedId = (RelicId)picked;
            return TryUnlock(unlockedId);
        }

        public int FillDraftChoices(RelicId[] outBuffer, System.Random rng)
        {
            if (outBuffer == null || outBuffer.Length == 0) return 0;

            Span<int> candidates = stackalloc int[RelicSlotCount];
            int count = 0;
            for (int i = 0; i < _levels.Length; i++)
            {
                if (_levels[i] == 0)
                {
                    candidates[count++] = i;
                }
            }

            if (count == 0) return 0;

            // Deterministic Fisher-Yates shuffle
            for (int i = count - 1; i > 0; i--)
            {
                int j = rng != null ? rng.Next(0, i + 1) : 0;
                int tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }

            int outCount = Mathf.Min(outBuffer.Length, count);
            for (int i = 0; i < outCount; i++)
            {
                outBuffer[i] = (RelicId)candidates[i];
            }
            return outCount;
        }

        public void ForceSetLevelForTest(RelicId id, int level)
        {
            int idx = (int)id;
            if (idx < 0 || idx >= _levels.Length) return;
            _levels[idx] = Mathf.Clamp(level, 0, 3);
            GameEventBus.RaiseRelicsChanged();
        }
    }
}
