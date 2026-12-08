using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// TOAST — thông báo ngắn trượt lên ở 1/3 dưới màn hình ("Nhận Linh Thảo ×2", "Túi đồ đã đầy!"…).
    ///
    /// TỐI ƯU: pool 3 label TMP dùng lại; không Instantiate/Destroy mỗi thông báo.
    /// Chống spam: nếu có toast đang chạy cùng text, chỉ reset thời gian (không xếp chồng).
    ///
    /// GẮN: Canvas/SafeArea/Panel_Toast với CanvasGroup. Kéo 3 TMP_Text (3 dòng luân phiên)
    /// hoặc để trống — script tự sinh label con nếu không gán.
    /// </summary>
    public class ToastUI : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text[] labels = new TMP_Text[3];

        [Header("Cấu hình")]
        [SerializeField] private float showDuration = 2.2f;
        [SerializeField] private float fadeDuration = 0.25f;

        private struct ToastEntry
        {
            public string Text;
            public float Age;
            public bool Active;
        }

        private ToastEntry[] _entries;
        private int _cursor;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            _entries = new ToastEntry[labels.Length > 0 ? labels.Length : 1];

            // Nếu chưa gán label, tự tạo 1 để game vẫn chạy được.
            if (labels.Length == 0 || labels[0] == null)
            {
                var go = new GameObject("ToastLabel", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 30;
                tmp.alignment = TextAlignmentOptions.Center;
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.1f, 0.18f);
                rt.anchorMax = new Vector2(0.9f, 0.3f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                labels = new[] { tmp };
                _entries = new ToastEntry[1];
            }

            for (int i = 0; i < labels.Length; i++)
                if (labels[i] != null) SetAlpha(labels[i], 0f);
            if (canvasGroup != null) canvasGroup.blocksRaycasts = false;
        }

        private void OnEnable() => EventBus.Toast += Show;
        private void OnDisable() => EventBus.Toast -= Show;

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            // Nếu trùng text đang hiện: reset đồng hồ thay vì xếp chồng.
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Active && _entries[i].Text == message)
                {
                    _entries[i] = new ToastEntry { Text = message, Age = 0f, Active = true };
                    return;
                }
            }

            int idx = _cursor % _entries.Length;
            _cursor++;
            _entries[idx] = new ToastEntry { Text = message, Age = 0f, Active = true };
            if (labels[idx] != null) labels[idx].text = message;
        }

        /// <summary>Đổi alpha cả chữ lẫn màu vertex (TMP cần cả hai để không bị "bóng ma").</summary>
        private static void SetAlpha(TMP_Text label, float a)
        {
            Color c = label.color;
            c.a = a;
            label.color = c;
            label.alpha = a;   // thuộc tính riêng của TMP (float)
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; // toast vẫn chạy khi game pause
            for (int i = 0; i < _entries.Length; i++)
            {
                if (!_entries[i].Active) continue;
                _entries[i].Age += dt;

                float age = _entries[i].Age;
                float alpha;
                if (age < fadeDuration) alpha = age / fadeDuration;
                else if (age > showDuration - fadeDuration) alpha = Mathf.Clamp01((showDuration - age) / fadeDuration);
                else alpha = 1f;

                if (labels[i] != null)
                {
                    SetAlpha(labels[i], alpha);
                    // Trượt nhẹ lên 12px trong 0.3s đầu.
                    var rt = labels[i].rectTransform;
                    rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, Mathf.Lerp(-8f, 0f, Mathf.Clamp01(age / 0.3f)));
                }

                if (age >= showDuration)
                {
                    _entries[i].Active = false;
                    if (labels[i] != null) SetAlpha(labels[i], 0f);
                }
            }
        }
    }
}
