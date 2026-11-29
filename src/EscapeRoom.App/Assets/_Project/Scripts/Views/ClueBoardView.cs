using TMPro;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho bảng gợi ý gắn tường: chỉ hiển thị chuỗi ClueText từ JSON màn chơi.
    /// </summary>
    public class ClueBoardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _clueText;

        private void Awake()
        {
            if (_clueText == null)
            {
                _clueText = GetComponentInChildren<TMP_Text>(includeInactive: true);
            }
        }

        /// <summary>
        /// Gán nội dung gợi ý lên bảng tường.
        /// </summary>
        public void SetClueText(string content)
        {
            if (_clueText == null)
            {
                _clueText = GetComponentInChildren<TMP_Text>(includeInactive: true);
            }

            if (_clueText != null)
            {
                _clueText.text = content ?? string.Empty;
            }
        }
    }
}