using System.Collections;
using BloodDebt.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BloodDebt.UI
{
    /// <summary>
    /// Persistent full-screen curtain providing smooth black fade-out / fade-in scene transitions
    /// without interrupting Unity PlayMode test runners or leaving Time.timeScale frozen.
    /// </summary>
    public class SceneTransitionFader : MonoBehaviour
    {
        private static SceneTransitionFader s_instance;

        private CanvasGroup _canvasGroup;
        private bool _isTransitioning;

        public bool IsTransitioning => _isTransitioning;

        public static SceneTransitionFader EnsureInstance()
        {
            if (s_instance != null) return s_instance;
            var go = new GameObject("_SceneTransitionFader");
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<SceneTransitionFader>();
            return s_instance;
        }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instance = this;
            DontDestroyOnLoad(gameObject);
            BuildCurtainCanvas();
        }

        private void BuildCurtainCanvas()
        {
            Canvas canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            if (gameObject.GetComponent<CanvasScaler>() == null)
            {
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
            }

            var imgGo = new GameObject("FadeCurtain");
            imgGo.transform.SetParent(transform, false);
            var rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = imgGo.AddComponent<Image>();
            img.color = new Color(0.01f, 0.01f, 0.015f, 1f);
            img.raycastTarget = false;

            _canvasGroup = imgGo.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
        }

        public static void LoadSceneWithFade(string sceneName, float fadeOutSec = 0.22f, float fadeInSec = 0.28f)
        {
            Time.timeScale = 1.0f;
            GameEventBus.SetGamePaused(false);
            LocalTimeScaleService.Reset();

            if (Application.isBatchMode || fadeOutSec <= 0.01f)
            {
                SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
                return;
            }

            SceneTransitionFader fader = EnsureInstance();
            if (fader._isTransitioning)
            {
                return;
            }
            fader.StartCoroutine(fader.FadeAndLoadRoutine(sceneName, fadeOutSec, fadeInSec));
        }

        private IEnumerator FadeAndLoadRoutine(string sceneName, float fadeOutSec, float fadeInSec)
        {
            _isTransitioning = true;
            if (_canvasGroup != null)
            {
                _canvasGroup.blocksRaycasts = true;
                float t = 0f;
                while (t < fadeOutSec)
                {
                    t += Time.unscaledDeltaTime;
                    _canvasGroup.alpha = Mathf.Clamp01(t / fadeOutSec);
                    yield return null;
                }
                _canvasGroup.alpha = 1f;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (op != null && !op.isDone)
            {
                yield return null;
            }

            if (_canvasGroup != null)
            {
                float t = 0f;
                while (t < fadeInSec)
                {
                    t += Time.unscaledDeltaTime;
                    _canvasGroup.alpha = 1f - Mathf.Clamp01(t / fadeInSec);
                    yield return null;
                }
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
            }
            _isTransitioning = false;
        }
    }
}
