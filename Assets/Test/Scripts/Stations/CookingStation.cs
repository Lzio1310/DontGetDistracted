using UnityEngine;
using UnityEngine.UI;

namespace CookingSystem.Core
{
    public class CookingStation : StationBase
    {
        [Header("Thời gian nấu")]
        [SerializeField] private float cookTime = 5f;
        [SerializeField] private float burnTime = 3f;

        [Header("Prefab kết quả")]
        [SerializeField] private GameObject rawMeatPrefab;    // visual khi đang nấu
        [SerializeField] private GameObject cookedMeatPrefab; // item lấy ra khi chín
        [SerializeField] private GameObject burnedMeatPrefab; // item lấy ra khi cháy

        [Header("UI")]
        [SerializeField] private GameObject progressBarUI;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private GameObject cookingParticlesPrefab;

        [Header("Sound")]
        [SerializeField] private AudioClip cookingSound;
        [SerializeField, Range(0f, 1f)] private float cookingSoundVolume = 0.6f;
        [SerializeField] private bool cookingSoundIs3D = true;

        // ─── State ───────────────────────────────────────────
        private GameObject currentVisualObj = null; // visual đang hiển thị trên bàn
        private GameObject originalIngredientObj = null; // ingredient gốc (rawmeat) - sẽ destroy khi lấy ra
        private GameObject activeCookingParticlesObj = null;
        private ParticleSystem activeCookingParticles = null;
        private AudioSource cookingAudioSource = null;
        private float timer = 0f;
        private bool isCooking = false;
        private MeatState currentState = MeatState.Raw;

        protected override void Awake()
        {
            base.Awake();
            stationName = "Cooking Station";
            if (progressBarUI != null) progressBarUI.SetActive(false);
        }

        // ═════════════════════════════════════════════════════
        // INTERACT
        // ═════════════════════════════════════════════════════
        public override void Interact(PlayerInteract player)
        {
            if (player.IsHoldingItem)
            {
                if (isCooking)
                {
                    Debug.Log("[CookingStation] Bàn đang bận!");
                    return;
                }

                if (player.HeldItem is Ingredient ing && ing.IsMeat)
                {
                    player.ReleaseItem();
                    StartCooking(ing);
                }
                else
                {
                    Debug.Log("[CookingStation] Chỉ nấu được thịt!");
                }
            }
            else
            {
                if (isCooking || currentVisualObj != null)
                    TakeOut(player);
                else
                    Debug.Log("[CookingStation] Không có gì trên bàn");
            }
        }

        // ═════════════════════════════════════════════════════
        // BẮT ĐẦU NẤU
        // ═════════════════════════════════════════════════════
        private void StartCooking(Ingredient ing)
        {
            // Lưu lại object gốc để destroy sau
            originalIngredientObj = ing.gameObject;
            originalIngredientObj.SetActive(false); // ẩn đi, KHÔNG dùng nữa

            timer = 0f;
            isCooking = true;
            currentState = MeatState.Raw;

            // Hiện visual rawmeat trên bàn
            SpawnVisual(rawMeatPrefab);

            if (progressBarUI != null) progressBarUI.SetActive(true);
            StartCookingParticles();
            StartCookingSound();

            Debug.Log($"[CookingStation] Bắt đầu nấu! Chín sau {cookTime}s");
        }

        // ═════════════════════════════════════════════════════
        // UPDATE
        // ═════════════════════════════════════════════════════
        private void Update()
        {
            if (!isCooking) return;

            timer += Time.deltaTime;
            UpdateProgressUI();

            EnsureCookingParticlesPlaying();

            if (currentState == MeatState.Raw && timer >= cookTime)
            {
                timer = 0f;
                currentState = MeatState.Cooked;
                SwapVisual(cookedMeatPrefab);
                Debug.Log("[CookingStation] ✅ Thịt CHÍN!");
            }
            else if (currentState == MeatState.Cooked && burnedMeatPrefab != null && timer >= burnTime)
            {
                timer = 0f;
                currentState = MeatState.Burned;
                SwapVisual(burnedMeatPrefab);
                isCooking = false;
                StopCookingParticles();
                StopCookingSound();
                Debug.Log("[CookingStation] ⚠️ Thịt CHÁY!");
            }
        }

        // ═════════════════════════════════════════════════════
        // LẤY THỊT RA - spawn item mới đúng loại
        // ═════════════════════════════════════════════════════
        private void TakeOut(PlayerInteract player)
        {
            // Chọn prefab đúng theo trạng thái hiện tại
            GameObject prefabToSpawn = currentState switch
            {
                MeatState.Cooked => cookedMeatPrefab,
                MeatState.Burned => burnedMeatPrefab != null ? burnedMeatPrefab : cookedMeatPrefab,
                _ => rawMeatPrefab // chưa chín → trả lại rawmeat
            };

            // Xoá visual trên bàn
            if (currentVisualObj != null)
            {
                Destroy(currentVisualObj);
                currentVisualObj = null;
            }

            // Xoá ingredient gốc (rawmeat ban đầu) luôn
            if (originalIngredientObj != null)
            {
                Destroy(originalIngredientObj);
                originalIngredientObj = null;
            }

            isCooking = false;
            timer = 0f;

            if (progressBarUI != null) progressBarUI.SetActive(false);
            StopCookingParticles();
            StopCookingSound();

            // Spawn item mới đúng loại để player cầm
            if (prefabToSpawn == null)
            {
                Debug.LogWarning("[CookingStation] Thiếu prefab!");
                return;
            }

            Vector3 spawnPos = itemPlacementPoint != null
                ? itemPlacementPoint.position
                : transform.position + Vector3.up * 0.2f;

            GameObject newObj = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);
            BaseItem newItem = newObj.GetComponent<BaseItem>();

            if (newItem != null)
            {
                player.PickupItem(newItem);
                Debug.Log($"[CookingStation] Lấy ra: {prefabToSpawn.name}");
            }
            else
            {
                Debug.LogWarning("[CookingStation] Prefab không có BaseItem component!");
            }
        }

        // ═════════════════════════════════════════════════════
        // VISUAL HELPERS
        // ═════════════════════════════════════════════════════
        private void SpawnVisual(GameObject prefab)
        {
            if (currentVisualObj != null)
                Destroy(currentVisualObj);

            if (prefab == null) return;

            Vector3 pos = itemPlacementPoint != null
                ? itemPlacementPoint.position
                : transform.position + Vector3.up * 0.15f;

            currentVisualObj = Instantiate(prefab, pos, Quaternion.identity);

            // Visual chỉ để nhìn, tắt hết collider/physics
            foreach (var c in currentVisualObj.GetComponentsInChildren<Collider>())
                c.enabled = false;
            var rb = currentVisualObj.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
        }

        private void SwapVisual(GameObject newPrefab)
        {
            SpawnVisual(newPrefab);
        }

        // ═════════════════════════════════════════════════════
        // UI
        // ═════════════════════════════════════════════════════
        private void StartCookingParticles()
        {
            StopCookingParticles();

            if (cookingParticlesPrefab == null) return;

            Vector3 pos = itemPlacementPoint != null
                ? itemPlacementPoint.position
                : transform.position + Vector3.up * 0.2f;

            activeCookingParticlesObj = Instantiate(cookingParticlesPrefab, pos, Quaternion.identity);
            activeCookingParticles = activeCookingParticlesObj.GetComponentInChildren<ParticleSystem>();

            if (activeCookingParticles != null)
            {
                var main = activeCookingParticles.main;
                main.loop = true;
                activeCookingParticles.Play();
            }

            Debug.Log("[CookingStation] Particles spawned");
        }

        private void EnsureCookingParticlesPlaying()
        {
            if (activeCookingParticlesObj == null)
            {
                StartCookingParticles();
                return;
            }

            if (activeCookingParticles != null && !activeCookingParticles.isPlaying)
            {
                activeCookingParticles.Play();
                Debug.Log("[CookingStation] Particles restarted");
            }
        }

        private void StopCookingParticles()
        {
            if (activeCookingParticlesObj == null) return;

            if (activeCookingParticles != null)
                activeCookingParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            Destroy(activeCookingParticlesObj);
            activeCookingParticlesObj = null;
            activeCookingParticles = null;
            Debug.Log("[CookingStation] Particles stopped");
        }

        private void StartCookingSound()
        {
            if (cookingSound == null) return;

            if (cookingAudioSource == null)
                cookingAudioSource = gameObject.AddComponent<AudioSource>();

            cookingAudioSource.clip = cookingSound;
            cookingAudioSource.loop = true;
            cookingAudioSource.playOnAwake = false;
            cookingAudioSource.volume = cookingSoundVolume;
            cookingAudioSource.spatialBlend = cookingSoundIs3D ? 1f : 0f;
            cookingAudioSource.minDistance = 1f;
            cookingAudioSource.maxDistance = 8f;

            if (!cookingAudioSource.isPlaying)
                cookingAudioSource.Play();
        }

        private void StopCookingSound()
        {
            if (cookingAudioSource != null && cookingAudioSource.isPlaying)
                cookingAudioSource.Stop();
        }

        private void UpdateProgressUI()
        {
            if (progressFillImage == null) return;

            float maxTime = currentState == MeatState.Cooked ? burnTime : cookTime;
            progressFillImage.fillAmount = Mathf.Clamp01(timer / maxTime);
            progressFillImage.color = currentState == MeatState.Cooked
                ? Color.yellow
                : Color.Lerp(Color.red, Color.green, timer / cookTime);
        }

        protected override bool CanAcceptItem(BaseItem item) => item is Ingredient i && i.IsMeat;
    }
}
