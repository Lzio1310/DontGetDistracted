using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class CashRegisterUI : MonoBehaviour
{
    [Header("References")]
    public CashRegister cashRegister;
    [SerializeField] private NPCSpawnScript npcSpawner;

    [Header("Order Flow")]
    [SerializeField] private bool autoLoadWaitingOrderWhenVisible = true;

    [Header("Layout Auto Fix")]
    [SerializeField] private bool autoFixContentLayout = true;
    [SerializeField] private bool autoFixScrollViewLayout = true;
    [SerializeField] private bool autoFixItemRowLayout = true;
    [SerializeField] private float itemRowHeight = 34f;
    [SerializeField] private float contentSpacing = 4f;
    [SerializeField] private float itemPaddingHorizontal = 10f;
    [SerializeField] private float itemPaddingVertical = 2f;
    [SerializeField] private float priceColumnWidth = 70f;

    [Header("World Space Quality")]
    [SerializeField] private bool improveWorldCanvasClarity = true;
    [SerializeField] private float worldCanvasDynamicPixelsPerUnit = 10f;

    [Header("Button Binding")]
    [SerializeField] private bool autoBindButtons = true;
    [SerializeField] private bool createEventSystemIfMissing = true;
    [SerializeField] private Button addButton;
    [SerializeField] private Button payButton;
    [SerializeField] private Button cancelButton;

    [Header("Pointer Interaction")]
    [SerializeField] private bool onlyInteractWhenWorkspaceMode = true;

    [Header("UI")]
    [SerializeField] private GameObject uiRoot;
    [SerializeField] private Canvas uiCanvas;
    public Transform content;
    public GameObject itemPrefab;
    public TextMeshProUGUI totalMoneyText;

    private int total = 0;
    private CustomerNPCScript currentOrderNPC;
    private CanvasGroup uiCanvasGroup;

    void Awake()
    {
        EnsureUIReferences();
        EnsureSpawnerReference();
        EnsureCanvasGroup();
        EnsureContentLayoutComponents();
        EnsureScrollViewLayout();
        EnsureCanvasQuality();
        EnsureEventSystemForMouse();
        EnsureButtonBindings();
    }

    void Start()
    {
        UpdateTotalText();

        // Re-bind in Start in case scene references are initialized after Awake.
        EnsureButtonBindings();
    }

    public void AddItem(string name, int price)
    {
        if (itemPrefab == null || !EnsureContentReference())
            return;

        GameObject item = Instantiate(itemPrefab, content, false);
        if (!item.activeSelf)
            item.SetActive(true);

        item.transform.SetAsLastSibling();
        item.transform.localScale = Vector3.one;
        item.transform.localPosition = new Vector3(item.transform.localPosition.x, item.transform.localPosition.y, 0f);

        ResolveItemTextSlots(item, out TextMeshProUGUI nameTmp, out TextMeshProUGUI priceTmp);
        Transform nameText = nameTmp != null ? nameTmp.transform : null;
        Transform priceText = priceTmp != null ? priceTmp.transform : null;

        if (autoFixItemRowLayout)
            ConfigureItemRowLayout(item, nameText, priceText);

        if (nameTmp != null)
        {
            EnsureRowTextVisible(nameTmp);
            nameTmp.text = string.IsNullOrWhiteSpace(name) ? "(Unknown)" : name;
        }

        if (priceTmp != null)
        {
            EnsureRowTextVisible(priceTmp);
            priceTmp.text = price.ToString();
        }

        total += price;
        UpdateTotalText();
    }

    public void Pay()
    {
        EnsureSpawnerReference();

        if (npcSpawner == null)
        {
            return;
        }

        if (currentOrderNPC == null)
        {
            bool hasOrder = LoadNextWaitingOrder();
            if (!hasOrder)
            {
                return;
            }
        }

        if (!npcSpawner.ConfirmOrderForNPC(currentOrderNPC))
        {
            return;
        }


        ClearAllItems();
        currentOrderNPC = null;

        if (autoLoadWaitingOrderWhenVisible && IsVisible())
        {
            LoadNextWaitingOrder();
        }
    }

    public void Cancel()
    {
        ClearAllItems();
        currentOrderNPC = null;

        if (autoLoadWaitingOrderWhenVisible && IsVisible())
        {
            LoadNextWaitingOrder();
        }
    }

    public void SetVisible(bool isVisible)
    {
        EnsureUIReferences();

        if (uiRoot != null)
        {
            uiRoot.SetActive(isVisible);

            if (isVisible && uiCanvas != null)
                uiCanvas.enabled = true;

            if (isVisible && autoLoadWaitingOrderWhenVisible)
                LoadNextWaitingOrder();

            return;
        }

        if (uiCanvas != null)
            uiCanvas.enabled = isVisible;

        if (isVisible && autoLoadWaitingOrderWhenVisible)
            LoadNextWaitingOrder();
    }

    public void SetPointerInteractionEnabled(bool canInteract)
    {
        if (!onlyInteractWhenWorkspaceMode)
            canInteract = true;

        EnsureCanvasGroup();

        if (uiCanvasGroup != null)
        {
            uiCanvasGroup.interactable = canInteract;
            uiCanvasGroup.blocksRaycasts = canInteract;
        }

        if (uiCanvas != null)
        {
            GraphicRaycaster raycaster = uiCanvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null)
                raycaster.enabled = canInteract;
        }
    }

    public bool IsVisible()
    {
        EnsureUIReferences();

        if (uiRoot != null)
            return uiRoot.activeSelf;

        return uiCanvas != null && uiCanvas.enabled;
    }

    private void EnsureUIReferences()
    {
        if (uiRoot == null)
            uiRoot = gameObject;

        if (uiCanvas == null)
            uiCanvas = uiRoot != null ? uiRoot.GetComponent<Canvas>() : GetComponent<Canvas>();
    }

    private void EnsureCanvasGroup()
    {
        if (uiRoot == null)
            return;

        uiCanvasGroup = uiRoot.GetComponent<CanvasGroup>();
        if (uiCanvasGroup == null)
            uiCanvasGroup = uiRoot.AddComponent<CanvasGroup>();
    }

    private void EnsureContentLayoutComponents()
    {
        if (!autoFixContentLayout || content == null)
            return;

        RectTransform contentRect = content as RectTransform;
        if (contentRect != null)
        {
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = new Vector2(contentRect.anchoredPosition.x, 0f);
            contentRect.offsetMin = new Vector2(0f, contentRect.offsetMin.y);
            contentRect.offsetMax = new Vector2(0f, contentRect.offsetMax.y);
        }

        VerticalLayoutGroup verticalLayout = content.GetComponent<VerticalLayoutGroup>();
        if (verticalLayout == null)
            verticalLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();

        verticalLayout.childAlignment = TextAnchor.UpperLeft;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = true;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.childForceExpandHeight = false;
        verticalLayout.spacing = contentSpacing;
        verticalLayout.padding = new RectOffset(4, 4, 4, 4);

        ContentSizeFitter contentSizeFitter = content.GetComponent<ContentSizeFitter>();
        if (contentSizeFitter == null)
            contentSizeFitter = content.gameObject.AddComponent<ContentSizeFitter>();

        contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void EnsureScrollViewLayout()
    {
        if (!autoFixScrollViewLayout)
            return;

        if (content == null)
            return;

        ScrollRect scrollRect = content.GetComponentInParent<ScrollRect>();
        if (scrollRect == null)
            return;

        RectTransform scrollRectTransform = scrollRect.transform as RectTransform;
        if (scrollRectTransform != null)
            scrollRectTransform.localScale = Vector3.one;

        scrollRect.horizontal = false;
        scrollRect.vertical = true;

        RectTransform viewport = scrollRect.viewport;
        if (viewport == null)
        {
            Transform viewportTransform = scrollRect.transform.Find("Viewport");
            if (viewportTransform != null)
                viewport = viewportTransform as RectTransform;

            if (viewport != null)
                scrollRect.viewport = viewport;
        }

        if (viewport != null)
        {
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.anchoredPosition = Vector2.zero;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.localScale = Vector3.one;

            Image viewportImage = viewport.GetComponent<Image>();
            if (viewportImage != null)
                viewportImage.raycastTarget = true;

            Mask mask = viewport.GetComponent<Mask>();
            if (mask == null)
                mask = viewport.gameObject.AddComponent<Mask>();

            mask.showMaskGraphic = false;
        }

        if (scrollRect.content != null)
        {
            RectTransform contentRect = scrollRect.content;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.offsetMin = new Vector2(0f, contentRect.offsetMin.y);
            contentRect.offsetMax = new Vector2(0f, contentRect.offsetMax.y);
            contentRect.localScale = Vector3.one;
        }

        if (scrollRect.horizontalScrollbar != null)
            scrollRect.horizontalScrollbar.gameObject.SetActive(false);
    }

    private void ConfigureItemRowLayout(GameObject item, Transform nameText, Transform priceText)
    {
        if (item == null)
            return;

        RectTransform rowRect = item.GetComponent<RectTransform>();
        if (rowRect != null)
        {
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.anchoredPosition = Vector2.zero;
            rowRect.offsetMin = new Vector2(0f, rowRect.offsetMin.y);
            rowRect.offsetMax = new Vector2(0f, rowRect.offsetMax.y);
            rowRect.sizeDelta = new Vector2(0f, itemRowHeight);
        }

        LayoutElement rowLayout = item.GetComponent<LayoutElement>();
        if (rowLayout == null)
            rowLayout = item.AddComponent<LayoutElement>();

        rowLayout.minHeight = itemRowHeight;
        rowLayout.preferredHeight = itemRowHeight;
        rowLayout.flexibleHeight = 0f;
        rowLayout.minWidth = 0f;
        rowLayout.preferredWidth = 0f;
        rowLayout.flexibleWidth = 1f;

        ConfigureTextRect(nameText, true);
        ConfigureTextRect(priceText, false);
    }

    private void ConfigureTextRect(Transform textTransform, bool isName)
    {
        if (textTransform == null)
            return;

        RectTransform textRect = textTransform as RectTransform;
        if (textRect == null)
            return;

        if (isName)
        {
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.offsetMin = new Vector2(itemPaddingHorizontal, itemPaddingVertical);
            textRect.offsetMax = new Vector2(-(priceColumnWidth + itemPaddingHorizontal), -itemPaddingVertical);
        }
        else
        {
            textRect.anchorMin = new Vector2(1f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(1f, 0.5f);
            textRect.sizeDelta = new Vector2(priceColumnWidth, 0f);
            textRect.anchoredPosition = new Vector2(-itemPaddingHorizontal, 0f);
        }

        TextMeshProUGUI tmp = textTransform.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.alignment = isName ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
        }

        Vector3 localPos = textRect.localPosition;
        textRect.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        textRect.localScale = Vector3.one;
    }

    private void ResolveItemTextSlots(GameObject item, out TextMeshProUGUI nameTmp, out TextMeshProUGUI priceTmp)
    {
        nameTmp = FindNamedText(item.transform, "Name", "ProductName", "ItemName");
        priceTmp = FindNamedText(item.transform, "Price", "Cost", "Amount");

        TextMeshProUGUI[] tmps = item.GetComponentsInChildren<TextMeshProUGUI>(true);

        if (nameTmp == null)
        {
            for (int i = 0; i < tmps.Length; i++)
            {
                if (tmps[i] == null)
                    continue;

                string lowerName = tmps[i].name.ToLowerInvariant();
                if (lowerName.Contains("name") || lowerName.Contains("item") || lowerName.Contains("product"))
                {
                    nameTmp = tmps[i];
                    break;
                }
            }
        }

        if (priceTmp == null)
        {
            for (int i = 0; i < tmps.Length; i++)
            {
                if (tmps[i] == null || tmps[i] == nameTmp)
                    continue;

                string lowerName = tmps[i].name.ToLowerInvariant();
                if (lowerName.Contains("price") || lowerName.Contains("cost") || lowerName.Contains("amount"))
                {
                    priceTmp = tmps[i];
                    break;
                }
            }
        }

        if (nameTmp == null && tmps.Length > 0)
            nameTmp = tmps[0];

        if (priceTmp == null)
        {
            for (int i = 0; i < tmps.Length; i++)
            {
                if (tmps[i] != null && tmps[i] != nameTmp)
                {
                    priceTmp = tmps[i];
                    break;
                }
            }
        }

        if (nameTmp == null)
            nameTmp = CreateFallbackRowText(item.transform, "Name");

        if (priceTmp == null)
            priceTmp = CreateFallbackRowText(item.transform, "Price");
    }

    private TextMeshProUGUI FindNamedText(Transform root, params string[] names)
    {
        if (root == null || names == null || names.Length == 0)
            return null;

        TextMeshProUGUI[] tmps = root.GetComponentsInChildren<TextMeshProUGUI>(true);

        for (int i = 0; i < tmps.Length; i++)
        {
            if (tmps[i] == null)
                continue;

            for (int j = 0; j < names.Length; j++)
            {
                if (string.Equals(tmps[i].name, names[j], System.StringComparison.OrdinalIgnoreCase))
                    return tmps[i];
            }
        }

        return null;
    }

    private TextMeshProUGUI CreateFallbackRowText(Transform parent, string objectName)
    {
        if (parent == null)
            return null;

        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = textObject.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 16f;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        return tmp;
    }

    private void EnsureRowTextVisible(TextMeshProUGUI tmp)
    {
        if (tmp == null)
            return;

        tmp.gameObject.SetActive(true);
        tmp.enabled = true;

        if (tmp.color.a < 0.1f || (tmp.color.r < 0.1f && tmp.color.g < 0.1f && tmp.color.b < 0.1f))
            tmp.color = new Color(1f, 1f, 1f, 1f);
    }

    private void EnsureCanvasQuality()
    {
        if (!improveWorldCanvasClarity || uiCanvas == null)
            return;

        if (uiCanvas.renderMode != RenderMode.WorldSpace)
            return;

        CanvasScaler scaler = uiCanvas.GetComponent<CanvasScaler>();
        if (scaler == null)
            return;

        if (scaler.dynamicPixelsPerUnit < worldCanvasDynamicPixelsPerUnit)
            scaler.dynamicPixelsPerUnit = worldCanvasDynamicPixelsPerUnit;
    }

    private void EnsureSpawnerReference()
    {
        if (npcSpawner == null)
            npcSpawner = FindFirstObjectByType<NPCSpawnScript>();
    }

    private void EnsureButtonBindings()
    {
        if (!autoBindButtons)
            return;

        if (payButton == null)
            payButton = FindButtonByName("Paybutton") ?? FindButtonByName("Pay");

        if (cancelButton == null)
            cancelButton = FindButtonByName("CancelButton") ?? FindButtonByName("Cancel");

        if (addButton == null)
            addButton = FindButtonByName("Addbutton") ?? FindButtonByName("Add");

        BindButton(payButton, Pay);
        BindButton(cancelButton, Cancel);
        BindButton(addButton, HandleAddButtonClicked);
    }

    private void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null || action == null)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private Button FindButtonByName(string exactName)
    {
        if (string.IsNullOrEmpty(exactName))
            return null;

        Transform root = uiRoot != null ? uiRoot.transform : transform;
        if (root == null)
            return null;

        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            if (button == null)
                continue;

            if (string.Equals(button.name, exactName, System.StringComparison.OrdinalIgnoreCase))
                return button;
        }

        return null;
    }

    private void HandleAddButtonClicked()
    {
        if (!IsVisible())
            return;

        LoadNextWaitingOrder();
    }

    private void EnsureEventSystemForMouse()
    {
        if (!createEventSystemIfMissing)
            return;

        if (FindFirstObjectByType<EventSystem>() != null)
            return;

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private bool LoadNextWaitingOrder()
    {
        EnsureSpawnerReference();
        EnsureContentReference();

        ClearAllItems();
        currentOrderNPC = null;

        if (npcSpawner == null)
            return false;

        if (!npcSpawner.TryGetNextWaitingOrder(out CustomerNPCScript npc, out List<ProductData> orderItems))
            return false;

        if (npc == null || orderItems == null || orderItems.Count == 0)
            return false;

        currentOrderNPC = npc;

        foreach (ProductData product in orderItems)
        {
            if (product == null)
                continue;

            AddItem(product.productName, product.price);
        }

        ForceRefreshContentLayout();

        return true;
    }

    private void ForceRefreshContentLayout()
    {
        if (!EnsureContentReference())
            return;

        Canvas.ForceUpdateCanvases();

        RectTransform contentRect = content as RectTransform;
        if (contentRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        ScrollRect scrollRect = content != null ? content.GetComponentInParent<ScrollRect>() : null;
        if (scrollRect != null)
        {
            if (scrollRect.content == null || scrollRect.content != contentRect)
                scrollRect.content = contentRect;

            if (scrollRect.viewport == null)
            {
                Transform viewportTransform = scrollRect.transform.Find("Viewport");
                if (viewportTransform != null)
                    scrollRect.viewport = viewportTransform as RectTransform;
            }

            try
            {
                scrollRect.StopMovement();
                scrollRect.velocity = Vector2.zero;
                scrollRect.verticalNormalizedPosition = 1f;
            }
            catch (MissingReferenceException)
            {
                // Skip this frame if ScrollRect internals still reference a destroyed RectTransform.
            }
        }
    }

    private void ClearAllItems()
    {
        if (!EnsureContentReference())
        {
            total = 0;
            UpdateTotalText();
            return;
        }

        if (content != null)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                Transform child = content.GetChild(i);
                if (child == null)
                    continue;

                Destroy(child.gameObject);
            }

            RectTransform contentRect = content as RectTransform;
            if (contentRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }

        total = 0;
        UpdateTotalText();
    }

    private void UpdateTotalText()
    {
        if (totalMoneyText != null)
            totalMoneyText.text = total.ToString();
    }

    private bool EnsureContentReference()
    {
        if (content != null)
            return true;

        Transform root = uiRoot != null ? uiRoot.transform : transform;
        if (root == null)
            return false;

        ScrollRect scrollRect = root.GetComponentInChildren<ScrollRect>(true);
        if (scrollRect == null || scrollRect.content == null)
            return false;

        content = scrollRect.content;
        return content != null;
    }
}
