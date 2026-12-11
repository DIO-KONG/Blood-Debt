using System;
using System.IO;
using UnityEngine;

namespace BloodDebt.Core
{
    /// <summary>
    /// Atomic JSON meta-progression persistence governing Blood Remnants currency,
    /// Blood Pact Sanctum 6x3 permanent upgrades, Blood Oath 0-V unlocks,
    /// 3 unlockable pool relics, and career statistics.
    /// Fresh profile defaults preserve exact M2-M6 gameplay baselines.
    /// </summary>
    public static class MetaSaveService
    {
        [Serializable]
        public sealed class MetaProfileData
        {
            public int schemaVersion = 1;
            public int bloodRemnants = 0;
            public int totalRemnantsEarned = 0;
            public int highestUnlockedOath = 0;
            public int highestClearedOath = -1;
            public int totalRunsPlayed = 0;
            public int totalVictories = 0;
            public int totalKillsCareer = 0;
            public int[] upgradeLevels = new int[6];
            public bool[] unlockedNewRelics = new bool[3]; // RelicId 3, 4, 5
            public bool[] discoveredLoreTablets = new bool[3]; // T01, T02, T03 environmental tablets
            public bool[] unlockedCutscenes = { true, true, false, false, false, false }; // CutsceneId 0..5
            public bool trueEndingUnlocked = false;
        }

        private const string DefaultFileName = "blood_debt_profile.json";
        public const int UpgradeCount = 6;
        public const int MaxUpgradeLevel = 3;
        public const int ActiveCutsceneCount = 5;

        private static readonly int[][] UpgradeCosts =
        {
            new[] { 40, 90, 160 },  // LanternCapacity
            new[] { 50, 110, 190 }, // BlackpowderPouch
            new[] { 60, 130, 220 }, // AncientBloodResonance
            new[] { 45, 100, 170 }, // GreedyHunter
            new[] { 70, 150, 240 }, // LastStandWill
            new[] { 55, 120, 200 }  // SacredOilEcho
        };

        private static readonly float[] LanternHpBonuses = { 0f, 15f, 30f, 50f };
        private static readonly float[] LanternAltarFloorBonuses = { 0f, 0.05f, 0.10f, 0.15f };
        private static readonly int[] PouchAmmoBonuses = { 0, 1, 2, 3 };
        private static readonly int[] ResonanceDebtBonuses = { 0, 2, 4, 6 };
        private static readonly float[] ResonanceGraceBonuses = { 0f, 0.10f, 0.20f, 0.35f };
        private static readonly float[] GreedyGoldMults = { 1.0f, 1.15f, 1.30f, 1.50f };
        private static readonly float[] EchoShieldValues = { 0f, 15f, 25f, 35f };
        private static readonly int[] EchoRerollCounts = { 0, 1, 1, 2 };

        private static MetaProfileData _data = new MetaProfileData();
        private static bool _loaded;
        private static bool _diskPersistenceEnabled = true;
        private static string _overrideFilePath;

        public static event Action OnMetaProfileChanged;

        public static int BloodRemnants { get { LoadIfNeeded(); return _data.bloodRemnants; } }
        public static int TotalRemnantsEarned { get { LoadIfNeeded(); return _data.totalRemnantsEarned; } }
        public static int HighestUnlockedOath { get { LoadIfNeeded(); return _data.highestUnlockedOath; } }
        public static int HighestClearedOath { get { LoadIfNeeded(); return _data.highestClearedOath; } }
        public static int TotalRunsPlayed { get { LoadIfNeeded(); return _data.totalRunsPlayed; } }
        public static int TotalVictories { get { LoadIfNeeded(); return _data.totalVictories; } }
        public static int TotalKillsCareer { get { LoadIfNeeded(); return _data.totalKillsCareer; } }
        public static bool TrueEndingUnlocked { get { LoadIfNeeded(); return _data.trueEndingUnlocked; } }
        public static bool HasClearedCampaign
        {
            get
            {
                LoadIfNeeded();
                return _data.totalVictories > 0 || _data.highestClearedOath >= 0 || IsCutsceneUnlocked(CutsceneId.EndingNormal);
            }
        }
        public static int DiscoveredLoreCount
        {
            get
            {
                LoadIfNeeded();
                int count = 0;
                for (int i = 0; i < _data.discoveredLoreTablets.Length; i++)
                {
                    if (_data.discoveredLoreTablets[i]) count++;
                }
                return count;
            }
        }

        public static bool IsLoreTabletDiscovered(int tabletIndex)
        {
            LoadIfNeeded();
            return tabletIndex >= 0 && tabletIndex < _data.discoveredLoreTablets.Length && _data.discoveredLoreTablets[tabletIndex];
        }

        public static bool MarkLoreTabletDiscovered(int tabletIndex)
        {
            LoadIfNeeded();
            if (tabletIndex < 0 || tabletIndex >= _data.discoveredLoreTablets.Length) return false;
            if (_data.discoveredLoreTablets[tabletIndex]) return false;
            _data.discoveredLoreTablets[tabletIndex] = true;
            Save();
            OnMetaProfileChanged?.Invoke();
            return true;
        }

        public static int UnlockedCutsceneCount
        {
            get
            {
                LoadIfNeeded();
                int count = 0;
                int limit = Mathf.Min(ActiveCutsceneCount, _data.unlockedCutscenes.Length);
                for (int i = 0; i < limit; i++)
                {
                    if (_data.unlockedCutscenes[i]) count++;
                }
                return count;
            }
        }

        public static bool IsCutsceneUnlocked(CutsceneId id)
        {
            LoadIfNeeded();
            int idx = (int)id;
            return idx >= 0 && idx < _data.unlockedCutscenes.Length && _data.unlockedCutscenes[idx];
        }

        public static bool MarkCutsceneUnlocked(CutsceneId id)
        {
            LoadIfNeeded();
            int idx = (int)id;
            if (idx < 0 || idx >= _data.unlockedCutscenes.Length) return false;
            if (_data.unlockedCutscenes[idx]) return false;
            _data.unlockedCutscenes[idx] = true;
            Save();
            OnMetaProfileChanged?.Invoke();
            return true;
        }

        // Derived Sanctum Modifiers (all 0 / 1.0x at Lv.0 to preserve M2-M6 baseline)
        public static float BonusMaxHp => LanternHpBonuses[GetUpgradeLevel(MetaUpgradeId.LanternCapacity)];
        public static float BonusAltarHpFloor => LanternAltarFloorBonuses[GetUpgradeLevel(MetaUpgradeId.LanternCapacity)];
        public static int BonusMaxAmmo => PouchAmmoBonuses[GetUpgradeLevel(MetaUpgradeId.BlackpowderPouch)];
        public static int StartingBloodDebtPerStage => ResonanceDebtBonuses[GetUpgradeLevel(MetaUpgradeId.AncientBloodResonance)];
        public static float BonusKillGraceSec => ResonanceGraceBonuses[GetUpgradeLevel(MetaUpgradeId.AncientBloodResonance)];
        public static float ChestGoldMultiplier => GreedyGoldMults[GetUpgradeLevel(MetaUpgradeId.GreedyHunter)];
        public static int BonusRemnantPerOpenedChest => GetUpgradeLevel(MetaUpgradeId.GreedyHunter) >= 3 ? 1 : 0;
        public static bool HasLastStandStageRefresh => GetUpgradeLevel(MetaUpgradeId.LastStandWill) >= 1;
        public static float LastStandBonusFloorFrac => GetUpgradeLevel(MetaUpgradeId.LastStandWill) >= 2 ? 0.10f : 0f;
        public static float LastStandPostShatterImmunitySec => GetUpgradeLevel(MetaUpgradeId.LastStandWill) >= 3 ? 2.0f : 0f;
        public static float StageStartShieldHp => EchoShieldValues[GetUpgradeLevel(MetaUpgradeId.SacredOilEcho)];
        public static int AltarRerollCount => EchoRerollCounts[GetUpgradeLevel(MetaUpgradeId.SacredOilEcho)];

        public static string ActiveFilePath =>
            !string.IsNullOrEmpty(_overrideFilePath)
                ? _overrideFilePath
                : Path.Combine(Application.persistentDataPath, DefaultFileName);

        public static void SetDiskPersistenceEnabledForTests(bool enabled)
        {
            _diskPersistenceEnabled = enabled;
        }

        public static void OverrideFilePathForTests(string path)
        {
            _overrideFilePath = path;
            _loaded = false;
        }

        public static void ResetProfileForTests()
        {
            _data = new MetaProfileData();
            _loaded = true;
            Save();
            OnMetaProfileChanged?.Invoke();
        }

        public static void LoadIfNeeded()
        {
            if (_loaded) return;
            _loaded = true;
            _data = new MetaProfileData();

            if (!_diskPersistenceEnabled)
            {
                return;
            }

            try
            {
                string path = ActiveFilePath;
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        MetaProfileData parsed = JsonUtility.FromJson<MetaProfileData>(json);
                        if (parsed != null)
                        {
                            _data = parsed;
                            SanitizeInPlace(_data);
                        }
                    }
                }
            }
            catch (Exception)
            {
                _data = new MetaProfileData();
            }
        }

        public static void Save()
        {
            LoadIfNeeded();
            if (!_diskPersistenceEnabled) return;

            try
            {
                string path = ActiveFilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tmpPath = path + ".tmp";
                string json = JsonUtility.ToJson(_data, true);
                File.WriteAllText(tmpPath, json);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tmpPath, path);
            }
            catch (Exception)
            {
                // Preserve runtime continuity even if persistent storage is locked
            }
        }

        public static int GetUpgradeLevel(MetaUpgradeId id)
        {
            LoadIfNeeded();
            int idx = (int)id;
            if (idx < 0 || idx >= UpgradeCount) return 0;
            return Mathf.Clamp(_data.upgradeLevels[idx], 0, MaxUpgradeLevel);
        }

        public static int GetNextUpgradeCost(MetaUpgradeId id)
        {
            int cur = GetUpgradeLevel(id);
            if (cur >= MaxUpgradeLevel) return 0;
            int idx = (int)id;
            if (idx < 0 || idx >= UpgradeCosts.Length) return 0;
            return UpgradeCosts[idx][cur];
        }

        public static bool TryBuyUpgrade(MetaUpgradeId id)
        {
            LoadIfNeeded();
            int idx = (int)id;
            if (idx < 0 || idx >= UpgradeCount) return false;
            int cur = _data.upgradeLevels[idx];
            if (cur >= MaxUpgradeLevel) return false;

            int cost = UpgradeCosts[idx][cur];
            if (_data.bloodRemnants < cost) return false;

            _data.bloodRemnants -= cost;
            _data.upgradeLevels[idx] = cur + 1;
            Save();
            OnMetaProfileChanged?.Invoke();
            return true;
        }

        public static int RefundAllUpgrades()
        {
            LoadIfNeeded();
            int refunded = 0;
            for (int i = 0; i < UpgradeCount; i++)
            {
                int lv = Mathf.Clamp(_data.upgradeLevels[i], 0, MaxUpgradeLevel);
                for (int step = 0; step < lv; step++)
                {
                    refunded += UpgradeCosts[i][step];
                }
                _data.upgradeLevels[i] = 0;
            }

            if (refunded > 0)
            {
                _data.bloodRemnants += refunded;
                Save();
                OnMetaProfileChanged?.Invoke();
            }
            return refunded;
        }

        public static bool IsRelicUnlockedInPool(RelicId id)
        {
            LoadIfNeeded();
            int idx = (int)id;
            if (idx < 3) return idx >= 0; // OverloadShatter, PiercingSilver, BoilingBloodwave always unlocked
            int newIdx = idx - 3;
            return newIdx >= 0 && newIdx < _data.unlockedNewRelics.Length && _data.unlockedNewRelics[newIdx];
        }

        public static int GetRelicUnlockCost(RelicId id)
        {
            switch (id)
            {
                case RelicId.BlackpowderShrapnel: return 80;
                case RelicId.CrimsonPhantomSpikes: return 100;
                case RelicId.ConsecratedOilAegis: return 120;
                default: return 0;
            }
        }

        public static bool TryUnlockRelicWithRemnants(RelicId id)
        {
            LoadIfNeeded();
            int newIdx = (int)id - 3;
            if (newIdx < 0 || newIdx >= _data.unlockedNewRelics.Length) return false;
            if (_data.unlockedNewRelics[newIdx]) return false;

            int cost = GetRelicUnlockCost(id);
            if (_data.bloodRemnants < cost) return false;

            _data.bloodRemnants -= cost;
            _data.unlockedNewRelics[newIdx] = true;
            Save();
            OnMetaProfileChanged?.Invoke();
            return true;
        }

        public static void GrantRemnants(int amount)
        {
            if (amount <= 0) return;
            LoadIfNeeded();
            _data.bloodRemnants += amount;
            _data.totalRemnantsEarned += amount;
            Save();
            OnMetaProfileChanged?.Invoke();
        }

        public static RunMetaSettlement SettleCompletedRun(in RunStatsSnapshot stats, bool isVictory, RunGameMode mode, int oathTier)
        {
            LoadIfNeeded();

            int cleanOath = mode == RunGameMode.FullThreeThemeRun
                ? Mathf.Clamp(oathTier, 0, BloodOathCatalog.MaxOathTier)
                : 0;
            BloodOathModifiers mods = BloodOathCatalog.GetModifiers(cleanOath);

            int baseRemnants = Mathf.Max(5, stats.TotalKills * 2 + stats.EliteKills * 8 + stats.DoorsBreached * 2 + stats.ChestsOpened * 3);
            int stageBonus = stats.StagesCleared * 20;
            int victoryBonus = isVictory
                ? (mode == RunGameMode.FullThreeThemeRun ? 60 : 20)
                : 0;
            int chestBonus = stats.ChestsOpened * BonusRemnantPerOpenedChest;

            int subtotal = baseRemnants + stageBonus + victoryBonus + chestBonus;
            int totalEarned = Mathf.Max(5, Mathf.RoundToInt(subtotal * mods.RemnantsRewardMultiplier));

            _data.totalRunsPlayed++;
            _data.totalKillsCareer += Mathf.Max(0, stats.TotalKills);
            _data.bloodRemnants += totalEarned;
            _data.totalRemnantsEarned += totalEarned;

            bool unlockedNewOath = false;
            int newlyUnlockedOath = _data.highestUnlockedOath;
            bool unlockedNewRelic = false;
            RelicId newlyUnlockedRelic = RelicId.BlackpowderShrapnel;
            bool unlockedTrueEnding = false;

            if (isVictory)
            {
                _data.totalVictories++;
                if (mode == RunGameMode.FullThreeThemeRun)
                {
                    if (cleanOath > _data.highestClearedOath)
                    {
                        _data.highestClearedOath = cleanOath;
                    }

                    if (cleanOath >= _data.highestUnlockedOath && _data.highestUnlockedOath < BloodOathCatalog.MaxOathTier)
                    {
                        _data.highestUnlockedOath = cleanOath + 1;
                        unlockedNewOath = true;
                        newlyUnlockedOath = _data.highestUnlockedOath;
                    }

                    // Clearing Oath 0 / 1 / 2 automatically unlocks new pool relics 3 / 4 / 5
                    if (cleanOath <= 2 && !_data.unlockedNewRelics[cleanOath])
                    {
                        _data.unlockedNewRelics[cleanOath] = true;
                        unlockedNewRelic = true;
                        newlyUnlockedRelic = (RelicId)(3 + cleanOath);
                    }

                    if (cleanOath >= BloodOathCatalog.MaxOathTier && !_data.trueEndingUnlocked)
                    {
                        _data.trueEndingUnlocked = true;
                        unlockedTrueEnding = true;
                    }
                }
            }

            Save();
            OnMetaProfileChanged?.Invoke();

            return new RunMetaSettlement
            {
                BaseRemnants = baseRemnants,
                StageBonusRemnants = stageBonus,
                VictoryBonusRemnants = victoryBonus,
                ChestBonusRemnants = chestBonus,
                OathMultiplier = mods.RemnantsRewardMultiplier,
                TotalRemnantsEarned = totalEarned,
                NewBalance = _data.bloodRemnants,
                UnlockedNewOath = unlockedNewOath,
                NewlyUnlockedOathTier = newlyUnlockedOath,
                UnlockedNewRelic = unlockedNewRelic,
                NewlyUnlockedRelicId = newlyUnlockedRelic,
                UnlockedTrueEnding = unlockedTrueEnding
            };
        }

        private static void SanitizeInPlace(MetaProfileData d)
        {
            d.schemaVersion = Mathf.Max(1, d.schemaVersion);
            d.bloodRemnants = Mathf.Max(0, d.bloodRemnants);
            d.totalRemnantsEarned = Mathf.Max(0, d.totalRemnantsEarned);
            d.highestUnlockedOath = Mathf.Clamp(d.highestUnlockedOath, 0, BloodOathCatalog.MaxOathTier);
            d.highestClearedOath = Mathf.Clamp(d.highestClearedOath, -1, BloodOathCatalog.MaxOathTier);

            if (d.upgradeLevels == null || d.upgradeLevels.Length != UpgradeCount)
            {
                var fixedLevels = new int[UpgradeCount];
                if (d.upgradeLevels != null)
                {
                    Array.Copy(d.upgradeLevels, fixedLevels, Mathf.Min(d.upgradeLevels.Length, UpgradeCount));
                }
                d.upgradeLevels = fixedLevels;
            }
            for (int i = 0; i < UpgradeCount; i++)
            {
                d.upgradeLevels[i] = Mathf.Clamp(d.upgradeLevels[i], 0, MaxUpgradeLevel);
            }

            if (d.unlockedNewRelics == null || d.unlockedNewRelics.Length != 3)
            {
                var fixedRelics = new bool[3];
                if (d.unlockedNewRelics != null)
                {
                    Array.Copy(d.unlockedNewRelics, fixedRelics, Mathf.Min(d.unlockedNewRelics.Length, 3));
                }
                d.unlockedNewRelics = fixedRelics;
            }

            if (d.discoveredLoreTablets == null || d.discoveredLoreTablets.Length != 3)
            {
                var fixedLore = new bool[3];
                if (d.discoveredLoreTablets != null)
                {
                    Array.Copy(d.discoveredLoreTablets, fixedLore, Mathf.Min(d.discoveredLoreTablets.Length, 3));
                }
                d.discoveredLoreTablets = fixedLore;
            }

            if (d.unlockedCutscenes == null || d.unlockedCutscenes.Length != 6)
            {
                var fixedCg = new bool[] { true, true, false, false, false, false };
                if (d.unlockedCutscenes != null)
                {
                    Array.Copy(d.unlockedCutscenes, fixedCg, Mathf.Min(d.unlockedCutscenes.Length, 6));
                }
                fixedCg[0] = true;
                fixedCg[1] = true;
                d.unlockedCutscenes = fixedCg;
            }
            else
            {
                d.unlockedCutscenes[0] = true;
                d.unlockedCutscenes[1] = true;
            }
        }
    }
}
