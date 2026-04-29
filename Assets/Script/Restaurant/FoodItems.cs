using UnityEngine;
using CookingSystem.Core;

public class FoodItem : MonoBehaviour
{
    [SerializeField] private string productId;
    [SerializeField] private string productName;
    [SerializeField] private int productPrice;

    public string ProductId => productId;
    public string ProductName => productName;
    public int ProductPrice => productPrice;

    public ItemType GetItemType()
    {
        var ingredient = GetComponent<Ingredient>();
        if (ingredient != null)
            return ingredient.EffectiveItemType;

        // 👉 Nếu là prefab burger hoàn chỉnh
        return ItemType.CompletedBurger;
    }

    public void ConfigureFromTenVatPham(TenVatPham tenVatPham)
    {
        if (tenVatPham == null)
            return;

        string displayName = string.IsNullOrWhiteSpace(tenVatPham.tenHienThi)
            ? tenVatPham.gameObject.name
            : tenVatPham.tenHienThi;

        if (string.IsNullOrWhiteSpace(productName))
            productName = displayName;

        if (string.IsNullOrWhiteSpace(productId))
            productId = NormalizeId(displayName);
    }

    private static string NormalizeId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return value.Trim().ToLowerInvariant().Replace(" ", "_");
    }
}
