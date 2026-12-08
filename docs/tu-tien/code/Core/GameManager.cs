using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// ĐIỂM VÀO DUY NHẤT của runtime. Đặt trên một GameObject "=== GAME ===" ở scene chính.
    ///
    /// Trách nhiệm:
    ///   1. Nạp GameBalance + giữ tham chiếu tới các hệ thống chính (service locator nhẹ).
    ///   2. Chính sách khung hình: 60 FPS khi chiến đấu, 30 FPS khi treo máy tĩnh tọa (tiết kiệm pin).
    ///   3. Tự lưu khi pause (bấm Home) và mỗi 60 giây.
    ///   4. Giữ màn hình không tắt khi đang chơi, tắt khi pause.
    ///
    /// KHÔNG nhồi logic gameplay vào đây — chỉ điều phối vòng đời.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameManager : MonoBehaviour
    {
        /// <summary>Reset singleton khi Enter Play Mode (domain reload tắt).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSingleton() => Instance = null;

        public static GameManager Instance { get; private set; }

        [Header("Dữ liệu")]
        [Tooltip("Bỏ trống để tự Resources.Load('Data/GameBalance').")]
        [SerializeField] private GameBalance balance;

        [Header("Tham chiếu hệ thống (kéo trong scene)")]
        [SerializeField] private CharacterStats playerStats;
        [SerializeField] private CultivationManager cultivation;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private QuestManager questManager;
        [SerializeField] private PlayerController playerController;

        [Header("Cấu hình")]
        [SerializeField] private bool autoSaveEnabled = true;
        [SerializeField] private float autoSaveInterval = 60f;
        [SerializeField] private bool keepScreenOn = true;

        private float _autoSaveTimer;
        private float _lastInputTime;
        private int _currentTargetFrameRate;
        private bool _idleMode;

        // Truy cập nhanh, không cần GetComponent.
        public GameBalance Balance => balance;
        public CharacterStats PlayerStats => playerStats;
        public CultivationManager Cultivation => cultivation;
        public InventorySystem Inventory => inventory;
        public SaveManager Save => saveManager;
        /// <summary>Hệ nhiệm vụ (null nếu scene không gắn QuestManager).</summary>
        public QuestManager Quests => questManager;
        private AlchemySystem _alchemyCache;
        /// <summary>AlchemySystem là "scene system" — tìm lười 1 lần, rồi cache.</summary>
        public AlchemySystem Alchemy => _alchemyCache != null ? _alchemyCache : (_alchemyCache = FindObjectOfType<AlchemySystem>());
        public PlayerController PlayerController => playerController;
        public bool IsIdleMode => _idleMode;

        // ------------------------------------------------------------------

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            balance = GameBalance.LoadOrDefault(balance);
            if (balance != null) balance.EnsureCaches();

            // Tự tìm hệ thống nếu quên kéo trong Inspector (tiện cho người mới).
            if (playerStats == null) playerStats = FindPlayerStats();
            if (cultivation == null) cultivation = FindObjectOfType<CultivationManager>();
            if (inventory == null) inventory = FindObjectOfType<InventorySystem>();
            if (saveManager == null) saveManager = FindObjectOfType<SaveManager>();
            if (questManager == null) questManager = FindObjectOfType<QuestManager>();
            if (playerController == null) playerController = FindObjectOfType<PlayerController>();

            if (saveManager == null)
            {
                var go = new GameObject("SaveManager");
                saveManager = go.AddComponent<SaveManager>();
            }

            ApplyFrameRatePolicy(balance != null ? balance.combatFrameRate : 60);
            if (keepScreenOn) Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0; // Android: tắt vSync, dùng targetFrameRate.
        }

        private void Start()
        {
            // Thứ tự khởi động quan trọng:
            //   SaveManager.Load()  → dữ liệu người chơi
            //   Cultivation.Init()  → gán cảnh giới, linh căn, công pháp
            //   Báo cáo offline     → UI mở bảng "bế quan"
            if (saveManager != null) saveManager.LoadGame();
            if (cultivation != null) cultivation.InitializeFromSave();
            if (inventory != null) inventory.InitializeFromSave();

            // Nhiệm vụ khởi tạo SAU cùng: cần cảnh giới + túi đồ đã nạp để đánh giá mục tiêu
            // dạng "đạt bậc X" / "sở hữu N vật phẩm" ngay khi nhận nhiệm vụ tân thủ.
            if (questManager != null) questManager.InitializeFromSave();
            _lastInputTime = Time.unscaledTime;
        }

        private void Update()
        {
            // ----- Đếm thời gian rảnh để hạ FPS -----
            bool hasInput = Input.touchCount > 0 || Input.anyKey ||
                            (playerController != null && playerController.HasMoveInput) ||
                            (cultivation != null && cultivation.IsTribulationActive);

            if (hasInput)
            {
                _lastInputTime = Time.unscaledTime;
                if (_idleMode) SetIdleMode(false);
            }
            else if (!_idleMode && Time.unscaledTime - _lastInputTime > (balance != null ? balance.idleAfterSeconds : 20f))
            {
                SetIdleMode(true);
            }

            // ----- AutoSave -----
            if (!autoSaveEnabled || saveManager == null) return;
            _autoSaveTimer += Time.unscaledDeltaTime;
            if (_autoSaveTimer >= autoSaveInterval)
            {
                _autoSaveTimer = 0f;
                saveManager.SaveGame(SaveReason.Auto);
            }
        }

        /// <summary>Tìm CharacterStats có IsPlayer = true (không nhặt nhầm quái).</summary>
        private static CharacterStats FindPlayerStats()
        {
            var all = FindObjectsOfType<CharacterStats>();
            for (int i = 0; i < all.Length; i++)
                if (all[i].IsPlayer) return all[i];
            return all.Length > 0 ? all[0] : null;
        }

        // ------------------------------------------------------------------
        //  FRAME RATE & PIN
        // ------------------------------------------------------------------

        /// <summary>
        /// Chuyển chế độ treo máy. Khi bật: 30 FPS + tắt hiệu ứng nặng + (tuỳ chọn) giảm độ phân giải render.
        /// CultivationManager gọi hàm này khi người chơi bấm "Tĩnh tọa treo máy".
        /// </summary>
        public void SetIdleMode(bool idle)
        {
            if (_idleMode == idle) return;
            _idleMode = idle;
            if (idle)
            {
                ApplyFrameRatePolicy(balance != null ? balance.idleFrameRate : 30);
                EventBus.RaiseToast("Đã bật chế độ treo máy tiết kiệm pin (30 FPS)");
            }
            else
            {
                ApplyFrameRatePolicy(balance != null ? balance.combatFrameRate : 60);
            }
            if (cultivation != null) cultivation.OnIdleModeChanged(idle);
        }

        private void ApplyFrameRatePolicy(int fps)
        {
            if (_currentTargetFrameRate == fps) return;
            _currentTargetFrameRate = fps;
            Application.targetFrameRate = fps;
        }

        // ------------------------------------------------------------------
        //  VÒNG ĐỜI ANDROID
        // ------------------------------------------------------------------

        private void OnApplicationPause(bool paused)
        {
            // Android bấm Home / chuyển app: LƯU NGAY để không mất tiến trình.
            if (paused)
            {
                if (saveManager != null) saveManager.SaveGame(SaveReason.AppPause);
                if (cultivation != null) cultivation.MarkOfflineStart();
                if (keepScreenOn) Screen.sleepTimeout = SleepTimeout.SystemSetting;
                Time.timeScale = 0f; // tiết kiệm pin: dừng mọi Update
            }
            else
            {
                Time.timeScale = 1f;
                if (keepScreenOn) Screen.sleepTimeout = SleepTimeout.NeverSleep;
                // Tính tu vi offline ngay khi quay lại, không cần kill app.
                if (cultivation != null) cultivation.ApplyOfflineProgressOnResume();
            }
        }

        private void OnApplicationQuit()
        {
            if (saveManager != null) saveManager.SaveGame(SaveReason.AppQuit);
        }

        /// <summary>Ghi nhận "mốc offline" theo giờ thiết bị. Gọi khi người chơi bấm treo máy.</summary>
        public void MarkIdleTimestamp() => _lastInputTime = Time.unscaledTime;
    }
}
