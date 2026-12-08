using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// NÉ TAI THỎ / NỐT RUỒI / THANH ĐIỀU HƯỚNG ANDROID.
    ///
    /// Gắn lên một RectTransform cha (thường là "SafeArea" nằm dưới Canvas).
    /// Script đọc Screen.safeArea (Unity chuẩn hoá đơn vị pixel theo màn hình)
    /// → đổi thành anchor 0..1 → gán anchorMin/anchorMax của RectTransform.
    ///
    /// LƯU Ý:
    ///   - Phải đặt anchorMin/anchorMax của con (thanh HUD) là stretch để hưởng lợi.
    ///   - Khi xoay máy / gập màn hình (foldable), OnRectTransformDimensionsChange sẽ chạy lại.
    ///   - Dùng 1 script duy nhất, không đẻ thêm Canvas con cho từng panel.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DefaultExecutionOrder(100)]
    public class SafeAreaHandler : MonoBehaviour
    {
        [Tooltip("Đệm thêm (pixel) vào vùng an toàn để UI không dính sát mép.")]
        [SerializeField] private Vector2 extraPadding = new Vector2(4f, 4f);

        private RectTransform _rect;
        private Rect _lastSafeArea;
        private ScreenOrientation _lastOrientation;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            Apply();
        }

        private void OnEnable() => Apply();

        private void Update()
        {
            // Kiểm tra rẻ: chỉ khi safeArea/màn hình/orientation đổi mới tính lại.
            if (Screen.safeArea != _lastSafeArea ||
                Screen.orientation != _lastOrientation ||
                Screen.width != _lastScreenSize.x || Screen.height != _lastScreenSize.y)
            {
                Apply();
            }
        }

        private void OnRectTransformDimensionsChange() => Apply();

        private void Apply()
        {
            if (_rect == null) return;

            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastOrientation = Screen.orientation;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;

            // Chuẩn hoá theo kích thước màn hình hiện tại (có thể là 0 khi bắt đầu frame đầu).
            if (Screen.width <= 0 || Screen.height <= 0) return;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            // Đệm thêm (chuẩn hoá).
            if (Screen.width > 0) { min.x += extraPadding.x / Screen.width; max.x -= extraPadding.x / Screen.width; }
            if (Screen.height > 0) { min.y += extraPadding.y / Screen.height; max.y -= extraPadding.y / Screen.height; }

            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }

        /// <summary>Cho phép bật/tắt đệm khi UI cần sát mép (màn hình ngang).</summary>
        public void SetExtraPadding(Vector2 padding)
        {
            extraPadding = padding;
            Apply();
        }
    }
}
