using System.Collections;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// RUNG MÀN HÌNH khi sét giáng / bạo kích / quái nổ.
    ///
    /// TỐI ƯU MOBILE:
    ///   - Rung bằng cách dời vị trí CAMERA (pixel-snapped), không dùng Cinemachine
    ///     để tránh phụ thuộc package và tránh re-render toàn canvas UI.
    ///   - Chạy trên unscaled time để vẫn rung khi Time.timeScale = 0 (hit-stop).
    ///   - Có trần cường độ để không gây chóng mặt / không phá Pixel Perfect (rung chẵn pixel).
    ///
    /// CÁCH GẮN: đặt script lên Main Camera (hoặc object cha của Camera).
    /// </summary>
    public class CameraShaker : MonoBehaviour
    {
        [Header("Cấu hình")]
        [Tooltip("Đơn vị pixel art: rung 1 = 1 pixel (khớp chuẩn Pixel Perfect).")]
        [SerializeField] private float maxAmplitudePixels = 3f;
        [SerializeField] private float defaultDuration = 0.2f;
        [SerializeField] private bool snapToPixelGrid = true;
        [Tooltip("Tần số rung (Hz) — 25–30 là đủ, cao hơn gây nhức mắt.")]
        [SerializeField] private float frequency = 28f;

        private Transform _cam;
        private Vector3 _basePos;
        private Coroutine _shakeRoutine;
        private float _remaining;
        private float _amplitudePixels;

        private void Awake()
        {
            _cam = transform;
            _basePos = _cam.localPosition;
        }

        /// <summary>Rung với biên độ (pixel art) và thời gian (giây).</summary>
        public void Shake(float duration, float amplitudePixels)
        {
            _amplitudePixels = Mathf.Min(Mathf.Max(_amplitudePixels, amplitudePixels), maxAmplitudePixels);
            _remaining = Mathf.Max(_remaining, duration > 0f ? duration : defaultDuration);

            if (_shakeRoutine == null)
                _shakeRoutine = StartCoroutine(ShakeRoutine());
        }

        public void ShakeLight() => Shake(0.12f, 1f);
        public void ShakeHeavy() => Shake(0.3f, 3f);

        private IEnumerator ShakeRoutine()
        {
            float t = 0f;
            while (_remaining > 0f)
            {
                _remaining -= Time.unscaledDeltaTime;
                t += Time.unscaledDeltaTime * frequency;

                // Giảm dần biên độ theo thời gian còn lại (hết rung mượt, không giật cục).
                float amp = _amplitudePixels * Mathf.Clamp01(_remaining / defaultDuration);

                // Nhiễu 2 trục lệch pha, không dùng Random để không "nhảy" khó chịu.
                float x = Mathf.Sin(t * 1.7f) * amp;
                float y = Mathf.Sin(t * 2.3f + 1.1f) * amp;

                // Chuyển pixel art → world unit theo PPU 16.
                const float pixelsToUnits = 1f / 16f;
                Vector3 offset = new Vector3(x, y, 0f) * pixelsToUnits;

                if (snapToPixelGrid)
                {
                    offset.x = Mathf.Round(offset.x * 16f) / 16f;
                    offset.y = Mathf.Round(offset.y * 16f) / 16f;
                }

                _cam.localPosition = _basePos + offset;
                yield return null;
            }

            _cam.localPosition = _basePos;
            _amplitudePixels = 0f;
            _shakeRoutine = null;
        }

        /// <summary>Counter-shake: rung nhẹ NGƯỢC chiều để "đỡ" cú đánh (dùng cho hit-stop quan trọng).</summary>
        public void Recoil(float amount)
        {
            StartCoroutine(RecoilRoutine(amount));
        }

        private IEnumerator RecoilRoutine(float amount)
        {
            Vector3 dir = new Vector3(-amount, 0.3f * amount, 0f) / 16f;
            float t = 0f;
            while (t < 0.15f)
            {
                t += Time.unscaledDeltaTime;
                _cam.localPosition = _basePos + dir * (1f - t / 0.15f);
                yield return null;
            }
            _cam.localPosition = _basePos;
        }
    }
}
