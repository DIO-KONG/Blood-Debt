using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    public enum HunterChestState
    {
        Closed = 0,
        Opened = 1,
        Smashed = 2
    }

    /// <summary>
    /// Hunter chest: Mordecai opens safely with [E] for Gold + 25% HP + 3 Silver Bullets;
    /// Viego contact or claw swings smash it to splinters with 0 loot.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class HunterChest : MonoBehaviour, IInteractable
    {
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openedSprite;
        [SerializeField] private Sprite smashedSprite;
        [SerializeField] private bool isGreedTier;

        private SpriteRenderer _sr;
        private int _chestSeed;

        public HunterChestState State { get; private set; } = HunterChestState.Closed;
        public bool IsGreedTier => isGreedTier;
        public int ChestSeed => _chestSeed;

        public InteractableKind Kind => InteractableKind.HunterChest;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            gameObject.layer = BloodDebtConstants.LayerInteractable;
        }

        public void ConfigureAssets(Sprite closed, Sprite opened, Sprite smashed)
        {
            closedSprite = closed;
            openedSprite = opened;
            smashedSprite = smashed;
        }

        public void ConfigureTier(bool greed)
        {
            isGreedTier = greed;
        }

        public void ConfigureTierAndSeed(bool greed, int deterministicSeed)
        {
            isGreedTier = greed;
            _chestSeed = deterministicSeed;
        }

        public void ResetChest()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            State = HunterChestState.Closed;
            if (closedSprite != null) _sr.sprite = closedSprite;
            SetGlintActive(true);
        }

        public bool CanInteract(PlayerForm form)
        {
            return State == HunterChestState.Closed && form == PlayerForm.Mordecai;
        }

        public string GetPromptText(PlayerForm form)
        {
            if (State != HunterChestState.Closed) return string.Empty;
            return form == PlayerForm.Mordecai
                ? LocalizationService.Get("PROMPT_CHEST_OPEN")
                : LocalizationService.Get("PROMPT_CHEST_SMASH_WARN");
        }

        public void Interact(IPlayerInteractionContext player)
        {
            if (player == null || State != HunterChestState.Closed || player.CurrentForm != PlayerForm.Mordecai)
            {
                return;
            }

            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            State = HunterChestState.Opened;
            if (openedSprite != null)
            {
                _sr.sprite = openedSprite;
            }
            SetGlintActive(false);

            int seed = _chestSeed != 0
                ? _chestSeed
                : Mathf.RoundToInt(transform.position.x * 100f) ^ Mathf.RoundToInt(transform.position.y * 31f);
            var rng = new System.Random(seed);
            int rawGold = isGreedTier ? (50 + rng.Next(0, 21)) : (30 + rng.Next(0, 21));
            int gold = Mathf.RoundToInt(rawGold * MetaSaveService.ChestGoldMultiplier);

            player.GrantChestRewards(gold, 0.25f, true);
            GameEventBus.RaiseChestOpened(isGreedTier);
            if (isGreedTier)
            {
                player.GrantGreedChestRelicOrGold(seed ^ 0x5A17, 40);
            }
            else
            {
                GameEventBus.RaisePromptChanged(LocalizationService.Format("PROMPT_CHEST_OPENED", gold), 2.4f);
            }
        }

        public bool TrySmash()
        {
            if (State != HunterChestState.Closed)
            {
                return false;
            }

            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            State = HunterChestState.Smashed;
            if (smashedSprite != null)
            {
                _sr.sprite = smashedSprite;
            }
            SetGlintActive(false);

            GameEventBus.RaiseChestSmashed();
            CombatFeedbackBus.RaiseCombatHit(new HitContext
            {
                Point = (Vector2)transform.position + new Vector2(0f, 0.35f),
                Direction = Vector2.right,
                Kind = AttackKind.ViegoClaw,
                Outcome = DamageOutcome.Hit,
                IsElite = false,
                ShieldBroken = false,
                HitstopSec = 0.02f,
                ImpulseForce = 0.30f
            });
            GameEventBus.RaisePromptChanged(LocalizationService.Get("PROMPT_CHEST_SMASHED"), 2.4f);
            return true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TrySmashIfViego(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TrySmashIfViego(other);
        }

        private void TrySmashIfViego(Collider2D other)
        {
            if (State != HunterChestState.Closed || other == null)
            {
                return;
            }

            IPlayerInteractionContext ctx = other.GetComponentInParent<IPlayerInteractionContext>();
            if (ctx != null && ctx.CurrentForm == PlayerForm.Viego)
            {
                TrySmash();
            }
        }

        private void SetGlintActive(bool active)
        {
            Transform tf = transform.Find("ChestGlintLight");
            if (tf != null)
            {
                tf.gameObject.SetActive(active);
            }
        }
    }
}
