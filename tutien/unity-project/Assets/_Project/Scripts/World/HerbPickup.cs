using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// LINH THẢO NGOÀI MAP — hái bằng nút "Tương Tác" (PlayerController.Interact tìm collider
    /// trên layer Interactable rồi gọi `IInteractable.Interact`).
    ///
    /// TỐI ƯU: không Update, không Animator — chỉ 1 SpriteRenderer + 1 Collider2D.
    /// Hái xong thì tắt object + hẹn giờ hồi lại (respawn) để map không bị "hết thuốc".
    ///
    /// GẮN: Prefab Herb_Base (SpriteRenderer 16×16 + CircleCollider2D IsTrigger, layer Interactable).
    /// Mỗi loại thảo = 1 prefab con đổi itemId/sprite/tint.
    /// </summary>
    public class HerbPickup : MonoBehaviour, IInteractable
    {
        [Header("Dữ liệu")]
        [SerializeField] private string itemId = "herb_linh_thao";
        [SerializeField] private int minCount = 1;
        [SerializeField] private int maxCount = 2;

        [Header("Hồi lại")]
        [Tooltip("Giây để cây mọc lại (0 = không hồi).")]
        [SerializeField] private float respawnSeconds = 90f;

        [Header("Hiệu ứng")]
        [Tooltip("Bật hiệu ứng hạt sáng khi hái (dùng FxHeal pixelfx có sẵn). Tắt nếu muốn nhẹ máy.")]
        [SerializeField] private bool playPickupFx = true;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Collider2D _collider;
        private float _respawnAt = -1f;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        /// <summary>Tên hiển thị trên nút Tương Tác (PlayerController đọc nếu component được hỏi).</summary>
        public string DisplayName
        {
            get
            {
                var def = GameBalance.Instance != null ? GameBalance.Instance.GetItem(itemId) : null;
                return def != null ? def.displayName : itemId;
            }
        }

        // ------------------------------------------------------------------

        public void Interact(GameObject interactor)
        {
            if (_respawnAt >= 0f) return;

            var inv = GameManager.Instance != null ? GameManager.Instance.Inventory : FindObjectOfType<InventorySystem>();
            if (inv == null) return;

            int count = Random.Range(Mathf.Max(1, minCount), Mathf.Max(minCount, maxCount) + 1);
            int added = inv.AddItem(itemId, count);
            if (added <= 0)
            {
                EventBus.RaiseToast("Túi đồ đã đầy — không hái được.");
                return;
            }

            if (FloatingTextPool.Instance != null) FloatingTextPool.Instance.Spawn(transform.position, added, false, new Color(0.55f, 0.95f, 0.55f));
            if (playPickupFx && FxSpawner.Instance != null)
                FxSpawner.Instance.SpawnOneShotAt("FxHeal", transform.position, 0.6f);

            // Ẩn cây (không Destroy — respawn bằng cách bật lại).
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            if (_collider != null) _collider.enabled = false;

            if (respawnSeconds > 0f)
            {
                _respawnAt = Time.time + respawnSeconds;
                // Coroutine trên object vẫn chạy vì ta không tắt GameObject.
                Invoke(nameof(Respawn), respawnSeconds);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void Respawn()
        {
            _respawnAt = -1f;
            if (spriteRenderer != null) spriteRenderer.enabled = true;
            if (_collider != null) _collider.enabled = true;
        }
    }
}
