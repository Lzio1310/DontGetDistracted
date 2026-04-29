using UnityEngine;

namespace CookingSystem.Core
{
    public class ItemSpawner : StationBase
    {
        [Header("Spawner Settings")]
        [SerializeField] private GameObject prefab; // 👉 dùng prefab trực tiếp
        [SerializeField] private float respawnDelay = 1f;

        private bool isOnCooldown = false;

        protected override void Awake()
        {
            base.Awake();
            stationName = prefab != null ? prefab.name : "Spawner";
        }

        public override void Interact(PlayerInteract player)
        {
            if (player.IsHoldingItem)
            {
                Debug.Log("Đang cầm đồ rồi");
                return;
            }

            if (isOnCooldown)
            {
                Debug.Log("Đang hồi...");
                return;
            }

            SpawnAndGive(player);
        }

        private void SpawnAndGive(PlayerInteract player)
        {
            if (prefab == null)
            {
                Debug.LogWarning("Chưa gán prefab!");
                return;
            }

            GameObject go = Instantiate(prefab, transform.position, Quaternion.identity);

            BaseItem item = go.GetComponent<BaseItem>();
            if (item == null)
            {
                Debug.LogError("Prefab thiếu BaseItem!");
                Destroy(go);
                return;
            }

            player.PickupItem(item);

            isOnCooldown = true;
            Invoke(nameof(ResetCooldown), respawnDelay);
        }

        private void ResetCooldown() => isOnCooldown = false;
    }
}