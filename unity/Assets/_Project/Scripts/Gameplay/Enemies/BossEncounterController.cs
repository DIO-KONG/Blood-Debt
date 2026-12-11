using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using UnityEngine;

namespace BloodDebt.Gameplay.Enemies
{
    /// <summary>
    /// Tracks the named Act Boss encounter inside the EliteArena chunk of each Act:
    /// Act I Crypt (Gavin, Warden of the Crypt), Act II Outer Wall (Warden of the Outer Portcullis),
    /// Act III Crimson Fortress (Konrad von Draken &amp; Archbishop Valerius). Drives top Boss HUD, Phase 2 summons/enrage, and gold bounty.
    /// </summary>
    public class BossEncounterController : MonoBehaviour
    {
        private readonly List<EnemyBase> _bossActors = new List<EnemyBase>(3);

        private ChunkStitcher _stitcher;
        private DualFormHFSM _player;
        private ThemeConfigSO _themeConfig;
        private ThemeId _themeId;

        private string _titleKey;
        private string _subtitleKey;
        private string _p2BarkKey;

        private float _arenaCenterX;
        private float _arenaMinX;
        private float _arenaMaxX;
        private float _arenaFloorY = 4f;
        private float _maxCombinedHp;

        private float _lastReportedHp = -1f;
        private float _lastReportedShield = -1f;
        private bool _lastReportedActive;
        private bool _lastReportedPhase2;

        public bool IsConfigured { get; private set; }
        public bool IsEncounterActive { get; private set; }
        public bool IsPhase2Triggered { get; private set; }
        public bool IsBossDefeated { get; private set; }
        public int TrackedBossCount => _bossActors.Count;
        public float MaxCombinedHp => _maxCombinedHp;
        public float CurrentCombinedHp
        {
            get
            {
                float hp = 0f;
                for (int i = 0; i < _bossActors.Count; i++)
                {
                    if (_bossActors[i] != null && _bossActors[i].IsAlive)
                    {
                        hp += Mathf.Max(0f, _bossActors[i].Hp);
                    }
                }
                return hp;
            }
        }

        public void ConfigureForStage(ThemeConfigSO themeConfig, ChunkStitcher stitcher, DualFormHFSM player)
        {
            _themeConfig = themeConfig;
            _themeId = themeConfig != null ? themeConfig.themeId : ThemeId.T01_OuterWall;
            _stitcher = stitcher;
            _player = player;

            _bossActors.Clear();
            IsConfigured = false;
            IsEncounterActive = false;
            IsPhase2Triggered = false;
            IsBossDefeated = false;
            _maxCombinedHp = 0f;
            _lastReportedHp = -1f;
            _lastReportedShield = -1f;
            _lastReportedActive = false;
            _lastReportedPhase2 = false;

            GameEventBus.RaiseBossEncounterStateChanged(false, string.Empty, string.Empty, 0f, 1f, 0f, false);

            if (_stitcher == null || _stitcher.ActiveChunks == null) return;

            ChunkDescriptor arenaDesc = null;
            for (int i = 0; i < _stitcher.ActiveChunks.Count; i++)
            {
                GameObject chunkGo = _stitcher.ActiveChunks[i];
                if (chunkGo == null) continue;
                var desc = chunkGo.GetComponent<ChunkDescriptor>();
                if (desc != null && desc.slotType == ChunkSlotType.EliteArena)
                {
                    arenaDesc = desc;
                    break;
                }
            }

            if (arenaDesc == null) return;

            _arenaMinX = arenaDesc.transform.position.x - 1f;
            _arenaMaxX = arenaDesc.transform.position.x + arenaDesc.widthCells + 1f;
            _arenaCenterX = arenaDesc.transform.position.x + arenaDesc.widthCells * 0.5f;
            _arenaFloorY = arenaDesc.transform.position.y + arenaDesc.socketFloorY;

            switch (_themeId)
            {
                case ThemeId.T03_AlchemicalCrypt:
                    _titleKey = "BOSS_T03_TITLE";
                    _subtitleKey = "BOSS_T03_SUBTITLE";
                    _p2BarkKey = "BOSS_T03_P2_BARK";
                    break;
                case ThemeId.T02_BloodFortress:
                    _titleKey = "BOSS_T02_TITLE";
                    _subtitleKey = "BOSS_T02_SUBTITLE";
                    _p2BarkKey = "BOSS_T02_P2_BARK";
                    break;
                default:
                    _titleKey = "BOSS_T01_TITLE";
                    _subtitleKey = "BOSS_T01_SUBTITLE";
                    _p2BarkKey = "BOSS_T01_P2_BARK";
                    break;
            }

            for (int i = 0; i < _stitcher.SpawnedEnemies.Count; i++)
            {
                GameObject eGo = _stitcher.SpawnedEnemies[i];
                if (eGo == null) continue;
                float ex = eGo.transform.position.x;
                if (ex < _arenaMinX || ex > _arenaMaxX) continue;

                EnemyBase enemy = eGo.GetComponent<EnemyBase>();
                if (enemy == null || enemy.Config == null) continue;

                string eid = enemy.Config.entityId;
                bool isBossMember = eid == "blood_knight" || (_themeId == ThemeId.T02_BloodFortress && eid == "blood_priest");
                if (!isBossMember) continue;

                float scaleFactor = eid == "blood_knight"
                    ? (_themeId == ThemeId.T02_BloodFortress ? 1.20f : 1.14f)
                    : 1.12f;
                Vector3 sc = eGo.transform.localScale;
                float sign = sc.x < 0f ? -1f : 1f;
                eGo.transform.localScale = new Vector3(sign * scaleFactor, scaleFactor, 1f);

                _bossActors.Add(enemy);
                _maxCombinedHp += enemy.MaxHp;
            }

            IsConfigured = _bossActors.Count > 0 && _maxCombinedHp > 0f;
        }

        private void Update()
        {
            if (!IsConfigured || IsBossDefeated) return;

            float hpSum = 0f;
            float shieldSum = 0f;
            int aliveCount = 0;

            for (int i = 0; i < _bossActors.Count; i++)
            {
                EnemyBase actor = _bossActors[i];
                if (actor != null && actor.IsAlive)
                {
                    aliveCount++;
                    hpSum += Mathf.Max(0f, actor.Hp);
                    shieldSum += Mathf.Max(0f, actor.CurrentBloodShield);
                }
            }

            if (aliveCount == 0)
            {
                CompleteBossDefeat();
                return;
            }

            bool playerNearby = _player != null && Mathf.Abs(_player.transform.position.x - _arenaCenterX) <= 17.5f;
            bool damaged = hpSum < _maxCombinedHp - 0.5f;
            if (!IsEncounterActive && (playerNearby || damaged))
            {
                IsEncounterActive = true;
            }

            if (!IsPhase2Triggered)
            {
                float threshold = _themeId == ThemeId.T02_BloodFortress ? 0.50f : 0.55f;
                bool halfHp = hpSum <= _maxCombinedHp * threshold;
                bool twinDown = _bossActors.Count > 1 && aliveCount < _bossActors.Count;
                if (halfHp || twinDown)
                {
                    TriggerPhase2();
                }
            }

            if (IsEncounterActive != _lastReportedActive ||
                IsPhase2Triggered != _lastReportedPhase2 ||
                !Mathf.Approximately(hpSum, _lastReportedHp) ||
                !Mathf.Approximately(shieldSum, _lastReportedShield))
            {
                _lastReportedActive = IsEncounterActive;
                _lastReportedPhase2 = IsPhase2Triggered;
                _lastReportedHp = hpSum;
                _lastReportedShield = shieldSum;

                string title = LocalizationService.Get(_titleKey);
                string subtitle = LocalizationService.Get(_subtitleKey);
                GameEventBus.RaiseBossEncounterStateChanged(
                    IsEncounterActive,
                    title,
                    subtitle,
                    hpSum,
                    _maxCombinedHp,
                    shieldSum,
                    IsPhase2Triggered);
            }
        }

        public void ForceTriggerPhase2ForTest()
        {
            if (!IsConfigured || IsPhase2Triggered || IsBossDefeated) return;
            IsEncounterActive = true;
            TriggerPhase2();
        }

        private void TriggerPhase2()
        {
            IsPhase2Triggered = true;
            for (int i = 0; i < _bossActors.Count; i++)
            {
                EnemyBase actor = _bossActors[i];
                if (actor != null && actor.IsAlive)
                {
                    float shieldFrac = _themeId == ThemeId.T02_BloodFortress ? 0.18f : 0.14f;
                    float spdMult = _themeId == ThemeId.T03_AlchemicalCrypt ? 1.22f : 1.28f;
                    actor.ApplyBloodPriestBuff(shieldFrac, spdMult, 10f);
                }
            }

            if (_stitcher != null)
            {
                if (_themeId == ThemeId.T03_AlchemicalCrypt)
                {
                    _stitcher.SpawnReinforcementEnemy("blood_thrall", new Vector3(_arenaMinX + 5.5f, _arenaFloorY, 0f), _themeConfig);
                    _stitcher.SpawnReinforcementEnemy("blood_thrall", new Vector3(_arenaMaxX - 5.5f, _arenaFloorY, 0f), _themeConfig);
                }
                else if (_themeId == ThemeId.T01_OuterWall)
                {
                    _stitcher.SpawnReinforcementEnemy("blood_thrall", new Vector3(_arenaMinX + 6.0f, _arenaFloorY, 0f), _themeConfig);
                    _stitcher.SpawnReinforcementEnemy("blood_bat", new Vector3(_arenaCenterX - 3.5f, _arenaFloorY + 4.5f, 0f), _themeConfig);
                    _stitcher.SpawnReinforcementEnemy("blood_bat", new Vector3(_arenaCenterX + 3.5f, _arenaFloorY + 4.5f, 0f), _themeConfig);
                }
                else if (_themeId == ThemeId.T02_BloodFortress)
                {
                    _stitcher.SpawnReinforcementEnemy("blood_bat", new Vector3(_arenaCenterX - 3.5f, _arenaFloorY + 4.5f, 0f), _themeConfig);
                    _stitcher.SpawnReinforcementEnemy("blood_bat", new Vector3(_arenaCenterX + 3.5f, _arenaFloorY + 4.5f, 0f), _themeConfig);
                }
            }

            GameEventBus.RaisePromptChanged(LocalizationService.Get(_p2BarkKey), 3.0f);
        }

        private void CompleteBossDefeat()
        {
            IsBossDefeated = true;
            IsEncounterActive = false;
            GameEventBus.RaiseBossEncounterStateChanged(false, string.Empty, string.Empty, 0f, _maxCombinedHp, 0f, IsPhase2Triggered);

            if (_player != null)
            {
                _player.GrantGoldForTest(50);
            }
            GameEventBus.RaisePromptChanged(
                LocalizationService.Format("BOSS_DEFEATED_FMT", LocalizationService.Get(_titleKey), 50),
                3.4f);
        }
    }
}
