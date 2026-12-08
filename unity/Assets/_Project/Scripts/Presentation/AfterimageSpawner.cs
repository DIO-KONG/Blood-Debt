using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Samples the active player SpriteRenderer at 0.045s intervals during Viego Dash,
    /// awakened Viego sprint (N >= 8), and Mordecai Roll to emit pooled fading trail silhouettes.
    /// </summary>
    public class AfterimageSpawner : MonoBehaviour
    {
        [SerializeField] private DualFormHFSM player;
        [SerializeField] private BloodDebtSystem bloodDebt;
        [SerializeField] private PoolManager poolManager;
        [SerializeField] private AfterimageGhost ghostPrefab;
        [SerializeField] private float sampleIntervalSec = 0.045f;
        [SerializeField] private float ghostDurationSec = 0.22f;

        private SpriteRenderer _mordecaiSr;
        private SpriteRenderer _viegoSr;
        private float _spawnTimerSec;

        public int TotalSpawnedGhosts { get; private set; }

        private void Awake()
        {
            ResolveReferences();
        }

        public void Configure(DualFormHFSM playerHfsm, PoolManager pool, AfterimageGhost prefab)
        {
            player = playerHfsm;
            poolManager = pool;
            ghostPrefab = prefab;
            ResolveReferences();
        }

        private void ResolveReferences()
        {
            if (player == null) player = FindAnyObjectByType<DualFormHFSM>();
            if (poolManager == null) poolManager = FindAnyObjectByType<PoolManager>();
            if (player != null)
            {
                if (bloodDebt == null) bloodDebt = player.GetComponent<BloodDebtSystem>();
                Transform mTf = player.transform.Find("MordecaiVisual");
                Transform vTf = player.transform.Find("ViegoVisual");
                if (mTf != null) _mordecaiSr = mTf.GetComponent<SpriteRenderer>();
                if (vTf != null) _viegoSr = vTf.GetComponent<SpriteRenderer>();
            }
        }

        private void Update()
        {
            if (player == null || ghostPrefab == null) return;
            if (player.CurrentRunPhase != RunPhase.Playing || !player.IsAlive) return;

            bool isViegoDash = player.CurrentForm == PlayerForm.Viego && player.CurrentState == PlayerActionState.Dash;
            bool isViegoFastRun = player.CurrentForm == PlayerForm.Viego &&
                                  player.CurrentState == PlayerActionState.Run &&
                                  bloodDebt != null &&
                                  bloodDebt.IsAwakened;
            bool isMordecaiRoll = player.CurrentForm == PlayerForm.Mordecai &&
                                  (player.CurrentState == PlayerActionState.Roll || player.CurrentState == PlayerActionState.FallToRoll);

            if (!isViegoDash && !isViegoFastRun && !isMordecaiRoll)
            {
                _spawnTimerSec = 0f;
                return;
            }

            _spawnTimerSec -= Time.deltaTime;
            if (_spawnTimerSec > 0f)
            {
                return;
            }
            _spawnTimerSec = sampleIntervalSec;

            SpriteRenderer sourceSr = player.CurrentForm == PlayerForm.Viego ? _viegoSr : _mordecaiSr;
            if (sourceSr == null || sourceSr.sprite == null) return;

            AfterimageGhost ghost = poolManager != null
                ? poolManager.Spawn(ghostPrefab, sourceSr.transform.position, Quaternion.identity)
                : Instantiate(ghostPrefab, sourceSr.transform.position, Quaternion.identity);
            if (ghost == null) return;

            Color startCol = player.CurrentForm == PlayerForm.Viego
                ? new Color(0.96f, 0.14f, 0.28f, isViegoDash ? 0.68f : 0.45f)
                : new Color(0.75f, 0.82f, 0.95f, 0.38f);
            Color endCol = player.CurrentForm == PlayerForm.Viego
                ? new Color(0.26f, 0.04f, 0.18f, 0f)
                : new Color(0.20f, 0.24f, 0.34f, 0f);

            TotalSpawnedGhosts++;
            ghost.Activate(
                sourceSr.sprite,
                sourceSr.transform.position,
                sourceSr.transform.lossyScale,
                startCol,
                endCol,
                isViegoDash ? ghostDurationSec : ghostDurationSec * 0.78f,
                poolManager,
                ghostPrefab);
        }
    }
}
