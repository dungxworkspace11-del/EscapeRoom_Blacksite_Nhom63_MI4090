using System.Collections;
using EscapeRoom.App.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Hiệu ứng cảm giác va chạm & phản hồi tức thời (Game Feel):
    /// Damage Vignette, URP ChromaticAberration pulse, CinemachineImpulseSource shake, và Floating Penalty Popup (không hiển thị điểm).
    /// </summary>
    public class GameFeelController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private GameplayFeedbackMediator _mediator;
        [SerializeField] private Volume _postProcessVolume;
        [SerializeField] private CinemachineImpulseSource _impulseSource;
        [SerializeField] private CanvasGroup _damageVignetteGroup;
        [SerializeField] private RectTransform _floatingPopupContainer;

        [Header("Impulse Forces")]
        [SerializeField] private float _laserHitImpulse = 0.75f;
        [SerializeField] private float _droneCatchImpulse = 0.65f;
        [SerializeField] private float _doorRumbleImpulse = 0.22f;

        private ChromaticAberration _chromaticAberration;
        private Coroutine _chromaticCoroutine;
        private Texture2D _vignetteTexture;
        private CanvasGroup _positiveVignetteGroup;

        private void Awake()
        {
            ResolveReferences();
            EnsureOverlayUi();
        }

        private void OnEnable()
        {
            if (_mediator != null)
            {
                _mediator.OnPenaltyTriggered += HandlePenaltyTriggered;
                _mediator.OnDoorUnlockedEvent += HandleDoorUnlocked;
            }
        }

        private void OnDisable()
        {
            if (_mediator != null)
            {
                _mediator.OnPenaltyTriggered -= HandlePenaltyTriggered;
                _mediator.OnDoorUnlockedEvent -= HandleDoorUnlocked;
            }

            ResetChromaticAberration();
        }

        private void OnDestroy()
        {
            ResetChromaticAberration();

            if (_damageVignetteGroup != null)
            {
                LeanTween.cancel(_damageVignetteGroup.gameObject);
            }

            if (_positiveVignetteGroup != null)
            {
                LeanTween.cancel(_positiveVignetteGroup.gameObject);
            }

            if (_vignetteTexture != null)
            {
                Destroy(_vignetteTexture);
            }
        }

        public void BindMediator(GameplayFeedbackMediator mediator)
        {
            if (_mediator != null)
            {
                _mediator.OnPenaltyTriggered -= HandlePenaltyTriggered;
                _mediator.OnDoorUnlockedEvent -= HandleDoorUnlocked;
            }

            _mediator = mediator;

            if (_mediator != null && isActiveAndEnabled)
            {
                _mediator.OnPenaltyTriggered += HandlePenaltyTriggered;
                _mediator.OnDoorUnlockedEvent += HandleDoorUnlocked;
            }
        }

        public void TriggerDamageFeedback(float impulseForce, string popupText, Color popupColor)
        {
            PulseDamageVignette(0.58f);
            PulseChromaticAberration(0.48f, 0.45f);
            TriggerImpulse(impulseForce);
            SpawnFloatingPopup(popupText, popupColor);
        }

        public void TriggerLaserDeathFeedback()
        {
            PulseDamageVignette(0.82f);
            PulseChromaticAberration(0.68f, 0.65f);
            TriggerImpulse(_laserHitImpulse);
            SpawnFloatingPopup("NHIỄM XẠ LASER", new Color(1f, 0.22f, 0.22f, 1f));
        }

        public void TriggerHintCost()
        {
            SpawnFloatingPopup("GỢI Ý BFS", UiElementFactory.AmberAccentColor);
        }

        public void TriggerDoorRumble()
        {
            TriggerImpulse(_doorRumbleImpulse);
        }

        public void TriggerLockMatchedFeedback(string label = "KHỚP NGÀM")
        {
            PulsePositiveVignette(0.22f);
            TriggerImpulse(0.15f);
            if (!string.IsNullOrWhiteSpace(label))
            {
                SpawnFloatingPopup(label, UiElementFactory.EmeraldPhosphorColor);
            }
        }

        public void TriggerUnlockCascadeFeel()
        {
            PulsePositiveVignette(0.22f);
            TriggerImpulse(0.15f);
        }

        public void SpawnFloatingPopup(string message, Color color)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            EnsureOverlayUi();
            if (_floatingPopupContainer == null)
            {
                return;
            }

            GameObject obj = new GameObject("FloatingPenaltyPopup");
            obj.transform.SetParent(_floatingPopupContainer, false);

            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(460f, 52f);
            rect.anchoredPosition = new Vector2(0f, 80f);

            CanvasGroup cg = obj.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.blocksRaycasts = false;

            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = message;
            tmp.fontSize = 30f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            LeanTween.moveY(rect, 170f, 1.15f).setEaseOutCubic().setIgnoreTimeScale(true);
            LeanTween.alphaCanvas(cg, 0f, 1.15f)
                .setEaseInQuad()
                .setIgnoreTimeScale(true)
                .setOnComplete(() =>
                {
                    if (obj != null)
                    {
                        Destroy(obj);
                    }
                });
        }

        private void HandlePenaltyTriggered(PenaltyKind kind, float secondsLost, int scoreLost)
        {
            int secs = Mathf.RoundToInt(secondsLost);
            switch (kind)
            {
                case PenaltyKind.LaserHit:
                    TriggerLaserDeathFeedback();
                    break;
                case PenaltyKind.DroneCatch:
                    TriggerDamageFeedback(
                        _droneCatchImpulse,
                        secs > 0 ? $"-{secs}s" : "NGUY HIỂM",
                        new Color(1f, 0.22f, 0.22f, 1f));
                    break;
                case PenaltyKind.HintUsed:
                    TriggerHintCost();
                    break;
            }
        }

        private void HandleDoorUnlocked()
        {
            TriggerDoorRumble();
        }

        private void PulseDamageVignette(float peakAlpha)
        {
            EnsureOverlayUi();
            if (_damageVignetteGroup == null)
            {
                return;
            }

            LeanTween.cancel(_damageVignetteGroup.gameObject);
            _damageVignetteGroup.alpha = 0f;
            LeanTween.alphaCanvas(_damageVignetteGroup, peakAlpha, 0.08f)
                .setIgnoreTimeScale(true)
                .setOnComplete(() =>
                {
                    if (_damageVignetteGroup != null)
                    {
                        LeanTween.alphaCanvas(_damageVignetteGroup, 0f, 0.42f)
                            .setEaseOutQuad()
                            .setIgnoreTimeScale(true);
                    }
                });
        }

        private void PulsePositiveVignette(float peakAlpha)
        {
            EnsureOverlayUi();
            if (_positiveVignetteGroup == null)
            {
                return;
            }

            LeanTween.cancel(_positiveVignetteGroup.gameObject);
            _positiveVignetteGroup.alpha = 0f;
            LeanTween.alphaCanvas(_positiveVignetteGroup, peakAlpha, 0.08f)
                .setIgnoreTimeScale(true)
                .setOnComplete(() =>
                {
                    if (_positiveVignetteGroup != null)
                    {
                        LeanTween.alphaCanvas(_positiveVignetteGroup, 0f, 0.42f)
                            .setEaseOutQuad()
                            .setIgnoreTimeScale(true);
                    }
                });
        }

        private void PulseChromaticAberration(float peakIntensity, float duration)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_chromaticAberration == null)
            {
                ResolveChromaticAberration();
            }

            if (_chromaticAberration == null)
            {
                return;
            }

            if (_chromaticCoroutine != null)
            {
                StopCoroutine(_chromaticCoroutine);
            }

            _chromaticCoroutine = StartCoroutine(ChromaticPulseCoroutine(peakIntensity, duration));
        }

        private void ResetChromaticAberration()
        {
            if (_chromaticCoroutine != null)
            {
                StopCoroutine(_chromaticCoroutine);
                _chromaticCoroutine = null;
            }

            if (_chromaticAberration != null)
            {
                _chromaticAberration.intensity.value = 0f;
            }
        }

        private IEnumerator ChromaticPulseCoroutine(float peakIntensity, float duration)
        {
            _chromaticAberration.active = true;
            _chromaticAberration.intensity.overrideState = true;
            _chromaticAberration.intensity.value = peakIntensity;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _chromaticAberration.intensity.value = Mathf.Lerp(peakIntensity, 0f, t);
                yield return null;
            }

            _chromaticAberration.intensity.value = 0f;
            _chromaticCoroutine = null;
        }

        private void TriggerImpulse(float force)
        {
            if (force <= 0f)
            {
                return;
            }

            if (_impulseSource == null)
            {
                _impulseSource = GetComponent<CinemachineImpulseSource>();
                if (_impulseSource == null)
                {
                    _impulseSource = FindFirstObjectByType<CinemachineImpulseSource>();
                }

                if (_impulseSource == null)
                {
                    _impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();
                }
            }

            _impulseSource.GenerateImpulseWithForce(force);
        }

        private void ResolveReferences()
        {
            if (_mediator == null)
            {
                _mediator = FindFirstObjectByType<GameplayFeedbackMediator>();
            }

            if (_postProcessVolume == null)
            {
                _postProcessVolume = FindFirstObjectByType<Volume>();
            }

            ResolveChromaticAberration();

            if (_impulseSource == null)
            {
                _impulseSource = GetComponent<CinemachineImpulseSource>();
                if (_impulseSource == null)
                {
                    _impulseSource = FindFirstObjectByType<CinemachineImpulseSource>();
                }
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                UniversalAdditionalCameraData camData = mainCam.GetUniversalAdditionalCameraData();
                if (camData != null)
                {
                    camData.renderPostProcessing = true;
                }
            }
        }

        private void ResolveChromaticAberration()
        {
            if (_postProcessVolume != null && _postProcessVolume.profile != null)
            {
                _postProcessVolume.profile.TryGet(out _chromaticAberration);
            }
        }

        private void EnsureOverlayUi()
        {
            if (_damageVignetteGroup != null && _positiveVignetteGroup != null && _floatingPopupContainer != null)
            {
                return;
            }

            Transform canvasParent = null;
            if (_damageVignetteGroup != null)
            {
                canvasParent = _damageVignetteGroup.transform.parent;
            }
            else if (_floatingPopupContainer != null)
            {
                canvasParent = _floatingPopupContainer.transform.parent;
            }
            else
            {
                Canvas canvas = UiElementFactory.CreateOverlayCanvas("GameFeel_Canvas", sortingOrder: 30);
                canvas.transform.SetParent(transform, false);
                canvasParent = canvas.transform;
            }

            if (_vignetteTexture == null)
            {
                _vignetteTexture = BuildVignetteTexture(128);
            }

            if (_damageVignetteGroup == null)
            {
                _damageVignetteGroup = CreateVignetteLayer(
                    canvasParent,
                    "DamageVignette",
                    new Color(0.9f, 0.08f, 0.08f, 1f));
            }

            if (_positiveVignetteGroup == null)
            {
                _positiveVignetteGroup = CreateVignetteLayer(
                    canvasParent,
                    "PositiveVignette",
                    new Color(0.08f, 0.88f, 0.72f, 1f));
            }

            if (_floatingPopupContainer == null)
            {
                GameObject popupRoot = new GameObject("FloatingPopups");
                popupRoot.transform.SetParent(canvasParent, false);
                _floatingPopupContainer = popupRoot.AddComponent<RectTransform>();
                _floatingPopupContainer.anchorMin = Vector2.zero;
                _floatingPopupContainer.anchorMax = Vector2.one;
                _floatingPopupContainer.offsetMin = Vector2.zero;
                _floatingPopupContainer.offsetMax = Vector2.zero;
            }
        }

        private CanvasGroup CreateVignetteLayer(Transform parent, string layerName, Color tintColor)
        {
            GameObject vignetteObj = new GameObject(layerName);
            vignetteObj.transform.SetParent(parent, false);
            RectTransform rect = vignetteObj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            RawImage rawImg = vignetteObj.AddComponent<RawImage>();
            rawImg.texture = _vignetteTexture;
            rawImg.color = tintColor;
            rawImg.raycastTarget = false;

            CanvasGroup group = vignetteObj.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private static Texture2D BuildVignetteTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.SmoothStep(0.45f, 1.25f, dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }
    }
}
