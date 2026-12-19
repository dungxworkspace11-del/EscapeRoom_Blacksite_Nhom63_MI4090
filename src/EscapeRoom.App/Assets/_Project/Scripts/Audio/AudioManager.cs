using System;
using System.Collections;
using System.Collections.Generic;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using UnityEngine;

namespace EscapeRoom.App.Audio
{
    /// <summary>
    /// AudioManager 5-Bus (DontDestroyOnLoad singleton) thực thi IAudioObserver:
    /// Dual BGM crossfade (1.2s), Ambience + pipe hiss ngẫu nhiên (25-45s),
    /// SFX 9 sự kiện Core + UI/Radio/View/Flashlight helpers, và Heartbeat khẩn cấp (< 15s).
    /// </summary>
    public class AudioManager : MonoBehaviour, IAudioObserver
    {
        public static AudioManager Instance { get; private set; }

        private const string BgmVolumePrefKey = "EscapeRoom_BgmVolume";
        private const string SfxVolumePrefKey = "EscapeRoom_SfxVolume";
        private const string MutePrefKey = "EscapeRoom_IsMuted";

        [Header("5-Bus Audio Sources")]
        [SerializeField] private AudioSource _bgmSourceA;
        [SerializeField] private AudioSource _bgmSourceB;
        [SerializeField] private AudioSource _ambienceSource;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioSource _sfxLoopSource;
        [SerializeField] private AudioSource _heartbeatSource;

        [Header("Nhac nen (BGM & Tension)")]
        [SerializeField] private AudioClip _bgmClip;
        [SerializeField] private AudioClip _bgmTensionClip;
        [SerializeField] private float _crossfadeDuration = 1.2f;

        [Header("Moi truong (Ambience & Pipe Hiss)")]
        [SerializeField] private AudioClip _ambienceClip;
        [SerializeField] private AudioClip[] _pipeHissClips;
        [SerializeField] private float _ambienceVolumeScale = 0.55f;

        [Header("Hieu ung am thanh Core (9 AudioEventType)")]
        [SerializeField] private AudioClip _atmInteractClip;
        [SerializeField] private AudioClip _atmLockedClip;
        [SerializeField] private AudioClip _atmUnlockedClip;
        [SerializeField] private AudioClip _keycardPickupClip;
        [SerializeField] private AudioClip _laserHitClip;
        [SerializeField] private AudioClip _droneAlertClip;
        [SerializeField] private AudioClip _doorUnlockedClip;
        [SerializeField] private AudioClip _victoryClip;
        [SerializeField] private AudioClip _gameOverClip;

        [Header("Hieu ung UI / Radio / Rig / Heartbeat")]
        [SerializeField] private AudioClip _uiClickClip;
        [SerializeField] private AudioClip _toastClip;
        [SerializeField] private AudioClip _radioOpenClip;
        [SerializeField] private AudioClip _radioCloseClip;
        [SerializeField] private AudioClip _typewriterBlipClip;
        [SerializeField] private AudioClip _viewToggleClip;
        [SerializeField] private AudioClip _flashlightToggleClip;
        [SerializeField] private AudioClip _heartbeatClip;

        [Header("Hieu ung Cua")]
        [SerializeField] private AudioClip _doorUnlockBeepClip;
        [SerializeField] private AudioClip _doorThudClip;

        [Header("Hieu ung Hologram / Hack / Walkie-Phone (Stage 3A)")]
        [SerializeField] private AudioClip _hologramOpenClip;
        [SerializeField] private AudioClip _hologramCloseClip;
        [SerializeField] private AudioClip _hackDecryptLoopClip;
        [SerializeField] private AudioClip _hackSuccessClip;
        [SerializeField] private AudioClip _phoneToggleClip;

        public event Action OnVolumeChanged;

        private readonly Dictionary<AudioEventType, AudioClip> _sfxMap = new Dictionary<AudioEventType, AudioClip>();
        private float _bgmVolume = 0.5f;
        private float _sfxVolume = 0.8f;
        private float _sfxLoopVolumeScale = 0.55f;
        private bool _isMuted;

        private bool _usingBgmA = true;
        private float _bgmWeightA = 1f;
        private float _bgmWeightB;
        private bool _isTensionMode;
        private Coroutine _crossfadeCoroutine;
        private Coroutine _pipeHissCoroutine;

        public float BgmVolume => _bgmVolume;
        public float SfxVolume => _sfxVolume;
        public bool IsMuted => _isMuted;
        public bool IsTensionMode => _isTensionMode;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Instance.AdoptMissingClipsFrom(this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureAudioSources();
            BuildSfxLookup();
            LoadAudioSettings();
            ApplyAudioSettings();
        }

        private void Start()
        {
            PlayBackgroundMusic();
            StartAmbienceLoop();
        }

        private void OnDestroy()
        {
            StopHackDecryptLoop();
            if (Instance == this)
            {
                Instance = null;
            }
        }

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

        public void PlayBackgroundMusic()
        {
            AudioClip target = _isTensionMode && _bgmTensionClip != null ? _bgmTensionClip : _bgmClip;
            if (target == null)
            {
                return;
            }

            AudioSource active = _usingBgmA ? _bgmSourceA : _bgmSourceB;
            if (active == null)
            {
                return;
            }

            if (active.clip != target)
            {
                active.clip = target;
            }

            active.loop = true;
            if (!active.isPlaying)
            {
                active.Play();
            }

            ApplyAudioSettings();
        }

        public void SetTensionMode(bool isTension)
        {
            if (_isTensionMode == isTension)
            {
                return;
            }

            _isTensionMode = isTension;
            AudioClip nextClip = isTension && _bgmTensionClip != null ? _bgmTensionClip : _bgmClip;
            if (nextClip != null)
            {
                CrossfadeBgm(nextClip, _crossfadeDuration);
            }
        }

        public void CrossfadeBgm(AudioClip nextClip, float duration = 1.2f)
        {
            if (nextClip == null)
            {
                return;
            }

            AudioSource current = _usingBgmA ? _bgmSourceA : _bgmSourceB;
            if (current != null && current.clip == nextClip && current.isPlaying)
            {
                return;
            }

            if (_crossfadeCoroutine != null)
            {
                StopCoroutine(_crossfadeCoroutine);
            }

            _crossfadeCoroutine = StartCoroutine(CrossfadeBgmCoroutine(nextClip, Mathf.Max(0.1f, duration)));
        }

        public void UpdateHeartbeat(float remainingSeconds, bool isPlaying)
        {
            if (_heartbeatSource == null || _heartbeatClip == null)
            {
                return;
            }

            if (!isPlaying || Time.timeScale <= 0f || _isMuted || remainingSeconds > 15f || remainingSeconds <= 0f)
            {
                if (_heartbeatSource.isPlaying)
                {
                    _heartbeatSource.Pause();
                }

                return;
            }

            if (_heartbeatSource.clip != _heartbeatClip)
            {
                _heartbeatSource.clip = _heartbeatClip;
            }

            _heartbeatSource.loop = true;
            float urgency = 1f - Mathf.Clamp01(remainingSeconds / 15f);
            _heartbeatSource.volume = Mathf.Lerp(0.18f, 0.85f, urgency) * _sfxVolume;
            _heartbeatSource.pitch = Mathf.Lerp(0.95f, 1.45f, urgency);

            if (!_heartbeatSource.isPlaying)
            {
                _heartbeatSource.Play();
            }
        }

        public void PlayUiClick() => PlayClip(_uiClickClip != null ? _uiClickClip : _atmInteractClip, 0.65f);
        public void PlayToast() => PlayClip(_toastClip != null ? _toastClip : _keycardPickupClip, 0.6f);
        public void PlayRadioChirp(bool isOpening = true)
        {
            AudioClip clip = isOpening
                ? (_radioOpenClip != null ? _radioOpenClip : _uiClickClip)
                : (_radioCloseClip != null ? _radioCloseClip : _uiClickClip);
            PlayClip(clip, 0.7f);
        }

        public void PlayTypewriterBlip() => PlayClip(_typewriterBlipClip != null ? _typewriterBlipClip : _uiClickClip, 0.35f);
        public void PlayViewToggle() => PlayClip(_viewToggleClip != null ? _viewToggleClip : _uiClickClip, 0.75f);
        public void PlayFlashlightToggle() => PlayClip(_flashlightToggleClip != null ? _flashlightToggleClip : _viewToggleClip, 0.8f);

        public void PlayDoorUnlockSequenceBeep()
        {
            AudioClip clip = _doorUnlockBeepClip != null ? _doorUnlockBeepClip
                : (_atmUnlockedClip != null ? _atmUnlockedClip
                : (_toastClip != null ? _toastClip : _uiClickClip));
            PlayClip(clip, 0.78f);
        }

        public void PlayDoorThud()
        {
            AudioClip clip = _doorThudClip != null ? _doorThudClip
                : (_doorUnlockedClip != null ? _doorUnlockedClip : _atmLockedClip);
            PlayClip(clip, 0.85f);
        }

        public void PlayHologramOpen()
        {
            AudioClip clip = _hologramOpenClip != null ? _hologramOpenClip
                : (_radioOpenClip != null ? _radioOpenClip
                : (_viewToggleClip != null ? _viewToggleClip : _uiClickClip));
            PlayClip(clip, 0.78f);
        }

        public void PlayHologramClose()
        {
            AudioClip clip = _hologramCloseClip != null ? _hologramCloseClip
                : (_radioCloseClip != null ? _radioCloseClip
                : (_viewToggleClip != null ? _viewToggleClip : _uiClickClip));
            PlayClip(clip, 0.72f);
        }

        public void StartHackDecryptLoop()
        {
            if (_sfxLoopSource == null)
            {
                _sfxLoopSource = EnsureChildAudioSource(_sfxLoopSource, "Bus_SFX_Loop", loop: true);
            }

            if (_sfxLoopSource == null)
            {
                return;
            }

            AudioClip clip = _hackDecryptLoopClip != null ? _hackDecryptLoopClip : _typewriterBlipClip;
            if (clip == null)
            {
                return;
            }

            _sfxLoopVolumeScale = _hackDecryptLoopClip != null ? 0.55f : 0.32f;
            if (_sfxLoopSource.clip != clip)
            {
                _sfxLoopSource.clip = clip;
            }

            _sfxLoopSource.loop = true;
            _sfxLoopSource.mute = _isMuted;
            _sfxLoopSource.volume = _isMuted ? 0f : _sfxVolume * _sfxLoopVolumeScale;

            if (!_isMuted && !_sfxLoopSource.isPlaying)
            {
                _sfxLoopSource.Play();
            }
        }

        public void StopHackDecryptLoop()
        {
            if (_sfxLoopSource != null && _sfxLoopSource.isPlaying)
            {
                _sfxLoopSource.Stop();
            }
        }

        public void PlayHackSuccess()
        {
            AudioClip clip = _hackSuccessClip != null ? _hackSuccessClip
                : (_atmUnlockedClip != null ? _atmUnlockedClip
                : (_toastClip != null ? _toastClip : _uiClickClip));
            PlayClip(clip, 0.85f);
        }

        public void PlayPhoneToggle(bool opening)
        {
            AudioClip clip = _phoneToggleClip != null ? _phoneToggleClip
                : (opening
                    ? (_radioOpenClip != null ? _radioOpenClip : _uiClickClip)
                    : (_radioCloseClip != null ? _radioCloseClip : _uiClickClip));
            PlayClip(clip, opening ? 0.75f : 0.65f);
        }

        public void PlayClip(AudioClip clip, float volumeScale = 1f)
        {
            if (_isMuted || _sfxSource == null || clip == null)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        public void SetBgmVolume(float volume)
        {
            _bgmVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(BgmVolumePrefKey, _bgmVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public void SetSfxVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public void SetMuted(bool isMuted)
        {
            _isMuted = isMuted;
            PlayerPrefs.SetInt(MutePrefKey, isMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        private void StartAmbienceLoop()
        {
            if (_ambienceSource != null && _ambienceClip != null)
            {
                _ambienceSource.clip = _ambienceClip;
                _ambienceSource.loop = true;
                if (!_ambienceSource.isPlaying)
                {
                    _ambienceSource.Play();
                }
            }

            if (_pipeHissCoroutine == null && _pipeHissClips != null && _pipeHissClips.Length > 0)
            {
                _pipeHissCoroutine = StartCoroutine(PipeHissLoopCoroutine());
            }
        }

        private IEnumerator CrossfadeBgmCoroutine(AudioClip nextClip, float duration)
        {
            AudioSource incoming = _usingBgmA ? _bgmSourceB : _bgmSourceA;
            AudioSource outgoing = _usingBgmA ? _bgmSourceA : _bgmSourceB;
            _usingBgmA = !_usingBgmA;

            float startWeightA = _bgmWeightA;
            float startWeightB = _bgmWeightB;
            float targetWeightA = _usingBgmA ? 1f : 0f;
            float targetWeightB = _usingBgmA ? 0f : 1f;

            if (incoming != null)
            {
                if (incoming.clip != nextClip)
                {
                    incoming.clip = nextClip;
                }

                incoming.loop = true;
                if (!incoming.isPlaying)
                {
                    incoming.Play();
                }
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _bgmWeightA = Mathf.Lerp(startWeightA, targetWeightA, t);
                _bgmWeightB = Mathf.Lerp(startWeightB, targetWeightB, t);
                ApplyBgmVolumes();
                yield return null;
            }

            _bgmWeightA = targetWeightA;
            _bgmWeightB = targetWeightB;
            ApplyBgmVolumes();

            if (outgoing != null && outgoing.isPlaying)
            {
                outgoing.Stop();
            }

            _crossfadeCoroutine = null;
        }

        private IEnumerator PipeHissLoopCoroutine()
        {
            while (true)
            {
                float wait = UnityEngine.Random.Range(25f, 45f);
                yield return new WaitForSecondsRealtime(wait);

                if (_isMuted || _sfxSource == null || _pipeHissClips == null || _pipeHissClips.Length == 0)
                {
                    continue;
                }

                if (Time.timeScale <= 0f)
                {
                    continue;
                }

                AudioClip clip = _pipeHissClips[UnityEngine.Random.Range(0, _pipeHissClips.Length)];
                if (clip != null)
                {
                    _sfxSource.PlayOneShot(clip, 0.45f);
                }
            }
        }

        private void EnsureAudioSources()
        {
            _bgmSourceA = EnsureChildAudioSource(_bgmSourceA, "Bus_BGM_A", loop: true);
            _bgmSourceB = EnsureChildAudioSource(_bgmSourceB, "Bus_BGM_B", loop: true);
            _ambienceSource = EnsureChildAudioSource(_ambienceSource, "Bus_Ambience", loop: true);
            _sfxSource = EnsureChildAudioSource(_sfxSource, "Bus_SFX", loop: false);
            _sfxLoopSource = EnsureChildAudioSource(_sfxLoopSource, "Bus_SFX_Loop", loop: true);
            _heartbeatSource = EnsureChildAudioSource(_heartbeatSource, "Bus_Heartbeat", loop: true);
        }

        private AudioSource EnsureChildAudioSource(AudioSource existing, string childName, bool loop)
        {
            if (existing != null)
            {
                existing.playOnAwake = false;
                existing.loop = loop;
                return existing;
            }

            Transform existingChild = transform.Find(childName);
            GameObject targetObj;
            if (existingChild != null)
            {
                targetObj = existingChild.gameObject;
            }
            else
            {
                targetObj = new GameObject(childName);
                targetObj.transform.SetParent(transform, false);
            }

            AudioSource src = targetObj.GetComponent<AudioSource>();
            if (src == null)
            {
                src = targetObj.AddComponent<AudioSource>();
            }

            src.playOnAwake = false;
            src.loop = loop;
            return src;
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
            ApplyBgmVolumes();

            if (_ambienceSource != null)
            {
                _ambienceSource.volume = _isMuted ? 0f : _bgmVolume * _ambienceVolumeScale;
                _ambienceSource.mute = _isMuted;
            }

            if (_sfxSource != null)
            {
                _sfxSource.volume = _isMuted ? 0f : _sfxVolume;
                _sfxSource.mute = _isMuted;
            }

            if (_sfxLoopSource != null)
            {
                _sfxLoopSource.volume = _isMuted ? 0f : _sfxVolume * _sfxLoopVolumeScale;
                _sfxLoopSource.mute = _isMuted;
            }

            if (_heartbeatSource != null)
            {
                _heartbeatSource.mute = _isMuted;
                if (_isMuted && _heartbeatSource.isPlaying)
                {
                    _heartbeatSource.Pause();
                }
            }

            OnVolumeChanged?.Invoke();
        }

        private void ApplyBgmVolumes()
        {
            float baseVol = _isMuted ? 0f : _bgmVolume;
            if (_bgmSourceA != null)
            {
                _bgmSourceA.volume = baseVol * _bgmWeightA;
                _bgmSourceA.mute = _isMuted;
            }

            if (_bgmSourceB != null)
            {
                _bgmSourceB.volume = baseVol * _bgmWeightB;
                _bgmSourceB.mute = _isMuted;
            }
        }

        private void AdoptMissingClipsFrom(AudioManager source)
        {
            if (source == null)
            {
                return;
            }

            if (_bgmClip == null) _bgmClip = source._bgmClip;
            if (_bgmTensionClip == null) _bgmTensionClip = source._bgmTensionClip;
            if (_ambienceClip == null) _ambienceClip = source._ambienceClip;
            if ((_pipeHissClips == null || _pipeHissClips.Length == 0) && source._pipeHissClips != null)
            {
                _pipeHissClips = source._pipeHissClips;
            }

            if (_atmInteractClip == null) _atmInteractClip = source._atmInteractClip;
            if (_atmLockedClip == null) _atmLockedClip = source._atmLockedClip;
            if (_atmUnlockedClip == null) _atmUnlockedClip = source._atmUnlockedClip;
            if (_keycardPickupClip == null) _keycardPickupClip = source._keycardPickupClip;
            if (_laserHitClip == null) _laserHitClip = source._laserHitClip;
            if (_droneAlertClip == null) _droneAlertClip = source._droneAlertClip;
            if (_doorUnlockedClip == null) _doorUnlockedClip = source._doorUnlockedClip;
            if (_victoryClip == null) _victoryClip = source._victoryClip;
            if (_gameOverClip == null) _gameOverClip = source._gameOverClip;

            if (_uiClickClip == null) _uiClickClip = source._uiClickClip;
            if (_toastClip == null) _toastClip = source._toastClip;
            if (_radioOpenClip == null) _radioOpenClip = source._radioOpenClip;
            if (_radioCloseClip == null) _radioCloseClip = source._radioCloseClip;
            if (_typewriterBlipClip == null) _typewriterBlipClip = source._typewriterBlipClip;
            if (_viewToggleClip == null) _viewToggleClip = source._viewToggleClip;
            if (_flashlightToggleClip == null) _flashlightToggleClip = source._flashlightToggleClip;
            if (_heartbeatClip == null) _heartbeatClip = source._heartbeatClip;
            if (_doorUnlockBeepClip == null) _doorUnlockBeepClip = source._doorUnlockBeepClip;
            if (_doorThudClip == null) _doorThudClip = source._doorThudClip;
            if (_hologramOpenClip == null) _hologramOpenClip = source._hologramOpenClip;
            if (_hologramCloseClip == null) _hologramCloseClip = source._hologramCloseClip;
            if (_hackDecryptLoopClip == null) _hackDecryptLoopClip = source._hackDecryptLoopClip;
            if (_hackSuccessClip == null) _hackSuccessClip = source._hackSuccessClip;
            if (_phoneToggleClip == null) _phoneToggleClip = source._phoneToggleClip;

            BuildSfxLookup();
            PlayBackgroundMusic();
            StartAmbienceLoop();
        }
    }
}