using System;

namespace EscapeRoom.App.Interaction
{
    /// <summary>
    /// Ngữ cảnh mở modal tương tác cho Seam #1 (ClueInspect, Keypad PIN, Fusebox...).
    /// </summary>
    public sealed class InteractableModalContext
    {
        public string EntityId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string BodyText { get; set; } = string.Empty;
        public string ClueText { get; set; } = string.Empty;
        public object Payload { get; set; }
    }

    /// <summary>
    /// Stage 3 Seam #1: Hợp đồng chung cho mọi Overlay/Modal tương tác 2D gắn với thiết bị 3D.
    /// </summary>
    public interface IInteractableModal
    {
        bool IsOpen { get; }
        event Action OnClosed;

        void Open(InteractableModalContext context);
        void Close();
    }
}
