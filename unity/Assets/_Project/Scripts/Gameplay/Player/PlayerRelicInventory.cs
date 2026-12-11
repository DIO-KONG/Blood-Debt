using System;
using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Tracks Lv.1-Lv.3 ownership for up to 6 transformative relics on PlayerRoot
    /// with MetaSaveService pool-unlock awareness, deterministic Altar draft, Reroll exclusion,
    /// and Blood Oath forge cost scaling.
    /// </summary>
    public class PlayerRelicInventory : MonoBehaviour
    {
        public const int RelicSlotCount = 6;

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

        public bool AllOwned
        {
            get
            {
                for (int i = 0; i < _levels.Length; i++)
                {
                    if (MetaSaveService.IsRelicUnlockedInPool((RelicId)i) && _levels[i] <= 0)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public bool AllMaxed
        {
            get
            {
                for (int i = 0; i < _levels.Length; i++)
                {
                    if (MetaSaveService.IsRelicUnlockedInPool((RelicId)i) && _levels[i] < 3)
                    {
                        return false;
                    }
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
            int baseCost = cfg != null ? cfg.GetUpgradeCostToNextLevel(lv) : (lv == 1 ? 60 : 110);
            int oathPenalty = BloodOathCatalog.GetModifiers(RunLaunchConfig.OathTier).ForgeCostPenaltyGold;
            return baseCost + oathPenalty;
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

        public void GetOwnedRelicIds(List<RelicId> results)
        {
            if (results == null) return;
            results.Clear();
            for (int i = 0; i < _levels.Length; i++)
            {
                if (_levels[i] > 0)
                {
                    results.Add((RelicId)i);
                }
            }
        }

        public bool TryUnlockRandomUnowned(System.Random rng, out RelicId unlockedId)
        {
            Span<int> candidates = stackalloc int[RelicSlotCount];
            int count = 0;
            for (int i = 0; i < _levels.Length; i++)
            {
                if (_levels[i] == 0 && MetaSaveService.IsRelicUnlockedInPool((RelicId)i))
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
            return FillDraftChoicesInternal(outBuffer, rng, useExclusions: false, RelicId.OverloadShatter, RelicId.OverloadShatter);
        }

        public int FillDraftChoicesExcluding(RelicId[] outBuffer, System.Random rng, RelicId excludeA, RelicId excludeB)
        {
            int excludedCount = FillDraftChoicesInternal(outBuffer, rng, useExclusions: true, excludeA, excludeB);
            if (excludedCount > 0) return excludedCount;
            return FillDraftChoicesInternal(outBuffer, rng, useExclusions: false, excludeA, excludeB);
        }

        private int FillDraftChoicesInternal(RelicId[] outBuffer, System.Random rng, bool useExclusions, RelicId excludeA, RelicId excludeB)
        {
            if (outBuffer == null || outBuffer.Length == 0) return 0;

            Span<int> candidates = stackalloc int[RelicSlotCount];
            int count = 0;
            for (int i = 0; i < _levels.Length; i++)
            {
                RelicId rid = (RelicId)i;
                if (_levels[i] != 0 || !MetaSaveService.IsRelicUnlockedInPool(rid))
                {
                    continue;
                }
                if (useExclusions && (rid == excludeA || rid == excludeB))
                {
                    continue;
                }
                candidates[count++] = i;
            }

            if (count == 0) return 0;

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
