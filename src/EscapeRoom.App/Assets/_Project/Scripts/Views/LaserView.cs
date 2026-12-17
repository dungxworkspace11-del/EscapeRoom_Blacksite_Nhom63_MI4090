using System;
using EscapeRoom.App.Audio;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View cho cụm tia Laser: bật/tắt hình ảnh tia đỏ và âm thanh 3D theo trạng thái IsBeamActive của Core.
    /// </summary>
    public class LaserView : MonoBehaviour
    {
        [SerializeField] private GameObject _beamVisual;
        [SerializeField] private SpatialAudioEmitter _audioEmitter;
        [SerializeField] private AudioClip _beamHumLoopClip;
        [SerializeField] private AudioClip _beamToggleClip;

        public event Action<bool> OnBeamStateChanged;

        private bool _hasInitializedState;
        private bool _isBeamActive;

        public bool IsBeamActive => _isBeamActive;

        private void Awake()
        {
            if (_beamVisual == null)
            {
                Transform found = transform.Find("BeamVisual");
                if (found != null)
                {
                    _beamVisual = found.gameObject;
                }
            }

            if (_audioEmitter == null)
            {
                _audioEmitter = GetComponent<SpatialAudioEmitter>();
            }
        }

        public void SetBeamActive(bool isActive)
        {
            bool changed = !_hasInitializedState || _isBeamActive != isActive;
            _hasInitializedState = true;
            _isBeamActive = isActive;

            if (_beamVisual != null && _beamVisual.activeSelf != isActive)
            {
                _beamVisual.SetActive(isActive);
            }

            if (changed)
            {
                if (_audioEmitter != null)
                {
                    if (_beamHumLoopClip != null)
                    {
                        _audioEmitter.SetLoopClip(_beamHumLoopClip, isActive, volumeScale: 0.45f, pitch: 1f);
                    }

                    if (_beamToggleClip != null)
                    {
                        _audioEmitter.PlayOneShot(_beamToggleClip, isActive ? 0.65f : 0.4f);
                    }
                }

                OnBeamStateChanged?.Invoke(isActive);
            }
        }
    }
}
