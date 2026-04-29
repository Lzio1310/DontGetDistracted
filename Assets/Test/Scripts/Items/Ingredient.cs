using System;
using UnityEngine;

namespace CookingSystem.Core
{
    public enum MeatState { Raw, Cooking, Cooked, Burned }

    public class Ingredient : BaseItem
    {
        [Header("Cooking State (chỉ dùng cho thịt)")]
        [SerializeField] private bool isMeat = false;
        private MeatState meatState = MeatState.Raw;
        private Plate currentPlate = null;

        public event Action<MeatState> OnMeatStateChanged;

        public MeatState CurrentMeatState => meatState;
        public bool IsMeat => isMeat;
        public Plate CurrentPlate => currentPlate;
        public bool IsOnPlate => currentPlate != null;

        // ItemType hiệu quả để check recipe
        public ItemType EffectiveItemType
        {
            get
            {
                if (!isMeat) return ItemType;
                return meatState switch
                {
                    MeatState.Cooked => ItemType.CookedMeat,
                    MeatState.Burned => ItemType.BurnedMeat,
                    _ => ItemType.RawMeat
                };
            }
        }

        

        // ═════════════════════════════════════════════════════
        // FORCE SET STATE - gọi từ CookingStation
        // ═════════════════════════════════════════════════════
        public void ForceSetState(MeatState newState)
        {
            if (meatState == newState) return;
            meatState = newState;
        
            OnMeatStateChanged?.Invoke(meatState);
            Debug.Log($"[Ingredient] Thịt → {meatState}");
        }

        // Giữ lại StartCooking/StopCooking cho tương thích
        public void StartCooking()
        {
            if (!isMeat) return;
            ForceSetState(MeatState.Cooking);
        }

        public void StopCooking()
        {
            if (!isMeat) return;
            if (meatState == MeatState.Cooking)
                ForceSetState(MeatState.Raw);
        }

        public float GetCookProgress() => 0f; // progress do CookingStation quản lý

        // ═════════════════════════════════════════════════════
        // PLATE
        // ═════════════════════════════════════════════════════
        public void OnPlacedOnPlate(Plate plate, Vector3 worldPosition)
        {
            currentPlate = plate;
            isPlaced = true;
            isHeld = false;

            transform.SetParent(plate.transform);
            transform.position = worldPosition;
            transform.localRotation = Quaternion.identity;

            rb.isKinematic = true;
            col.enabled = false;
        }

        public void OnRemovedFromPlate()
        {
            currentPlate = null;
            transform.SetParent(null);
        }

        // ═════════════════════════════════════════════════════
        // VISUAL
        // ═════════════════════════════════════════════════════
    

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (itemData != null && itemData.itemType == ItemType.RawMeat)
                isMeat = true;
        }
#endif
    }
}