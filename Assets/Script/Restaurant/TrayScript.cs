using System.Collections.Generic;
using UnityEngine;
using CookingSystem.Core;

public class TrayScript : MonoBehaviour
{
    [SerializeField] private List<ProductData> trayItems = new List<ProductData>();

    public IReadOnlyList<ProductData> GetTrayItems() => trayItems;

    public void AddItem(ProductData item)
    {
        if (item == null)
            return;

        trayItems.Add(new ProductData
        {
            id = item.id,
            productName = item.productName,
            price = item.price,
            orderedCount = item.orderedCount,
            itemType = item.itemType
        });
    }

    public void ClearTray()
    {
        trayItems.Clear();
    }

    public bool RegisterItemFromObject(GameObject foodObject)
    {
        if (foodObject == null)
            return false;

        FoodItem foodItem = foodObject.GetComponent<FoodItem>();
        if (foodItem == null)
            return false;

        ItemType type = foodItem.GetItemType();
        if (type == ItemType.None)
        {
            Debug.Log("[Tray] Món không hợp lệ.");
            return false;
        }

        trayItems.Add(new ProductData
        {
            id = foodItem.ProductId,
            productName = foodItem.ProductName,
            price = foodItem.ProductPrice,
            itemType = type
        });

        Debug.Log($"[Tray] Đã thêm {foodItem.ProductName}");

        return true;
    }

    public bool MatchesOrder(IReadOnlyList<ProductData> expectedOrder, out string reason)
    {
        reason = "";

        if (expectedOrder == null || expectedOrder.Count == 0)
        {
            reason = "Order rỗng";
            return false;
        }

        if (trayItems.Count != expectedOrder.Count)
        {
            reason = $"Sai số lượng ({trayItems.Count}/{expectedOrder.Count})";
            return false;
        }

        bool[] matched = new bool[trayItems.Count];

        for (int i = 0; i < expectedOrder.Count; i++)
        {
            ProductData expected = expectedOrder[i];
            bool foundMatch = false;

            for (int j = 0; j < trayItems.Count; j++)
            {
                if (matched[j])
                    continue;

                if (IsMatchingProduct(expected, trayItems[j]))
                {
                    matched[j] = true;
                    foundMatch = true;
                    break;
                }
            }

            if (!foundMatch)
            {
                reason = $"Sai món: order={GetProductDescription(expected)}";
                return false;
            }
        }

        return true;
    }

    private bool IsMatchingProduct(ProductData expected, ProductData actual)
    {
        if (expected == null || actual == null)
            return false;

        if (expected.itemType != ItemType.None && actual.itemType != ItemType.None)
        {
            if (expected.itemType == actual.itemType)
                return true;
        }

        if (!string.IsNullOrWhiteSpace(expected.id) && !string.IsNullOrWhiteSpace(actual.id))
        {
            if (NormalizeString(expected.id) == NormalizeString(actual.id))
                return true;
        }

        if (!string.IsNullOrWhiteSpace(expected.productName) && !string.IsNullOrWhiteSpace(actual.productName))
        {
            if (NormalizeString(expected.productName) == NormalizeString(actual.productName))
                return true;
        }

        return false;
    }

    private string NormalizeString(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToLowerInvariant();
    }

    private string GetProductDescription(ProductData product)
    {
        if (product == null)
            return "(null)";

        if (!string.IsNullOrWhiteSpace(product.productName))
            return product.productName;

        if (!string.IsNullOrWhiteSpace(product.id))
            return product.id;

        return product.itemType != ItemType.None ? product.itemType.ToString() : "unknown";
    }
}
