using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>LOẠI MỤC TIÊU NHIỆM VỤ — mỗi giá trị map 1-1 với một event của EventBus.</summary>
    public enum QuestObjectiveType
    {
        KillEnemy = 0,          // EventBus.EnemyKilled
        CollectItem = 1,        // EventBus.ItemAdded
        ReachStage = 2,         // EventBus.StageChanged
        BrewPill = 3,           // EventBus.AlchemyCompleted
        MeditateSeconds = 4,    // cộng dồn trong Update khi đang tĩnh tọa
        Breakthrough = 5,       // EventBus.BreakthroughResolved (thành công)
        UseItem = 6,            // EventBus.ItemRemoved có chủ đích
    }

    /// <summary>
    /// MỘT MỤC TIÊU trong nhiệm vụ.
    /// `targetId` giới hạn phạm vi: chỉ đếm quái "yeu_thu_lang" hoặc vật phẩm "herb_linh_thao".
    /// Để trống = đếm mọi đối tượng thuộc loại đó.
    /// </summary>
    [Serializable]
    public class QuestObjective
    {
        public QuestObjectiveType type = QuestObjectiveType.KillEnemy;

        [Tooltip("Để trống = đếm mọi thứ thuộc loại này. Ví dụ: 'yeu_thu_lang' hoặc 'herb_linh_thao'.")]
        public string targetId = string.Empty;

        [Min(1)] public int requiredCount = 1;

        [Tooltip("Chỉ dùng cho ReachStage: bậc cảnh giới cần đạt (1..42).")]
        public int requiredGlobalStage = 1;
    }

    /// <summary>PHẦN THƯỞNG nhiệm vụ. Tách riêng để tái dùng cho sự kiện / điểm danh sau này.</summary>
    [Serializable]
    public class QuestReward
    {
        [Min(0)] public int spiritStones;

        [Tooltip("Tu vi cộng thẳng — 'ngộ đạo' một lần, KHÔNG nhân hệ số linh căn.")]
        [Min(0)] public long cultivationExp;

        [Tooltip("Vật phẩm thưởng. itemId phải tồn tại trong GameBalance.items.")]
        public string[] itemIds = new string[0];

        [Tooltip("Số lượng tương ứng với itemIds (cùng độ dài).")]
        public int[] itemCounts = new int[0];

        [Tooltip("Chất lượng vật phẩm thưởng (0 = Phàm Phẩm).")]
        [Range(0, 6)] public int itemQuality;
    }

    /// <summary>Nhóm nhiệm vụ — chỉ dùng để lọc/sắp xếp trong UI.</summary>
    public enum QuestCategory
    {
        TanThu = 0,       // Tân thủ / hướng dẫn
        ChinhTuyen = 1,   // Nhiệm vụ chính
        Phu = 2,          // Nhiệm vụ phụ
        Ngay = 3,         // Nhiệm vụ ngày
        SuKien = 4,       // Sự kiện giới hạn
    }

    /// <summary>
    /// SCRIPTABLEOBJECT NHIỆM VỤ.
    ///
    /// TẠO: Chuột phải trong Project ▸ Create ▸ Tu Tiên ▸ Nhiệm Vụ (Quest).
    ///
    /// THIẾT KẾ: mỗi nhiệm vụ là một asset; nối chuỗi bằng `nextQuest` và khoá bằng
    /// `prerequisite`. Nhờ vậy nội dung nhiệm vụ nằm hoàn toàn trong dữ liệu — người thiết kế
    /// sửa được mà không cần lập trình viên, và không có "bảng cứng" trong code.
    ///
    /// TẠI SAO dùng MẢNG + vòng lặp `for` thay vì List + LINQ:
    /// QuestManager kiểm tra tiến độ mỗi khi có event; mảng tránh cấp phát enumerator,
    /// giữ mục tiêu GC &lt; 1 KB/s (§5.1.9 của tài liệu tối ưu).
    /// </summary>
    [CreateAssetMenu(fileName = "Quest_", menuName = "Tu Tiên/Nhiệm Vụ (Quest)", order = 60)]
    public class QuestSO : ScriptableObject
    {
        [Header("Định danh")]
        [Tooltip("ID duy nhất, chữ thường + gạch dưới. Ví dụ: quest_first_kill")]
        public string questId = "quest_id";

        public string displayName = "Nhiệm vụ mới";

        [TextArea(3, 8)]
        [Tooltip("Lời thoại / mô tả hiển thị trong panel nhiệm vụ.")]
        public string description = "Mô tả nhiệm vụ…";

        public Sprite icon;

        [Header("Phân loại")]
        public QuestCategory category = QuestCategory.TanThu;

        [Tooltip("Cấp cảnh giới tối thiểu để nhiệm vụ xuất hiện (1 = từ đầu).")]
        [Min(1)] public int requiredGlobalStage = 1;

        [Tooltip("Phải xong nhiệm vụ này trước mới mở khoá (để trống = mở ngay).")]
        public QuestSO prerequisite;

        [Tooltip("Tự nhận khi nhiệm vụ này hoàn thành (để trống = hết chuỗi).")]
        public QuestSO nextQuest;

        [Header("Mục tiêu")]
        [Tooltip("Hoàn thành khi TẤT CẢ mục tiêu đạt yêu cầu (thường chỉ cần 1).")]
        public QuestObjective[] objectives = new QuestObjective[0];

        [Header("Thưởng")]
        public QuestReward reward = new QuestReward();

        [Header("Tuỳ chọn")]
        [Tooltip("Tự nhận ngay khi đủ điều kiện, không cần bấm nhận.")]
        public bool autoAccept;

        [Tooltip("Hiện ở góc màn hình dưới dạng 'đang theo dõi'.")]
        public bool showInHudTracker = true;

        /// <summary>Tổng số bước cần làm — để tính % cho thanh tiến độ.</summary>
        public int TotalRequiredSteps
        {
            get
            {
                if (objectives == null) return 0;
                int sum = 0;
                for (int i = 0; i < objectives.Length; i++)
                    if (objectives[i] != null) sum += Mathf.Max(1, objectives[i].requiredCount);
                return sum;
            }
        }

        /// <summary>Kiểm tra cấu hình asset (dùng cho Editor validator và lúc nạp).</summary>
        public bool Validate(out string error)
        {
            if (string.IsNullOrWhiteSpace(questId)) { error = "questId rỗng"; return false; }
            if (string.IsNullOrWhiteSpace(displayName)) { error = "displayName rỗng"; return false; }
            if (objectives == null || objectives.Length == 0) { error = "chưa có mục tiêu"; return false; }

            for (int i = 0; i < objectives.Length; i++)
            {
                QuestObjective o = objectives[i];
                if (o == null) { error = $"mục tiêu #{i} null"; return false; }
                if (o.requiredCount < 1) { error = $"mục tiêu #{i} requiredCount < 1"; return false; }
                if (o.type == QuestObjectiveType.ReachStage && o.requiredGlobalStage < 1)
                { error = $"mục tiêu #{i} ReachStage cần requiredGlobalStage >= 1"; return false; }
            }

            if (reward != null && reward.itemIds != null && reward.itemIds.Length > 0)
            {
                if (reward.itemCounts == null || reward.itemCounts.Length != reward.itemIds.Length)
                { error = "reward.itemIds và reward.itemCounts phải cùng độ dài"; return false; }
            }

            error = null;
            return true;
        }
    }
}
