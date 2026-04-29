// ============================================================
// ItemData.cs
// ScriptableObject định nghĩa metadata của từng loại item
// ============================================================
using UnityEngine;

namespace CookingSystem.Core
{
    /// <summary>
    /// Phân loại item trong game
    /// </summary>
    public enum ItemType
    {
        None = 0,
        Plate = 1,
        BreadBottom = 2,
        Lettuce = 3,
        Tomato = 4,
        RawMeat = 5,
        CookedMeat = 6,
        BurnedMeat = 7,
        Sauce = 8,
        BreadTop = 9,
        CompletedBurger = 10,
       
        Chikcen =11 ,

    }

    /// <summary>
    /// ScriptableObject chứa dữ liệu tĩnh của một loại item.
    /// Tạo bằng cách: Right-click > Create > CookingSystem > Item Data
    /// </summary>
    [CreateAssetMenu(fileName = "New Item", menuName = "CookingSystem/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("Thông tin cơ bản")]
        [Tooltip("Loại item này là gì")]
        public ItemType itemType;

        [Tooltip("Tên hiển thị trong UI")]
        public string displayName;

        [Tooltip("Mô tả ngắn")]
        [TextArea(2, 4)]
        public string description;

        [Header("Visual")]
        [Tooltip("Icon hiển thị trong UI / HUD")]
        public Sprite icon;

        [Tooltip("Prefab 3D của item này trong thế giới game")]
        public GameObject itemPrefab;

        [Header("Thông tin chế biến")]
        [Tooltip("Có thể đặt lên đĩa không?")]
        public bool canPlaceOnPlate = true;

        [Tooltip("Thời gian nấu (giây) - chỉ dùng cho meat")]
        public float cookTime = 5f;

        [Tooltip("Thời gian cho đến khi cháy (giây) - sau khi đã chín")]
        public float burnTime = 3f;

        [Header("Màu sắc (nếu không có prefab)")]
        [Tooltip("Màu fallback khi không có prefab")]
        public Color itemColor = Color.white;
    }
}
