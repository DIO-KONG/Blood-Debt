using BloodDebt.Core;
using BloodDebt.Gameplay.Input;
using BloodDebt.Level;
using UnityEngine;

namespace BloodDebt.Gameplay.Player
{
    /// <summary>
    /// Coordinates Theme 01 stage construction, player spawn/restart, and LocalTimeScaleService real-time ticking.
    /// </summary>
    public class RunSessionController : MonoBehaviour
    {
        [SerializeField] private ChunkStitcher chunkStitcher;
        [SerializeField] private DualFormHFSM player;
        [SerializeField] private PlayerInputStateMachine playerInput;

        public ChunkStitcher Stitcher => chunkStitcher;
        public DualFormHFSM Player => player;

        private void Awake()
        {
            if (chunkStitcher == null) chunkStitcher = FindAnyObjectByType<ChunkStitcher>();
            if (player == null) player = FindAnyObjectByType<DualFormHFSM>();
            if (playerInput == null && player != null) playerInput = player.GetComponent<PlayerInputStateMachine>();
        }

        private void Start()
        {
            StartOrRestartRun();
        }

        public void Configure(ChunkStitcher stitcher, DualFormHFSM playerHfsm)
        {
            chunkStitcher = stitcher;
            player = playerHfsm;
            playerInput = playerHfsm != null ? playerHfsm.GetComponent<PlayerInputStateMachine>() : null;
        }

        public void StartOrRestartRun()
        {
            LocalTimeScaleService.Reset();
            Time.timeScale = 1.0f;

            if (chunkStitcher != null)
            {
                chunkStitcher.BuildStage();
            }

            if (player != null)
            {
                Vector3 spawnPos = chunkStitcher != null ? chunkStitcher.PlayerSpawnPosition : new Vector3(4.5f, 4.0f, 0f);
                player.ResetRunAtSpawn(spawnPos);
            }

            GameEventBus.RaisePromptChanged(
                "M2 垂直切片：[A/D] 移动 · [W/Space] 跳 · [S+Space] 下穿平台 · [J/LMB] 短剑回弹 · [K/RMB] 银弹 · [F] 摔灯变身 · [Shift/L] 血影破门",
                5.0f);
        }

        private void Update()
        {
            LocalTimeScaleService.Tick(Time.deltaTime);

            if (playerInput != null && player != null &&
                player.CurrentRunPhase != RunPhase.Playing &&
                playerInput.TryConsume(PlayerInputCommand.Restart))
            {
                StartOrRestartRun();
            }
        }
    }
}
