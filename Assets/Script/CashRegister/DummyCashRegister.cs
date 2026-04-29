using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DummyCashRegister : MonoBehaviour
{
    [Header("Dummy Products")]
    public List<ProductData> products = new List<ProductData>();

    [Header("UI")]
    public Transform content;
    public GameObject itemPrefab;
    public TextMeshProUGUI totalMoneyText;

    int total = 0;

    void Start()
    {
        // Dummy data (có thể chỉnh trong Inspector)
        products.Add(new ProductData { id = "P01", productName = "Bread", price = 20 });
        products.Add(new ProductData { id = "P02", productName = "Milk", price = 15 });
        products.Add(new ProductData { id = "P03", productName = "Egg", price = 10 });
        products.Add(new ProductData { id = "P04", productName = "Coffee", price = 30 });
    }

    public void AddProductByIndex(int index)
    {
        if (index < 0 || index >= products.Count) return;

        ProductData p = products[index];

        GameObject item = Instantiate(itemPrefab, content);
        item.transform.Find("Name").GetComponent<TextMeshProUGUI>().text = p.productName;
        item.transform.Find("Price").GetComponent<TextMeshProUGUI>().text = p.price.ToString();

        total += p.price;
        totalMoneyText.text = total.ToString();
    }

    public void Pay()
    {

        foreach (Transform child in content)
            Destroy(child.gameObject);

        total = 0;
        totalMoneyText.text = "0";
    }

    public void Cancel()
    {
        Pay();
    }
}
