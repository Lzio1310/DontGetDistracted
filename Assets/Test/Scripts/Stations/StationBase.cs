// ============================================================
// StationBase.cs
// Lớp cơ sở cho tất cả các bàn chế biến
// ============================================================
using UnityEngine;

namespace CookingSystem.Core
{
    /// <summary>
    /// Lớp cơ sở cho mọi loại Station (bàn) trong bếp.
    /// Xử lý logic đặt/lấy item, highlight khi player nhìn vào.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class StationBase : MonoBehaviour, IInteractable
    {
        // ─── Serialized Fields ───────────────────────────────
        [Header("Station Settings")]
        [SerializeField] protected string stationName = "Station";
        [SerializeField] protected Transform itemPlacementPoint; // Nơi đặt item lên bàn
        [SerializeField] protected MeshRenderer stationRenderer;

        [Header("Visual Feedback")]
        [SerializeField] protected Color normalColor = Color.white;
        [SerializeField] protected Color highlightColor = new Color(1f, 1f, 0.5f);
        [SerializeField] protected Color invalidColor = new Color(1f, 0.3f, 0.3f);

        // ─── State ──────────────────────────────────────────
        protected BaseItem currentItem = null;   // Item đang đặt trên bàn
        protected bool isHighlighted = false;
        protected Material stationMaterial;

        // ─── Properties ─────────────────────────────────────
        public BaseItem CurrentItem => currentItem;
        public bool HasItem => currentItem != null;
        public virtual bool CanInteract => true;
        public string StationName => stationName;

        // ─── Unity Lifecycle ─────────────────────────────────
        protected virtual void Awake()
        {
            // Tự động tìm placement point nếu chưa assign
            if (itemPlacementPoint == null)
            {
                var go = new GameObject("PlacementPoint");
                go.transform.SetParent(transform);
                // Đặt hơi cao hơn mặt bàn một chút
                go.transform.localPosition = new Vector3(0, 0.1f, 0);
                itemPlacementPoint = go.transform;
            }

            // Cache material để thay màu
            if (stationRenderer != null)
            {
                stationMaterial = stationRenderer.material;
                stationMaterial.color = normalColor;
            }
        }

        // ─── IInteractable ───────────────────────────────────
        public virtual void Interact(PlayerInteract player)
        {
            // Base logic: nếu player đang cầm gì, đặt xuống; ngược lại, nhặt lên
            if (player.IsHoldingItem)
                TryPlaceItemFromPlayer(player);
            else
                TryGiveItemToPlayer(player);
        }

        public virtual void OnHoverEnter()
        {
            isHighlighted = true;
            SetStationColor(highlightColor);
        }

        public virtual void OnHoverExit()
        {
            isHighlighted = false;
            SetStationColor(normalColor);
        }

        // ─── Item Management (Virtual để subclass override) ──
        /// <summary>
        /// Player đặt item xuống bàn
        /// </summary>
        protected virtual void TryPlaceItemFromPlayer(PlayerInteract player)
        {
            if (currentItem != null)
            {
                Debug.Log($"[{stationName}] Bàn đã có item rồi");
                return;
            }

            var item = player.HeldItem;
            if (!CanAcceptItem(item))
            {
                Debug.Log($"[{stationName}] Không thể đặt {item.ItemType} lên bàn này");
                FlashInvalidColor();
                return;
            }

            player.ReleaseItem();
            PlaceItemOnStation(item);
        }

        /// <summary>
        /// Player nhặt item từ bàn
        /// </summary>
        protected virtual void TryGiveItemToPlayer(PlayerInteract player)
        {
            if (currentItem == null)
            {
                Debug.Log($"[{stationName}] Không có item trên bàn");
                return;
            }

            var item = currentItem;
            RemoveItemFromStation();
            player.PickupItem(item);
        }

        /// <summary>
        /// Đặt item vật lý lên bàn
        /// </summary>
        protected virtual void PlaceItemOnStation(BaseItem item)
        {
            currentItem = item;
            item.OnPutDown(itemPlacementPoint.position, itemPlacementPoint.rotation);
            Debug.Log($"[{stationName}] Đã đặt {item.ItemType} lên bàn");
        }

        /// <summary>
        /// Lấy item khỏi bàn
        /// </summary>
        protected virtual void RemoveItemFromStation()
        {
            Debug.Log($"[{stationName}] Đã lấy {currentItem?.ItemType} khỏi bàn");
            currentItem = null;
        }

        /// <summary>
        /// Override để kiểm tra item có hợp lệ không (subclass)
        /// </summary>
        protected virtual bool CanAcceptItem(BaseItem item)
        {
            return item != null;
        }

        // ─── Visual Helpers ──────────────────────────────────
        protected void SetStationColor(Color color)
        {
            if (stationMaterial != null)
                stationMaterial.color = color;
        }

        protected void FlashInvalidColor()
        {
            // Tạm thời đổi màu đỏ rồi trả về
            SetStationColor(invalidColor);
            Invoke(nameof(RestoreHighlightColor), 0.3f);
        }

        private void RestoreHighlightColor()
        {
            SetStationColor(isHighlighted ? highlightColor : normalColor);
        }

        // ─── Gizmos ──────────────────────────────────────────
        protected virtual void OnDrawGizmosSelected()
        {
            if (itemPlacementPoint == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(itemPlacementPoint.position, 0.1f);
            Gizmos.DrawLine(transform.position, itemPlacementPoint.position);
        }
    }
}
