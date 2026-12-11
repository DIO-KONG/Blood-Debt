using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BloodDebt.UI
{
    /// <summary>
    /// Top-center Gothic Boss health bar tracking active Act Boss encounters,
    /// Blood Shield overlay, and Phase II enrage badge.
    /// </summary>
    public class BossHealthBarView : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI phaseTagText;
        [SerializeField] private Image hpFillImage;
        [SerializeField] private Image shieldFillImage;
        [SerializeField] private TextMeshProUGUI hpValueText;

        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            HideImmediate();
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            GameEventBus.OnBossEncounterStateChanged += HandleBossStateChanged;
            GameEventBus.OnThemeStageStarted += HandleStageStarted;
        }

        private void OnDisable()
        {
            GameEventBus.OnBossEncounterStateChanged -= HandleBossStateChanged;
            GameEventBus.OnThemeStageStarted -= HandleStageStarted;
        }

        public void WireReferences(
            GameObject root,
            TextMeshProUGUI titleTxt,
            TextMeshProUGUI subTxt,
            TextMeshProUGUI phaseTxt,
            Image hpFill,
            Image shieldFill,
            TextMeshProUGUI hpValTxt)
        {
            panelRoot = root;
            titleText = titleTxt;
            subtitleText = subTxt;
            phaseTagText = phaseTxt;
            hpFillImage = hpFill;
            shieldFillImage = shieldFill;
            hpValueText = hpValTxt;
            HideImmediate();
        }

        public void HideImmediate()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void HandleStageStarted(ThemeId themeId, int stageIdx, int totalStages, int seed)
        {
            HideImmediate();
        }

        private void HandleBossStateChanged(
            bool active,
            string title,
            string subtitle,
            float currentHp,
            float maxHp,
            float shieldHp,
            bool isPhase2)
        {
            if (panelRoot == null) return;
            if (!active || maxHp <= 0f || currentHp <= 0f)
            {
                panelRoot.SetActive(false);
                return;
            }

            if (!panelRoot.activeSelf)
            {
                panelRoot.SetActive(true);
            }

            if (titleText != null) titleText.text = title;
            if (subtitleText != null) subtitleText.text = subtitle;

            float hpFrac = Mathf.Clamp01(currentHp / maxHp);
            if (hpFillImage != null) hpFillImage.fillAmount = hpFrac;

            if (shieldFillImage != null)
            {
                float shieldFrac = Mathf.Clamp01(shieldHp / maxHp);
                shieldFillImage.fillAmount = shieldFrac;
                shieldFillImage.gameObject.SetActive(shieldHp > 0.5f);
            }

            if (hpValueText != null)
            {
                hpValueText.text = $"{Mathf.CeilToInt(currentHp)} / {Mathf.CeilToInt(maxHp)}";
            }

            if (phaseTagText != null)
            {
                phaseTagText.gameObject.SetActive(isPhase2);
                if (isPhase2)
                {
                    phaseTagText.text = LocalizationService.Get("BOSS_PHASE2_TAG");
                }
            }
        }
    }
}
