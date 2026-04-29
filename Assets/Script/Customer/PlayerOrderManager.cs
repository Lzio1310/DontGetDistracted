using UnityEngine;
using UnityEngine.InputSystem; // BẮT BUỘC

public class PlayerOrderManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NPCSpawnScript npcSpawner;

    [Header("Manual Confirm")]
    [SerializeField] private bool allowKeyboardQuickConfirm = false;

    [Header("Auto Confirm (Optional)")]
    [SerializeField] private bool autoConfirmOrders = false;
    [SerializeField] private float autoConfirmDelay = 2f;

    private float lastAutoConfirmTime;

    void Start()
    {
        if (npcSpawner == null)
        {
            npcSpawner = FindFirstObjectByType<NPCSpawnScript>();
           // npcSpawner = FindObjectOfType<NPCSpawnScript>();
            npcSpawner = Object.FindFirstObjectByType<NPCSpawnScript>();
        }
    }

    void Update()
    {
        if (npcSpawner == null) return;

        // Optional quick confirm for testing only.
        if (allowKeyboardQuickConfirm && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            ConfirmOrder();
        }

        // Auto confirm nếu bật
        if (autoConfirmOrders)
        {
            if (Time.time - lastAutoConfirmTime >= autoConfirmDelay)
            {
                if (npcSpawner.GetWaitingNPCCount() > 0 &&
                    npcSpawner.GetAvailableTableCount() > 0)
                {
                    ConfirmOrder();
                    lastAutoConfirmTime = Time.time;
                }
            }
        }
    }

    public void ConfirmOrder()
    {
        if (npcSpawner == null) return;

        int waitingCount = npcSpawner.GetWaitingNPCCount();
        int tableCount = npcSpawner.GetAvailableTableCount();

        if (waitingCount > 0 && tableCount > 0)
        {
            npcSpawner.ConfirmNextOrder();
        }
    }

    public int GetWaitingCustomerCount()
    {
        return npcSpawner != null ? npcSpawner.GetWaitingNPCCount() : 0;
    }

    public int GetAvailableTableCount()
    {
        return npcSpawner != null ? npcSpawner.GetAvailableTableCount() : 0;
    }
}
