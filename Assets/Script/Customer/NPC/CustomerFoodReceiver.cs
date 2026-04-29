using System.Collections.Generic;
using UnityEngine;
using CookingSystem.Core;

public class CustomerFoodReceiver : MonoBehaviour, IInteractable
{
    [Header("Target NPC")]
    [SerializeField] private CustomerNPCScript customerNPC;

    [Header("Tray Placement")]
    [SerializeField] private Transform trayPlacementPoint;

    public bool CanInteract => customerNPC != null && customerNPC.CanReceiveFood();

    public void Interact(CookingSystem.Core.PlayerInteract player)
    {
        if (player == null || !player.IsHoldingItem) return;
        if (customerNPC == null || !customerNPC.CanReceiveFood()) return;

        Plate plate = player.HeldItem as Plate;
        if (plate == null) return;
        if (plate.ItemCount == 0) return;

        TrayScript tray = plate.GetComponent<TrayScript>();
        if (tray == null)
            tray = plate.gameObject.AddComponent<TrayScript>();

        tray.ClearTray();
        bool addedAny = false;

        foreach (BaseItem item in plate.GetItems())
        {
            if (item == null) continue;
            if (tray.RegisterItemFromObject(item.gameObject))
                addedAny = true;
        }

        if (!addedAny)
        {
            Debug.Log("[FoodReceiver] Plate không có đồ ăn hợp lệ.");
            return;
        }

        if (customerNPC.TryReceiveTray(tray))
        {
            plate.SetServed(true);

            if (trayPlacementPoint != null)
            {
                plate.OnPutDown(trayPlacementPoint.position, trayPlacementPoint.rotation);
            }
            else if (customerNPC.TryGetTrayPlacementPose(out Vector3 position, out Quaternion rotation))
            {
                plate.OnPutDown(position, rotation);
            }
            else
            {
                plate.OnPutDown(plate.transform.position, plate.transform.rotation);
            }

            player.ReleaseItem();
            Debug.Log("[FoodReceiver] NPC đã nhận đồ ăn.");
        }
        else
        {
            Debug.Log("[FoodReceiver] NPC từ chối tray.");
        }
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }
}
