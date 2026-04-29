using UnityEngine;

public class Killer : MonoBehaviour
{
    [Header("Mau")]
    public float maxHealth = 100f;
    public float defaultBulletDamage = 25f;
    public bool destroyOnDeath = true;
    public float destroyDelay = 0f;

    [Header("Nhan dan")]
    public string bulletTag = "Bullet";
    public string bulletNameHint = "bullet";
    public bool allowNameCheck = true;
    public bool destroyProjectileWhenHit = true;

    [Header("Dung yen")]
    public bool lockPosition = true;
    public bool lockRotation = true;

    [Header("Dismember")]
    public GameObject dismemberedPrefab;
    public float dismemberImpulse = 12f;
    public float randomImpulse = 3f;
    public float upwardImpulse = 2f;
    public float dismemberLifetime = 8f;
    public bool disableOriginalBodyOnDeath = true;

    private float currentHealth;
    private bool isDead;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private Rigidbody rb;
    private Vector3 lastHitPoint;
    private Vector3 lastHitDirection;
    private bool hasHitData;

    void Start()
    {
        currentHealth = Mathf.Max(1f, maxHealth);
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        rb = GetComponent<Rigidbody>();
        lastHitPoint = transform.position;
        lastHitDirection = transform.forward;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    void LateUpdate()
    {
        if (isDead)
        {
            return;
        }

        if (lockPosition)
        {
            transform.position = spawnPosition;
        }

        if (lockRotation)
        {
            transform.rotation = spawnRotation;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isDead || collision == null)
        {
            return;
        }

        Vector3 hitPoint = collision.contactCount > 0
            ? collision.GetContact(0).point
            : collision.collider.bounds.center;

        TryReceiveProjectileDamage(collision.collider, hitPoint);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isDead || other == null)
        {
            return;
        }

        TryReceiveProjectileDamage(other, other.bounds.center);
    }

    void TryReceiveProjectileDamage(Collider otherCollider, Vector3 hitPoint)
    {
        GameObject projectile = otherCollider.attachedRigidbody != null
            ? otherCollider.attachedRigidbody.gameObject
            : otherCollider.gameObject;

        Bullet bulletComponent = projectile.GetComponent<Bullet>();
        if (bulletComponent == null)
        {
            bulletComponent = otherCollider.GetComponentInParent<Bullet>();
        }

        if (bulletComponent != null)
        {
            return;
        }

        if (projectile == gameObject)
        {
            return;
        }

        if (!IsProjectile(projectile))
        {
            return;
        }

        Vector3 hitDirection = ResolveProjectileDirection(projectile);
        TakeDamage(defaultBulletDamage, hitPoint, hitDirection);

        if (destroyProjectileWhenHit)
        {
            Destroy(projectile);
        }
    }

    Vector3 ResolveProjectileDirection(GameObject projectile)
    {
        if (projectile == null)
        {
            return transform.forward;
        }

        Rigidbody projectileRb = projectile.GetComponent<Rigidbody>();
        if (projectileRb != null && projectileRb.linearVelocity.sqrMagnitude > 0.0001f)
        {
            return projectileRb.linearVelocity.normalized;
        }

        return projectile.transform.forward;
    }

    bool IsProjectile(GameObject candidate)
    {
        if (candidate == null)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(bulletTag) && candidate.CompareTag(bulletTag))
        {
            return true;
        }

        if (!allowNameCheck || string.IsNullOrEmpty(bulletNameHint))
        {
            return false;
        }

        return candidate.name.ToLowerInvariant().Contains(bulletNameHint.ToLowerInvariant());
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, transform.position, transform.forward);
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (isDead || amount <= 0f)
        {
            return;
        }

        hasHitData = true;
        lastHitPoint = hitPoint;
        lastHitDirection = hitDirection.sqrMagnitude > 0.0001f
            ? hitDirection.normalized
            : transform.forward;

        currentHealth -= amount;
        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    void Die()
    {
        isDead = true;

        if (dismemberedPrefab != null)
        {
            SpawnDismemberedBody();
        }

        if (disableOriginalBodyOnDeath)
        {
            DisableOriginalBody();
        }

        if (!destroyOnDeath)
        {
            return;
        }

        Destroy(gameObject, Mathf.Max(0f, destroyDelay));
    }

    public float GetCurrentHealth()
    {
        return currentHealth;
    }

    void SpawnDismemberedBody()
    {
        GameObject corpse = Instantiate(dismemberedPrefab, transform.position, transform.rotation);

        Killer[] nestedKillers = corpse.GetComponentsInChildren<Killer>(true);
        for (int i = 0; i < nestedKillers.Length; i++)
        {
            nestedKillers[i].enabled = false;
        }

        Rigidbody[] bodyParts = corpse.GetComponentsInChildren<Rigidbody>(true);
        Vector3 forceDirection = hasHitData ? lastHitDirection : transform.forward;
        Vector3 forcePoint = hasHitData ? lastHitPoint : transform.position;

        for (int i = 0; i < bodyParts.Length; i++)
        {
            Rigidbody part = bodyParts[i];
            if (part == null)
            {
                continue;
            }

            Vector3 randomVector = Random.insideUnitSphere * randomImpulse;
            randomVector.y = Mathf.Abs(randomVector.y);

            Vector3 impulse = forceDirection * dismemberImpulse + Vector3.up * upwardImpulse + randomVector;
            part.AddForceAtPosition(impulse, forcePoint, ForceMode.Impulse);
        }

        if (dismemberLifetime > 0f)
        {
            Destroy(corpse, dismemberLifetime);
        }
    }

    void DisableOriginalBody()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].enabled = false;
        }

        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.enabled = false;
        }
    }
}
