using System.Collections;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Views;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Cutscene chuyển cảnh khi bấm Play tại Scene_MainMenu:
    /// 1) CRT Power-Off thu gọn UI (0.0-0.28s)
    /// 2) Dolly Zoom chạy dọc hành lang 24m (0.12-1.30s) về (3, 1.55, 20.6), FOV -> 46°
    /// 3) Mở cửa Blast Door + chớp sáng Light Burst (1.05-2.25s) chuyển sang SceneTransitionService.
    /// </summary>
    public class MenuPortalTransition : MonoBehaviour
    {
        [SerializeField] private float _collapseDuration = 0.28f;
        [SerializeField] private Vector3 _targetCameraPos = new Vector3(3f, 1.55f, 20.6f);
        [SerializeField] private float _targetFov = 46f;
        [SerializeField] private float _burstMaxIntensity = 55f;

        private bool _isPlaying;

        public bool IsPlaying => _isPlaying;

        public void PlaySequenceAndLoad(
            CanvasGroup uiGroupToCollapse,
            DoorView backdropDoor,
            Light portalBurstLight,
            string targetScene,
            LoadIntent intent,
            LoadingInfo info)
        {
            if (_isPlaying)
            {
                return;
            }

            StartCoroutine(SequenceCoroutine(
                uiGroupToCollapse,
                backdropDoor,
                portalBurstLight,
                targetScene,
                intent,
                info));
        }

        private IEnumerator SequenceCoroutine(
            CanvasGroup uiGroupToCollapse,
            DoorView backdropDoor,
            Light portalBurstLight,
            string targetScene,
            LoadIntent intent,
            LoadingInfo info)
        {
            _isPlaying = true;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                MenuCameraSway sway = mainCam.GetComponent<MenuCameraSway>();
                if (sway != null)
                {
                    sway.SetSwayEnabled(false);
                }
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUiClick();
            }

            // 1. CRT Power-Off Collapse (0.0 - 0.28s)
            if (uiGroupToCollapse != null)
            {
                uiGroupToCollapse.blocksRaycasts = false;
                uiGroupToCollapse.interactable = false;
                LeanTween.cancel(uiGroupToCollapse.gameObject);
                LeanTween.scaleY(uiGroupToCollapse.gameObject, 0.02f, _collapseDuration)
                    .setEaseInBack()
                    .setIgnoreTimeScale(true);
                LeanTween.alphaCanvas(uiGroupToCollapse, 0f, _collapseDuration * 0.9f)
                    .setIgnoreTimeScale(true);
            }

            if (backdropDoor == null)
            {
                backdropDoor = FindFirstObjectByType<DoorView>();
            }

            GameObject tempLightObj = null;
            if (portalBurstLight == null)
            {
                tempLightObj = new GameObject("MenuPortalBurstLight");
                tempLightObj.transform.position = new Vector3(_targetCameraPos.x, 2.2f, _targetCameraPos.z + 2.2f);
                portalBurstLight = tempLightObj.AddComponent<Light>();
                portalBurstLight.type = LightType.Point;
                portalBurstLight.color = new Color(0.68f, 0.95f, 1f, 1f);
                portalBurstLight.range = 24f;
                portalBurstLight.intensity = 0f;
            }

            CanvasGroup flashGroup = CreateScreenFlashOverlay();

            Vector3 camStartPos = mainCam != null ? mainCam.transform.position : Vector3.zero;
            Quaternion camStartRot = mainCam != null ? mainCam.transform.rotation : Quaternion.identity;
            float camStartFov = mainCam != null ? mainCam.fieldOfView : 60f;
            float startBurstIntensity = portalBurstLight != null ? portalBurstLight.intensity : 0f;

            bool doorTriggered = false;
            float totalDuration = 2.25f;
            float elapsed = 0f;

            while (elapsed < totalDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                // 2. Dolly Zoom (0.12 - 1.30s)
                if (mainCam != null && elapsed >= 0.12f)
                {
                    float zoomT = Mathf.Clamp01((elapsed - 0.12f) / (1.30f - 0.12f));
                    float eased = EaseInOutCubic(zoomT);
                    mainCam.transform.position = Vector3.Lerp(camStartPos, _targetCameraPos, eased);
                    mainCam.transform.rotation = Quaternion.Slerp(camStartRot, Quaternion.identity, eased);
                    mainCam.fieldOfView = Mathf.Lerp(camStartFov, _targetFov, eased);
                }

                // 3. Blast Door Open + Light Burst (1.05 - 2.25s)
                if (elapsed >= 1.05f)
                {
                    if (!doorTriggered)
                    {
                        doorTriggered = true;
                        if (backdropDoor != null)
                        {
                            backdropDoor.SetUnlocked(true, immediate: false);
                        }
                    }

                    float burstT = Mathf.Clamp01((elapsed - 1.05f) / (2.25f - 1.05f));
                    float easedBurst = burstT * burstT;

                    if (portalBurstLight != null)
                    {
                        portalBurstLight.intensity = Mathf.Lerp(startBurstIntensity, _burstMaxIntensity, easedBurst);
                    }

                    if (flashGroup != null)
                    {
                        flashGroup.alpha = Mathf.Lerp(0f, 0.85f, easedBurst);
                    }
                }

                yield return null;
            }

            // Bắt đầu tải cảnh TRƯỚC khi hủy lớp flash (sortingOrder 100 phủ lên 90) để tránh nháy khung hình
            SceneTransitionService.EnsureInstance().LoadSceneWithOverlay(targetScene, intent, info);
            yield return new WaitForSecondsRealtime(0.28f);

            if (flashGroup != null)
            {
                Destroy(flashGroup.transform.root.gameObject);
            }

            if (tempLightObj != null)
            {
                Destroy(tempLightObj);
            }

            _isPlaying = false;
        }

        private CanvasGroup CreateScreenFlashOverlay()
        {
            Canvas canvas = UiElementFactory.CreateOverlayCanvas("MenuPortalFlash_Canvas", sortingOrder: 90);
            GameObject panel = UiElementFactory.CreatePanel(
                canvas.transform,
                "FlashPanel",
                new Color(0.84f, 0.96f, 1f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            Image img = panel.GetComponent<Image>();
            if (img != null)
            {
                img.raycastTarget = false;
            }

            CanvasGroup cg = panel.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
            return cg;
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }
    }
}
