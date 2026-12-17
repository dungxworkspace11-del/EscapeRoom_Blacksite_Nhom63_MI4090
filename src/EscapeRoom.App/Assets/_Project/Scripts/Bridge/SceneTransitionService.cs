using System;
using System.Collections;
using EscapeRoom.App.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Điều phối chuyển cảnh bất đồng bộ kèm LoadingScreenOverlay (DontDestroyOnLoad).
    /// Bảo đảm đồng hồ game chỉ bắt đầu đếm khi màn hình chờ đã mờ hẳn (không mất 0s nào của người chơi).
    /// </summary>
    public class SceneTransitionService : MonoBehaviour
    {
        public static SceneTransitionService Instance { get; private set; }

        private const float SceneLoadWeight = 0.65f;
        private const float MinFullLoadingSeconds = 1.5f;
        private const float FadeInDuration = 0.25f;
        private const float FadeOutDuration = 0.4f;

        private bool _isTransitioning;

        public bool IsTransitioning => _isTransitioning;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static SceneTransitionService EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }

            SceneTransitionService existing = FindFirstObjectByType<SceneTransitionService>();
            if (existing != null)
            {
                return existing;
            }

            GameObject obj = new GameObject("SceneTransitionService");
            return obj.AddComponent<SceneTransitionService>();
        }

        public void LoadSceneWithOverlay(
            string targetSceneName,
            LoadIntent intent,
            LoadingInfo info,
            Action onReadyToStart = null)
        {
            if (_isTransitioning)
            {
                return;
            }

            StartCoroutine(LoadSceneCoroutine(targetSceneName, intent, info, onReadyToStart));
        }

        public void RunSectorTransition(
            LoadingInfo info,
            Action buildWork,
            Action onReadyToStart = null,
            float fadeDuration = 0.4f)
        {
            if (_isTransitioning)
            {
                buildWork?.Invoke();
                onReadyToStart?.Invoke();
                return;
            }

            StartCoroutine(SectorTransitionCoroutine(info, buildWork, onReadyToStart, fadeDuration));
        }

        private IEnumerator LoadSceneCoroutine(
            string targetSceneName,
            LoadIntent intent,
            LoadingInfo info,
            Action onReadyToStart)
        {
            _isTransitioning = true;
            GameLaunchContext.PrepareLoading(intent, info);
            GameLaunchContext.IsTransitionServiceActive = true;

            LoadingScreenOverlay overlay = LoadingScreenOverlay.EnsureInstance();
            overlay.ShowForIntent(intent, info);
            overlay.FadeIn(FadeInDuration);

            float startRealtime = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(FadeInDuration);

            AsyncOperation asyncOp = SceneManager.LoadSceneAsync(targetSceneName);
            if (asyncOp != null)
            {
                asyncOp.allowSceneActivation = false;
                while (asyncOp.progress < 0.9f)
                {
                    float norm = Mathf.Clamp01(asyncOp.progress / 0.9f);
                    overlay.SetProgress(norm * SceneLoadWeight);
                    yield return null;
                }

                overlay.SetProgress(SceneLoadWeight);
                asyncOp.allowSceneActivation = true;
                while (!asyncOp.isDone)
                {
                    yield return null;
                }
            }

            yield return null;

            GameplayController controller = FindFirstObjectByType<GameplayController>();
            if (controller != null)
            {
                yield return controller.PrepareInitialLevelCoroutine(p =>
                {
                    overlay.SetProgress(SceneLoadWeight + Mathf.Clamp01(p) * (1f - SceneLoadWeight));
                });
            }
            else
            {
                overlay.SetProgress(1f);
            }

            if (intent == LoadIntent.SessionStart || intent == LoadIntent.SaveRestore)
            {
                float elapsed = Time.realtimeSinceStartup - startRealtime;
                float remainingWait = MinFullLoadingSeconds - elapsed;
                if (remainingWait > 0f)
                {
                    yield return new WaitForSecondsRealtime(remainingWait);
                }
            }

            overlay.SetProgress(1f);
            GameLaunchContext.IsTransitionServiceActive = false;

            if (controller != null)
            {
                controller.BeginPreparedSession();
            }

            onReadyToStart?.Invoke();
            overlay.FadeOut(FadeOutDuration);
            yield return new WaitForSecondsRealtime(FadeOutDuration);
            _isTransitioning = false;
        }

        private IEnumerator SectorTransitionCoroutine(
            LoadingInfo info,
            Action buildWork,
            Action onReadyToStart,
            float fadeDuration)
        {
            _isTransitioning = true;
            float clampedFade = Mathf.Clamp(fadeDuration, 0.35f, 0.6f);

            LoadingScreenOverlay overlay = LoadingScreenOverlay.EnsureInstance();
            overlay.ShowForIntent(LoadIntent.SectorTransition, info);
            overlay.FadeIn(clampedFade * 0.5f);
            yield return new WaitForSecondsRealtime(clampedFade * 0.5f);

            overlay.SetProgress(0.65f);
            buildWork?.Invoke();
            yield return null;

            overlay.SetProgress(1f);
            onReadyToStart?.Invoke();
            overlay.FadeOut(clampedFade * 0.5f);
            yield return new WaitForSecondsRealtime(clampedFade * 0.5f);
            _isTransitioning = false;
        }
    }
}
