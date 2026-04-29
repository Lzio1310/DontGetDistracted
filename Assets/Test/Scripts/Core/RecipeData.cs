// ============================================================
// RecipeData.cs
// ScriptableObject định nghĩa công thức nấu ăn
// ============================================================
using UnityEngine;

namespace CookingSystem.Core
{
    /// <summary>
    /// Công thức nấu ăn - danh sách nguyên liệu theo đúng thứ tự.
    /// Tạo bằng: Right-click > Create > CookingSystem > Recipe Data
    /// </summary>
    [CreateAssetMenu(fileName = "New Recipe", menuName = "CookingSystem/Recipe Data")]
    public class RecipeData : ScriptableObject
    {
        [Header("Thông tin công thức")]
        public string recipeName = "New Recipe";

        [Tooltip("Icon của món ăn hoàn thành")]
        public Sprite recipeIcon;

        [Tooltip("Điểm nhận được khi hoàn thành")]
        public int scoreValue = 100;

        [Tooltip("Thời gian để hoàn thành (giây) cho order system")]
        public float timeLimit = 60f;

        [Header("Nguyên liệu (THEO ĐÚNG THỨ TỰ từ dưới lên trên)")]
        [Tooltip("Thứ tự đặt nguyên liệu - index 0 = đầu tiên")]
        public ItemType[] requiredIngredients;

        /// <summary>
        /// Kiểm tra xem danh sách ingredients có khớp với công thức không
        /// </summary>
        /// <param name="currentIngredients">Mảng ingredients hiện tại trên đĩa</param>
        /// <returns>true nếu hoàn toàn khớp</returns>
        public bool IsComplete(ItemType[] currentIngredients)
        {
            if (currentIngredients == null) return false;
            if (currentIngredients.Length != requiredIngredients.Length) return false;

            for (int i = 0; i < requiredIngredients.Length; i++)
            {
                if (currentIngredients[i] != requiredIngredients[i])
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Kiểm tra item tiếp theo có hợp lệ không (partial check)
        /// </summary>
        /// <param name="currentCount">Số lượng ingredients đã đặt</param>
        /// <param name="nextItem">Item sắp đặt tiếp theo</param>
        public bool IsNextIngredientValid(int currentCount, ItemType nextItem)
        {
            if (currentCount >= requiredIngredients.Length) return false;
            return requiredIngredients[currentCount] == nextItem;
        }
    }
}
