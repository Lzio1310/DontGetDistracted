using UnityEngine;
using System.Collections;
using TMPro;

public class DoubleBarrelShotgun : MonoBehaviour
{
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform bulletPoint;
    [SerializeField] private float bulletSpeed = 1000f;
    [SerializeField] private float bulletDamage = 20f;
    public Transform shellEjectPoint; // Point where shells are ejected
    public GameObject shellPrefab; // Prefab for the shell casing
    // Shotgun specific parameters
    [SerializeField] private int pelletCount = 8;
    [SerializeField] private float spreadAngle = 10f;
    [SerializeField] private int maxAmmo = 2; // Maximum ammo capacity
    [SerializeField] private int ammoLeft = 20; // Reserve ammo
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private float reloadTime = 2.0f;

    private int ammoInGun;

    // Reload state tracking
    private bool isReloading = false;

    // Recoil parameters
    [Header("Recoil Settings")]
    [SerializeField] private float recoilDistance = 0.3f;
    [SerializeField] private float recoilSpeed = 10f;
    [SerializeField] private float returnSpeed = 5f;

    [Header("Reload Animation")]
    [SerializeField] private float reloadMoveDistance = 0.5f;
    [SerializeField] private float reloadMoveSpeed = 3f; // Speed of the reload animation
    [SerializeField] private Camera playerCamera; // Reference to the main camera

    private Vector3 originalLocalPosition;
    private bool isInRecoil = false;
    private float currentRecoilTime = 0f;
    private float recoilDuration = 0.1f;

    void Start()
    {
        originalLocalPosition = transform.localPosition;

        // Initialize ammo in gun to max capacity
        ammoInGun = maxAmmo;
        ammoLeft = Mathf.Max(0, ammoLeft);
        UpdateAmmoUI();
    }

    void Update()
    {
        // Thay thế _input.shoot bằng Input.GetMouseButtonDown(0)
        if (Input.GetMouseButtonDown(0) && !isReloading)
        {
            if (ammoInGun > 0)
            {
                Shoot();
                ApplyRecoil();
                ammoInGun--;
                UpdateAmmoUI();

                if (ammoInGun <= 0)
                {
                    if (ammoLeft > 0)
                    {
                        isReloading = true;
                        StartCoroutine(ReloadShotgun());
                    }
                    else
                    {
                    }
                }
            }
            else
            {
            }
        }


        if (Input.GetKeyDown(KeyCode.R) && !isReloading && ammoInGun < maxAmmo && ammoLeft > 0)
        {
            StartCoroutine(ReloadShotgun());
        }
        else if (Input.GetKeyDown(KeyCode.R) && ammoLeft <= 0)
        {
        }

        HandleRecoil();
    }

    private void HandleRecoil()
    {
        if (isInRecoil)
        {
            currentRecoilTime += Time.deltaTime;

            if (currentRecoilTime <= recoilDuration)
            {
                Vector3 recoilPosition = originalLocalPosition;
                recoilPosition.z -= recoilDistance;

                transform.localPosition = Vector3.Lerp(
                    transform.localPosition,
                    recoilPosition,
                    Time.deltaTime * recoilSpeed);
            }
            else
            {
                transform.localPosition = Vector3.Lerp(
                    transform.localPosition,
                    originalLocalPosition,
                    Time.deltaTime * returnSpeed);

                if (Vector3.Distance(transform.localPosition, originalLocalPosition) < 0.01f)
                {
                    transform.localPosition = originalLocalPosition;
                    isInRecoil = false;
                }
            }
        }
    }

    private void ApplyRecoil()
    {
        isInRecoil = true;
        currentRecoilTime = 0f;
    }

    private IEnumerator ReloadShotgun()
    {
        isReloading = true;

        // Store original position
        Vector3 startPosition = transform.localPosition;

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        // Change this line - eject shells for empty slots in the gun, not for bullets still in the gun
        int shellsToEject = maxAmmo - ammoInGun;

        // Debug to check

        for (int i = 0; i < shellsToEject; i++)
        {
            GameObject shell = Instantiate(shellPrefab, shellEjectPoint.position, shellEjectPoint.rotation);

            Rigidbody shellRb = shell.GetComponent<Rigidbody>();
            if (shellRb != null)
            {
                // Change from right to forward
                shellRb.AddForce(shellEjectPoint.forward * Random.Range(3f, 5f), ForceMode.Impulse);
                shellRb.AddForce(Vector3.up * Random.Range(1f, 2f), ForceMode.Impulse);

                shellRb.AddTorque(
                    Random.Range(-2f, 2f),
                    Random.Range(-2f, 2f),
                    Random.Range(-2f, 2f),
                    ForceMode.Impulse
                );
            }

            Destroy(shell, 5f);

            // Small delay between shell ejections if there are multiple
            if (shellsToEject > 1) yield return new WaitForSeconds(0.1f);
        }

        // Calculate position to move to - move gun away from camera view
        Vector3 reloadPosition = startPosition;
        // Move gun down and forward relative to camera view
        reloadPosition -= playerCamera.transform.up * reloadMoveDistance;
        reloadPosition += playerCamera.transform.forward * (reloadMoveDistance * 0.5f);

        // Animate gun moving away
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime * reloadMoveSpeed;
            transform.localPosition = Vector3.Lerp(startPosition, reloadPosition, t);
            yield return null;
        }

        // Wait for reload time
        yield return new WaitForSeconds(reloadTime);

        // Update ammo counts
        int ammoNeeded = maxAmmo - ammoInGun;
        int ammoToLoad = Mathf.Min(ammoNeeded, ammoLeft);
        ammoInGun += ammoToLoad;
        ammoLeft -= ammoToLoad;
        UpdateAmmoUI();

        // Animate gun moving back
        t = 0;
        while (t < 1)
        {
            t += Time.deltaTime * reloadMoveSpeed;
            transform.localPosition = Vector3.Lerp(reloadPosition, startPosition, t);
            yield return null;
        }

        // Ensure gun is exactly at original position
        transform.localPosition = startPosition;

        isReloading = false;
    }

    private void Shoot()
    {


        for (int i = 0; i < pelletCount; i++)
        {
            Vector3 spreadDirection = CalculateSpreadDirection();
            GameObject bullet = Instantiate(bulletPrefab, bulletPoint.transform.position, Quaternion.LookRotation(spreadDirection));
            Bullet bulletScript = bullet.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.Configure(bulletDamage, gameObject);
                bulletScript.Launch(spreadDirection, bulletSpeed);
            }
            else
            {
                Rigidbody bulletRb = bullet.GetComponent<Rigidbody>();
                if (bulletRb != null)
                {
                    bulletRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    bulletRb.interpolation = RigidbodyInterpolation.Interpolate;
                    bulletRb.linearVelocity = spreadDirection * bulletSpeed;
                }
            }
        }
    }

    private Vector3 CalculateSpreadDirection()
    {
        Vector3 forwardDir = bulletPoint.transform.forward;
        float spreadX = Random.Range(-spreadAngle, spreadAngle);
        float spreadY = Random.Range(-spreadAngle, spreadAngle);
        Quaternion spreadRotation = Quaternion.Euler(spreadX, spreadY, 0f);
        Vector3 direction = spreadRotation * forwardDir;
        return direction.normalized;
    }

    private void UpdateAmmoUI()
    {
        if (ammoText != null)
        {
            ammoText.text = ammoInGun + " / " + ammoLeft;
        }
    }

    // Add this method to your class
    private void EjectShell()
    {
        if (shellPrefab == null || shellEjectPoint == null) return;

        GameObject shell = Instantiate(shellPrefab, shellEjectPoint.position, shellEjectPoint.rotation);

        Rigidbody shellRb = shell.GetComponent<Rigidbody>();
        if (shellRb != null)
        {
            // Change direction to forward instead of right
            shellRb.AddForce(shellEjectPoint.forward * Random.Range(3f, 5f), ForceMode.Impulse);
            // Add a small upward force
            shellRb.AddForce(Vector3.up * Random.Range(1f, 2f), ForceMode.Impulse);

            // Add rotation
            shellRb.AddTorque(
                Random.Range(-2f, 2f),
                Random.Range(-2f, 2f),
                Random.Range(-2f, 2f),
                ForceMode.Impulse
            );
        }

        Destroy(shell, 5f);
    }
}