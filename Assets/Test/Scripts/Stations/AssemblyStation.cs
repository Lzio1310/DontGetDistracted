using UnityEngine;

namespace CookingSystem.Core
{
    public class AssemblyStation : StationBase
    {
        [Header("Assembly Settings")]
        [SerializeField] private RecipeData targetRecipe;
        [SerializeField] private GameObject completedBurgerPrefab;
        [SerializeField] private Vector3 burgerSpawnOffset = new Vector3(0, 0.15f, 0);

        [Header("Stack Settings")]
        [SerializeField] private float gapBetweenLayers = 0.005f;

        [Header("UI")]
        [SerializeField] private GameObject completionUI;

        // ─── State ───────────────────────────────────────────
        private System.Collections.Generic.List<Ingredient> stackedIngredients
            = new System.Collections.Generic.List<Ingredient>();
        private float currentTopY = float.MinValue;
        private bool isCompleted = false;
        private GameObject spawnedBurger = null;

        protected override void Awake()
        {
            base.Awake();
            stationName = "Assembly Station";
        }

        // ═════════════════════════════════════════════════════
        // INTERACT
        // ═════════════════════════════════════════════════════
        public override void Interact(PlayerInteract player)
        {
            if (player.IsHoldingItem)
            {
                // Burger xong → không nhận thêm
                if (isCompleted)
                {
                    Debug.Log("[AssemblyStation] Burger đã xong, lấy đi!");
                    return;
                }

                if (player.HeldItem is Ingredient ingredient)
                    TryAddIngredient(player, ingredient);
                else
                    FlashInvalidColor();
            }
            else
            {
                // Tay trống → lấy burger hoàn chỉnh
                if (isCompleted)
                    TakeBurger(player);
                else
                    Debug.Log("[AssemblyStation] Chưa xong burger");
            }
        }

        // ═════════════════════════════════════════════════════
        // THÊM INGREDIENT
        // ═════════════════════════════════════════════════════
        private void TryAddIngredient(PlayerInteract player, Ingredient ingredient)
        {
            if (targetRecipe == null)
            {
                Debug.LogWarning("[AssemblyStation] Chưa gán RecipeData!");
                return;
            }

            int currentCount = stackedIngredients.Count;
            ItemType effectiveType = ingredient.EffectiveItemType;

            // Kiểm tra thứ tự
            if (!targetRecipe.IsNextIngredientValid(currentCount, effectiveType))
            {
                Debug.Log($"[AssemblyStation] Sai thứ tự! Cần: {targetRecipe.requiredIngredients[currentCount]}, đặt: {effectiveType}");
                FlashInvalidColor();
                return;
            }

            player.ReleaseItem();
            PlaceIngredientOnStation(ingredient);
            stackedIngredients.Add(ingredient);

            Debug.Log($"[AssemblyStation] {effectiveType} ({stackedIngredients.Count}/{targetRecipe.requiredIngredients.Length})");

            // Kiểm tra hoàn thành
            if (targetRecipe.IsComplete(GetCurrentTypes()))
                CompleteBurger();
        }

        // ═════════════════════════════════════════════════════
        // ĐẶT INGREDIENT LÊN BÀN - tự tính bounds
        // ═════════════════════════════════════════════════════
        private void PlaceIngredientOnStation(Ingredient ingredient)
        {
            // Tắt physics
            var rb = ingredient.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
            var col = ingredient.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            // Đặt ra xa để đọc bounds sạch
            ingredient.transform.SetParent(null);
            ingredient.transform.rotation = Quaternion.identity;
            ingredient.transform.position = new Vector3(9999, 9999, 9999);

            // Đọc bounds thực tế
            Bounds bounds = GetCombinedBounds(ingredient.gameObject);
            float bottomOffset = bounds.center.y - bounds.min.y; // pivot → đáy
            float topOffset = bounds.max.y - bounds.center.y;  // pivot → đỉnh

            // Lần đầu → lấy mặt trên bàn
            if (currentTopY == float.MinValue)
                currentTopY = GetStationTopY();

            float pivotY = currentTopY + gapBetweenLayers + bottomOffset;

            ingredient.transform.position = new Vector3(
                itemPlacementPoint.position.x,
                pivotY,
                itemPlacementPoint.position.z
            );

            currentTopY = pivotY + topOffset;
        }

        private float GetStationTopY()
        {
            if (stationRenderer != null)
                return stationRenderer.bounds.max.y;
            return itemPlacementPoint.position.y;
        }

        private Bounds GetCombinedBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                var c = go.GetComponentInChildren<Collider>();
                if (c != null) return c.bounds;
                return new Bounds(go.transform.position, Vector3.one * 0.05f);
            }
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // ═════════════════════════════════════════════════════
        // HOÀN THÀNH BURGER
        // ═════════════════════════════════════════════════════
        private void CompleteBurger()
        {
            isCompleted = true;

            // Ẩn các lớp ingredient
            foreach (var ing in stackedIngredients)
                if (ing != null) ing.gameObject.SetActive(false);

            // Spawn burger prefab
            if (completedBurgerPrefab != null)
            {
                Vector3 pos = itemPlacementPoint.position + burgerSpawnOffset;
                spawnedBurger = Instantiate(completedBurgerPrefab, pos, Quaternion.identity);

                foreach (var c in spawnedBurger.GetComponentsInChildren<Collider>())
                    c.enabled = false;
                var rb = spawnedBurger.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
            }

            if (completionUI != null) completionUI.SetActive(true);
            Debug.Log("[AssemblyStation] BURGER HOÀN THÀNH!");
            GameManager.Instance?.OnOrderCompleted(targetRecipe, null);
        }

        // ═════════════════════════════════════════════════════
        // LẤY BURGER - player nhặt burger lên tay (không cần đĩa)
        // ═════════════════════════════════════════════════════
        private void TakeBurger(PlayerInteract player)
        {
            if (spawnedBurger == null) return;

            // Lấy BaseItem từ burger prefab
            BaseItem burgerItem = spawnedBurger.GetComponent<BaseItem>();
            if (burgerItem != null)
            {
                // Bật lại collider để nhặt được
                var col = spawnedBurger.GetComponent<Collider>();
                if (col != null) col.enabled = true;

                player.PickupItem(burgerItem);
            }
            else
            {
                Debug.LogWarning("[AssemblyStation] Burger prefab không có BaseItem!");
            }

            // Reset bàn
            ResetStation();
            if (completionUI != null) completionUI.SetActive(false);
        }

        private void ResetStation()
        {
            foreach (var ing in stackedIngredients)
                if (ing != null) Destroy(ing.gameObject);
            stackedIngredients.Clear();

            spawnedBurger = null;
            isCompleted = false;
            currentTopY = float.MinValue;
        }

        private ItemType[] GetCurrentTypes()
        {
            var types = new ItemType[stackedIngredients.Count];
            for (int i = 0; i < stackedIngredients.Count; i++)
                types[i] = stackedIngredients[i].EffectiveItemType;
            return types;
        }

        protected override bool CanAcceptItem(BaseItem item) => item is Ingredient;
    }
}