using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho cụm tia Laser: bật hoặc tắt hình ảnh tia đỏ theo trạng thái IsBeamActive của Core.
    /// </summary>
    public class LaserView : MonoBehaviour
    {
        [SerializeField] private GameObject _beamVisual;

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
        }

        /// <summary>
        /// Đồng bộ trạng thái bật/tắt tia Laser với LaserTrap thuần C#.
        /// </summary>
        public void SetBeamActive(bool isActive)
        {
            if (_beamVisual != null && _beamVisual.activeSelf != isActive)
            {
                _beamVisual.SetActive(isActive);
            }
        }
    }
}