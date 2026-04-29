// ============================================================
// IInteractable.cs
// Interface cho tất cả object có thể tương tác trong game
// ============================================================
namespace CookingSystem.Core
{
    /// <summary>
    /// Interface cơ bản cho mọi object có thể tương tác.
    /// Implement interface này để object xuất hiện trong raycast của PlayerInteract.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Gọi khi player nhấn nút tương tác (E)</summary>
        void Interact(PlayerInteract player);

        /// <summary>Gọi khi raycast của player chạm vào object này</summary>
        void OnHoverEnter();

        /// <summary>Gọi khi raycast của player rời khỏi object này</summary>
        void OnHoverExit();

        /// <summary>Có thể tương tác không? (dùng để disable tương tác tạm thời)</summary>
        bool CanInteract { get; }
    }
}
