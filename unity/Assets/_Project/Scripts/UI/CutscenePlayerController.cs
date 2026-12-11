using System;
using BloodDebt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BloodDebt.UI
{
    /// <summary>
    /// Full-screen CG cutscene player supporting hardware-decoded VideoClip playback with live bilingual
    /// subtitles, plus automatic Ken Burns concept-art fallback when no .mp4 asset is loaded yet.
    /// Lives on an always-active canvas host so OnCutsceneRequested is always received cleanly.
    /// </summary>
    public class CutscenePlayerController : MonoBehaviour
    {
        [SerializeField] private CutsceneScriptSO[] cutsceneScripts;
        [SerializeField] private bool pauseGameplayWhilePlaying;
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private RawImage videoRawImage;
        [SerializeField] private Image fallbackArtImage;
        [SerializeField] private TextMeshProUGUI titleBannerText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI skipHintText;
        [SerializeField] private Image skipProgressRing;
        [SerializeField] private Button skipButton;

        private const float HoldToSkipDurationSec = 0.65f;

        private VideoPlayer _videoPlayer;
        private RenderTexture _renderTexture;
        private CutsceneScriptSO _activeScript;
        private Action _onCompleteCallback;
        private float _elapsedSec;
        private float _holdSkipTimerSec;
        private bool _isPlaying;
        private bool _pausedByMe;
        private bool _videoPrepared;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public bool IsPlaying => _isPlaying;
        public bool IsUsingVideoClip => _isPlaying && _activeScript != null && _activeScript.videoClip != null;
        public CutsceneId ActiveCutsceneId => _activeScript != null ? _activeScript.cutsceneId : CutsceneId.MenuLoop;

        private void Awake()
        {
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
            if (skipButton != null)
            {
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(SkipImmediate);
            }
            if (!_isPlaying)
            {
                HideOverlayImmediate();
            }
        }

        private void OnEnable()
        {
            GameEventBus.OnCutsceneRequested += HandleCutsceneRequested;
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnCutsceneRequested -= HandleCutsceneRequested;
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            if (_pausedByMe)
            {
                Time.timeScale = 1.0f;
                GameEventBus.SetGamePaused(false);
                _pausedByMe = false;
            }
        }

        private void OnDestroy()
        {
            if (_pausedByMe)
            {
                Time.timeScale = 1.0f;
                GameEventBus.SetGamePaused(false);
                _pausedByMe = false;
            }
            CleanupVideoResources();
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        public void WireReferences(
            CutsceneScriptSO[] scripts,
            bool pauseGameplay,
            GameObject root,
            RawImage videoRaw,
            Image fallbackImg,
            TextMeshProUGUI titleTxt,
            TextMeshProUGUI subTxt,
            TextMeshProUGUI skipTxt,
            Image skipRing,
            Button skipBtn)
        {
            cutsceneScripts = scripts;
            pauseGameplayWhilePlaying = pauseGameplay;
            overlayRoot = root;
            videoRawImage = videoRaw;
            fallbackArtImage = fallbackImg;
            titleBannerText = titleTxt;
            subtitleText = subTxt;
            skipHintText = skipTxt;
            skipProgressRing = skipRing;
            skipButton = skipBtn;

            if (skipButton != null)
            {
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(SkipImmediate);
            }
            HideOverlayImmediate();
        }

        public bool TryGetScript(CutsceneId id, out CutsceneScriptSO script)
        {
            if (cutsceneScripts != null)
            {
                for (int i = 0; i < cutsceneScripts.Length; i++)
                {
                    if (cutsceneScripts[i] != null && cutsceneScripts[i].cutsceneId == id)
                    {
                        script = cutsceneScripts[i];
                        return true;
                    }
                }
            }
            script = null;
            return false;
        }

        private void HandleCutsceneRequested(CutsceneId id, bool onlyIfVideoClipReady)
        {
            if (!TryGetScript(id, out CutsceneScriptSO script)) return;
            if (onlyIfVideoClipReady && script.videoClip == null) return;
            PlayCutscene(script, null);
        }

        public bool PlayCutsceneById(CutsceneId id, Action onComplete = null)
        {
            if (!TryGetScript(id, out CutsceneScriptSO script)) return false;
            PlayCutscene(script, onComplete);
            return true;
        }

        public void PlayCutscene(CutsceneScriptSO script, Action onComplete = null)
        {
            if (script == null)
            {
                onComplete?.Invoke();
                return;
            }

            _activeScript = script;
            _onCompleteCallback = onComplete;
            _elapsedSec = 0f;
            _holdSkipTimerSec = 0f;
            _isPlaying = true;
            _videoPrepared = false;

            MetaSaveService.MarkCutsceneUnlocked(script.cutsceneId);

            if (overlayRoot != null) overlayRoot.SetActive(true);
            if (skipProgressRing != null) skipProgressRing.fillAmount = 0f;
            if (titleBannerText != null)
            {
                titleBannerText.text = string.IsNullOrEmpty(script.titleLocKey)
                    ? string.Empty
                    : LocalizationService.Get(script.titleLocKey);
            }
            if (skipHintText != null)
            {
                skipHintText.text = LocalizationService.Get("CG_SKIP_HINT");
            }

            if (pauseGameplayWhilePlaying)
            {
                Time.timeScale = 0f;
                GameEventBus.SetGamePaused(true);
                _pausedByMe = true;
            }

            if (script.videoClip != null)
            {
                if (fallbackArtImage != null) fallbackArtImage.gameObject.SetActive(false);
                if (videoRawImage != null) videoRawImage.gameObject.SetActive(true);
                StartVideoClip(script.videoClip);
            }
            else
            {
                if (videoRawImage != null) videoRawImage.gameObject.SetActive(false);
                if (fallbackArtImage != null)
                {
                    fallbackArtImage.gameObject.SetActive(true);
                    fallbackArtImage.sprite = script.fallbackArtwork;
                    fallbackArtImage.preserveAspect = true;
                    fallbackArtImage.rectTransform.localScale = Vector3.one;
                    fallbackArtImage.rectTransform.anchoredPosition = Vector2.zero;
                }
            }

            RefreshSubtitleLine();
        }

        private void StartVideoClip(VideoClip clip)
        {
            if (_renderTexture == null)
            {
                _renderTexture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
                _renderTexture.Create();
            }
            if (_videoPlayer == null)
            {
                _videoPlayer = gameObject.AddComponent<VideoPlayer>();
                _videoPlayer.playOnAwake = false;
                _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
                _videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
                _videoPlayer.loopPointReached += HandleVideoLoopPointReached;
            }

            _videoPlayer.Stop();
            _videoPlayer.targetTexture = _renderTexture;
            _videoPlayer.clip = clip;
            _videoPlayer.isLooping = false;
            if (videoRawImage != null) videoRawImage.texture = _renderTexture;
            _videoPlayer.Prepare();
        }

        private void HandleVideoLoopPointReached(VideoPlayer source)
        {
            if (_isPlaying)
            {
                FinishCutscene();
            }
        }

        public void SkipImmediate()
        {
            if (!_isPlaying) return;
            GameEventBus.RaiseUiClickTriggered();
            FinishCutscene();
        }

        private void FinishCutscene()
        {
            _isPlaying = false;
            if (_videoPlayer != null && _videoPlayer.isPlaying)
            {
                _videoPlayer.Stop();
            }
            HideOverlayImmediate();

            if (_pausedByMe)
            {
                Time.timeScale = 1.0f;
                GameEventBus.SetGamePaused(false);
                _pausedByMe = false;
            }

            Action cb = _onCompleteCallback;
            _onCompleteCallback = null;
            _activeScript = null;
            cb?.Invoke();
        }

        private void HideOverlayImmediate()
        {
            if (overlayRoot != null) overlayRoot.SetActive(false);
            if (subtitleText != null) subtitleText.text = string.Empty;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (!_isPlaying || _activeScript == null) return;
            if (titleBannerText != null && !string.IsNullOrEmpty(_activeScript.titleLocKey))
            {
                titleBannerText.text = LocalizationService.Get(_activeScript.titleLocKey);
            }
            if (skipHintText != null)
            {
                skipHintText.text = LocalizationService.Get("CG_SKIP_HINT");
            }
            RefreshSubtitleLine();
        }

        private void Update()
        {
            if (!_isPlaying || _activeScript == null) return;

            float dt = Time.unscaledDeltaTime;
            _elapsedSec += dt;

            if (_activeScript.videoClip != null && _videoPlayer != null)
            {
                if (!_videoPrepared && _videoPlayer.isPrepared)
                {
                    _videoPrepared = true;
                    _videoPlayer.Play();
                }
                if (_videoPlayer.isPlaying)
                {
                    _elapsedSec = (float)_videoPlayer.time;
                }
            }
            else
            {
                float dur = Mathf.Max(2.5f, _activeScript.fallbackDurationSec);
                float t = Mathf.Clamp01(_elapsedSec / dur);
                if (fallbackArtImage != null)
                {
                    float scale = Mathf.Lerp(1.00f, 1.13f, t);
                    fallbackArtImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
                    fallbackArtImage.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-18f, 18f, t), Mathf.Lerp(-8f, 6f, t));
                }
                if (_elapsedSec >= dur)
                {
                    FinishCutscene();
                    return;
                }
            }

            RefreshSubtitleLine();
            TickHoldToSkip(dt);
        }

        private void RefreshSubtitleLine()
        {
            if (subtitleText == null || _activeScript == null) return;
            CutsceneSubtitleLine[] lines = _activeScript.subtitleLines;
            if (lines == null || lines.Length == 0)
            {
                subtitleText.text = string.Empty;
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                if (_elapsedSec >= lines[i].startSec && _elapsedSec <= lines[i].endSec)
                {
                    subtitleText.text = LocalizationService.Get(lines[i].locKey);
                    subtitleText.color = lines[i].speakerColor.a > 0.01f ? lines[i].speakerColor : Color.white;
                    return;
                }
            }
            subtitleText.text = string.Empty;
        }

        private void TickHoldToSkip(float dt)
        {
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            bool holding = (kb != null && (kb.spaceKey.isPressed || kb.escapeKey.isPressed)) ||
                           (gp != null && (gp.buttonSouth.isPressed || gp.startButton.isPressed));

            if (holding)
            {
                _holdSkipTimerSec += dt;
                if (skipProgressRing != null)
                {
                    skipProgressRing.fillAmount = Mathf.Clamp01(_holdSkipTimerSec / HoldToSkipDurationSec);
                }
                if (_holdSkipTimerSec >= HoldToSkipDurationSec)
                {
                    SkipImmediate();
                }
            }
            else if (_holdSkipTimerSec > 0f)
            {
                _holdSkipTimerSec = Mathf.Max(0f, _holdSkipTimerSec - dt * 2.5f);
                if (skipProgressRing != null)
                {
                    skipProgressRing.fillAmount = Mathf.Clamp01(_holdSkipTimerSec / HoldToSkipDurationSec);
                }
            }
        }

        private void CleanupVideoResources()
        {
            if (_videoPlayer != null)
            {
                _videoPlayer.loopPointReached -= HandleVideoLoopPointReached;
                _videoPlayer.Stop();
            }
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }
        }
    }
}
