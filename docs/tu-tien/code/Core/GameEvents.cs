using UnityEngine;

namespace TuTien
{
    // =====================================================================
    //  GAME EVENTS – các struct dữ liệu đi qua EventBus.
    //  Struct (không phải class) để truyền sự kiện KHÔNG tạo rác GC mỗi frame.
    //  Mọi trường đều là kiểu giá trị; string chỉ dùng khi thực sự cần.
    // =====================================================================

    /// <summary>Giai đoạn của một lần độ kiếp (dùng cho HUD + hiệu ứng).</summary>
    public enum TribulationPhase
    {
        Preparing = 0,      // Tụ linh: nén tu vi, khoá di chuyển
        CloudGathering = 1, // Kiếp vân kéo đến, trời tối dần
        MentalDemon = 2,    // Tâm ma (từ Nguyên Anh trở lên)
        Strike = 3,         // Đang giáng sét
        Rest = 4,           // Nghỉ giữa hai đạo sét
        Result = 5          // Kết thúc: thành công / thất bại
    }

    /// <summary>Bản chụp toàn bộ chỉ số để UI đọc một lần, không gọi GetStat() 10 lần.</summary>
    public struct StatSnapshot
    {
        public float Health;
        public float MaxHealth;
        public float Spirit;
        public float MaxSpirit;
        public float Attack;
        public float Defense;
        public float MoveSpeed;
        public float CritChance;
        public float CritDamage;
        public float DivineSense;
        public float DamageReduction;
        public float Lifesteal;

        public float Health01 => MaxHealth > 0f ? Mathf.Clamp01(Health / MaxHealth) : 0f;
        public float Spirit01 => MaxSpirit > 0f ? Mathf.Clamp01(Spirit / MaxSpirit) : 0f;
    }

    /// <summary>Bản chụp trạng thái tu luyện cho thanh Tu Vi + bảng cảnh giới.</summary>
    public struct CultivationSnapshot
    {
        public int GlobalStage;        // 1..42
        public string RealmName;       // "Trúc Cơ"
        public string StageName;       // "Sơ kỳ"
        public float Current;          // tu vi hiện có
        public float Required;         // tu vi cần để đột phá
        public float RatePerSecond;    // tốc độ hấp thụ hiện tại
        public bool IsMeditating;
        public bool IsTribulation;

        public float Progress01 => Required > 0f ? Mathf.Clamp01(Current / Required) : 0f;
        public string DisplayName => string.IsNullOrEmpty(StageName) ? RealmName : RealmName + " · " + StageName;
    }

    /// <summary>Thông tin một đòn sát thương (truyền bằng `in` để không copy).</summary>
    public struct DamageInfo
    {
        public UnityEngine.Object Source; // ai gây ra (có thể null)
        public SpiritElement Element;     // hệ của đòn
        public float Amount;              // sát thương gốc
        public bool IsCritical;           // bạo kích
        public Vector2 HitPoint;          // điểm va chạm (để bắn số bay lên)
        public string SourceTag;          // "sword", "enemy", "tribulation"…

        public DamageInfo(UnityEngine.Object source, SpiritElement element, float amount, Vector2 hitPoint, string tag, bool crit = false)
        {
            Source = source; Element = element; Amount = amount; HitPoint = hitPoint;
            SourceTag = tag; IsCritical = crit;
        }
    }

    /// <summary>Kết quả một lần vượt ải (đột phá nhỏ hoặc đại cảnh giới).</summary>
    public struct BreakthroughResult
    {
        public bool Success;
        public bool MajorGate;   // có phải ải lớn (cần độ kiếp) không
        public int NewStage;
        public string Message;
    }

    /// <summary>Thông tin lôi kiếp đang diễn ra.</summary>
    public struct TribulationInfo
    {
        public int Bolts;                 // tổng số đạo sét (3/6/9)
        public int CurrentBolt;           // đạo đang giáng (1-based)
        public float TotalHealthFraction; // tổng % máu mà toàn bộ kiếp sẽ lấy đi (trước giảm trừ)
        public bool NeedsMentalDemon;
    }

    /// <summary>Tổng kết tu luyện offline hiển thị lúc mở game.</summary>
    public struct OfflineReport
    {
        public long OfflineSeconds;      // thời gian vắng mặt thực tế
        public long CountedSeconds;      // thời gian được tính (đã cắt trần)
        public float CultivationGained;  // tu vi nhận được
        public bool Capped;              // đã chạm trần 12 giờ chưa
        public string Title;
    }

    /// <summary>Kết quả một mẻ luyện đan.</summary>
    public struct AlchemyResult
    {
        public bool Success;
        public string OutputItemId;
        public int Count;
        public float QualityScore;   // 0..1, quyết định phẩm chất
        public string QualityLabel;  // "Cực phẩm", "Thượng phẩm", "Phế đan"
        public int Quality;          // 0..6 — phẩm chất của ô đan thành phẩm
        public int ExpGained;
        public string Message;
    }

    /// <summary>Payload khi quái chết (để spawn loot, cộng tu vi, bắn chữ).</summary>
    public struct EnemyKilledInfo
    {
        public string EnemyId;
        public Vector2 Position;
        public int EnemyLevel;
        public long CultivationReward;
    }
}
