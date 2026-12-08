using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Định nghĩa MỘT ĐẠI CẢNH GIỚI (10 asset: Phàm Nhân → Độ Kiếp).
    /// Bậc con (Sơ/Trung/Hậu/Đỉnh phong; Luyện Khí 1–9 tầng) nằm trong mảng `subStages`,
    /// nên chỉ cần 10 asset là đủ bảng 42 bậc.
    ///
    /// BẢNG CHỈ SỐ CHUẨN: mọi giá trị dưới đây chép từ `docs/du-lieu/bang-canh-gioi.csv`
    /// (sinh bằng công thức trong `docs/05-so-lieu.md`). KHÔNG sửa tay lẻ tẻ một asset,
    /// hãy sửa CSV/generator rồi import lại bằng menu Tu Tiên ▸ Import Realm Table.
    /// </summary>
    [CreateAssetMenu(fileName = "Realm_", menuName = "Tu Tiên/Realm", order = 0)]
    public class RealmSO : ScriptableObject
    {
        // ------------------------------------------------------------------
        //  NHẬN DIỆN
        // ------------------------------------------------------------------

        [Header("Nhận diện")]
        [Tooltip("Chỉ số đại cảnh giới, 0 = Phàm Nhân … 9 = Độ Kiếp. Phải khớp thứ tự trong CultivationManager.")]
        [Range(0, 9)] public int realmIndex;

        [Tooltip("Tên đại cảnh giới hiển thị: Phàm Nhân, Luyện Khí, Trúc Cơ …")]
        public string displayName = "Luyện Khí";

        [Tooltip("Mô tả ngắn hiển thị trong bảng Cảnh Giới (2–3 dòng).")]
        [TextArea(2, 4)] public string description;

        [Tooltip("Màu chủ đạo của cảnh giới: viền khung, tên cảnh giới, hiệu ứng đột phá.")]
        public Color uiColor = Color.white;

        [Tooltip("Icon huy hiệu cảnh giới 16×16/24×24 (tuỳ chọn).")]
        public Sprite badgeIcon;

        // ------------------------------------------------------------------
        //  CẤU TRÚC BẬC CON
        // ------------------------------------------------------------------

        [Serializable]
        public class SubStage
        {
            [Tooltip("Tên bậc: 'Tầng 1' … 'Tầng 9' hoặc 'Sơ kỳ','Trung kỳ','Hậu kỳ','Đỉnh phong'.")]
            public string name;

            [Tooltip("Tu vi cần để ĐỘT PHÁ khỏi bậc này (đi lên bậc kế). Bậc cuối realm lấy theo realm kế tiếp.")]
            public float requiredCultivation;

            [Header("Chỉ số gốc của bậc (chưa tính trang bị)")]
            public float maxHealth = 180f;
            public float maxSpirit = 60f;
            public float attack = 18f;
            public float defense = 6f;
            public float moveSpeed = 3.2f;
            public float critChance = 0.05f;
            public float critDamage = 1.5f;
            public float divineSense = 8f;

            [Header("Cửa ải đột phá")]
            [Tooltip("Có phải ải lớn (đột phá đại cảnh giới) cần độ Lôi Kiếp không?")]
            public bool isMajorGate;

            [Tooltip("Loại lôi kiếp khi vượt ải này.")]
            public TribulationType tribulation = TribulationType.KhongCo;

            [Tooltip("Tỉ lệ vượt ải CƠ SỞ trước khi cộng Đạo Tâm / đan dược / pháp bảo hộ thân.")]
            [Range(0f, 1f)] public float baseSuccessRate = 1f;

            [Tooltip("Ải này có thêm Tâm Ma Kiếp (từ Nguyên Anh trở lên) không?")]
            public bool requiresMentalDemon;

            [Header("Thời gian nền để đột phá (chỉ dùng cho cân bằng, không bắt buộc)")]
            [Tooltip("Số phút NGƯỜI CHƠI TÍCH CỰC cần để hấp thụ đủ tu vi ở tốc độ nền (baseline).")]
            public float baselineMinutes;
        }

        [Header("Các bậc trong đại cảnh giới (Luyện Khí = 9, còn lại = 4)")]
        public List<SubStage> subStages = new List<SubStage>();

        // ------------------------------------------------------------------
        //  THUỘC TÍNH PHÁI SINH
        // ------------------------------------------------------------------

        [Header("Đặc trưng đại cảnh giới")]
        [Tooltip("Số phi kiếm khi ở đại cảnh giới này (Luyện Khí 1, Trúc Cơ 3, Kim Đan 6, Nguyên Anh 9…).")]
        [Range(0, 12)] public int flyingSwordCount = 1;

        [Tooltip("Nhân tu luyện tổng khi bước vào cảnh giới (dùng cho mô phỏng số liệu).")]
        public float realmCultivationMultiplier = 1f;

        [Tooltip("Tuổi thọ tối đa (năm) — dùng cho hệ thống Thọ Nguyên mở rộng.")]
        public int lifespanYears = 100;

        [Tooltip("Nhân sát thương Thần Thông bậc 1 của cảnh giới này (so với hệ số công).")]
        public float powerCurve = 1f;

        // ------------------------------------------------------------------
        //  API ĐỌC DÙNG CHUNG
        // ------------------------------------------------------------------

        public int SubStageCount => subStages != null ? subStages.Count : 0;

        /// <summary>Lấy bậc con, tự kẹp để không bao giờ IndexOutOfRange khi save cũ.</summary>
        public SubStage GetSubStage(int index)
        {
            if (subStages == null || subStages.Count == 0) return new SubStage();
            return subStages[Mathf.Clamp(index, 0, subStages.Count - 1)];
        }

        /// <summary>
        /// Kiểm tra dữ liệu ngay trong Editor (gọi từ RealmValidator hoặc OnValidate).
        /// Trả về danh sách lỗi để hiện Console – sai số liệu ở đây sẽ làm lệch toàn bộ game.
        /// </summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (subStages == null || subStages.Count == 0)
            {
                errors.Add($"[{name}] Chưa có bậc con nào.");
                return errors;
            }

            int expected = realmIndex == 1 ? 9 : 4; // Luyện Khí 9 tầng, Phàm Nhân 1, còn lại 4
            if (realmIndex == 0) expected = 1;
            if (subStages.Count != expected)
                errors.Add($"[{name}] Cần {expected} bậc con nhưng đang có {subStages.Count}.");

            for (int i = 0; i < subStages.Count; i++)
            {
                var s = subStages[i];
                if (string.IsNullOrWhiteSpace(s.name)) errors.Add($"[{name}] Bậc {i} chưa có tên.");
                if (s.requiredCultivation <= 0f) errors.Add($"[{name}] Bậc {i} requiredCultivation phải > 0.");
                if (s.maxHealth <= 0f || s.attack <= 0f) errors.Add($"[{name}] Bậc {i} HP/Công phải > 0.");
                if (i > 0 && s.requiredCultivation < subStages[i - 1].requiredCultivation)
                    errors.Add($"[{name}] Bậc {i} yêu cầu tu vi NHỎ HƠN bậc trước – người chơi sẽ kẹt.");
                if (s.isMajorGate && s.tribulation == TribulationType.KhongCo && realmIndex > 1)
                    errors.Add($"[{name}] Bậc {i} là ải lớn nhưng chưa gán loại lôi kiếp.");
            }
            return errors;
        }

#if UNITY_EDITOR
        // Tự kiểm tra khi sửa trong Inspector để phát hiện lỗi sớm.
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(displayName)) displayName = name.Replace("Realm_", "");
        }
#endif
    }
}
