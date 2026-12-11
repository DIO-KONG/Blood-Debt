using BloodDebt.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BloodDebt.UI
{
    /// <summary>
    /// Animated MainMenu backdrop controller: swaps seamlessly from pre-clear menu art (menu.jpg)
    /// to post-clear takeover art (ending_viego_killed_mordcai.jpg) once campaign is cleared,
    /// or plays optional VideoClip loop, with smooth breathing motion.
    /// </summary>
    public class MenuBackdropVideoController : MonoBehaviour
    {
        [SerializeField] private CutsceneScriptSO menuLoopScript;
        [SerializeField] private RawImage videoBackdropRawImage;
        [SerializeField] private RectTransform fallbackArtworkRect;
        [SerializeField] private Image backdropArtworkImage;

        private VideoPlayer _videoPlayer;
        private RenderTexture _renderTexture;
        private bool _usingVideo;

        public bool IsPlayingVideoLoop => _usingVideo;
        public bool IsShowingPostClearBackdrop { get; private set; }
        public Sprite ActiveBackdropSprite => backdropArtworkImage != null ? backdropArtworkImage.sprite : null;

        private void OnEnable()
        {
            MetaSaveService.OnMetaProfileChanged += ApplyBackdropMode;
        }

        private void OnDisable()
        {
            MetaSaveService.OnMetaProfileChanged -= ApplyBackdropMode;
        }

        private void Start()
        {
            ApplyBackdropMode();
        }

        private void OnDestroy()
        {
            if (_videoPlayer != null) _videoPlayer.Stop();
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }
        }

        public void WireReferences(CutsceneScriptSO script, RawImage videoRaw, RectTransform fallbackRect, Image artworkImg = null)
        {
            menuLoopScript = script;
            videoBackdropRawImage = videoRaw;
            fallbackArtworkRect = fallbackRect;
            backdropArtworkImage = artworkImg != null
                ? artworkImg
                : (fallbackRect != null ? fallbackRect.GetComponent<Image>() : null);
            if (Application.isPlaying)
            {
                ApplyBackdropMode();
            }
            else if (videoBackdropRawImage != null)
            {
                videoBackdropRawImage.gameObject.SetActive(false);
            }
        }

        public void ApplyBackdropMode()
        {
            _usingVideo = menuLoopScript != null && menuLoopScript.videoClip != null;
            if (_usingVideo && videoBackdropRawImage != null)
            {
                IsShowingPostClearBackdrop = false;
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
                    _videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
                    _videoPlayer.isLooping = true;
                }
                _videoPlayer.clip = menuLoopScript.videoClip;
                _videoPlayer.targetTexture = _renderTexture;
                videoBackdropRawImage.texture = _renderTexture;
                videoBackdropRawImage.gameObject.SetActive(true);
                _videoPlayer.Play();
            }
            else
            {
                if (videoBackdropRawImage != null) videoBackdropRawImage.gameObject.SetActive(false);
                if (backdropArtworkImage != null && menuLoopScript != null)
                {
                    bool cleared = MetaSaveService.HasClearedCampaign && menuLoopScript.postClearMenuSprite != null;
                    IsShowingPostClearBackdrop = cleared;
                    Sprite chosen = cleared ? menuLoopScript.postClearMenuSprite : menuLoopScript.fallbackArtwork;
                    if (chosen != null)
                    {
                        backdropArtworkImage.sprite = chosen;
                    }
                }
            }
        }

        private void Update()
        {
            if (_usingVideo || fallbackArtworkRect == null) return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 0.42f);
            float scale = Mathf.Lerp(1.02f, 1.07f, wave);
            fallbackArtworkRect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
