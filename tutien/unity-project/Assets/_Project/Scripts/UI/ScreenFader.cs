using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// CHUYỂN CẢNH & LÀM MỜ MÀN HÌNH — thành phần "game feel" rẻ nhất nhưng hiệu quả nhất.
    ///
    /// Dùng cho:
    ///   1. Vào/ra bí cảnh (Cave_Stage ⇄ SecretRealm_01) — tránh thấy scene "pop" đột ngột.
    ///   2. Fade to black khi chết / hồi sinh.
    ///   3. Hiệu ứng "màn đêm buông" trước độ kiếp.
    ///
    /// TỐI ƯU: 1 Image full-screen + CanvasGroup; KHÔNG dùng shader/Blit ⇒ không tốn draw call
    /// thêm ngoài 1 lần vẽ sprite đen. Coroutine chạy unscaled (timeScale có thể = 0 khi pause).
    ///
    /// GẮN: Canvas (cao nhất) / Image màu đen phủ toàn màn hình (Raycast Target = OFF khi không fade).
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        [Header("Tham chiếu")]
        [SerializeField] private Image fadeImage;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Cấu hình")]
        [SerializeField] private float defaultFadeTime = 0.45f;
        [SerializeField] private Color fadeColor = Color.black;

        private Coroutine _routine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSingleton() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (fadeImage == null) fadeImage = GetComponentInChildren<Image>();
            if (canvasGroup == null && fadeImage != null) canvasGroup = fadeImage.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

            if (fadeImage != null) fadeImage.color = fadeColor;
            SetAlpha(0f);
            canvasGroup.blocksRaycasts = false;
        }

        // ------------------------------------------------------------------

        /// <summary>Mờ dần sang đen (fade out) rồi gọi callback — dùng trước khi load scene.</summary>
        public void FadeOut(Action onComplete = null, float duration = -1f)
        {
            RunFade(0f, 1f, true, onComplete, duration);
        }

        /// <summary>Hiện dần từ đen (fade in) — gọi ở Start() của scene mới.</summary>
        public void FadeIn(float duration = -1f)
        {
            RunFade(1f, 0f, false, null, duration);
        }

        /// <summary>Hiện dần + chặn chạm (dùng khi vào scene mới cần khoá input 1 nhịp).</summary>
        public void FadeInBlocking(float duration = -1f)
        {
            RunFade(1f, 0f, true, null, duration);
        }

        /// <summary>Nạp scene có fade: đen dần → load → sáng dần (qua SceneManager).</summary>
        public void LoadSceneWithFade(string sceneName, float duration = -1f)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("[ScreenFader] Tên scene rỗng.");
                return;
            }

            FadeOut(() =>
            {
                // SceneManager.LoadScene đồng bộ — với scene nhỏ (< 2 s) là đủ.
                // Scene lớn: dùng LoadSceneAsync + allowSceneActivation (xem ghi chú dưới).
                SceneManager.LoadScene(sceneName);
                // Không gọi FadeIn ở đây: object này nằm ở scene cũ (nếu không DontDestroyOnLoad).
            }, duration);
        }

        /// <summary>Fade không đổi scene (ví dụ: nhá đen khi trúng đòn nặng).</summary>
        public void Flash(float duration = 0.18f)
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(FlashRoutine(duration));
        }

        // ------------------------------------------------------------------
        //  COROUTINE
        // ------------------------------------------------------------------

        private void RunFade(float from, float to, bool blockRaycasts, Action onComplete, float duration)
        {
            if (!isActiveAndEnabled)
            {
                // Không thể StartCoroutine khi object inactive — set thẳng để không kẹt màn hình đen.
                SetAlpha(to);
                onComplete?.Invoke();
                return;
            }

            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(FadeRoutine(from, to, blockRaycasts, onComplete,
                                                  duration > 0f ? duration : defaultFadeTime));
        }

        private IEnumerator FadeRoutine(float from, float to, bool blockRaycasts, Action onComplete, float duration)
        {
            canvasGroup.blocksRaycasts = blockRaycasts;
            float t = 0f;
            SetAlpha(from);

            while (t < duration)
            {
                // unscaledDeltaTime: fade vẫn chạy khi Time.timeScale = 0 (pause, độ kiếp).
                t += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)));
                yield return null;
            }

            SetAlpha(to);
            // Chỉ chặn chạm khi màn hình còn đen; fade-in xong phải nhả ra.
            canvasGroup.blocksRaycasts = blockRaycasts && to > 0.01f;
            _routine = null;
            onComplete?.Invoke();
        }

        private void SetAlpha(float a)
        {
            if (canvasGroup != null) canvasGroup.alpha = a;
            if (fadeImage != null)
            {
                Color c = fadeColor;
                c.a = a;
                fadeImage.color = c;
            }
        }
    }
}
