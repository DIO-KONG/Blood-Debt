using System;
using UnityEngine;

namespace BloodDebt.Core
{
    public enum PlayerForm
    {
        Mordecai = 0,
        Viego = 1
    }

    public enum AttackKind
    {
        MordecaiSwordA = 0,
        MordecaiSwordB = 1,
        MordecaiFlintlock = 2,
        ViegoClaw1 = 3,
        ViegoClaw2 = 4,
        ViegoClaw3 = 5,
        ViegoDashBreach = 6,
        EnemyMelee = 7,
        EnemyProjectile = 8,
        HazardSpike = 9
    }

    public enum RunState
    {
        Playing = 0,
        StageCleared = 1,
        Defeated = 2
    }

    [Serializable]
    public struct DamageInfo
    {
        public float Amount;
        public Vector2 HitPoint;
        public Vector2 HitDirection;
        public Vector2 Knockback;
        public AttackKind Kind;
        public bool BreaksShield;
        public bool IsPlayerSource;
        public bool FromViego;
        public GameObject Instigator;
    }

    [Serializable]
    public struct DamageResult
    {
        public bool WasHit;
        public bool WasBlocked;
        public bool Killed;
        public bool TargetIsElite;
        public bool TargetIsHeavyArmor;
        public float ActualDamage;
        public int BloodDebtReward;
    }

    [Serializable]
    public struct HitContext
    {
        public Vector2 Point;
        public Vector2 Direction;
        public AttackKind Kind;
        public bool Killed;
        public bool Blocked;
        public bool IsElite;
        public bool ShieldBroken;
        public float HitstopSec;
        public float ImpulseStrength;
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        bool IsElite { get; }
        bool IsHeavyArmor { get; }
        DamageResult ApplyDamage(in DamageInfo info);
    }

    public interface IBreakableDoor
    {
        bool IsBroken { get; }
        bool TryShatter(Vector2 dashDirection);
        void NotifyBlockedByMordecai();
    }

    public interface IInteractable
    {
        string PromptText { get; }
        bool CanInteract(PlayerForm form);
        void Interact(GameObject actor, PlayerForm form);
    }

    public interface IShatterableChest
    {
        bool IsClosed { get; }
        void SmashByViego();
    }

    public interface IPlayerRewardReceiver
    {
        void GrantChestReward(int gold, float healFraction, bool refillAmmo);
        void OnAltarRekindle(float minHealthFraction);
    }

    public interface IPlayerFormProvider
    {
        PlayerForm CurrentForm { get; }
    }

    public interface ITimeScalable
    {
        void OnLocalTimeScaleChanged(float worldScale);
    }

    public interface IStageController
    {
        void RestartStage();
    }

    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }
}
