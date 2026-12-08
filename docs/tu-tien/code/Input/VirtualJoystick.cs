using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// VIRTUAL JOYSTICK CẢM ỨNG ĐA ĐIỂM (multi-touch).
    ///
    /// VẤN ĐỀ THƯỜNG GẶP: dùng Input.GetMouseButton làm joystick "ăn" luôn ngón tay
    /// đang bấm nút kỹ năng ⇒ nhân vật chạy loạn khi bắn chiêu.
    ///
    /// GIẢI PHÁP:
    ///   - Kế thừa IPointerDownHandler / IDragHandler / IPointerUpHandler của EventSystem
    ///     ⇒ EventSystem tự tách pointerId, mỗi ngón là một pointer độc lập.
    ///   - `activePointerId` chỉ nhận sự kiện từ đúng ngón đã bắt đầu trên joystick.
    ///   - Chết vùng (dead zone) 15% để tránh rung tay.
    ///   - Nền joystick FLOATING (theo ngón) hoặc FIXED (cố định) — cấu hình được.
    ///
    /// ĐỂ DÙNG:
    ///   1. Tạo Canvas → GameObject "Joystick" (RectTransform 200×200, Image trong suốt,
    ///      Raycast Target = ON) ở góc trái dưới.
    ///   2. Con "Background" (Image mờ 96×96), con "Handle" (Image đặc 56×56).
    ///      background/handle PHẢI là con trực tiếp của Joystick (khác local space).
    ///   3. Gắn script này lên "Joystick", kéo Background/Handle vào field.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Tham chiếu UI")]
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;

        [Header("Cấu hình")]
        [Tooltip("Bán kính di chuyển của tay cầm (pixel UI).")]
        [SerializeField] private float handleRange = 90f;
        [Range(0f, 0.5f)] [SerializeField] private float deadZone = 0.15f;
        [Tooltip("Nếu bật, joystick di chuyển theo ngón tay (floating). Nếu tắt, cố định.")]
        [SerializeField] private bool floatingMode = true;
        [Tooltip("Bán kính vùng chạm tối đa khi floating (pixel UI). 0 = toàn bộ nửa trái màn hình.")]
        [SerializeField] private float floatingRadius = 260f;

        [Header("Phản hồi")]
        [SerializeField] private bool hapticOnMove = false;

        private RectTransform _rect;
        private Canvas _canvas;
        private Vector2 _input;
        private Vector2 _neutralAnchoredPos;
        private int _activePointerId = -1;
        private bool _wasHapticFired;

        /// <summary>Hướng di chuyển đã chuẩn hoá (−1..1). PlayerController đọc mỗi frame.</summary>
        public Vector2 Input => _input;
        public bool IsActive => _activePointerId >= 0;

        private void OnEnable()
        {
            // Vị trí tay cầm phải quay về giữa NỀN, không phải về tâm RectTransform của script.
            if (handle != null && background != null)
                handle.anchoredPosition = background.rect.center;
        }

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            if (background == null) background = _rect;
            _neutralAnchoredPos = background.anchoredPosition;
            SetHandle(Vector2.zero);   // tay cầm về giữa nền
        }

        // ------------------------------------------------------------------
        //  EVENT SYSTEM
        // ------------------------------------------------------------------

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId >= 0) return; // đã có ngón khác điều khiển
            _activePointerId = eventData.pointerId;

            if (floatingMode)
            {
                // Đặt nền joystick về vị trí ngón tay (trong vùng cho phép).
                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)background.parent, eventData.position,
                    _canvas != null && _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera,
                    out localPoint);

                Vector2 clamped = localPoint;
                float maxDist = floatingRadius;
                if (maxDist > 0f && clamped.magnitude > maxDist) clamped = clamped.normalized * maxDist;
                background.anchoredPosition = clamped;
            }

            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;

            // Quy đổi vị trí ngón tay về local space của BACKGROUND (anchor/pivot đều được).
            Vector2 localPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position,
                _canvas != null && _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera,
                out localPoint);

            // Với anchor/pivot 0.5, rect.center = (0,0) và vị trí chuột khi chạm giữa = (0,0) — không cần trừ.
            // Nếu bạn đổi pivot của background khác 0.5, thêm (0.5−pivot)×sizeRect tại đây.

            Vector2 clamped = Vector2.ClampMagnitude(localPoint, handleRange);
            SetHandle(clamped);

            Vector2 normalized = clamped / handleRange;
            _input = normalized.magnitude < deadZone ? Vector2.zero : normalized;

            // Haptic 1 lần khi vượt deadzone (tránh rung liên tục).
            if (hapticOnMove && !_wasHapticFired && _input != Vector2.zero)
            {
                _wasHapticFired = true;
#if UNITY_ANDROID && !UNITY_EDITOR
                Handheld.Vibrate();
#endif
            }
            if (_input == Vector2.zero) _wasHapticFired = false;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = -1;
            _input = Vector2.zero;
            SetHandle(Vector2.zero);
            if (floatingMode) background.anchoredPosition = _neutralAnchoredPos;
            _wasHapticFired = false;
        }

        /// <summary>Đặt tay cầm theo offset từ tâm nền (background có thể bị dời khi floating).</summary>
        private void SetHandle(Vector2 offsetFromCenter)
        {
            if (handle == null) return;
            Vector2 center = background != null ? background.rect.center : Vector2.zero;
            handle.anchoredPosition = center + offsetFromCenter;
        }

        private void OnDisable()
        {
            _activePointerId = -1;
            _input = Vector2.zero;
        }
    }
}
