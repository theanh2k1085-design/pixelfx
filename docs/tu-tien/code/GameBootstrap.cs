using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// BOOTSTRAP TỰ ĐỘNG — kéo-thả tối thiểu cho người mới.
    ///
    /// Nếu bạn CHƯA muốn dựng scene thủ công, gắn script này lên 1 GameObject trống trong scene
    /// đầu tiên (Boot) với `autoCreateSystems = true`. Nó sẽ:
    ///   1. Tạo === GAME === (GameManager + SaveManager) nếu chưa có
    ///   2. Tạo === SYSTEMS === (InventorySystem, AlchemySystem, PlayerStatusEffects, LootDropper)
    ///   3. Tạo === FX === (FxSpawner, FloatingTextPool, ObjectPooler)
    ///   4. Tìm Player trong scene; gắn CharacterStats/CultivationManager/FlyingSwordController nếu thiếu
    ///
    /// DÙNG CHO PROTOTYPE / TEST NHANH. Bản phát hành nên dựng scene thủ công (Giai đoạn 1–8)
    /// để kiểm soát reference và thứ tự khởi tạo.
    ///
    /// Script này KHÔNG dùng FindObjectOfType trong Update — chỉ chạy 1 lần lúc Awake.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Cấu hình")]
        [SerializeField] private GameBalance balance;      // kéo GameBalance.asset vào (hoặc để trống → Resources)
        [SerializeField] private bool autoCreateSystems = true;

        [Header("Bật chế độ thử nhanh")]
        [Tooltip("Tự tạo Player nếu scene không có (1 hình vuông + stats bậc 1).")]
        [SerializeField] private bool createPlaceholderPlayer = false;

        private void Awake()
        {
            GameBalance.LoadOrDefault(balance);            // đảm bảo registry có trước mọi thứ

            if (!autoCreateSystems) return;

            EnsureGameManager();
            EnsureSystems();
            EnsureFx();
            EnsurePlayer();
        }

        private void EnsureGameManager()
        {
            if (GameManager.Instance != null) return;
            var existing = FindObjectOfType<GameManager>();
            if (existing != null) return;

            var go = new GameObject("=== GAME ===");
            // Thứ tự quan trọng: SaveManager phải có trước để GameManager.Awake tìm thấy,
            // tránh việc GameManager tự tạo thêm 1 SaveManager thứ hai.
            go.AddComponent<SaveManager>();
            go.AddComponent<GameManager>();
        }

        private void EnsureSystems()
        {
            var root = GameObject.Find("=== SYSTEMS ===");
            if (root == null) root = new GameObject("=== SYSTEMS ===");

            if (FindObjectOfType<InventorySystem>() == null) root.AddComponent<InventorySystem>();
            if (FindObjectOfType<AlchemySystem>() == null) root.AddComponent<AlchemySystem>();
            if (FindObjectOfType<LootDropper>() == null) root.AddComponent<LootDropper>();
            PlayerStatusEffects.EnsureExists();
        }

        private void EnsureFx()
        {
            var root = GameObject.Find("=== FX ===");
            if (root == null) root = new GameObject("=== FX ===");

            if (FindObjectOfType<FxSpawner>() == null) root.AddComponent<FxSpawner>();
            if (FindObjectOfType<FloatingTextPool>() == null) root.AddComponent<FloatingTextPool>();
            if (FindObjectOfType<ObjectPooler>() == null) root.AddComponent<ObjectPooler>();

            // Camera rung: gắn vào Main Camera nếu thiếu.
            var cam = Camera.main;
            if (cam != null && cam.GetComponent<CameraShaker>() == null)
                cam.gameObject.AddComponent<CameraShaker>();
        }

        private void EnsurePlayer()
        {
            CharacterStats stats = null;
            var all = FindObjectsOfType<CharacterStats>();
            for (int i = 0; i < all.Length; i++)
                if (all[i].IsPlayer) { stats = all[i]; break; }
            if (stats == null)
            {
                if (!createPlaceholderPlayer) return;

                // Nhân vật placeholder: 1 sprite vuông trắng, stats bậc 1, kiếm 1 thanh.
                var player = new GameObject("Player");
                player.tag = "Player";
                var sr = player.AddComponent<SpriteRenderer>();
                sr.sprite = CreateWhiteSquareSprite();
                sr.sortingOrder = 20;
                player.AddComponent<CircleCollider2D>().radius = 0.3f;

                var rb = player.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.freezeRotation = true;

                stats = player.AddComponent<CharacterStats>();
                player.AddComponent<CultivationManager>();
                player.AddComponent<FlyingSwordController>();
                player.AddComponent<PlayerController>();
                if (Camera.main != null)
                {
                    var follow = Camera.main.gameObject.AddComponent<SimpleCameraFollow>();
                    follow.target = player.transform;
                }
                Debug.Log("[GameBootstrap] Đã tạo Player placeholder — thay bằng prefab thật khi xong GĐ1.");
            }
            else
            {
                if (stats.GetComponent<CultivationManager>() == null) stats.gameObject.AddComponent<CultivationManager>();
                if (stats.GetComponent<FlyingSwordController>() == null) stats.gameObject.AddComponent<FlyingSwordController>();
            }
        }

        /// <summary>Tạo sprite 16×16 trắng (pivot giữa) — dùng cho prototype.</summary>
        private static Sprite CreateWhiteSquareSprite()
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var px = new Color32[16 * 16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(226, 214, 180, 255);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Point;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }
    }

    /// <summary>Camera follow đơn giản cho prototype (không dùng Cinemachine).</summary>
    public class SimpleCameraFollow : MonoBehaviour
    {
        [Tooltip("Mục tiêu cần bám theo (gán Player).")]
        public Transform target;
        [SerializeField] private float smoothTime = 0.12f;
        [SerializeField] private Vector3 offset = new Vector3(0f, 0.3f, -10f);

        private Vector3 _velocity;

        private void LateUpdate()
        {
            if (target == null) return;
            // Pixel snap để không nhòe pixel art khi camera di chuyển.
            Vector3 desired = target.position + offset;
            desired.x = Mathf.Round(desired.x * 16f) / 16f;
            desired.y = Mathf.Round(desired.y * 16f) / 16f;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
        }
    }
}
