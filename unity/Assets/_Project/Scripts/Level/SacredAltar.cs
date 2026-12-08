using BloodDebt.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BloodDebt.Level
{
    /// <summary>
    /// End-of-stage Sacred Oil Altar (3x3u). Touching in Viego form (or pressing [E]) rekindles the lantern,
    /// restores Mordecai form, clears Blood Debt (N -> 0), floors HP >= 70%, and marks Stage Cleared.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class SacredAltar : MonoBehaviour, IInteractable
    {
        [SerializeField] private ThemeId stageTheme = ThemeId.T01_OuterWall;
        [SerializeField] private float minHealFraction = 0.70f;
        [SerializeField] private Light2D altarLight;

        public bool IsActivated { get; private set; }
        public string PromptText => IsActivated ? string.Empty : "[E] Rekindle Sacred Altar";

        private void Awake()
        {
            gameObject.layer = BloodDebtConstants.LayerInteractable;
            if (altarLight == null) altarLight = GetComponentInChildren<Light2D>();
        }

        public void SetAltarLight(Light2D l2d)
        {
            altarLight = l2d;
        }

        public bool CanInteract(PlayerForm form)
        {
            return !IsActivated;
        }

        public void Interact(GameObject actor, PlayerForm form)
        {
            Activate(actor);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsActivated || other == null) return;
            var formProvider = other.GetComponent<IPlayerFormProvider>() ?? other.GetComponentInParent<IPlayerFormProvider>();
            if (formProvider != null && formProvider.CurrentForm == PlayerForm.Viego)
            {
                Activate(other.gameObject);
            }
        }

        private void Activate(GameObject actor)
        {
            if (IsActivated) return;
            IsActivated = true;

            var receiver = actor != null
                ? (actor.GetComponent<IPlayerRewardReceiver>() ?? actor.GetComponentInParent<IPlayerRewardReceiver>())
                : null;
            receiver?.OnAltarRekindle(minHealFraction);

            if (altarLight != null)
            {
                altarLight.intensity = 1.9f;
                altarLight.pointLightOuterRadius = 8.5f;
            }

            GameEventBus.RaiseInteractPromptChanged(string.Empty);
            GameEventBus.RaiseAltarReached(stageTheme);
        }
    }
}
