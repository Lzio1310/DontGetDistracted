using CookingSystem.Core;
using UnityEngine;

public class PlayerClean : MonoBehaviour
{
    public Camera playerCamera;
    public float cleanDistance = 3f;

    [Header("Tự tìm PlayerInteract")]
    public PlayerInteract playerInteract;

    void Start()
    {
        // Tự tìm PlayerInteract nếu chưa gán
        if (playerInteract == null)
        {
            playerInteract = Object.FindFirstObjectByType<PlayerInteract>();
        }

        // Tự tìm camera nếu chưa gán
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }



    }

    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            TryClean();
        }
    }

    void TryClean()
    {
        // ❌ Không cầm khăn thì không lau
        if (playerInteract == null || !playerInteract.isHoldingCloth)
        {
            return;
        }

        Ray ray = playerCamera.ScreenPointToRay(
            new Vector3(Screen.width / 2, Screen.height / 2)
        );

        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, cleanDistance))
        {
            if (hit.collider.CompareTag("WaterPuddle"))
            {
                WaterPuddle puddle = hit.collider.GetComponent<WaterPuddle>();
                if (puddle != null)
                {
                    puddle.Clean();
                }
            }
        }
    }
}
