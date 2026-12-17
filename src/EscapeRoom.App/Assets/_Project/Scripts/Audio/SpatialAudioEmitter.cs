using UnityEngine;

namespace EscapeRoom.App.Audio
{
    /// <summary>
    /// Nguồn phát âm thanh 3D gắn trực tiếp lên thiết bị (Door, Laser, Drone),
    /// tự đồng bộ âm lượng SFX và trạng thái Mute với AudioManager.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SpatialAudioEmitter : MonoBehaviour
    {
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private float _minDistance = 1.5f;
        [SerializeField] private float _maxDistance = 14f;
        [SerializeField] private float _baseVolume = 0.85f;

        private float _currentClipVolume = 1f;

        private void Awake()
        {
            ConfigureAudioSource();
        }

        private void OnEnable()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.OnVolumeChanged += RefreshVolume;
            }

            RefreshVolume();
        }

        private void OnDisable()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.OnVolumeChanged -= RefreshVolume;
            }
        }

        public void PlayOneShot(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || _audioSource == null)
            {
                return;
            }

            if (AudioManager.Instance != null && AudioManager.Instance.IsMuted)
            {
                return;
            }

            float sfxVol = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.8f;
            _audioSource.PlayOneShot(clip, Mathf.Clamp01(_baseVolume * volumeScale * sfxVol));
        }

        public void SetLoopClip(AudioClip clip, bool shouldPlay, float volumeScale = 1f, float pitch = 1f)
        {
            if (_audioSource == null)
            {
                ConfigureAudioSource();
            }

            if (_audioSource == null)
            {
                return;
            }

            _currentClipVolume = Mathf.Clamp01(volumeScale);
            _audioSource.loop = true;
            _audioSource.pitch = Mathf.Clamp(pitch, 0.4f, 2.2f);
            RefreshVolume();

            if (!shouldPlay || clip == null)
            {
                if (_audioSource.isPlaying)
                {
                    _audioSource.Stop();
                }

                return;
            }

            if (_audioSource.clip != clip)
            {
                _audioSource.clip = clip;
            }

            if (!_audioSource.isPlaying)
            {
                _audioSource.Play();
            }
        }

        public void SetPitch(float pitch)
        {
            if (_audioSource != null)
            {
                _audioSource.pitch = Mathf.Clamp(pitch, 0.4f, 2.2f);
            }
        }

        public void StopLoop()
        {
            if (_audioSource != null && _audioSource.isPlaying)
            {
                _audioSource.Stop();
            }
        }

        public void RefreshVolume()
        {
            if (_audioSource == null)
            {
                return;
            }

            bool isMuted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
            float sfxVol = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.8f;
            _audioSource.mute = isMuted;
            _audioSource.volume = isMuted ? 0f : Mathf.Clamp01(_baseVolume * _currentClipVolume * sfxVol);
        }

        private void ConfigureAudioSource()
        {
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null)
                {
                    _audioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 1f;
            _audioSource.dopplerLevel = 0f;
            _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _audioSource.minDistance = Mathf.Max(0.2f, _minDistance);
            _audioSource.maxDistance = Mathf.Max(_minDistance + 1f, _maxDistance);
        }
    }
}
