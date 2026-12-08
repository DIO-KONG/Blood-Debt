using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    /// <summary>
    /// Hunter Chest (1x0.75u): Mordecai [E] opens cleanly for Gold + 25% HP + 3 ammo refill.
    /// Viego touching an unopened chest smashes it for zero reward.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class HunterChest : MonoBehaviour, IInteractable, IShatterableChest
    {
        public enum ChestState { Closed = 0, Opened = 1, Smashed = 2 }

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openedSprite;
        [SerializeField] private Sprite smashedSprite;
        [SerializeField] private bool isGreedVault;
        [SerializeField] private int standardGoldReward = 40;
        [SerializeField] private int greedGoldReward = 60;
        [SerializeField] private float healFraction = 0.25f;

        public ChestState CurrentState { get; private set; } = ChestState.Closed;
        public bool IsClosed => CurrentState == ChestState.Closed;
        public bool IsGreedVault => isGreedVault;
        public string PromptText => IsClosed ? "[E] Open Hunter Chest" : string.Empty;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            gameObject.layer = BloodDebtConstants.LayerInteractable;
            if (!isGreedVault && gameObject.name.Contains("greed"))
            {
                isGreedVault = true;
            }
            if (closedSprite != null && spriteRenderer != null)
            {
                spriteRenderer.sprite = closedSprite;
            }
        }

        public void SetSprites(Sprite closed, Sprite opened, Sprite smashed)
        {
            closedSprite = closed;
            openedSprite = opened;
            smashedSprite = smashed;
            if (spriteRenderer != null && closedSprite != null && IsClosed)
            {
                spriteRenderer.sprite = closedSprite;
            }
        }

        public bool CanInteract(PlayerForm form)
        {
            return IsClosed && form == PlayerForm.Mordecai;
        }

        public void Interact(GameObject actor, PlayerForm form)
        {
            if (!IsClosed || form != PlayerForm.Mordecai) return;

            CurrentState = ChestState.Opened;
            if (spriteRenderer != null && openedSprite != null)
            {
                spriteRenderer.sprite = openedSprite;
            }

            int gold = isGreedVault ? greedGoldReward : standardGoldReward;
            var receiver = actor != null ? actor.GetComponent<IPlayerRewardReceiver>() : null;
            receiver?.GrantChestReward(gold, healFraction, refillAmmo: true);

            GameEventBus.RaiseChestOpened(transform.position, gold, isGreedVault);
            GameEventBus.RaiseInteractPromptChanged(string.Empty);
        }

        public void SmashByViego()
        {
            if (!IsClosed) return;

            CurrentState = ChestState.Smashed;
            if (spriteRenderer != null && smashedSprite != null)
            {
                spriteRenderer.sprite = smashedSprite;
            }

            GameEventBus.RaiseChestSmashed(transform.position);
            GameEventBus.RaiseInteractPromptChanged(string.Empty);
            CombatFeedbackBus.RaiseHit(new HitContext
            {
                Point = transform.position + Vector3.up * 0.4f,
                Direction = Vector2.right,
                Kind = AttackKind.ViegoDashBreach,
                HitstopSec = 0f,
                ImpulseStrength = 0.25f
            });
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsClosed || other == null) return;
            var formProvider = other.GetComponent<IPlayerFormProvider>() ?? other.GetComponentInParent<IPlayerFormProvider>();
            if (formProvider != null && formProvider.CurrentForm == PlayerForm.Viego)
            {
                SmashByViego();
            }
        }
    }
}
