#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>
    /// HỘP THOẠI AN TOÀN CHO CẢ EDITOR LẪN BATCHMODE (CI / dòng lệnh).
    ///
    /// VẤN ĐỀ: `EditorUtility.DisplayDialog` trong `-batchmode` không có người bấm.
    /// Unity trả về `false` ngay (hoặc treo ở một số bản) ⇒ mọi luồng code kiểu
    ///     if (!EditorUtility.DisplayDialog("Xoá?", …)) return;
    /// sẽ ÂM THẦM bỏ qua bước đang cần chạy khi build trên CI. Đây là loại lỗi
    /// chỉ lộ ra khi build trên máy khác / GitHub Actions, không lộ trên máy dev.
    ///
    /// GIẢI PHÁP: mọi chỗ cần hộp thoại gọi qua lớp này.
    ///   • Có UI      → hiện hộp thoại như bình thường.
    ///   • Batchmode  → chỉ ghi log, và trả về giá trị mặc định hợp lý.
    /// </summary>
    public static class EditorDialogs
    {
        private static bool IsBatch => Application.isBatchMode;

        /// <summary>Thông báo đã xong. Không có người bấm thì ghi log.</summary>
        public static void Info(string title, string message)
        {
            if (IsBatch) { Debug.Log($"[{title}] {message}"); return; }
            EditorUtility.DisplayDialog(title, message, "OK");
        }

        /// <summary>Lỗi chặn tiến trình. Luôn ghi log để CI thấy.</summary>
        public static void Error(string title, string message)
        {
            Debug.LogError($"[{title}] {message}");
            if (IsBatch) return;
            EditorUtility.DisplayDialog(title, message, "Đóng");
        }

        /// <summary>
        /// Câu hỏi Có/Không.
        ///
        /// `defaultInBatch` là giá trị trả về khi không có người bấm. Chọn theo hướng AN TOÀN:
        ///   • Hành động phá huỷ (xoá asset) → false (không xoá).
        ///   • Hành động cần thiết để build được → true (cứ làm).
        /// </summary>
        public static bool Confirm(string title, string message, bool defaultInBatch = false,
                                   string ok = "Đồng ý", string cancel = "Huỷ")
        {
            if (IsBatch)
            {
                Debug.Log($"[{title}] (batchmode) → mặc định {(defaultInBatch ? "ĐỒNG Ý" : "HUỶ")}: {message}");
                return defaultInBatch;
            }

            return EditorUtility.DisplayDialog(title, message, ok, cancel);
        }
    }
}
#endif
