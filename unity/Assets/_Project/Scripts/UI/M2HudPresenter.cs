using BloodDebt.Core;
using BloodDebt.Gameplay;
using TMPro;
using UnityEngine;

namespace BloodDebt.UI
{
    /// <summary>
    /// Minimal functional M2 HUD showing Form, HP bar, Blood Debt (N/20 + Awakened),
    /// Survival Valve badges, 3 Silver Bullets, Gold, contextual prompts, and Clear/Defeat banner.
    /// </summary>
    public sealed class M2HudPresenter : MonoBehaviour
    {
        [SerializeField] private TMP_Text formLabel;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private UnityEngine.UI.Image hpFillImage;
        [SerializeField] private TMP_Text debtText;
        [SerializeField] private UnityEngine.UI.Image debtFillImage;
        [SerializeField] private TMP_Text statusBadgeText;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private GameObject resultBannerRoot;
        [SerializeField] private TMP_Text resultBannerText;

        private string _interactPrompt = string.Empty;
        private string _doorPrompt = string.Empty;
        private float _doorPromptTimer;

        private static readonly Color MordecaiColor = new Color(0.95f, 0.72f, 0.30f, 1f);
        private static readonly Color ViegoColor = new Color(0.90f, 0.16f, 0.25f, 1f);
        private static readonly Color AwakenedGold = new Color(1.0f, 0.82f, 0.24f, 1f);

        private void Awake()
        {
            if (resultBannerRoot != null) resultBannerRoot.SetActive(false);
            if (statusBadgeText != null) statusBadgeText.text = string.Empty;
            if (promptText != null) promptText.text = string.Empty;
        }

        public void SetWidgets(
            TMP_Text formLbl,
            TMP_Text hpLbl,
            UnityEngine.UI.Image hpFill,
            TMP_Text debtLbl,
            UnityEngine.UI.Image debtFill,
            TMP_Text statusLbl,
            TMP_Text ammoLbl,
            TMP_Text goldLbl,
            TMP_Text promptLbl,
            GameObject bannerRoot,
            TMP_Text bannerLbl)
        {
            formLabel = formLbl;
            hpText = hpLbl;
            hpFillImage = hpFill;
            debtText = debtLbl;
            debtFillImage = debtFill;
            statusBadgeText = statusLbl;
            ammoText = ammoLbl;
            goldText = goldLbl;
            promptText = promptLbl;
            resultBannerRoot = bannerRoot;
            resultBannerText = bannerLbl;
        }

        private void OnEnable()
        {
            GameEventBus.OnFormChanged += HandleFormChanged;
            GameEventBus.OnHealthChanged += HandleHealthChanged;
            GameEventBus.OnBloodDebtChanged += HandleBloodDebtChanged;
            GameEventBus.OnAmmoChanged += HandleAmmoChanged;
            GameEventBus.OnGoldChanged += HandleGoldChanged;
            GameEventBus.OnDrainStatusChanged += HandleDrainStatusChanged;
            GameEventBus.OnInteractPromptChanged += HandleInteractPrompt;
            GameEventBus.OnDoorBlockedPrompt += HandleDoorBlocked;
            GameEventBus.OnRunStateChanged += HandleRunStateChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnFormChanged -= HandleFormChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnBloodDebtChanged -= HandleBloodDebtChanged;
            GameEventBus.OnAmmoChanged -= HandleAmmoChanged;
            GameEventBus.OnGoldChanged -= HandleGoldChanged;
            GameEventBus.OnDrainStatusChanged -= HandleDrainStatusChanged;
            GameEventBus.OnInteractPromptChanged -= HandleInteractPrompt;
            GameEventBus.OnDoorBlockedPrompt -= HandleDoorBlocked;
            GameEventBus.OnRunStateChanged -= HandleRunStateChanged;
        }

        private void Update()
        {
            if (_doorPromptTimer > 0f)
            {
                _doorPromptTimer -= Time.deltaTime;
                if (_doorPromptTimer <= 0f)
                {
                    _doorPrompt = string.Empty;
                    RefreshPrompt();
                }
            }
        }

        private void HandleFormChanged(PlayerForm form)
        {
            if (formLabel == null) return;
            bool isMord = form == PlayerForm.Mordecai;
            formLabel.text = isMord ? "MORDECAI [F] Shatter" : "VIEGO [BERSERK]";
            formLabel.color = isMord ? MordecaiColor : ViegoColor;
        }

        private void HandleHealthChanged(float current, float max)
        {
            float ratio = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;
            if (hpFillImage != null) hpFillImage.fillAmount = ratio;
            if (hpText != null) hpText.text = $"HP {Mathf.CeilToInt(current)}/{Mathf.RoundToInt(max)}";
        }

        private void HandleBloodDebtChanged(int current, int delta, bool isAwakened)
        {
            int cap = BloodDebtSystem.Instance != null ? BloodDebtSystem.Instance.NormalMaxStacks : 20;
            if (debtFillImage != null)
            {
                debtFillImage.fillAmount = Mathf.Clamp01((float)current / Mathf.Max(1, cap));
                debtFillImage.color = isAwakened ? AwakenedGold : new Color(0.55f, 0.14f, 0.18f, 1f);
            }
            if (debtText != null)
            {
                debtText.text = isAwakened
                    ? $"DEBT {current}/{cap} [AWAKENED N>=8]"
                    : $"DEBT {current}/{cap}";
                debtText.color = isAwakened ? AwakenedGold : Color.white;
            }
        }

        private void HandleAmmoChanged(int current, int max)
        {
            if (ammoText == null) return;
            string pips = string.Empty;
            for (int i = 0; i < max; i++)
            {
                pips += i < current ? " [*]" : " [ ]";
            }
            ammoText.text = $"SILVER{pips}";
        }

        private void HandleGoldChanged(int current, int delta)
        {
            if (goldText != null) goldText.text = $"GOLD {current}";
        }

        private void HandleDrainStatusChanged(float freezeRemaining, bool isBreachSlowMo)
        {
            if (statusBadgeText == null) return;
            if (isBreachSlowMo)
            {
                statusBadgeText.text = "[BREACH 0.25x]";
                statusBadgeText.color = AwakenedGold;
            }
            else if (freezeRemaining > 0.01f)
            {
                statusBadgeText.text = "[STANCHED]";
                statusBadgeText.color = new Color(0.45f, 0.95f, 0.60f, 1f);
            }
            else
            {
                statusBadgeText.text = string.Empty;
            }
        }

        private void HandleInteractPrompt(string prompt)
        {
            _interactPrompt = prompt ?? string.Empty;
            RefreshPrompt();
        }

        private void HandleDoorBlocked(Vector2 pos)
        {
            _doorPrompt = "Heavy Door! Press [F] to Shatter Lantern then [Shift] Dash to breach.";
            _doorPromptTimer = 2.2f;
            RefreshPrompt();
        }

        private void HandleRunStateChanged(RunState state)
        {
            if (resultBannerRoot == null || resultBannerText == null) return;
            if (state == RunState.Playing)
            {
                resultBannerRoot.SetActive(false);
                return;
            }

            resultBannerRoot.SetActive(true);
            resultBannerText.text = state == RunState.StageCleared
                ? "STAGE 01 CLEARED\nLantern Rekindled at Sacred Altar — Press [R] to Restart"
                : "DEFEATED BY THE BLOOD\nPress [R] to Restart";
            resultBannerText.color = state == RunState.StageCleared ? AwakenedGold : ViegoColor;
        }

        private void RefreshPrompt()
        {
            if (promptText == null) return;
            promptText.text = !string.IsNullOrEmpty(_doorPrompt) ? _doorPrompt : _interactPrompt;
        }
    }
}
