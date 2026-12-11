using UnityEngine;

namespace BloodDebt.Core
{
    public enum PlayerForm
    {
        Mordecai = 0,
        Viego = 1
    }

    public enum PlayerActionState
    {
        Idle = 0,
        Run = 1,
        Jump = 2,
        FallIdle = 3,
        Land = 4,
        Roll = 5,
        FallToRoll = 6,
        Dash = 7,
        SlashA = 8,
        SlashB = 9,
        Shoot = 10,
        Reload = 11,
        Claw1 = 12,
        Claw2 = 13,
        Claw3 = 14,
        Interact = 15,
        Transform = 16,
        Roar = 17,
        Hit = 18,
        Death = 19
    }

    public enum RelicId
    {
        OverloadShatter = 0,
        PiercingSilver = 1,
        BoilingBloodwave = 2,
        BlackpowderShrapnel = 3,
        CrimsonPhantomSpikes = 4,
        ConsecratedOilAegis = 5
    }

    public enum MetaUpgradeId
    {
        LanternCapacity = 0,
        BlackpowderPouch = 1,
        AncientBloodResonance = 2,
        GreedyHunter = 3,
        LastStandWill = 4,
        SacredOilEcho = 5
    }

    public enum RunGameMode
    {
        FullThreeThemeRun = 0,
        SingleStageShowcase = 1
    }

    public enum AttackKind
    {
        MordecaiSword = 0,
        MordecaiFlintlock = 1,
        ViegoClaw = 2,
        EnemyMelee = 3,
        EnemyProjectile = 4,
        HazardSpike = 5,
        RelicOverloadShatter = 6,
        RelicBoilingBloodwave = 7,
        RelicBurningZone = 8,
        HazardExplosion = 9,
        HazardFlame = 10,
        HazardAcid = 11
    }

    public enum DamageOutcome
    {
        IgnoredInvulnerable = 0,
        BlockedClang = 1,
        Hit = 2,
        Killed = 3
    }

    public enum InteractableKind
    {
        HunterChest = 0,
        SacredAltar = 1,
        LoreTablet = 2
    }

    public enum CutsceneId
    {
        MenuLoop = 0,
        Opening = 1,
        Act2Fortress = 2,
        Act3Crypt = 3,
        EndingNormal = 4,
        EndingTrue = 5
    }

    public enum RunPhase
    {
        Playing = 0,
        Victory = 1,
        Defeat = 2,
        AltarSanctuary = 3
    }

    public enum PlayerInputCommand
    {
        Jump = 0,
        PrimaryAttack = 1,
        SecondaryAttack = 2,
        DodgeDash = 3,
        ShatterLantern = 4,
        Interact = 5,
        Restart = 6
    }

    public struct DamageRequest
    {
        public float Amount;
        public Vector2 HitPoint;
        public Vector2 HitDirection;
        public AttackKind Kind;
        public int BloodDebtStacks;
        public bool CanBreakFrontShield;
        public float HitstopSec;
        public float KnockbackSpeed;
    }

    public struct DamageReport
    {
        public DamageOutcome Outcome;
        public float AppliedDamage;
        public bool TargetIsElite;
        public bool TargetIsHighArmor;
        public bool GrantsMajorKillHeal;
        public bool ShieldWasBroken;
        public int BloodDebtReward;
        public int GoldReward;
        public int AmmoReward;
    }

    public struct HitContext
    {
        public Vector2 Point;
        public Vector2 Direction;
        public AttackKind Kind;
        public DamageOutcome Outcome;
        public bool IsElite;
        public bool ShieldBroken;
        public float HitstopSec;
        public float ImpulseForce;
        public float AppliedDamage;
        public int BloodDebtReward;
        public string SourceOrTargetId;
    }

    public struct RunStatsSnapshot
    {
        public float ElapsedSec;
        public int TotalKills;
        public int EliteKills;
        public int HighestBloodDebt;
        public int CurrentKillStreak;
        public int BestKillStreak;
        public int DoorsBreached;
        public int ChestsOpened;
        public int ChestsSmashed;
        public int TotalGoldEarned;
        public int StagesCleared;
        public string KilledBySourceKey;
    }

    public struct BloodOathModifiers
    {
        public int OathTier;
        public float EnemyHpMultiplier;
        public float EnemyDamageMultiplier;
        public float EnemyWindupMultiplier;
        public float DrainRateMultiplier;
        public int ForgeCostPenaltyGold;
        public float AltarHealFloorOverride;
        public float AmbientDarknessMultiplier;
        public float RemnantsRewardMultiplier;
    }

    public struct RunMetaSettlement
    {
        public int BaseRemnants;
        public int StageBonusRemnants;
        public int VictoryBonusRemnants;
        public int ChestBonusRemnants;
        public float OathMultiplier;
        public int TotalRemnantsEarned;
        public int NewBalance;
        public bool UnlockedNewOath;
        public int NewlyUnlockedOathTier;
        public bool UnlockedNewRelic;
        public RelicId NewlyUnlockedRelicId;
        public bool UnlockedTrueEnding;
    }

    public struct DoorBreachContext
    {
        public Vector2 Position;
        public float DirectionX;
        public float DilationScale;
        public float DilationDurationSec;
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        DamageReport ReceiveDamage(in DamageRequest request);
    }

    public interface IPlayerInteractionContext
    {
        PlayerForm CurrentForm { get; }
        void GrantChestRewards(int gold, float healFraction, bool refillAmmo);
        void GrantGreedChestRelicOrGold(int deterministicRollSeed, int fallbackBonusGold);
        void RekindleAtAltar(ThemeId completedTheme);
    }

    public interface IInteractable
    {
        InteractableKind Kind { get; }
        bool CanInteract(PlayerForm form);
        string GetPromptText(PlayerForm form);
        void Interact(IPlayerInteractionContext player);
    }

    public interface IEnemySpawnInitializable
    {
        void ApplyConfigOverride(EnemyConfigSO configOverride);
        void ApplyThemeMaxHp(float maxHpOverride);
        void ApplyOathModifiers(float hpMultiplier, float damageMultiplier, float windupMultiplier);
    }
}
