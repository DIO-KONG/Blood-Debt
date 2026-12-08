using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Level
{
    /// <summary>
    /// End-of-stage Sacred Oil Altar: touching as Viego (or pressing [E] as Mordecai)
    /// rekindles the lantern, clears Blood Debt stacks to 0, heals HP to at least 70%, and completes the stage.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class SacredAltar : MonoBehaviour, IInteractable
    {
        [SerializeField] private ThemeId themeId = ThemeId.T01_OuterWall;

        private Light2D _altarLight;
        private float _baseLightIntensity = 1.15f;

        public bool IsActivated { get; private set; }

        public InteractableKind Kind => InteractableKind.SacredAltar;

        private void Awake()
        {
            gameObject.layer = BloodDebtConstants.LayerInteractable;
            _altarLight = GetComponentInChildren<Light2D>(true);
            if (_altarLight != null)
            {
                _baseLightIntensity = _altarLight.intensity;
            }
        }

        public void ConfigureTheme(ThemeId theme)
        {
            themeId = theme;
        }

        public void ResetAltar()
        {
            IsActivated = false;
            if (_altarLight != null)
            {
                _altarLight.intensity = _baseLightIntensity;
            }
        }

        public bool CanInteract(PlayerForm form)
        {
            return !IsActivated;
        }

        public string GetPromptText(PlayerForm form)
        {
            if (IsActivated) return string.Empty;
            return form == PlayerForm.Viego
                ? LocalizationService.Get("PROMPT_ALTAR_VIEGO")
                : LocalizationService.Get("PROMPT_ALTAR_MORDECAI");
        }

        public void Interact(IPlayerInteractionContext player)
        {
            TriggerRekindle(player);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsActivated || other == null) return;
            IPlayerInteractionContext ctx = other.GetComponentInParent<IPlayerInteractionContext>();
            if (ctx != null && ctx.CurrentForm == PlayerForm.Viego)
            {
                TriggerRekindle(ctx);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (IsActivated || other == null) return;
            IPlayerInteractionContext ctx = other.GetComponentInParent<IPlayerInteractionContext>();
            if (ctx != null && ctx.CurrentForm == PlayerForm.Viego)
            {
                TriggerRekindle(ctx);
            }
        }

        private void TriggerRekindle(IPlayerInteractionContext player)
        {
            if (IsActivated || player == null)
            {
                return;
            }

            IsActivated = true;
            if (_altarLight != null)
            {
                _altarLight.intensity = _baseLightIntensity * 1.9f;
            }
            player.RekindleAtAltar(themeId);
        }
    }
}
