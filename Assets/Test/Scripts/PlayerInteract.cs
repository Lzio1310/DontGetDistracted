using UnityEngine;
using TMPro;

namespace CookingSystem.Core
{
    public class PlayerInteract : MonoBehaviour
    {
        [Header("Camera")]
        public Camera playerCamera;

        [Header("TÆ°Æ¡ng tÃ¡c")]
        public float range = 2.5f;
        public Transform holdPoint;
        public LayerMask interactLayer;
        public KeyCode interactKey = KeyCode.E;
        public KeyCode dropKey = KeyCode.G;

        [Header("Giao diá»‡n (UI)")]
        public TextMeshProUGUI nameText;

        [Header("Váº­t lÃ½")]
        public float throwForce = 3f;

        [Header("Tráº¡ng thÃ¡i")]
        public bool isHoldingCloth = false;

        // Cooking item (BaseItem)
        private BaseItem heldCookingItem = null;
        // Generic item (tag VatPham)
        private GameObject heldGenericItem = null;

        private IInteractable currentLookTarget = null;

        public bool IsHoldingItem => heldCookingItem != null || heldGenericItem != null;
        public BaseItem HeldItem => heldCookingItem;

        private void Awake()
        {
            if (playerCamera == null)
                playerCamera = Camera.main;

            if (holdPoint == null)
            {
                var go = new GameObject("HoldPoint");
                go.transform.SetParent(transform);
                go.transform.localPosition = new Vector3(0, 1.2f, 0.6f);
                holdPoint = go.transform;
            }
        }

        private void Start()
        {
            if (nameText != null)
                nameText.gameObject.SetActive(false);
        }

        private void Update()
        {
            HandleRaycastAndUI();
            HandleInput();
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // RAYCAST + UI
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        private void HandleRaycastAndUI()
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            LayerMask mask = interactLayer == 0 ? ~0 : interactLayer;

            if (Physics.Raycast(ray, out RaycastHit hit, range, mask))
            {
                // Ưu tiên 1: IInteractable (Station + BaseItem dưới đất)
                var interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract)
                {
                    UpdateHoverTarget(interactable);

                    var baseItem = hit.collider.GetComponentInParent<BaseItem>();
                    if (baseItem != null && baseItem.Data != null)
                    {
                        // Phân biệt trạng thái để hiện text phù hợp
                        string action = baseItem.IsHeld ? "" : "Nhặt [E] ";
                        ShowNameUI(action + baseItem.Data.displayName);
                    }
                    else
                    {
                        HideNameUI();
                    }
                    return;
                }

                // Ưu tiên 2: VatPham thường
                UpdateHoverTarget(null);

                if (hit.collider.CompareTag("VatPham"))
                {
                    string tenHienThi = hit.collider.name;
                    TenVatPham tvp = hit.collider.GetComponent<TenVatPham>();
                    if (tvp != null && !string.IsNullOrEmpty(tvp.tenHienThi))
                        tenHienThi = tvp.tenHienThi;

                    ShowNameUI("Nhặt [E] " + tenHienThi);
                    return;
                }
            }
            else
            {
                UpdateHoverTarget(null);
            }

            HideNameUI();
        }

        private void UpdateHoverTarget(IInteractable newTarget)
        {
            if (newTarget == currentLookTarget) return;
            currentLookTarget?.OnHoverExit();
            newTarget?.OnHoverEnter();
            currentLookTarget = newTarget;
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // INPUT
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        private void HandleInput()
        {
            if (Input.GetKeyDown(dropKey))
            {
                if (heldCookingItem != null) DropCookingItem();
                else if (heldGenericItem != null) DropGenericItem();
            }

            if (Input.GetKeyDown(interactKey))
                HandleInteract();
        }

        private void HandleInteract()
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            LayerMask mask = interactLayer == 0 ? ~0 : interactLayer;

            if (!Physics.Raycast(ray, out RaycastHit hit, range, mask)) return;

            // IInteractable (Station / BaseItem náº±m dÆ°á»›i Ä‘áº¥t)
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract)
            {
                interactable.Interact(this);
                return;
            }

            // VatPham thÆ°á»ng
            if (hit.collider.CompareTag("VatPham"))
            {
                if (IsHoldingItem) return;

                TenVatPham tvp = hit.collider.GetComponent<TenVatPham>();
                Rigidbody rb = hit.collider.GetComponent<Rigidbody>();

                if (rb != null) PickUpGenericItem(hit.collider.gameObject);
                else SpawnGenericItem(tvp);
            }
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // COOKING ITEM MANAGEMENT
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public void PickupItem(BaseItem item)
        {
            if (item == null || IsHoldingItem) return;
            heldCookingItem = item;
            item.OnPickedUp(holdPoint);
            isHoldingCloth = false;
        }

        public void ReleaseItem()
        {
            if (heldCookingItem == null) return;
            heldCookingItem = null;
            isHoldingCloth = false;
        }

        private void DropCookingItem()
        {
            if (heldCookingItem == null) return;
            var item = heldCookingItem;
            heldCookingItem = null;
            isHoldingCloth = false;

            // TÃ¡ch khá»i tay rá»“i nÃ©m
            item.transform.SetParent(null);
            item.OnDropped();

            // NÃ©m vá» phÃ­a camera
            var rb = item.GetComponent<Rigidbody>();
            if (rb != null)
                rb.AddForce(playerCamera.transform.forward * throwForce, ForceMode.Impulse);
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // GENERIC ITEM MANAGEMENT (giá»¯ nguyÃªn tá»« code gá»‘c)
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        void SpawnGenericItem(TenVatPham info)
        {
            if (info == null || info.modelPrefab == null) return;
            GameObject newItem = Instantiate(info.modelPrefab, holdPoint.position, holdPoint.rotation);
            
            // Check if it's a cooking item (has BaseItem component)
            BaseItem baseItem = newItem.GetComponent<BaseItem>();
            if (baseItem != null)
            {
                PickupItem(baseItem);
            }
            else
            {
                EquipGenericItem(newItem);
            }
        }

        void PickUpGenericItem(GameObject item)
        {
            if (item == null) return;
            EquipGenericItem(item);
        }

        void EquipGenericItem(GameObject item)
        {
            if (item == null || holdPoint == null) return;

            Rigidbody rb = item.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            Collider[] cols = item.GetComponentsInChildren<Collider>();
            foreach (var c in cols) c.enabled = false;

            item.transform.SetParent(holdPoint);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;

            heldGenericItem = item;
            isHoldingCloth = item.GetComponent<ClothItem>() != null;
        }

        void DropGenericItem()
        {
            if (heldGenericItem == null) return;

            GameObject item = heldGenericItem;
            item.transform.SetParent(null);

            Rigidbody rb = item.GetComponent<Rigidbody>();
            if (rb == null) rb = item.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            Collider[] cols = item.GetComponentsInChildren<Collider>();
            foreach (var c in cols)
            {
                c.enabled = true;
                c.isTrigger = false;
            }

            if (playerCamera != null)
                rb.AddForce(playerCamera.transform.forward * throwForce, ForceMode.Impulse);

            heldGenericItem = null;
            isHoldingCloth = false;
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // UI HELPERS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        private void ShowNameUI(string text)
        {
            if (nameText == null) return;
            nameText.gameObject.SetActive(true);
            nameText.text = text;
        }

        private void HideNameUI()
        {
            if (nameText == null) return;
            nameText.gameObject.SetActive(false);
        }

        private void OnDrawGizmosSelected()
        {
            if (playerCamera == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(
                playerCamera.transform.position,
                playerCamera.transform.position + playerCamera.transform.forward * range
            );
        }
    }
}


