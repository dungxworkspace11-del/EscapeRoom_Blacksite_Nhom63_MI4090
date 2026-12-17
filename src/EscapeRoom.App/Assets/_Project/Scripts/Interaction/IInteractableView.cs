namespace EscapeRoom.App.Interaction
{
    /// <summary>
    /// Stage 3 Seam #1: Hợp đồng chung cho các View 3D có thể tương tác/highlight trong tầm nhìn hoặc vùng kích hoạt.
    /// </summary>
    public interface IInteractableView
    {
        string EntityId { get; }
        string PromptActionLabel { get; }
        bool CanOpenModal { get; }

        void SetHighlight(bool inRange, string prompt, bool isLocked);
        void OnInteracted(bool success);
    }
}
