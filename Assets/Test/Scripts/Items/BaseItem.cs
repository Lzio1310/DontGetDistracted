using UnityEngine;

namespace CookingSystem.Core
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public abstract class BaseItem : MonoBehaviour, IInteractable
    {
        [Header("Item Configuration")]
        [SerializeField] protected ItemData itemData;
        [SerializeField] protected MeshRenderer meshRenderer;

        protected bool isHeld = false;
        protected bool isPlaced = false;
        protected Rigidbody rb;
        protected Collider col;

        public ItemData Data => itemData;
        public ItemType ItemType => itemData != null ? itemData.itemType : ItemType.None;
        public bool IsHeld => isHeld;
        public bool IsPlaced => isPlaced;
        public virtual bool CanInteract => true; // ← luôn true để nhặt lại được

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();

            if (meshRenderer == null)
                meshRenderer = GetComponentInChildren<MeshRenderer>();

            if (meshRenderer != null && itemData != null)
            {
                var mat = meshRenderer.material;
                if (mat != null)
                    mat.color = itemData.itemColor;
            }

            // Tự gán tag để raycast nhận ra
            gameObject.tag = "Interactable";
        }

        protected virtual void Start() { }

        // ─── IInteractable ───────────────────────────────────
        public virtual void Interact(PlayerInteract player)
        {
            // Nếu đang nằm dưới đất (không ai cầm) → cho nhặt lên
            if (!isHeld)
                player.PickupItem(this);
        }

        public virtual void OnHoverEnter()
        {
            // Highlight khi nhìn vào - đổi màu sáng hơn
            if (meshRenderer != null)
                meshRenderer.material.color = Color.Lerp(
                    meshRenderer.material.color, Color.white, 0.4f);
        }

        public virtual void OnHoverExit()
        {
            // Trả về màu gốc
            if (meshRenderer != null && itemData != null)
                meshRenderer.material.color = itemData.itemColor;
        }

        // ─── Item State Management ───────────────────────────
        public virtual void OnPickedUp(Transform holdPoint)
        {
            isHeld = true;
            isPlaced = false;

            rb.isKinematic = true;
            col.enabled = false;

            transform.SetParent(holdPoint);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public virtual void OnPutDown(Vector3 position, Quaternion rotation)
        {
            isHeld = false;
            isPlaced = true;

            transform.SetParent(null);
            transform.position = position;
            transform.rotation = rotation;

            rb.isKinematic = true;
            col.enabled = true;  // ← bật lại collider
        }

        public virtual void OnDropped()
        {
            isHeld = false;
            isPlaced = false;

            transform.SetParent(null);

            rb.isKinematic = false;
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            col.enabled = true;
        }

        protected virtual void OnValidate()
        {
            if (itemData == null)
                Debug.LogWarning($"[BaseItem] {gameObject.name} chưa gán ItemData!", this);
        }
    }
}