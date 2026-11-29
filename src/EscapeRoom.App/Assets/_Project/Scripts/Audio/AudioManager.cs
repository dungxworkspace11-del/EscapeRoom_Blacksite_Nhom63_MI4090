using System.Collections.Generic;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using UnityEngine;

namespace EscapeRoom.App.Audio
{
    /// <summary>
    /// Observer âm thanh tách riêng nhạc nền (BGM) và hiệu ứng (SFX), thực thi IAudioObserver.
    /// Lưu và khôi phục cài đặt âm lượng, trạng thái tắt tiếng cho màn hình Settings.
    /// </summary>
    public class AudioManager : MonoBehaviour, IAudioObserver
    {
        private const string BgmVolumePrefKey = "EscapeRoom_BgmVolume";
        private const string SfxVolumePrefKey = "EscapeRoom_SfxVolume";
        private const string MutePrefKey = "EscapeRoom_IsMuted";

        [Header("Audio Sources")]
        [SerializeField] private AudioSource _bgmSource;
        [SerializeField] private AudioSource _sfxSource;

        [Header("Nhac nen (BGM)")]
        [SerializeField] private AudioClip _bgmClip;

        [Header("Hieu ung am thanh (SFX)")]
        [SerializeField] private AudioClip _atmInteractClip;
        [SerializeField] private AudioClip _atmLockedClip;
        [SerializeField] private AudioClip _atmUnlockedClip;
        [SerializeField] private AudioClip _keycardPickupClip;
        [SerializeField] private AudioClip _laserHitClip;
        [SerializeField] private AudioClip _droneAlertClip;
        [SerializeField] private AudioClip _doorUnlockedClip;
        [SerializeField] private AudioClip _victoryClip;
        [SerializeField] private AudioClip _gameOverClip;

        private readonly Dictionary<AudioEventType, AudioClip> _sfxMap = new Dictionary<AudioEventType, AudioClip>();
        private float _bgmVolume = 0.5f;
        private float _sfxVolume = 0.8f;
        private bool _isMuted;

        public float BgmVolume => _bgmVolume;
        public float SfxVolume => _sfxVolume;
        public bool IsMuted => _isMuted;

        private void Awake()
        {
            EnsureAudioSources();
            BuildSfxLookup();
            LoadAudioSettings();
            ApplyAudioSettings();
        }

        private void Start()
        {
            PlayBackgroundMusic();
        }

        /// <summary>
        /// Nhận sự kiện âm thanh phát ra từ Core Logic (Observer Pattern).
        /// </summary>
        public void OnPlayAudio(AudioEventType audioEvent)
        {
            if (_isMuted || _sfxSource == null)
            {
                return;
            }

            if (_sfxMap.TryGetValue(audioEvent, out AudioClip clip) && clip != null)
            {
                _sfxSource.PlayOneShot(clip);
            }
        }

        /// <summary>
        /// Bắt đầu phát nhạc nền lặp vòng nếu đã gán BGM clip.
        /// </summary>
        public void PlayBackgroundMusic()
        {
            if (_bgmSource == null || _bgmClip == null)
            {
                return;
            }

            if (_bgmSource.clip != _bgmClip)
            {
                _bgmSource.clip = _bgmClip;
            }

            _bgmSource.loop = true;
            if (!_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }
        }

        /// <summary>
        /// Chỉnh âm lượng nhạc nền (0..1) và lưu cài đặt.
        /// </summary>
        public void SetBgmVolume(float volume)
        {
            _bgmVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(BgmVolumePrefKey, _bgmVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        /// <summary>
        /// Chỉnh âm lượng hiệu ứng SFX (0..1) và lưu cài đặt.
        /// </summary>
        public void SetSfxVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        /// <summary>
        /// Bật hoặc tắt toàn bộ âm thanh (Mute) và lưu cài đặt.
        /// </summary>
        public void SetMuted(bool isMuted)
        {
            _isMuted = isMuted;
            PlayerPrefs.SetInt(MutePrefKey, isMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        private void EnsureAudioSources()
        {
            if (_bgmSource == null)
            {
                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.playOnAwake = false;
                _bgmSource.loop = true;
            }

            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.loop = false;
            }
        }

        private void BuildSfxLookup()
        {
            _sfxMap[AudioEventType.AtmInteract] = _atmInteractClip;
            _sfxMap[AudioEventType.AtmLocked] = _atmLockedClip;
            _sfxMap[AudioEventType.AtmUnlocked] = _atmUnlockedClip;
            _sfxMap[AudioEventType.KeycardPickup] = _keycardPickupClip;
            _sfxMap[AudioEventType.LaserHit] = _laserHitClip;
            _sfxMap[AudioEventType.DroneAlert] = _droneAlertClip;
            _sfxMap[AudioEventType.DoorUnlocked] = _doorUnlockedClip;
            _sfxMap[AudioEventType.Victory] = _victoryClip;
            _sfxMap[AudioEventType.GameOver] = _gameOverClip;
        }

        private void LoadAudioSettings()
        {
            _bgmVolume = PlayerPrefs.GetFloat(BgmVolumePrefKey, 0.5f);
            _sfxVolume = PlayerPrefs.GetFloat(SfxVolumePrefKey, 0.8f);
            _isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
        }

        private void ApplyAudioSettings()
        {
            if (_bgmSource != null)
            {
                _bgmSource.volume = _isMuted ? 0f : _bgmVolume;
                _bgmSource.mute = _isMuted;
            }

            if (_sfxSource != null)
            {
                _sfxSource.volume = _isMuted ? 0f : _sfxVolume;
                _sfxSource.mute = _isMuted;
            }
        }
    }
}