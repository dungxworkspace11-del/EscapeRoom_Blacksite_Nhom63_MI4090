using EscapeRoom.App.Interaction;
using TMPro;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho bảng gợi ý gắn tường: hiển thị ClueText và thực thi IInteractableView (Seam #1)
    /// để người chơi có thể bấm [E] mở ClueInspectOverlay đọc rõ toàn bộ hồ sơ.
    /// </summary>
    public class ClueBoardView : MonoBehaviour, IInteractableView
    {
        [SerializeField] private TMP_Text _clueText;
        [SerializeField] private GameObject _highlightIndicator;
        [SerializeField] private string _entityId = "CLUE_BOARD";

        public string EntityId => _entityId;
        public string PromptActionLabel => "Kiểm tra Máy trạm dữ liệu [E]";
        public bool CanOpenModal => true;

        private void Awake()
        {
            if (_clueText == null)
            {
                _clueText = GetComponentInChildren<TMP_Text>(includeInactive: true);
            }

            if (_highlightIndicator != null)
            {
                _highlightIndicator.SetActive(false);
            }
        }

        public void SetHighlight(bool inRange, string prompt, bool isLocked)
        {
            if (_highlightIndicator != null && _highlightIndicator.activeSelf != inRange)
            {
                _highlightIndicator.SetActive(inRange);
            }
        }

        public void OnInteracted(bool success)
        {
        }

        public void SetClueText(string content)
        {
            if (_clueText == null)
            {
                _clueText = GetComponentInChildren<TMP_Text>(includeInactive: true);
            }

            if (_clueText != null)
            {
                float maxSize = _clueText.enableAutoSizing ? _clueText.fontSizeMax : _clueText.fontSize;
                if (maxSize > 0.01f)
                {
                    _clueText.enableAutoSizing = true;
                    _clueText.fontSizeMax = maxSize;
                    _clueText.fontSizeMin = Mathf.Max(0.05f, maxSize * 0.35f);
                }

                _clueText.textWrappingMode = TextWrappingModes.Normal;
                _clueText.text = content ?? string.Empty;
            }
        }
    }
}
