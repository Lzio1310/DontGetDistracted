using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private float damage = 20f;
    [SerializeField] private float impactForce = 12f;
    [SerializeField] private bool destroyOnHit = true;

    [Header("Lifetime")]
    [SerializeField] private float lifeTime = 2f;

    [Header("Debug")]
    [SerializeField] private bool debugHit;

    private Rigidbody rb;
    private Collider[] selfColliders;
    private bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        selfColliders = GetComponentsInChildren<Collider>(true);

        if (rb != null)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    void OnEnable()
    {
        hasHit = false;
        if (lifeTime > 0f)
        {
            Destroy(gameObject, lifeTime);
        }
    }

    public void Configure(float newDamage, GameObject owner)
    {
        damage = Mathf.Max(0f, newDamage);
        IgnoreOwnerCollisions(owner);
    }

    public void Launch(Vector3 direction, float speed)
    {
        if (rb == null)
        {
            return;
        }

        Vector3 launchDirection = direction.sqrMagnitude > 0.0001f
            ? direction.normalized
            : transform.forward;

        rb.linearVelocity = launchDirection * speed;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (hasHit || collision == null)
        {
            return;
        }

        Vector3 hitPoint = collision.contactCount > 0
            ? collision.GetContact(0).point
            : collision.collider.bounds.center;

        HandleImpact(collision.collider, hitPoint);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasHit || other == null)
        {
            return;
        }

        HandleImpact(other, other.bounds.center);
    }

    void HandleImpact(Collider hitCollider, Vector3 hitPoint)
    {
        hasHit = true;

        Vector3 hitDirection = rb != null && rb.linearVelocity.sqrMagnitude > 0.0001f
            ? rb.linearVelocity.normalized
            : transform.forward;

        Killer killer = ResolveKiller(hitCollider);
        if (killer != null)
        {
            killer.TakeDamage(damage, hitPoint, hitDirection);
        }
        else if (debugHit)
        {
            Debug.Log($"[Bullet] Hit {hitCollider.name} but no Killer found in hierarchy.", this);
        }

        if (hitCollider.attachedRigidbody != null)
        {
            hitCollider.attachedRigidbody.AddForceAtPosition(hitDirection * impactForce, hitPoint, ForceMode.Impulse);
        }

        if (destroyOnHit)
        {
            Destroy(gameObject);
        }
    }

    Killer ResolveKiller(Collider hitCollider)
    {
        if (hitCollider == null)
        {
            return null;
        }

        Killer killer = hitCollider.GetComponent<Killer>();
        if (killer != null)
        {
            return killer;
        }

        killer = hitCollider.GetComponentInParent<Killer>();
        if (killer != null)
        {
            return killer;
        }

        killer = hitCollider.GetComponentInChildren<Killer>();
        if (killer != null)
        {
            return killer;
        }

        if (hitCollider.attachedRigidbody != null)
        {
            killer = hitCollider.attachedRigidbody.GetComponent<Killer>();
            if (killer != null)
            {
                return killer;
            }

            killer = hitCollider.attachedRigidbody.GetComponentInParent<Killer>();
            if (killer != null)
            {
                return killer;
            }
        }

        Transform root = hitCollider.transform.root;
        if (root == null)
        {
            return null;
        }

        killer = root.GetComponent<Killer>();
        if (killer != null)
        {
            return killer;
        }

        return root.GetComponentInChildren<Killer>(true);
    }

    void IgnoreOwnerCollisions(GameObject owner)
    {
        if (owner == null || selfColliders == null || selfColliders.Length == 0)
        {
            return;
        }

        Collider[] ownerColliders = owner.GetComponentsInChildren<Collider>(true);
        if (ownerColliders == null || ownerColliders.Length == 0)
        {
            return;
        }

        for (int i = 0; i < selfColliders.Length; i++)
        {
            Collider self = selfColliders[i];
            if (self == null)
            {
                continue;
            }

            for (int j = 0; j < ownerColliders.Length; j++)
            {
                Collider ownerCol = ownerColliders[j];
                if (ownerCol == null)
                {
                    continue;
                }

                Physics.IgnoreCollision(self, ownerCol, true);
            }
        }
    }
}
