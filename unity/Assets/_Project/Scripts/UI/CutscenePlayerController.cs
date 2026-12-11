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
    /// Full-screen CG cutscene player supporting multi-slide crossfade/flicker sequences (16:9),
    /// optional hardware-decoded VideoClip playback, live bilingual subtitles, and single-art Ken Burns fallback.
    /// Lives on an always-active canvas host so OnCutsceneRequested is always received cleanly.
    /// </summary>
    public class CutscenePlayerController : MonoBehaviour
    {
        public static bool SuppressAutoPlayForTests { get; set; }

        [SerializeField] private CutsceneScriptSO[] cutsceneScripts;
        [SerializeField] private bool pauseGameplayWhilePlaying;
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private RawImage videoRawImage;
        [SerializeField] private Image fallbackArtImage;
        [SerializeField] private Image slideFrontImage;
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
        private float _slideTransitionElapsed;
        private float _holdSkipTimerSec;
        private int _activeSlideIndex = -1;
        private bool _isPlaying;
        private bool _pausedByMe;
        private bool _videoPrepared;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        public bool IsPlaying => _isPlaying;
        public bool IsUsingVideoClip => _isPlaying && _activeScript != null && _activeScript.videoClip != null;
        public bool IsUsingSlideSequence => _isPlaying && _activeScript != null && _activeScript.videoClip == null && _activeScript.HasPlayableSlides;
        public int ActiveSlideIndex => _activeSlideIndex;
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
            Button skipBtn,
            Image frontImg = null)
        {
            cutsceneScripts = scripts;
            pauseGameplayWhilePlaying = pauseGameplay;
            overlayRoot = root;
            videoRawImage = videoRaw;
            fallbackArtImage = fallbackImg;
            slideFrontImage = frontImg;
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

        private void HandleCutsceneRequested(CutsceneId id, bool onlyIfReady)
        {
            if (SuppressAutoPlayForTests) return;
            if (!TryGetScript(id, out CutsceneScriptSO script)) return;
            if (onlyIfReady && !script.HasPlayableMedia) return;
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
            _slideTransitionElapsed = 0f;
            _holdSkipTimerSec = 0f;
            _activeSlideIndex = -1;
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
                if (slideFrontImage != null) slideFrontImage.gameObject.SetActive(false);
                if (videoRawImage != null) videoRawImage.gameObject.SetActive(true);
                StartVideoClip(script.videoClip);
            }
            else if (script.HasPlayableSlides)
            {
                if (videoRawImage != null) videoRawImage.gameObject.SetActive(false);
                if (fallbackArtImage != null)
                {
                    fallbackArtImage.gameObject.SetActive(false);
                    fallbackArtImage.sprite = null;
                    fallbackArtImage.color = Color.white;
                    fallbackArtImage.preserveAspect = true;
                    fallbackArtImage.rectTransform.localScale = Vector3.one;
                    fallbackArtImage.rectTransform.anchoredPosition = Vector2.zero;
                }
                if (slideFrontImage != null)
                {
                    slideFrontImage.gameObject.SetActive(true);
                    slideFrontImage.preserveAspect = true;
                    slideFrontImage.rectTransform.localScale = Vector3.one;
                    slideFrontImage.rectTransform.anchoredPosition = Vector2.zero;
                }
                ApplySlideBeatIndex(0, isFirstBeat: true);
            }
            else
            {
                if (videoRawImage != null) videoRawImage.gameObject.SetActive(false);
                if (slideFrontImage != null) slideFrontImage.gameObject.SetActive(false);
                if (fallbackArtImage != null)
                {
                    fallbackArtImage.gameObject.SetActive(true);
                    fallbackArtImage.sprite = script.fallbackArtwork;
                    fallbackArtImage.color = Color.white;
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
            _activeSlideIndex = -1;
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
            else if (_activeScript.HasPlayableSlides)
            {
                float dur = Mathf.Max(2.5f, _activeScript.fallbackDurationSec);
                TickSlideSequence(dt, dur);
                if (_elapsedSec >= dur)
                {
                    FinishCutscene();
                    return;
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

        private void TickSlideSequence(float dt, float totalDurationSec)
        {
            CutsceneSlideBeat[] beats = _activeScript.slideBeats;
            int targetIdx = 0;
            for (int i = 0; i < beats.Length; i++)
            {
                if (_elapsedSec >= beats[i].startSec)
                {
                    targetIdx = i;
                }
            }

            if (targetIdx != _activeSlideIndex)
            {
                ApplySlideBeatIndex(targetIdx, isFirstBeat: _activeSlideIndex < 0);
            }
            else
            {
                _slideTransitionElapsed += dt;
            }

            CutsceneSlideBeat beat = beats[_activeSlideIndex];
            Image activeImg = slideFrontImage != null ? slideFrontImage : fallbackArtImage;
            if (activeImg == null) return;

            float nextStart = (_activeSlideIndex + 1 < beats.Length)
                ? beats[_activeSlideIndex + 1].startSec
                : totalDurationSec;
            float beatDur = Mathf.Max(0.15f, nextStart - beat.startSec);
            float beatT = Mathf.Clamp01((_elapsedSec - beat.startSec) / beatDur);

            float s0 = beat.scaleStart > 0.1f ? beat.scaleStart : 1.0f;
            float s1 = beat.scaleEnd > 0.1f ? beat.scaleEnd : s0;
            float scale = Mathf.Lerp(s0, s1, beatT);
            activeImg.rectTransform.localScale = new Vector3(scale, scale, 1f);

            Vector2 pan = Vector2.Lerp(beat.panStart, beat.panEnd, beatT);
            if (beat.shakeIntensity > 0.01f)
            {
                pan += new Vector2(Mathf.Sin(_elapsedSec * 73f), Mathf.Cos(_elapsedSec * 97f)) * beat.shakeIntensity;
            }
            activeImg.rectTransform.anchoredPosition = pan;

            Color baseTint = beat.tint.a > 0.01f ? beat.tint : Color.white;
            float alpha = beat.fadeInSec <= 0.01f
                ? 1f
                : Mathf.Clamp01(_slideTransitionElapsed / beat.fadeInSec);
            activeImg.color = new Color(baseTint.r, baseTint.g, baseTint.b, alpha * baseTint.a);
        }

        private void ApplySlideBeatIndex(int targetIdx, bool isFirstBeat)
        {
            CutsceneSlideBeat[] beats = _activeScript.slideBeats;
            if (beats == null || targetIdx < 0 || targetIdx >= beats.Length) return;

            CutsceneSlideBeat beat = beats[targetIdx];
            if (!isFirstBeat && slideFrontImage != null && fallbackArtImage != null && slideFrontImage.sprite != null)
            {
                fallbackArtImage.gameObject.SetActive(true);
                fallbackArtImage.sprite = slideFrontImage.sprite;
                fallbackArtImage.color = new Color(slideFrontImage.color.r, slideFrontImage.color.g, slideFrontImage.color.b, 1f);
                fallbackArtImage.rectTransform.localScale = slideFrontImage.rectTransform.localScale;
                fallbackArtImage.rectTransform.anchoredPosition = slideFrontImage.rectTransform.anchoredPosition;
            }
            else if (isFirstBeat && fallbackArtImage != null && slideFrontImage != null)
            {
                fallbackArtImage.gameObject.SetActive(false);
            }

            _activeSlideIndex = targetIdx;
            _slideTransitionElapsed = 0f;

            Image activeImg = slideFrontImage != null ? slideFrontImage : fallbackArtImage;
            if (activeImg != null)
            {
                activeImg.gameObject.SetActive(true);
                activeImg.sprite = beat.sprite != null ? beat.sprite : _activeScript.fallbackArtwork;
                Color baseTint = beat.tint.a > 0.01f ? beat.tint : Color.white;
                float startAlpha = beat.fadeInSec <= 0.01f ? baseTint.a : 0f;
                activeImg.color = new Color(baseTint.r, baseTint.g, baseTint.b, startAlpha);
                float s0 = beat.scaleStart > 0.1f ? beat.scaleStart : 1.0f;
                activeImg.rectTransform.localScale = new Vector3(s0, s0, 1f);
                activeImg.rectTransform.anchoredPosition = beat.panStart;
            }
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
