using System.Collections.Generic;
using UnityEngine;

namespace CookingSystem.Core
{
    public class Plate : BaseItem
    {
        [Header("Plate Settings")]
        [SerializeField] private int maxItems = 4;
        [SerializeField] private float itemSpacing = 1f;
        [SerializeField] private float itemHeightOffset = 0.1f;

        private class PlateEntry
        {
            public BaseItem item;
            public Vector3 originalScale;
        }

        private List<PlateEntry> entries = new List<PlateEntry>();
        private bool isServed = false;

        public int ItemCount => entries.Count;
        public bool IsFull => entries.Count >= maxItems;
        public bool IsServed => isServed;
        public override bool CanInteract => !isServed && base.CanInteract;

        // ═════════════════════════════════════════════════════
        // INTERACT
        // ═════════════════════════════════════════════════════
        public override void Interact(PlayerInteract player)
        {
            if (isServed)
                return;

            if (player.IsHoldingItem)
            {
                if (IsFull)
                {
                    Debug.Log("[Plate] Đĩa đầy!");
                    return;
                }

                var heldItem = player.HeldItem;
                if (heldItem == null) return;

                if (AddItem(heldItem))
                {
                    player.ReleaseItem();
                }
            }
            else
            {
                player.PickupItem(this);
            }
        }

        public void SetServed(bool served)
        {
            isServed = served;
        }

        // ═════════════════════════════════════════════════════
        // ADD ITEM (KHÔNG CHECK GÌ HẾT)
        // ═════════════════════════════════════════════════════
        public bool AddItem(BaseItem item)
        {
            if (item == null || IsFull) return false;

            item.OnDropped();

            // Tắt physics
            var rb = item.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.freezeRotation = true;
            }

            var col = item.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            // Xếp dạng grid 2x2
            int count = entries.Count;
            float half = itemSpacing / 2f;

            Vector3[] slots = new Vector3[]
            {
                new Vector3(-half, itemHeightOffset,  half),
                new Vector3( half, itemHeightOffset,  half),
                new Vector3(-half, itemHeightOffset, -half),
                new Vector3( half, itemHeightOffset, -half),
            };

            Vector3 offset = count < slots.Length
                ? slots[count]
                : Vector3.up * itemHeightOffset;

            Vector3 originalWorldScale = item.transform.lossyScale;

            // Gắn vào plate và giữ world transform ban đầu
            item.transform.SetParent(transform, true);
            item.transform.localPosition = offset;

            if (item.ItemType == ItemType.Chikcen)
            {
                // Use Y-rotation so chicken keeps correct proportions under plate's non-uniform scale.
                item.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
            else
            {
                item.transform.localRotation = Quaternion.identity;
            }

            FixScale(item.transform, originalWorldScale);

            entries.Add(new PlateEntry
            {
                item = item,
                originalScale = originalWorldScale
            });

            return true;
        }

        // ═════════════════════════════════════════════════════
        // FIX SCALE
        // ═════════════════════════════════════════════════════
        private void FixScale(Transform item, Vector3 targetWorldScale)
        {
            Vector3 parentScale = transform.lossyScale;

            item.localScale = new Vector3(
                targetWorldScale.x / parentScale.x,
                targetWorldScale.y / parentScale.y,
                targetWorldScale.z / parentScale.z
            );
        }

        private void LateUpdate()
        {
            foreach (var e in entries)
            {
                if (e.item == null) continue;
                FixScale(e.item.transform, e.originalScale);
            }
        }

        // ═════════════════════════════════════════════════════
        // LẤY ITEM
        // ═════════════════════════════════════════════════════
        public List<BaseItem> GetItems()
        {
            List<BaseItem> list = new List<BaseItem>();

            foreach (var e in entries)
            {
                if (e.item != null)
                    list.Add(e.item);
            }

            return list;
        }

        // ═════════════════════════════════════════════════════
        // CLEAR
        // ═════════════════════════════════════════════════════
        public void ClearPlate()
        {
            foreach (var e in entries)
            {
                if (e.item != null)
                    Destroy(e.item.gameObject);
            }

            entries.Clear();
            isServed = false;
        }

    }
}