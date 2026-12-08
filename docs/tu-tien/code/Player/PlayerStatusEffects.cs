using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// GOM TOÀN BỘ TRẠNG THÁI TỨC THỜI của người chơi mà không thuộc về CharacterStats:
    ///   - Đạo Tâm (0..1) — tăng tỉ lệ đột phá
    ///   - Đạo Thương (debuff sau độ kiếp thất bại)
    ///   - Tụ Linh Trận (giảm thời gian thiền + nhân tu luyện)
    ///   - Pháp bảo hộ thân (cho lôi kiếp)
    ///   - Đan Phá Cảnh tồn kho (dùng trong ải lớn)
    ///   - "Hồi phục nhanh" – tắt khi vào thiền (tránh cộng dồn vô hạn)
    ///
    /// Singleton nhẹ, không cần kéo-thả: tự FindObjectOfType hoặc AddComponent nếu thiếu.
    /// </summary>
    public class PlayerStatusEffects : MonoBehaviour
    {
        public static PlayerStatusEffects Instance { get; private set; }

        [Header("Đạo Tâm & Đạo Thương")]
        [Range(0f, 1f)][SerializeField] private float daoTam01 = 0.2f;
        [SerializeField] private float daoThuongRemaining;
        [SerializeField] private float daoThuongPenalty;

        [Header("Trận pháp & Pháp bảo")]
        [SerializeField] private bool hasLightningFormation;
        [SerializeField] private int guardianTreasureCount;
        [SerializeField] private float formationCultivationBonus = 0.2f;

        [Header("Đan Phá Cảnh (tiêu hao khi độ kiếp)")]
        [SerializeField] private int breakthroughPills;

        [Header("Trạng thái khác")]
        [SerializeField] private bool meditationFastRegenActive;

        public float DaoTam01 => daoTam01;
        public bool HasLightningFormation => hasLightningFormation;
        public int GuardianTreasureCount => guardianTreasureCount;
        public int BreakthroughPills => breakthroughPills;
        public bool IsDaoThuong => daoThuongRemaining > 0f;

        /// <summary>Hệ số tu luyện từ trạng thái: trận pháp +20%, Đạo Thương −30%.</summary>
        public float CultivationMultiplier
        {
            get
            {
                float m = 1f;
                if (hasLightningFormation) m += formationCultivationBonus;
                if (IsDaoThuong) m *= 1f - Mathf.Clamp01(daoThuongPenalty);
                return m;
            }
        }

        public event Action<float> DaoTamChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        /// <summary>
        /// Reset singleton khi Enter Play Mode (domain reload tắt). Nếu không, Instance "chết"
        /// của lần chạy trước vẫn còn và mọi lệnh EnsureExists() trả về object đã bị huỷ.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSingleton() => Instance = null;

        private void Update()
        {
            if (daoThuongRemaining > 0f)
            {
                daoThuongRemaining -= Time.deltaTime;
                if (daoThuongRemaining <= 0f)
                {
                    daoThuongRemaining = 0f;
                    EventBus.RaisePlayerDebuffChanged("DaoThuong", 0f);
                    EventBus.RaiseToast("Đạo Thương đã lành, khí tức ổn định trở lại.");
                }
            }
        }

        // ------------------------------------------------------------------
        //  API
        // ------------------------------------------------------------------

        public void ApplyDaoThuong(float seconds, float penalty01)
        {
            daoThuongRemaining = Mathf.Max(daoThuongRemaining, seconds);
            daoThuongPenalty = Mathf.Clamp01(penalty01);
        }

        public void CureDaoThuong()
        {
            daoThuongRemaining = 0f;
            EventBus.RaisePlayerDebuffChanged("DaoThuong", 0f);
        }

        /// <summary>Tăng Đạo Tâm khi người chơi thiền lâu / hoàn thành sự kiện. Clamp 0..1.</summary>
        public void AddDaoTam(float amount)
        {
            daoTam01 = Mathf.Clamp01(daoTam01 + amount);
            DaoTamChanged?.Invoke(daoTam01);
        }

        public void SetLightningFormation(bool active) => hasLightningFormation = active;
        public void SetGuardianTreasures(int count) => guardianTreasureCount = Mathf.Max(0, count);
        public void AddBreakthroughPills(int count) => breakthroughPills = Mathf.Max(0, breakthroughPills + count);

        /// <summary>Tiêu số đan Phá Cảnh đang có, trả về số viên được dùng cho lần độ kiếp này.</summary>
        public int ConsumeBreakthroughPills()
        {
            int used = breakthroughPills;
            breakthroughPills = 0;
            return used;
        }

        public void StopRegen() => meditationFastRegenActive = false;

        /// <summary>Buộc dựng instance nếu scene chưa có (gọi từ GameManager.Awake).</summary>
        public static PlayerStatusEffects EnsureExists()
        {
            if (Instance != null) return Instance;
            var existing = FindObjectOfType<PlayerStatusEffects>();
            if (existing != null) return existing;
            var go = new GameObject("PlayerStatusEffects");
            return go.AddComponent<PlayerStatusEffects>();
        }

        /// <summary>Chụp trạng thái để save.</summary>
        public StatusEffectsState Capture() => new StatusEffectsState
        {
            DaoTam01 = daoTam01,
            DaoThuongRemaining = daoThuongRemaining,
            DaoThuongPenalty = daoThuongPenalty,
            HasLightningFormation = hasLightningFormation,
            GuardianTreasureCount = guardianTreasureCount,
            BreakthroughPills = breakthroughPills,
        };

        public void Restore(StatusEffectsState s)
        {
            if (s == null) return;
            daoTam01 = Mathf.Clamp01(s.DaoTam01);
            daoThuongRemaining = Mathf.Max(0f, s.DaoThuongRemaining);
            daoThuongPenalty = s.DaoThuongPenalty;
            hasLightningFormation = s.HasLightningFormation;
            guardianTreasureCount = s.GuardianTreasureCount;
            breakthroughPills = s.BreakthroughPills;
        }
    }

    [Serializable]
    public class StatusEffectsState
    {
        public float DaoTam01 = 0.2f;
        public float DaoThuongRemaining;
        public float DaoThuongPenalty;
        public bool HasLightningFormation;
        public int GuardianTreasureCount;
        public int BreakthroughPills;
    }
}
