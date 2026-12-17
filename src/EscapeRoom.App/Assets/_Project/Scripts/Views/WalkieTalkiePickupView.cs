using EscapeRoom.App.Audio;
using EscapeRoom.App.Interaction;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Vật phẩm Bộ đàm K.A.I đặt sát mặt bàn ở đầu LV01 (không xoay hay lơ lửng).
    /// Chớp đèn LED hổ phách và phát tiếng nhiễu sóng không gian định kỳ để dẫn người chơi tới nhặt [E].
    /// </summary>
    public class WalkieTalkiePickupView : MonoBehaviour, IInteractableView
    {
        [SerializeField] private string _entityId = "WALKIE_TALKIE";
        [SerializeField] private Light _ledLight;
        [SerializeField] private Renderer _ledRenderer;
        [SerializeField] private GameObject _highlightIndicator;
        [SerializeField] private SpatialAudioEmitter _spatialEmitter;
        [SerializeField] private float _chirpInterval = 4.2f;

        private bool _isCollected;
        private float _chirpTimer = 1.1f;
        private AudioClip _staticBurstClip;

        public string EntityId => _entityId;
        public string PromptActionLabel => "Nhặt Bộ Đàm K.A.I [E]";
        public bool CanOpenModal => false;
        public bool IsCollected => _isCollected;

        private void Awake()
        {
            if (_ledLight == null) _ledLight = GetComponentInChildren<Light>(includeInactive: true);
            if (_spatialEmitter == null) _spatialEmitter = GetComponent<SpatialAudioEmitter>();
            if (_highlightIndicator != null) _highlightIndicator.SetActive(false);
            _staticBurstClip = CreateStaticChirpClip();
        }

        private void Update()
        {
            if (_isCollected)
            {
                return;
            }

            float pulse = Mathf.Sin(Time.unscaledTime * 5.5f) > 0.2f ? 1f : 0.15f;
            if (_ledLight != null)
            {
                _ledLight.intensity = pulse * 2.2f;
            }

            if (_ledRenderer != null && _ledRenderer.material != null && _ledRenderer.material.HasProperty("_EmissionColor"))
            {
                _ledRenderer.material.SetColor("_EmissionColor", new Color(0.95f, 0.55f, 0.12f, 1f) * (pulse * 2.4f));
            }

            _chirpTimer -= Time.deltaTime;
            if (_chirpTimer <= 0f)
            {
                _chirpTimer = Mathf.Max(2.0f, _chirpInterval);
                if (_spatialEmitter != null && _staticBurstClip != null)
                {
                    _spatialEmitter.PlayOneShot(_staticBurstClip, 0.55f);
                }
            }
        }

        public void SetHighlight(bool inRange, string prompt, bool isLocked)
        {
            if (_highlightIndicator != null && _highlightIndicator.activeSelf != inRange && !_isCollected)
            {
                _highlightIndicator.SetActive(inRange);
            }
        }

        public void OnInteracted(bool success)
        {
            if (success)
            {
                Collect();
            }
        }

        public void Collect()
        {
            SetCollectedImmediate(true);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayRadioChirp(isOpening: true);
            }
        }

        public void SetCollectedImmediate(bool collected)
        {
            _isCollected = collected;
            if (_highlightIndicator != null)
            {
                _highlightIndicator.SetActive(false);
            }

            gameObject.SetActive(!collected);
        }

        private static AudioClip CreateStaticChirpClip()
        {
            const int sampleRate = 22050;
            int length = Mathf.RoundToInt(sampleRate * 0.28f);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Sin(Mathf.PI * (i / (float)length));
                float carrier = Mathf.Sin(2f * Mathf.PI * 1420f * t) * 0.25f;
                float noise = (Mathf.PerlinNoise(i * 0.37f, 0.5f) * 2f - 1f) * 0.35f;
                data[i] = (carrier + noise) * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create("RadioStaticChirp", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
