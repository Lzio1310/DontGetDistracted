// ============================================================
// GameManager.cs
// Singleton quản lý game: điểm số, order, UI tổng
// ============================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CookingSystem.Core
{
    /// <summary>
    /// GameManager Singleton - điểm tập trung của toàn bộ game logic.
    /// Quản lý: Score, Order System, Game State, UI
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // ─── Singleton ───────────────────────────────────────
        private static GameManager _instance;
        public static GameManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindFirstObjectByType<GameManager>();
                return _instance;
            }
        }

        // ─── Serialized Fields ───────────────────────────────
        [Header("Game Settings")]
        [SerializeField] private float gameDuration = 180f;     // 3 phút
        [SerializeField] private List<RecipeData> availableRecipes;

        [Header("Order Settings")]
        [SerializeField] private float orderInterval = 15f;     // Tần suất nhận order
        [SerializeField] private int maxActiveOrders = 3;

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Transform orderContainer;      // UI chứa các order card
        [SerializeField] private GameObject orderCardPrefab;    // Prefab order card
        [SerializeField] private GameObject completionPanel;    // Panel kết thúc game
        [SerializeField] private TextMeshProUGUI finalScoreText;
        [SerializeField] private GameObject burgerCompletePopup; // Popup khi xong burger

        // ─── State ──────────────────────────────────────────
        private int score = 0;
        private float remainingTime;
        private bool isGameActive = false;
        private List<Order> activeOrders = new List<Order>();

        // ─── Inner Classes ───────────────────────────────────
        [System.Serializable]
        public class Order
        {
            public RecipeData recipe;
            public float timeLimit;
            public float remainingTime;
            public GameObject uiCard;
            public bool isCompleted;
        }

        // ─── Unity Lifecycle ─────────────────────────────────
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void Start()
        {
            StartGame();
        }

        private void Update()
        {
            if (!isGameActive) return;

            UpdateTimer();
            UpdateOrders();
        }

        // ─── Game Flow ───────────────────────────────────────
        public void StartGame()
        {
            score = 0;
            remainingTime = gameDuration;
            isGameActive = true;

            UpdateScoreUI();

            // Bắt đầu spawn orders
            StartCoroutine(OrderSpawnRoutine());

            Debug.Log("[GameManager] Game bắt đầu!");
        }

        private void UpdateTimer()
        {
            remainingTime -= Time.deltaTime;

            if (remainingTime <= 0)
            {
                remainingTime = 0;
                EndGame();
            }

            // Cập nhật UI timer
            if (timerText != null)
            {
                int minutes = Mathf.FloorToInt(remainingTime / 60);
                int seconds = Mathf.FloorToInt(remainingTime % 60);
                timerText.text = $"{minutes:00}:{seconds:00}";

                // Đổi màu khi còn ít thời gian
                timerText.color = remainingTime < 30f ? Color.red : Color.white;
            }
        }

        private void EndGame()
        {
            isGameActive = false;
            StopAllCoroutines();

            // Hiện panel kết thúc
            if (completionPanel != null) completionPanel.SetActive(true);
            if (finalScoreText != null) finalScoreText.text = $"Điểm cuối: {score}";

            Debug.Log($"[GameManager] Game kết thúc! Điểm: {score}");
        }

        // ─── Order System ─────────────────────────────────────
        private IEnumerator OrderSpawnRoutine()
        {
            // Spawn order đầu tiên ngay lập tức
            SpawnOrder();

            while (isGameActive)
            {
                yield return new WaitForSeconds(orderInterval);
                if (activeOrders.Count < maxActiveOrders)
                    SpawnOrder();
            }
        }

        private void SpawnOrder()
        {
            if (availableRecipes == null || availableRecipes.Count == 0)
            {
                Debug.LogWarning("[GameManager] Không có recipe nào!");
                return;
            }

            // Chọn ngẫu nhiên một recipe
            var recipe = availableRecipes[Random.Range(0, availableRecipes.Count)];
            var order = new Order
            {
                recipe = recipe,
                timeLimit = recipe.timeLimit,
                remainingTime = recipe.timeLimit,
                isCompleted = false
            };

            // Tạo UI card cho order
            if (orderCardPrefab != null && orderContainer != null)
            {
                order.uiCard = Instantiate(orderCardPrefab, orderContainer);
                UpdateOrderCard(order);
            }

            activeOrders.Add(order);
            Debug.Log($"[GameManager] Order mới: {recipe.recipeName}");
        }

        private void UpdateOrders()
        {
            for (int i = activeOrders.Count - 1; i >= 0; i--)
            {
                var order = activeOrders[i];
                if (order.isCompleted) continue;

                order.remainingTime -= Time.deltaTime;
                UpdateOrderCard(order);

                if (order.remainingTime <= 0)
                {
                    // Order hết giờ - phạt điểm
                    AddScore(-50);
                    RemoveOrder(order);
                    Debug.Log("[GameManager] ⏰ Order hết giờ! -50 điểm");
                }
            }
        }

        private void UpdateOrderCard(Order order)
        {
            if (order.uiCard == null) return;

            // Cập nhật timer trên card
            var timerLabel = order.uiCard.GetComponentInChildren<TextMeshProUGUI>();
            if (timerLabel != null)
            {
                timerLabel.text = $"{order.recipe.recipeName} - {Mathf.CeilToInt(order.remainingTime)}s"; 
                timerLabel.color = order.remainingTime < 10f ? Color.red : Color.white;
            }
        }

        private void RemoveOrder(Order order)
        {
            if (order.uiCard != null)
                Destroy(order.uiCard);
            activeOrders.Remove(order);
        }

        // ─── Score & Completion ───────────────────────────────
        /// <summary>
        /// Gọi khi Assembly Station hoàn thành burger
        /// </summary>
        public void OnOrderCompleted(RecipeData recipe, Plate plate)
        {
            // Tìm order match với recipe này
            Order matchedOrder = null;
            foreach (var order in activeOrders)
            {
                if (order.recipe == recipe && !order.isCompleted)
                {
                    matchedOrder = order;
                    break;
                }
            }

            // Tính điểm thưởng (có time bonus)
            int earnedScore = recipe.scoreValue;
            if (matchedOrder != null)
            {
                float timeBonus = matchedOrder.remainingTime / matchedOrder.timeLimit;
                earnedScore += Mathf.RoundToInt(50 * timeBonus);
                matchedOrder.isCompleted = true;
            }

            AddScore(earnedScore);
            ShowBurgerCompletePopup(earnedScore);

            Debug.Log($"[GameManager] ✅ Burger hoàn thành! +{earnedScore} điểm");
        }

        /// <summary>
        /// Gọi khi player giao món tại Delivery Station
        /// </summary>
        public void OnBurgerDelivered(Plate plate)
        {
            // Tìm và xóa order đã hoàn thành
            foreach (var order in activeOrders)
            {
                if (order.isCompleted)
                {
                    RemoveOrder(order);
                    break;
                }
            }
        }

        private void AddScore(int amount)
        {
            score = Mathf.Max(0, score + amount);
            UpdateScoreUI();
        }

        private void UpdateScoreUI()
        {
            if (scoreText != null)
                scoreText.text = $"Điểm: {score}";
        }

        private void ShowBurgerCompletePopup(int scoreEarned)
        {
            if (burgerCompletePopup == null) return;

            burgerCompletePopup.SetActive(true);

            var text = burgerCompletePopup.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
                text.text = $"🍔 Burger Hoàn Thành!\n+{scoreEarned} điểm";

            // Tự ẩn sau 2 giây
            StartCoroutine(HidePopupAfterDelay(2f));
        }

        private IEnumerator HidePopupAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (burgerCompletePopup != null)
                burgerCompletePopup.SetActive(false);
        }

        // ─── Public Utilities ─────────────────────────────────
        public int Score => score;
        public bool IsGameActive => isGameActive;
        public float RemainingTime => remainingTime;
    }
}
