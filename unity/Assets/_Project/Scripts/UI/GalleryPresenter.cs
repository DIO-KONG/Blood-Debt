using System;
using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BloodDebt.UI
{
    /// <summary>
    /// CG Memory Gallery ("记忆回廊 / Gallery") displaying unlocked cutscenes with MP4 readiness status
    /// and launching CutscenePlayerController (MP4 or Ken Burns fallback).
    /// </summary>
    public class GalleryPresenter : MonoBehaviour
    {
        [SerializeField] private GameObject rootOverlay;
        [SerializeField] private TextMeshProUGUI headerTitleText;
        [SerializeField] private TextMeshProUGUI statusSummaryText;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private Image[] cardThumbnails;
        [SerializeField] private TextMeshProUGUI[] cardTitleLabels;
        [SerializeField] private TextMeshProUGUI[] cardBadgeLabels;
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI backLabel;
        [SerializeField] private CutsceneScriptSO[] cutsceneScripts;
        [SerializeField] private CutscenePlayerController cutscenePlayer;

        private bool _isOpen;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public event Action OnBackRequested;

        public bool IsOpen => _isOpen && rootOverlay != null && rootOverlay.activeSelf;

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            BindListeners();
            if (!_isOpen) HideImmediate();
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            MetaSaveService.OnMetaProfileChanged += HandleMetaChanged;
            RefreshView();
        }

        private void OnDisable()
        {
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            MetaSaveService.OnMetaProfileChanged -= HandleMetaChanged;
        }

        public void WireReferences(
            GameObject overlay,
            TextMeshProUGUI headerTxt,
            TextMeshProUGUI summaryTxt,
            Button[] cards,
            Image[] thumbs,
            TextMeshProUGUI[] titles,
            TextMeshProUGUI[] badges,
            Button backBtn,
            TextMeshProUGUI backLbl,
            CutsceneScriptSO[] scripts,
            CutscenePlayerController playerCtrl)
        {
            rootOverlay = overlay;
            headerTitleText = headerTxt;
            statusSummaryText = summaryTxt;
            cardButtons = cards;
            cardThumbnails = thumbs;
            cardTitleLabels = titles;
            cardBadgeLabels = badges;
            backButton = backBtn;
            backLabel = backLbl;
            cutsceneScripts = scripts;
            cutscenePlayer = playerCtrl;

            BindListeners();
            HideImmediate();
        }

        private void BindListeners()
        {
            if (cardButtons != null)
            {
                for (int i = 0; i < cardButtons.Length; i++)
                {
                    if (cardButtons[i] == null) continue;
                    int idx = i;
                    cardButtons[i].onClick.RemoveAllListeners();
                    cardButtons[i].onClick.AddListener(() => PlayCard(idx));
                }
            }
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(Close);
            }
        }

        public void Open()
        {
            _isOpen = true;
            if (rootOverlay != null) rootOverlay.SetActive(true);
            RefreshView();
            if (EventSystem.current != null && backButton != null)
            {
                EventSystem.current.SetSelectedGameObject(backButton.gameObject);
            }
        }

        public void Close()
        {
            if (!_isOpen) return;
            GameEventBus.RaiseUiClickTriggered();
            HideImmediate();
            OnBackRequested?.Invoke();
        }

        public void HideImmediate()
        {
            _isOpen = false;
            if (rootOverlay != null) rootOverlay.SetActive(false);
        }

        public void PlayCardForTest(int index)
        {
            PlayCard(index);
        }

        private void PlayCard(int idx)
        {
            if (cutsceneScripts == null || idx < 0 || idx >= cutsceneScripts.Length) return;
            CutsceneScriptSO script = cutsceneScripts[idx];
            if (script == null || !MetaSaveService.IsCutsceneUnlocked(script.cutsceneId)) return;
            if (cutscenePlayer == null) return;

            GameEventBus.RaiseUiClickTriggered();
            cutscenePlayer.PlayCutscene(script, RefreshView);
        }

        private void HandleLanguageChanged(GameLanguage _) => RefreshView();
        private void HandleMetaChanged() => RefreshView();

        private void Update()
        {
            if (!IsOpen) return;
            if (cutscenePlayer != null && cutscenePlayer.IsPlaying) return;

            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) ||
                (gp != null && gp.buttonEast.wasPressedThisFrame))
            {
                Close();
            }
        }

        private void RefreshView()
        {
            if (headerTitleText != null) headerTitleText.text = LocalizationService.Get("GALLERY_TITLE");
            if (backLabel != null) backLabel.text = LocalizationService.Get("SET_BACK");

            int unlocked = MetaSaveService.UnlockedCutsceneCount;
            int total = cutsceneScripts != null && cutsceneScripts.Length > 0 ? cutsceneScripts.Length : MetaSaveService.ActiveCutsceneCount;
            if (statusSummaryText != null)
            {
                statusSummaryText.text = LocalizationService.Format("GALLERY_SUMMARY_FMT", unlocked, total);
            }

            if (cardButtons == null) return;
            for (int i = 0; i < cardButtons.Length; i++)
            {
                CutsceneScriptSO script = cutsceneScripts != null && i < cutsceneScripts.Length ? cutsceneScripts[i] : null;
                bool active = script != null;
                if (cardButtons[i] != null) cardButtons[i].gameObject.SetActive(active);
                if (!active) continue;

                bool isUnlocked = MetaSaveService.IsCutsceneUnlocked(script.cutsceneId);
                bool hasMedia = script.HasPlayableMedia;
                if (cardButtons[i] != null) cardButtons[i].interactable = isUnlocked;

                if (cardThumbnails != null && i < cardThumbnails.Length && cardThumbnails[i] != null)
                {
                    cardThumbnails[i].sprite = script.fallbackArtwork;
                    cardThumbnails[i].color = isUnlocked ? Color.white : new Color(0.18f, 0.16f, 0.18f, 0.85f);
                }
                if (cardTitleLabels != null && i < cardTitleLabels.Length && cardTitleLabels[i] != null)
                {
                    cardTitleLabels[i].text = isUnlocked
                        ? LocalizationService.Get(script.titleLocKey)
                        : LocalizationService.Get("GALLERY_LOCKED_CARD");
                }
                if (cardBadgeLabels != null && i < cardBadgeLabels.Length && cardBadgeLabels[i] != null)
                {
                    cardBadgeLabels[i].text = !isUnlocked
                        ? LocalizationService.Get("GALLERY_BADGE_LOCKED")
                        : (hasMedia ? LocalizationService.Get("GALLERY_BADGE_MP4") : LocalizationService.Get("GALLERY_BADGE_KENBURNS"));
                }
            }
        }
    }
}
