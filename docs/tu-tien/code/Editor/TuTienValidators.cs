#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>
    /// Menu "Tu Tiên ▸ 2. Validate Data": quét toàn bộ ScriptableObject và in lỗi ra Console.
    /// Chạy trước mỗi lần Build để không phát hành bản có cảnh giới thiếu số.
    /// </summary>
    public static class TuTienValidators
    {
        [MenuItem("Tu Tiên/2. Validate Data", priority = 20)]
        public static void ValidateAll()
        {
            var gb = Resources.Load<GameBalance>("Data/GameBalance");
            if (gb == null)
            {
                Debug.LogError("Không tìm thấy Resources/Data/GameBalance.asset. Chạy Tu Tiên ▸ 1. Import Realm Table trước.");
                return;
            }

            var errors = new System.Collections.Generic.List<string>();
            gb.ValidateAll(errors);

            int total = gb.TotalStages;
            if (total != 42)
                errors.Add($"Tổng số bậc = {total}, cần đúng 42 (1 + 9 + 8×4).");

            if (errors.Count == 0)
                Debug.Log($"[TuTienValidators] OK — dữ liệu hợp lệ. {gb.RealmsOrdered.Length} cảnh giới, {total} bậc, " +
                          $"{gb.items?.Length ?? 0} vật phẩm, {gb.recipes?.Length ?? 0} đan phương.");
            else
                foreach (string e in errors) Debug.LogError("[TuTienValidators] " + e);
        }

        [MenuItem("Tu Tiên/3. Tạo Folder Chuẩn", priority = 30)]
        public static void CreateFolderStructure()
        {
            string[] folders =
            {
                "Assets/_Project/Art/Characters", "Assets/_Project/Art/Enemies", "Assets/_Project/Art/Tiles",
                "Assets/_Project/Art/VFX", "Assets/_Project/Art/UI", "Assets/_Project/Art/Generated",
                "Assets/_Project/Audio/Music", "Assets/_Project/Audio/SFX",
                "Assets/_Project/Prefabs/Enemies", "Assets/_Project/Prefabs/VFX", "Assets/_Project/Prefabs/UI",
                "Assets/_Project/Resources/Data", "Assets/_Project/Resources/Atlas",
                "Assets/_Project/Scenes", "Assets/_Project/ScriptableObjects/Realms",
                "Assets/_Project/ScriptableObjects/Items", "Assets/_Project/ScriptableObjects/Manuals",
                "Assets/_Project/ScriptableObjects/Recipes", "Assets/_Project/Scripts",
            };
            foreach (string f in folders)
                if (!AssetDatabase.IsValidFolder(f))
                {
                    string parent = System.IO.Path.GetDirectoryName(f)?.Replace('\\', '/');
                    string name = System.IO.Path.GetFileName(f);
                    if (!string.IsNullOrEmpty(parent)) AssetDatabase.CreateFolder(parent, name);
                }
            AssetDatabase.Refresh();
            Debug.Log("[TuTien] Đã tạo cấu trúc thư mục chuẩn.");
        }

        [MenuItem("Tu Tiên/4. Xuất JSON bảng cảnh giới (debug)", priority = 40)]
        public static void DumpRealmJson()
        {
            var gb = Resources.Load<GameBalance>("Data/GameBalance");
            if (gb == null) { Debug.LogError("Thiếu GameBalance."); return; }

            var sb = new System.Text.StringBuilder(8192);
            sb.Append("{\"stages\":[");
            int stage = 1;
            foreach (var realm in gb.RealmsOrdered)
            {
                for (int i = 0; i < realm.SubStageCount; i++, stage++)
                {
                    var s = realm.GetSubStage(i);
                    if (stage > 1) sb.Append(',');
                    sb.Append($"{{\"stage\":{stage},\"realm\":\"{realm.displayName}\",\"name\":\"{s.name}\"," +
                              $"\"req\":{s.requiredCultivation},\"hp\":{s.maxHealth},\"atk\":{s.attack},\"def\":{s.defense}}}");
                }
            }
            sb.Append("]}");
            string path = System.IO.Path.Combine(Application.dataPath, "../realm_dump.json");
            System.IO.File.WriteAllText(path, sb.ToString());
            Debug.Log("[TuTien] Đã xuất " + path);
        }
    }
}
#endif
