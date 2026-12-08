using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// BẢNG TỔNG KẾT TU LUYỆN OFFLINE ("Trong lúc bế quan ngươi đã thu được X tu vi").
    ///
    /// Luồng:
    ///   1. SaveManager.Load → CultivationManager.InitializeFromSave → tính offline → EventBus.OfflineReportReady
    ///   2. Panel này mở ra với animation mờ dần + đếm số nhảy (count-up) trong 1.2 s.
    ///   3. Người chơi bấm "Thu Nhận" → đóng, Time vẫn chạy bình thường.
    ///
    /// LƯU Ý: panel dùng unscaled time để vẫn động khi game pause.
    /// </summary>
    public class OfflineReportPanel : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text cultivationText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text capWarningText;
        [SerializeField] private Button claimButton;

        private OfflineReport _report;

        private void Awake()
        {
            if (root == null) root = gameObject;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (claimButton != null) claimButton.onClick.AddListener(Claim);
            root.SetActive(false);
        }

        private void OnEnable() => EventBus.OfflineReportReady += HandleReport;
        private void OnDisable() => EventBus.OfflineReportReady -= HandleReport;

        private void HandleReport(OfflineReport report)
        {
            _report = report;
            if (root == null) return;
            root.SetActive(true);
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            if (titleText != null) titleText.text = "BẾ QUAN XUẤT QUAN";
            if (timeText != null)
                timeText.text = $"Ngươi đã bế quan {FormatDuration(report.CountedSeconds)}.";
            if (capWarningText != null)
                capWarningText.gameObject.SetActive(report.Capped);
            if (capWarningText != null && report.Capped)
                capWarningText.text = "Đã chạm trần tích luỹ — quay lại thường xuyên để không bỏ phí linh khí.";

            StopAllCoroutines();
            StartCoroutine(CountUp(report.CultivationGained));
        }

        private IEnumerator CountUp(float total)
        {
            float t = 0f;
            const float duration = 1.2f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                k = 1f - (1f - k) * (1f - k); // ease-out
                if (cultivationText != null)
                    cultivationText.text = "+" + HudController.FormatNumber(total * k) + " tu vi";
                yield return null;
            }
            if (cultivationText != null)
                cultivationText.text = "+" + HudController.FormatNumber(total) + " tu vi";
        }

        private void Claim()
        {
            if (root != null) root.SetActive(false);
            EventBus.RaiseToast("Tiếp tục hành trình tu tiên!");
        }

        private static string FormatDuration(long seconds)
        {
            long h = seconds / 3600;
            long m = (seconds % 3600) / 60;
            if (h > 0) return $"{h} giờ {m} phút";
            if (m > 0) return $"{m} phút";
            return $"{seconds} giây";
        }
    }
}
