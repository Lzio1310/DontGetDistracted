using CookingSystem.Core;

[System.Serializable]
public class ProductData
{
    public string id;
    public string productName;
    public int price;
    public int orderedCount;
    public ItemType itemType; // 🔥 QUAN TRỌNG
}