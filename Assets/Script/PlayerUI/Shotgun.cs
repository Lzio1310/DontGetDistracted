using UnityEngine;
using System.Collections;

public class Shotgun : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;

    [Header("Shoot")]
    [SerializeField] private int pelletCount = 8;
    [SerializeField] private float spreadAngle = 8f;
    [SerializeField] private float range = 60f;
    [SerializeField] private float damagePerPellet = 12f;
    [SerializeField] private float fireCooldown = 0.6f;
    [SerializeField] private float hitForce = 10f;
    [SerializeField] private LayerMask hitMask = ~0;

    [Header("Ammo")]
    [SerializeField] private int magazineSize = 2;
    [SerializeField] private int reserveAmmo = 20;
    [SerializeField] private float reloadTime = 1.8f;

    private int ammoInMagazine;
    private bool isReloading;
    private float nextFireTime;

    void Start()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        ammoInMagazine = Mathf.Max(0, magazineSize);
        reserveAmmo = Mathf.Max(0, reserveAmmo);
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            TryShoot();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            TryReload();
        }
    }

    private void TryShoot()
    {
        if (isReloading || Time.time < nextFireTime)
        {
            return;
        }

        if (ammoInMagazine <= 0)
        {
            TryReload();
            return;
        }

        nextFireTime = Time.time + fireCooldown;
        ammoInMagazine--;

        for (int i = 0; i < pelletCount; i++)
        {
            FirePellet();
        }
    }

    private void FirePellet()
    {
        if (playerCamera == null)
        {
            return;
        }

        Vector3 shootDirection = GetSpreadDirection(playerCamera.transform.forward);
        Vector3 rayOrigin = playerCamera.transform.position;

        if (!Physics.Raycast(rayOrigin, shootDirection, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Collide))
        {
            return;
        }

        Killer killer = hit.collider.GetComponentInParent<Killer>();
        if (killer != null)
        {
            killer.TakeDamage(damagePerPellet, hit.point, shootDirection);
        }

        if (hit.rigidbody != null)
        {
            hit.rigidbody.AddForceAtPosition(shootDirection * hitForce, hit.point, ForceMode.Impulse);
        }
    }

    private Vector3 GetSpreadDirection(Vector3 baseForward)
    {
        float spreadX = Random.Range(-spreadAngle, spreadAngle);
        float spreadY = Random.Range(-spreadAngle, spreadAngle);
        Quaternion spreadRotation = Quaternion.Euler(spreadX, spreadY, 0f);
        return (spreadRotation * baseForward).normalized;
    }

    private void TryReload()
    {
        if (isReloading)
        {
            return;
        }

        if (ammoInMagazine >= magazineSize || reserveAmmo <= 0)
        {
            return;
        }

        StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;

        yield return new WaitForSeconds(reloadTime);

        int needAmmo = magazineSize - ammoInMagazine;
        int loadAmount = Mathf.Min(needAmmo, reserveAmmo);
        ammoInMagazine += loadAmount;
        reserveAmmo -= loadAmount;

        isReloading = false;
    }

    public int GetAmmoInMagazine()
    {
        return ammoInMagazine;
    }

    public int GetReserveAmmo()
    {
        return reserveAmmo;
    }
}
