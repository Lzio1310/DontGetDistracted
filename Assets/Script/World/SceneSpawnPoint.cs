using UnityEngine;

public class SceneSpawnPoint : MonoBehaviour
{
    [SerializeField] private string spawnId = "TaxiSpawn";

    public string SpawnId => spawnId;

    private void OnDrawGizmos()
    {
        // Draw spawn point indicator
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.5f);

        // Draw forward direction
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 2f);

        // Draw label
#if UNITY_EDITOR
        UnityEditor.Handles.color = Color.white;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.8f, $"Spawn: {spawnId}");
#endif
    }

    private void OnDrawGizmosSelected()
    {
        // Draw larger indicator when selected
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 1f);
    }
}
