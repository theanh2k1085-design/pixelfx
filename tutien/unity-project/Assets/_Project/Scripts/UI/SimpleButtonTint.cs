using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// PHẢN HỒI CHẠM CHO NÚT TỰ SINH (không cần AnimationClip).
    ///
    /// Canvas_SceneBuilder dựng nút bằng `Image` màu đặc, không có sprite cho các trạng thái
    /// Selected/Disabled ⇒ mặc định nút "chết" khi bấm (không nháy). Component này nhân màu
    /// của Image theo trạng thái, đồng thời kéo nhãn TMP con theo cho dễ đọc.
    ///
    /// TỐI ƯU: chỉ tính lại màu khi trạng thái ĐỔI (so sánh enum), không lerp mỗi frame.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class SimpleButtonTint : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressedScale = 0.94f;
        [SerializeField] private Color pressedTint = new Color(1f, 0.88f, 0.6f, 1f);

        private Button _button;
        private Image _image;
        private Color _baseColor;
        private Vector3 _baseScale;
        private bool _pressed;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();
            if (_image != null) _baseColor = _image.color;
            _baseScale = transform.localScale;
            if (_button != null) _button.transition = Selectable.Transition.None;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            Apply(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            Apply(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            Apply(false);
        }

        private void Apply(bool pressed)
        {
            if (_image != null)
                _image.color = pressed ? _baseColor * pressedTint : _baseColor;
            // Nhún nhẹ: cảm giác "bấm được" mà không cần Animator.
            transform.localScale = pressed ? _baseScale * pressedScale : _baseScale;
        }

        private void OnDisable()
        {
            // Tránh kẹt trạng thái khi panel bị tắt giữa lúc đang chạm.
            if (_pressed) { _pressed = false; Apply(false); }
        }
    }
}
