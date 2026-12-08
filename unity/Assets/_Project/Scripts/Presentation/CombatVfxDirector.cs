using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Spawns dual-palette procedural pixel VFX sequences (muzzle flash, gunsmoke, silver piercing beam,
    /// sword slash, blood claws, shatter ring, and impact sparks) from PoolManager.
    /// </summary>
    public class CombatVfxDirector : MonoBehaviour
    {
        [SerializeField] private PoolManager poolManager;
        [SerializeField] private DualFormHFSM player;
        [SerializeField] private PixelVfxInstance vfxPrefab;

        [Header("Procedural VFX Sprite Strips")]
        [SerializeField] private Sprite[] muzzleFlashFrames;
        [SerializeField] private Sprite[] gunsmokeFrames;
        [SerializeField] private Sprite[] swordSlashFrames;
        [SerializeField] private Sprite[] bloodClawFrames;
        [SerializeField] private Sprite[] shatterRingFrames;
        [SerializeField] private Sprite[] piercingBeamFrames;
        [SerializeField] private Sprite[] hitSparkFrames;

        private PlayerActionState _lastPlayerAction = PlayerActionState.Idle;

        public int TotalVfxSpawned { get; private set; }

        private void Awake()
        {
            if (poolManager == null) poolManager = FindAnyObjectByType<PoolManager>();
            if (player == null) player = FindAnyObjectByType<DualFormHFSM>();
        }

        public void Configure(
            PoolManager pool,
            DualFormHFSM playerHfsm,
            PixelVfxInstance prefab,
            Sprite[] muzzle,
            Sprite[] smoke,
            Sprite[] sword,
            Sprite[] claw,
            Sprite[] shatter,
            Sprite[] beam,
            Sprite[] spark)
        {
            poolManager = pool;
            player = playerHfsm;
            vfxPrefab = prefab;
            muzzleFlashFrames = muzzle;
            gunsmokeFrames = smoke;
            swordSlashFrames = sword;
            bloodClawFrames = claw;
            shatterRingFrames = shatter;
            piercingBeamFrames = beam;
            hitSparkFrames = spark;
        }

        private void OnEnable()
        {
            CombatFeedbackBus.OnFlintlockFired += HandleFlintlockFired;
            CombatFeedbackBus.OnCombatHit += HandleCombatHit;
            GameEventBus.OnLanternShattered += HandleLanternShattered;
        }

        private void OnDisable()
        {
            CombatFeedbackBus.OnFlintlockFired -= HandleFlintlockFired;
            CombatFeedbackBus.OnCombatHit -= HandleCombatHit;
            GameEventBus.OnLanternShattered -= HandleLanternShattered;
        }

        private void Update()
        {
            if (player == null) player = FindAnyObjectByType<DualFormHFSM>();
            if (player == null) return;

            PlayerActionState cur = player.CurrentState;
            if (cur != _lastPlayerAction)
            {
                _lastPlayerAction = cur;
                int facing = player.transform.localScale.x < 0f ? -1 : 1;
                if (player.TryGetComponent(out PlayerController2D motor))
                {
                    facing = motor.FacingDirection;
                }

                if (cur == PlayerActionState.SlashA || cur == PlayerActionState.SlashB)
                {
                    Vector3 arcPos = player.transform.position + new Vector3(facing * 0.95f, 1.0f, 0f);
                    float flipY = cur == PlayerActionState.SlashB ? -1f : 1f;
                    Color slashCol = new Color(0.88f, 0.90f, 0.95f, 0.80f);
                    SpawnVfx(swordSlashFrames, arcPos, new Vector3(facing * 1.05f, flipY * 1.05f, 1f), 0f, 26f, slashCol, new Color(slashCol.r, slashCol.g, slashCol.b, 0.15f), Vector2.zero, false, 6);
                }
                else if (cur == PlayerActionState.Claw1 || cur == PlayerActionState.Claw2 || cur == PlayerActionState.Claw3)
                {
                    Vector3 arcPos = player.transform.position + new Vector3(facing * 1.15f, 1.05f, 0f);
                    float flipY = cur == PlayerActionState.Claw2 ? -1f : 1f;
                    float sc = cur == PlayerActionState.Claw3 ? 1.25f : 1.05f;
                    Color clawCol = new Color(0.95f, 0.85f, 0.88f, 0.80f);
                    SpawnVfx(bloodClawFrames, arcPos, new Vector3(facing * sc, flipY * sc, 1f), 0f, 24f, clawCol, new Color(clawCol.r, clawCol.g, clawCol.b, 0.15f), new Vector2(facing * 0.8f, 0f), false, 7);
                }
            }
        }

        private void HandleFlintlockFired(Vector2 muzzlePos, Vector2 dir)
        {
            float signX = dir.x < 0f ? -1f : 1f;
            Vector3 pos = new Vector3(muzzlePos.x, muzzlePos.y, 0f);
            SpawnVfx(muzzleFlashFrames, pos, new Vector3(signX, 1f, 1f), 0f, 34f, new Color(1f, 0.94f, 0.86f, 0.80f), new Color(1f, 0.8f, 0.6f, 0.12f), Vector2.zero, false, 8);
            SpawnVfx(gunsmokeFrames, pos + new Vector3(signX * 0.25f, 0.05f, 0f), new Vector3(signX, 1f, 1f), 0f, 18f, new Color(0.76f, 0.78f, 0.84f, 0.38f), new Color(0.55f, 0.58f, 0.65f, 0f), new Vector2(signX * 1.2f, 0.45f), true, 4);

            if (player != null && player.RelicInventory != null && player.RelicInventory.GetLevel(RelicId.PiercingSilver) > 0)
            {
                Vector3 beamPos = pos + new Vector3(signX * 4.5f, 0f, 0f);
                SpawnVfx(piercingBeamFrames, beamPos, new Vector3(signX * 4.5f, 1.1f, 1f), 0f, 24f, new Color(0.88f, 0.94f, 1f, 0.72f), new Color(0.72f, 0.86f, 1f, 0.08f), Vector2.zero, false, 7);
            }
        }

        private void HandleCombatHit(HitContext ctx)
        {
            Vector3 pos = new Vector3(ctx.Point.x, ctx.Point.y, 0f);
            Color startCol = ctx.Outcome == DamageOutcome.BlockedClang
                ? new Color(0.88f, 0.85f, 0.66f, 0.72f)
                : (ctx.Kind == AttackKind.MordecaiFlintlock || ctx.Kind == AttackKind.MordecaiSword
                    ? new Color(0.95f, 0.80f, 0.60f, 0.72f)
                    : new Color(0.92f, 0.20f, 0.30f, 0.74f));
            Color endCol = new Color(startCol.r, startCol.g, startCol.b, 0.10f);
            float sc = ctx.Outcome == DamageOutcome.Killed ? 1.20f : 0.92f;
            float angle = (ctx.Point.x * 57f) % 90f;
            SpawnVfx(hitSparkFrames, pos, new Vector3(sc, sc, 1f), angle, 28f, startCol, endCol, Vector2.zero, true, 9);
        }

        private void HandleLanternShattered(int stacks, bool isForcedLastStand)
        {
            if (player == null) player = FindAnyObjectByType<DualFormHFSM>();
            Vector3 pos = player != null ? player.transform.position + new Vector3(0f, 0.95f, 0f) : Vector3.zero;
            float sc = stacks >= 8 ? 1.45f : 1.05f;
            SpawnVfx(shatterRingFrames, pos, new Vector3(sc, sc, 1f), 0f, 22f, new Color(0.95f, 0.90f, 0.92f, 0.80f), new Color(0.85f, 0.25f, 0.30f, 0.12f), Vector2.zero, false, 10);
        }

        private void SpawnVfx(
            Sprite[] frames,
            Vector3 pos,
            Vector3 scale,
            float rotDeg,
            float fps,
            Color startCol,
            Color endCol,
            Vector2 drift,
            bool useWorldTime,
            int sortingOrder)
        {
            if (vfxPrefab == null || frames == null || frames.Length == 0) return;
            PixelVfxInstance inst = poolManager != null
                ? poolManager.Spawn(vfxPrefab, pos, Quaternion.identity)
                : Instantiate(vfxPrefab, pos, Quaternion.identity);
            if (inst == null) return;

            TotalVfxSpawned++;
            inst.Play(frames, pos, scale, rotDeg, fps, startCol, endCol, drift, useWorldTime, sortingOrder, poolManager, vfxPrefab);
        }
    }
}
