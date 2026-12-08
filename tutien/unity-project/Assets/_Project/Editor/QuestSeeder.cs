#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>
    /// SINH CHUỖI NHIỆM VỤ TÂN THỦ (7 nhiệm vụ) — để người chơi mới KHÔNG bị "thả vào
    /// động phủ trống không biết làm gì".
    ///
    /// CHUỖI:
    ///   1. Khai mở linh căn    — đạt bậc 2               → 200 tu vi
    ///   2. Hái linh thảo       — thu thập 3 herb_linh_thao → 2 Tụ Khí Đan
    ///   3. Luyện đan đầu tay   — luyện 1 đan thành công   → 150 linh thạch
    ///   4. Sát yêu thú         — diệt 3 yeu_thu_lang      → 500 tu vi + 100 linh thạch
    ///   5. Tĩnh tọa ngộ đạo    — thiền 30 giây            → 300 tu vi
    ///   6. Đột phá lần đầu     — đột phá thành công 1 lần → 2 Hồi Huyết Đan
    ///   7. Bậc 5 — mở bí cảnh  — đạt bậc 5              → 1000 linh thạch + 800 tu vi
    ///
    /// MENU: Tu Tiên ▸ 5c. Seed Nhiệm Vụ Tân Thủ
    ///
    /// AN TOÀN: chạy lại nhiều lần không tạo trùng (asset đã có thì ghi đè field, nối lại
    /// chuỗi nextQuest). Không xoá QuestSO bạn tự tạo.
    /// </summary>
    public static class QuestSeeder
    {
        private const string QuestFolder = "Assets/_Project/Resources/Data/Quests";
        private const string GbPath = "Assets/_Project/Resources/Data/GameBalance.asset";

        [MenuItem("Tu Tiên/5c. Seed Nhiệm Vụ Tân Thủ", priority = 52)]
        public static void SeedQuests()
        {
            if (AssetDatabase.LoadAssetAtPath<GameBalance>(GbPath) == null)
            {
                EditorDialogs.Error("Thiếu GameBalance",
                    "Chạy trước: Tu Tiên ▸ 1. Import Realm Table (CSV)");
                return;
            }

            EnsureFolder(QuestFolder);

            // ----- Tạo 7 asset -----
            QuestSO q1 = CreateQuest("Quest_01_LinhCan", "Khai mở linh căn",
                "Ngưng thần cảm ứng linh khí trời đất. Mỗi bậc cảnh giới là một lần thoát thai hoán cốt.",
                QuestCategory.TanThu, 1,
                new QuestObjective { type = QuestObjectiveType.ReachStage, requiredGlobalStage = 2, requiredCount = 1 },
                new QuestReward { cultivationExp = 200 }, autoAccept: true);

            QuestSO q2 = CreateQuest("Quest_02_HaiThao", "Hái linh thảo",
                "Linh thảo mọc quanh động phủ. Hãy hái 3 bụi để pha chế đan dược đầu tiên.",
                QuestCategory.TanThu, 1,
                new QuestObjective { type = QuestObjectiveType.CollectItem, targetId = "herb_linh_thao", requiredCount = 3 },
                new QuestReward { itemIds = new[] { "pill_tu_khi_1" }, itemCounts = new[] { 2 }, itemQuality = 1 });

            QuestSO q3 = CreateQuest("Quest_03_LuyenDan", "Luyện đan đầu tay",
                "Lò đan trong động phủ đã nguội lạnh nhiều năm. Hãy khai lò và luyện thành công một viên đan.",
                QuestCategory.TanThu, 1,
                new QuestObjective { type = QuestObjectiveType.BrewPill, requiredCount = 1 },
                new QuestReward { spiritStones = 150, cultivationExp = 100 });

            QuestSO q4 = CreateQuest("Quest_04_SatYeu", "Trừ yêu bảo vệ động phủ",
                "Yêu thú lang quần quanh khu rừng phía bắc. Diệt 3 con để dọn đường đi lại.",
                QuestCategory.TanThu, 2,
                new QuestObjective { type = QuestObjectiveType.KillEnemy, targetId = "yeu_thu_lang", requiredCount = 3 },
                new QuestReward
                {
                    cultivationExp = 500,
                    spiritStones = 100,
                });

            QuestSO q5 = CreateQuest("Quest_05_TinhToa", "Tĩnh tọa ngộ đạo",
                "Ngồi thiền 30 giây. Linh khí sẽ tự chảy vào kinh mạch — đây là nguồn tu vi bền vững nhất.",
                QuestCategory.TanThu, 2,
                new QuestObjective { type = QuestObjectiveType.MeditateSeconds, requiredCount = 30 },
                new QuestReward { cultivationExp = 300 });

            QuestSO q6 = CreateQuest("Quest_06_DotPha", "Lần đột phá đầu tiên",
                "Tu vi đã đầy. Bấm nút ĐỘT PHÁ để vượt ải — lần đầu tiên sẽ không có lôi kiếp.",
                QuestCategory.TanThu, 3,
                new QuestObjective { type = QuestObjectiveType.Breakthrough, requiredCount = 1 },
                new QuestReward
                {
                    itemIds = new[] { "pill_hoi_huyet_1" },
                    itemCounts = new[] { 2 },
                    itemQuality = 1,
                });

            QuestSO q7 = CreateQuest("Quest_07_BiCanh", "Bậc 5 — mở bí cảnh",
                "Đạt bậc cảnh giới 5 để đủ sức bước vào bí cảnh phía nam động phủ.",
                QuestCategory.ChinhTuyen, 5,
                new QuestObjective { type = QuestObjectiveType.ReachStage, requiredGlobalStage = 5, requiredCount = 1 },
                new QuestReward { spiritStones = 1000, cultivationExp = 800 });

            // ----- Nối chuỗi -----
            q1.nextQuest = q2; q2.prerequisite = q1;
            q2.nextQuest = q3; q3.prerequisite = q2;
            q3.nextQuest = q4; q4.prerequisite = q3;
            q4.nextQuest = q5; q5.prerequisite = q4;
            q5.nextQuest = q6; q6.prerequisite = q5;
            q6.nextQuest = q7; q7.prerequisite = q6;

            // ----- Gán vào GameBalance -----
            GameBalance gb = AssetDatabase.LoadAssetAtPath<GameBalance>(GbPath);
            if (gb != null)
            {
                gb.quests = new[] { q1, q2, q3, q4, q5, q6, q7 };
                EditorUtility.SetDirty(gb);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[QuestSeeder] ✅ Đã tạo 7 nhiệm vụ tân thủ tại Resources/Data/Quests.\n" +
                      "  • Gán vào GameBalance.quests để QuestManager tự tìm.\n" +
                      "  • Bấm Play: tracker góc phải hiện '▸ Khai mở linh căn  0%'.\n" +
                      "  • Nút NHIỆM VỤ trên HUD mở bảng đầy đủ.");
        }

        [MenuItem("Tu Tiên/5d. Xoá nhiệm vụ do Seeder tạo", priority = 53)]
        public static void DeleteSeededQuests()
        {
            if (!AssetDatabase.IsValidFolder(QuestFolder)) return;
            // defaultInBatch = false → CI không tự xoá dữ liệu.
            if (!EditorDialogs.Confirm("Xoá nhiệm vụ mẫu?",
                    "Xoá toàn bộ QuestSO trong Resources/Data/Quests.\n" +
                    "Nhiệm vụ bạn tự tạo ở thư mục khác KHÔNG bị ảnh hưởng.",
                    defaultInBatch: false, ok: "Xoá", cancel: "Huỷ"))
                return;

            string[] guids = AssetDatabase.FindAssets("t:QuestSO", new[] { QuestFolder });
            for (int i = 0; i < guids.Length; i++)
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guids[i]));

            GameBalance gb = AssetDatabase.LoadAssetAtPath<GameBalance>(GbPath);
            if (gb != null) { gb.quests = new QuestSO[0]; EditorUtility.SetDirty(gb); }

            AssetDatabase.SaveAssets();
            Debug.Log($"[QuestSeeder] Đã xoá {guids.Length} nhiệm vụ mẫu.");
        }

        // ==================================================================
        //  TIỆN ÍCH
        // ==================================================================

        private static QuestSO CreateQuest(string assetName, string displayName, string description,
                                           QuestCategory category, int requiredStage,
                                           QuestObjective objective, QuestReward reward,
                                           bool autoAccept = false)
        {
            string path = $"{QuestFolder}/{assetName}.asset";
            QuestSO q = AssetDatabase.LoadAssetAtPath<QuestSO>(path);
            bool isNew = q == null;
            if (isNew) q = ScriptableObject.CreateInstance<QuestSO>();

            q.questId = assetName.Replace("Quest_", "quest_").ToLowerInvariant();
            q.displayName = displayName;
            q.description = description;
            q.category = category;
            q.requiredGlobalStage = Mathf.Max(1, requiredStage);
            q.objectives = new[] { objective };
            q.reward = reward;
            q.autoAccept = autoAccept;
            q.showInHudTracker = true;

            if (isNew) AssetDatabase.CreateAsset(q, path);
            else EditorUtility.SetDirty(q);

            return q;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
